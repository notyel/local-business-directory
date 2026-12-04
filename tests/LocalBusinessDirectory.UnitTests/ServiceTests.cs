using System.ComponentModel.DataAnnotations;
using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Common;
using LocalBusinessDirectory.Application.Common.Validation;
using LocalBusinessDirectory.Application.Directory;
using LocalBusinessDirectory.Application.Engagement;
using LocalBusinessDirectory.Application.Identity;
using LocalBusinessDirectory.Application.Notifications;
using LocalBusinessDirectory.Application.Resources;
using LocalBusinessDirectory.Domain.Businesses;
using LocalBusinessDirectory.Domain.Engagement;
using LocalBusinessDirectory.Domain.Operations;
using LocalBusinessDirectory.Infrastructure;
using LocalBusinessDirectory.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LocalBusinessDirectory.UnitTests;

[TestClass]
public sealed class FavoriteServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 15, 0, 0, DateTimeKind.Utc);
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _businessId = Guid.NewGuid();
    private readonly Mock<IFavoriteRepository> _favorites = new();
    private readonly Mock<IBusinessRepository> _businesses = new();
    private readonly Mock<IDirectoryService> _directory = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IClock> _clock = new();

    private FavoriteService CreateService()
    {
        _clock.SetupGet(c => c.UtcNow).Returns(Now);
        return new FavoriteService(_favorites.Object, _businesses.Object, _directory.Object, _unitOfWork.Object, _clock.Object);
    }

    private void SetupBusiness(BusinessStatus status) =>
        _businesses.Setup(b => b.FindAsync(_businessId, It.IsAny<CancellationToken>())).ReturnsAsync(new Business { Status = status });

    [TestMethod]
    public async Task Adding_a_favorite_saves_it_and_returns_the_new_count()
    {
        // Arrange
        SetupBusiness(BusinessStatus.Published);
        _businesses.Setup(b => b.RecalculateFavoritesAsync(_businessId, It.IsAny<CancellationToken>())).ReturnsAsync(7);
        var service = CreateService();

        // Act
        var result = await service.SetAsync(_userId, _businessId, favorite: true);

        // Assert
        Assert.AreEqual(new FavoriteToggleResult(true, 7), result.Value);
        _favorites.Verify(f => f.Add(It.Is<Favorite>(x => x.UserId == _userId && x.BusinessId == _businessId && x.CreatedAt == Now)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Losing_the_race_against_another_request_is_idempotent()
    {
        // Arrange
        SetupBusiness(BusinessStatus.Published);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new UniqueConstraintException("pk_favorites", new InvalidOperationException()));
        _businesses.Setup(b => b.RecalculateFavoritesAsync(_businessId, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = CreateService();

        // Act
        var result = await service.SetAsync(_userId, _businessId, favorite: true);

        // Assert
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(1, result.Value!.FavoriteCount);
    }

    [TestMethod]
    public async Task Unexpected_errors_are_not_swallowed()
    {
        // Arrange
        SetupBusiness(BusinessStatus.Published);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());
        var service = CreateService();

        // Act
        var act = () => service.SetAsync(_userId, _businessId, favorite: true);

        // Assert
        await Assert.ThrowsExactlyAsync<TimeoutException>(act);
    }

    [TestMethod]
    public async Task Suspended_businesses_cannot_be_favorited()
    {
        // Arrange
        SetupBusiness(BusinessStatus.Suspended);
        var service = CreateService();

        // Act
        var result = await service.SetAsync(_userId, _businessId, favorite: true);

        // Assert
        Assert.AreEqual(ResultStatus.NotFound, result.Status);
        Assert.AreEqual(ErrorMessages.NoEncontrado, result.FirstError);
        _unitOfWork.VerifyNoOtherCalls();
    }
}

[TestClass]
public sealed class EmailDispatcherTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 15, 0, 0, DateTimeKind.Utc);
    private readonly Mock<IEmailRepository> _repository = new();
    private readonly Mock<IEmailTransport> _transport = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private EmailDispatcher CreateDispatcher(params EmailMessage[] due)
    {
        var clock = new Mock<IClock>();
        clock.SetupGet(c => c.UtcNow).Returns(Now);
        _repository.Setup(r => r.ClaimDueAsync(Now, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(due);
        return new EmailDispatcher(_repository.Object, _transport.Object, _unitOfWork.Object, clock.Object,
            Options.Create(new EmailOptions()), NullLogger<EmailDispatcher>.Instance);
    }

    [TestMethod]
    public async Task Sent_messages_are_marked_and_saved()
    {
        // Arrange
        var message = new EmailMessage();
        var dispatcher = CreateDispatcher(message);

        // Act
        var sent = await dispatcher.DispatchPendingAsync();

        // Assert
        Assert.AreEqual(1, sent);
        Assert.AreEqual(EmailStatus.Sent, message.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Transport_timeouts_schedule_a_retry_and_do_not_stop_the_batch()
    {
        // Arrange
        var slow = new EmailMessage();
        var ok = new EmailMessage();
        _transport.Setup(t => t.SendAsync(slow, It.IsAny<CancellationToken>())).ThrowsAsync(new TaskCanceledException("timeout"));
        var dispatcher = CreateDispatcher(slow, ok);

        // Act
        var sent = await dispatcher.DispatchPendingAsync();

        // Assert
        Assert.AreEqual(1, sent);
        Assert.AreEqual(1, slow.Attempts);
        Assert.AreEqual("timeout", slow.LastError);
        Assert.AreEqual(Now.AddMinutes(1), slow.NextAttemptAt);
        Assert.AreEqual(EmailStatus.Sent, ok.Status);
    }

    [TestMethod]
    public async Task Cancellation_requested_by_the_host_stops_the_batch()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var message = new EmailMessage();
        _transport.Setup(t => t.SendAsync(message, It.IsAny<CancellationToken>())).Callback(source.Cancel).ThrowsAsync(new OperationCanceledException());
        var dispatcher = CreateDispatcher(message);

        // Act
        var act = () => dispatcher.DispatchPendingAsync(source.Token);

        // Assert
        await Assert.ThrowsAsync<OperationCanceledException>(act);
        Assert.AreEqual(0, message.Attempts);
    }
}

[TestClass]
public sealed class ConstructorNullChecksTests
{
    /// <summary>Servicios de Application e Infrastructure con dependencias en su constructor.</summary>
    public static IEnumerable<object[]> Services() =>
        new[] { typeof(FavoriteService).Assembly, typeof(DependencyInjection).Assembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true, ContainsGenericParameters: false } && t.GetInterfaces().Any(i => i.Namespace?.StartsWith("LocalBusinessDirectory", StringComparison.Ordinal) == true))
            .SelectMany(t => t.GetConstructors().Where(c => c.GetParameters().Length > 0 && c.GetParameters().All(p => p.ParameterType.IsInterface)))
            .SelectMany(c => c.GetParameters().Select(p => new object[] { c.DeclaringType!, p.Name! }));

    [TestMethod]
    [DynamicData(nameof(Services))]
    public void Null_dependencies_are_rejected(Type type, string parameter)
    {
        // Arrange
        var constructor = type.GetConstructors().Single();
        var arguments = constructor.GetParameters().Select(p => p.Name == parameter ? null : CreateDependency(p.ParameterType)).ToArray();

        // Act
        var act = () => constructor.Invoke(arguments);

        // Assert
        var exception = Assert.ThrowsExactly<System.Reflection.TargetInvocationException>(act);
        var inner = Assert.IsInstanceOfType<ArgumentNullException>(exception.InnerException);
        Assert.AreEqual(parameter, inner.ParamName);
    }

    private static object CreateDependency(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IOptions<>))
        {
            var value = Activator.CreateInstance(type.GenericTypeArguments[0]);
            return typeof(Options).GetMethod(nameof(Options.Create))!.MakeGenericMethod(type.GenericTypeArguments[0]).Invoke(null, [value])!;
        }

        return ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;
    }
}

[TestClass]
public sealed class OptionsValidationTests
{
    private static bool IsValid(object options) => Validator.TryValidateObject(options, new ValidationContext(options), null, validateAllProperties: true);

    [TestMethod]
    public void Default_security_options_are_valid() => Assert.IsTrue(IsValid(new SecurityOptions()));

    [TestMethod]
    public void Weak_password_hashing_is_rejected() => Assert.IsFalse(IsValid(new SecurityOptions { PasswordHashIterations = 1_000 }));

    [TestMethod]
    public void Storage_needs_a_rooted_public_path() => Assert.IsFalse(IsValid(new StorageOptions { PublicBasePath = "media" }));

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    [DataRow("valor", true)]
    public void Not_empty_or_whitespace(string? value, bool valid) => Assert.AreEqual(valid, new NotEmptyOrWhitespaceAttribute().IsValid(value));
}

[TestClass]
public sealed class ResourceTests
{
    [TestMethod]
    [DataRow(typeof(ErrorMessages))]
    [DataRow(typeof(LogMessages))]
    [DataRow(typeof(Infrastructure.Resources.ErrorMessages))]
    [DataRow(typeof(Infrastructure.Resources.LogMessages))]
    [DataRow(typeof(Domain.Resources.ErrorMessages))]
    [DataRow(typeof(Mailing.Resources.ErrorMessages))]
    [DataRow(typeof(Mailing.Resources.LogMessages))]
    public void Every_key_has_a_text(Type resources)
    {
        // Arrange
        var properties = resources.GetProperties();

        // Act
        var missing = properties.Where(p => (string?)p.GetValue(null) == p.Name).Select(p => p.Name);

        // Assert
        Assert.IsNotEmpty(properties);
        Assert.IsEmpty(missing);
    }
}
