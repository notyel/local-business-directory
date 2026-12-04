using System.Collections.Concurrent;

[assembly: DoNotParallelize]

namespace LocalBusinessDirectory.IntegrationTests.Infrastructure;

/// <summary>Aplicaciones de prueba compartidas por todas las clases: cada una se arranca una sola vez, al usarse.</summary>
[TestClass]
public static class SharedApps
{
    private static readonly ConcurrentDictionary<Type, Lazy<Task<TestApp>>> Apps = new();

    /// <summary>Obtiene la aplicación indicada y la arranca si hace falta.</summary>
    /// <typeparam name="TApp">Tipo de aplicación de prueba.</typeparam>
    /// <returns>La aplicación lista para usar.</returns>
    public static async Task<TApp> GetAsync<TApp>() where TApp : TestApp, new() =>
        (TApp)await Apps.GetOrAdd(typeof(TApp), _ => new Lazy<Task<TestApp>>(async () =>
        {
            var app = new TApp();
            await app.InitializeAsync();
            return app;
        })).Value;

    /// <summary>Detiene las aplicaciones y elimina sus bases de datos al terminar.</summary>
    /// <returns>Tarea que termina cuando todo está liberado.</returns>
    [AssemblyCleanup]
    public static async Task CleanupAsync()
    {
        foreach (var app in Apps.Values.Where(a => a.IsValueCreated && a.Value.IsCompletedSuccessfully))
        {
            await (await app.Value).DisposeAsync();
        }
    }
}

/// <summary>Base de las pruebas que necesitan la aplicación completa.</summary>
/// <typeparam name="TApp">Tipo de aplicación de prueba.</typeparam>
public abstract class AppTestBase<TApp> where TApp : TestApp, new()
{
    /// <summary>Aplicación compartida.</summary>
    protected TApp App { get; private set; } = null!;

    /// <summary>Prepara la aplicación antes de cada prueba.</summary>
    /// <returns>Tarea que termina cuando la aplicación está lista.</returns>
    [TestInitialize]
    public async Task InitializeAppAsync() => App = await SharedApps.GetAsync<TApp>();
}
