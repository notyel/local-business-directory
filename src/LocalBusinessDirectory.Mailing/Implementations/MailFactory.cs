using LocalBusinessDirectory.Mailing.Abstractions;
using LocalBusinessDirectory.Mailing.Resources;

namespace LocalBusinessDirectory.Mailing.Implementations;

/// <summary>Asunto, plantilla y tono de cada correo. Los asuntos admiten marcadores <c>{{Nombre}}</c>.</summary>
public sealed class MailFactory : IMailFactory
{
    private static readonly Dictionary<MailType, MailConfig> Configs = new()
    {
        [MailType.VerifyEmail] = new()
        {
            Subject = "Confirma tu correo en Nayuba",
            TemplateName = "Identity/VerifyEmail.html",
            Preheader = "Un clic y tu cuenta queda lista para reseñar y registrar negocios."
        },
        [MailType.PasswordReset] = new()
        {
            Subject = "Restablece tu contraseña de Nayuba",
            TemplateName = "Identity/PasswordReset.html",
            Tone = MailTone.Alert,
            Preheader = "El enlace vence en 1 hora y solo se puede usar una vez."
        },
        [MailType.PasswordChanged] = new()
        {
            Subject = "Tu contraseña de Nayuba cambió",
            TemplateName = "Identity/PasswordChanged.html",
            Tone = MailTone.Alert,
            Preheader = "Si no fuiste tú, restablece tu contraseña de inmediato."
        },
        [MailType.NewReview] = new()
        {
            Subject = "Nueva reseña de {{Rating}} estrellas para {{BusinessName}}",
            TemplateName = "Engagement/NewReview.html",
            Preheader = "Una persona contó cómo fue su experiencia en {{BusinessName}}."
        },
        [MailType.BusinessApproved] = new()
        {
            Subject = "{{BusinessName}} ya está publicado en Nayuba",
            TemplateName = "Businesses/BusinessApproved.html",
            Tone = MailTone.Success,
            Preheader = "Tu ficha ya aparece en el buscador y en el mapa."
        },
        [MailType.BusinessSuspended] = new()
        {
            Subject = "{{BusinessName}} fue suspendido en Nayuba",
            TemplateName = "Businesses/BusinessSuspended.html",
            Tone = MailTone.Alert,
            Preheader = "Te contamos el motivo y cómo solicitar una revisión."
        },
        [MailType.ClaimApproved] = new()
        {
            Subject = "Reclamación aprobada: ahora administras {{BusinessName}}",
            TemplateName = "Businesses/ClaimApproved.html",
            Tone = MailTone.Success,
            Preheader = "Ya puedes actualizar horarios, fotos y datos de contacto."
        },
        [MailType.ClaimRejected] = new()
        {
            Subject = "No pudimos aprobar tu reclamación de {{BusinessName}}",
            TemplateName = "Businesses/ClaimRejected.html",
            Tone = MailTone.Warning,
            Preheader = "Revisa el motivo y vuelve a intentarlo con más evidencia."
        },
        [MailType.OwnershipTransferred] = new()
        {
            Subject = "Cambio de propietario de {{BusinessName}}",
            TemplateName = "Businesses/OwnershipTransferred.html",
            Tone = MailTone.Warning,
            Preheader = "La ficha pasó a su propietario verificado."
        },
        [MailType.OrderCreated] = new()
        {
            Subject = "Orden {{OrderNumber}} creada en Nayuba",
            TemplateName = "Billing/OrderCreated.html",
            Preheader = "Valor: {{Amount}}. Incluye el número de la orden como referencia del pago."
        },
        [MailType.OrderPaid] = new()
        {
            Subject = "Pago confirmado: orden {{OrderNumber}}",
            TemplateName = "Billing/OrderPaid.html",
            Tone = MailTone.Success,
            Preheader = "El servicio ya está activo."
        },
        [MailType.SubscriptionExpiring] = new()
        {
            Subject = "El plan {{PlanName}} de {{BusinessName}} vence pronto",
            TemplateName = "Billing/SubscriptionExpiring.html",
            Tone = MailTone.Warning,
            Preheader = "Vence el {{EndsAt}}. Renuévalo para conservar sus beneficios."
        }
    };

    /// <inheritdoc />
    public MailConfig GetConfig(MailType mailType) =>
        Configs.TryGetValue(mailType, out var config)
            ? config
            : throw new KeyNotFoundException(ErrorMessages.Format(ErrorMessages.ElCorreoNoEstaRegistradoEnMailFactory, mailType));

    /// <inheritdoc />
    public bool TryGetConfig(MailType mailType, out MailConfig? config) => Configs.TryGetValue(mailType, out config);

    /// <summary>Tipos registrados (para pruebas que verifican que todas las plantillas existen).</summary>
    public static IReadOnlyCollection<MailType> RegisteredTypes => Configs.Keys;
}
