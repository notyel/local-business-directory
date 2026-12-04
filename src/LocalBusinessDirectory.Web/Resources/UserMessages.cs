using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Web.Resources;

/// <summary>Avisos de confirmación que se muestran al usuario; los textos están en <c>UserMessages.resx</c>.</summary>
public static class UserMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Web.Resources.UserMessages", typeof(UserMessages).Assembly);

    /// <summary>«Agregado a tus favoritos.»</summary>
    public static string AgregadoATusFavoritos => Get(nameof(AgregadoATusFavoritos));

    /// <summary>«¡Bienvenido! Te enviamos un correo para verificar tu cuenta.»</summary>
    public static string BienvenidoTeEnviamosUnCorreoParaVerificarTu => Get(nameof(BienvenidoTeEnviamosUnCorreoParaVerificarTu));

    /// <summary>«¡Bienvenido! Tu cuenta se creó con {0}.»</summary>
    public static string BienvenidoTuCuentaSeCreoCon => Get(nameof(BienvenidoTuCuentaSeCreoCon));

    /// <summary>«Blog indexado: {0} nuevos, {1} actualizados, {2} eliminados, {3} sin cambios.»</summary>
    public static string BlogIndexadoNuevosActualizadosEliminadosSinCambios => Get(nameof(BlogIndexadoNuevosActualizadosEliminadosSinCambios));

    /// <summary>«Campaña guardada. Actívala cuando esté lista (y su orden, si tiene, esté pagada).»</summary>
    public static string CampanaGuardadaActivalaCuandoEsteListaYSu => Get(nameof(CampanaGuardadaActivalaCuandoEsteListaYSu));

    /// <summary>«Categoría actualizada.»</summary>
    public static string CategoriaActualizada => Get(nameof(CategoriaActualizada));

    /// <summary>«Categoría creada.»</summary>
    public static string CategoriaCreada => Get(nameof(CategoriaCreada));

    /// <summary>«Creamos la orden {0}. El destacado se activa al confirmar el pago.»</summary>
    public static string CreamosLaOrdenElDestacadoSeActivaAl => Get(nameof(CreamosLaOrdenElDestacadoSeActivaAl));

    /// <summary>«Creamos la orden {0}. Te enviamos las instrucciones de pago por correo; el plan se activa al confirmar el pago.»</summary>
    public static string CreamosLaOrdenTeEnviamosLasInstruccionesDe => Get(nameof(CreamosLaOrdenTeEnviamosLasInstruccionesDe));

    /// <summary>«Creamos {0} y ordenamos tus productos.»</summary>
    public static string CreamosYOrdenamosTusProductos => Get(nameof(CreamosYOrdenamosTusProductos));

    /// <summary>«El lugar de interés ya está publicado. Agrega fotos y horarios de visita para completar su perfil.»</summary>
    public static string ElLugarDeInteresYaEstaPublicadoAgrega => Get(nameof(ElLugarDeInteresYaEstaPublicadoAgrega));

    /// <summary>«El negocio se despublicó y ya no aparece en el directorio.»</summary>
    public static string ElNegocioSeDespublicoYYaNoAparece => Get(nameof(ElNegocioSeDespublicoYYaNoAparece));

    /// <summary>«El negocio vuelve a estar publicado.»</summary>
    public static string ElNegocioVuelveAEstarPublicado => Get(nameof(ElNegocioVuelveAEstarPublicado));

    /// <summary>«El servicio se actualizó.»</summary>
    public static string ElServicioSeActualizo => Get(nameof(ElServicioSeActualizo));

    /// <summary>«El servicio se agregó.»</summary>
    public static string ElServicioSeAgrego => Get(nameof(ElServicioSeAgrego));

    /// <summary>«El servicio se eliminó.»</summary>
    public static string ElServicioSeElimino => Get(nameof(ElServicioSeElimino));

    /// <summary>«Eliminado de tus favoritos.»</summary>
    public static string EliminadoDeTusFavoritos => Get(nameof(EliminadoDeTusFavoritos));

    /// <summary>«Estado de la campaña actualizado.»</summary>
    public static string EstadoDeLaCampanaActualizado => Get(nameof(EstadoDeLaCampanaActualizado));

    /// <summary>«Gracias por tu reporte. Nuestro equipo lo revisará.»</summary>
    public static string GraciasPorTuReporteNuestroEquipoLoRevisara => Get(nameof(GraciasPorTuReporteNuestroEquipoLoRevisara));

    /// <summary>«Gracias por tu reporte. Revisaremos la reseña.»</summary>
    public static string GraciasPorTuReporteRevisaremosLaResena => Get(nameof(GraciasPorTuReporteRevisaremosLaResena));

    /// <summary>«¡Gracias! Tu reseña se publicó.»</summary>
    public static string GraciasTuResenaSePublico => Get(nameof(GraciasTuResenaSePublico));

    /// <summary>«Imagen actualizada.»</summary>
    public static string ImagenActualizada => Get(nameof(ImagenActualizada));

    /// <summary>«La categoría se creó.»</summary>
    public static string LaCategoriaSeCreo => Get(nameof(LaCategoriaSeCreo));

    /// <summary>«La categoría se eliminó. Sus productos quedaron sin categoría.»</summary>
    public static string LaCategoriaSeEliminoSusProductosQuedaronSin => Get(nameof(LaCategoriaSeEliminoSusProductosQuedaronSin));

    /// <summary>«La categoría se renombró.»</summary>
    public static string LaCategoriaSeRenombro => Get(nameof(LaCategoriaSeRenombro));

    /// <summary>«La excepción de horario se agregó.»</summary>
    public static string LaExcepcionDeHorarioSeAgrego => Get(nameof(LaExcepcionDeHorarioSeAgrego));

    /// <summary>«La excepción se eliminó.»</summary>
    public static string LaExcepcionSeElimino => Get(nameof(LaExcepcionSeElimino));

    /// <summary>«La foto del producto se eliminó.»</summary>
    public static string LaFotoDelProductoSeElimino => Get(nameof(LaFotoDelProductoSeElimino));

    /// <summary>«La foto del producto se subió.»</summary>
    public static string LaFotoDelProductoSeSubio => Get(nameof(LaFotoDelProductoSeSubio));

    /// <summary>«La foto se actualizó.»</summary>
    public static string LaFotoSeActualizo => Get(nameof(LaFotoSeActualizo));

    /// <summary>«La imagen se eliminó.»</summary>
    public static string LaImagenSeElimino => Get(nameof(LaImagenSeElimino));

    /// <summary>«La imagen se subió correctamente.»</summary>
    public static string LaImagenSeSubioCorrectamente => Get(nameof(LaImagenSeSubioCorrectamente));

    /// <summary>«La orden se anuló.»</summary>
    public static string LaOrdenSeAnulo => Get(nameof(LaOrdenSeAnulo));

    /// <summary>«La sesión se cerró.»</summary>
    public static string LaSesionSeCerro => Get(nameof(LaSesionSeCerro));

    /// <summary>«Los cambios se guardaron.»</summary>
    public static string LosCambiosSeGuardaron => Get(nameof(LosCambiosSeGuardaron));

    /// <summary>«Los horarios se guardaron.»</summary>
    public static string LosHorariosSeGuardaron => Get(nameof(LosHorariosSeGuardaron));

    /// <summary>«Moviste {0}.»</summary>
    public static string Moviste => Get(nameof(Moviste));

    /// <summary>«No había otras sesiones abiertas.»</summary>
    public static string NoHabiaOtrasSesionesAbiertas => Get(nameof(NoHabiaOtrasSesionesAbiertas));

    /// <summary>«Oferta guardada.»</summary>
    public static string OfertaGuardada => Get(nameof(OfertaGuardada));

    /// <summary>«Orden anulada.»</summary>
    public static string OrdenAnulada => Get(nameof(OrdenAnulada));

    /// <summary>«Pago confirmado y servicio activado.»</summary>
    public static string PagoConfirmadoYServicioActivado => Get(nameof(PagoConfirmadoYServicioActivado));

    /// <summary>«Plan guardado.»</summary>
    public static string PlanGuardado => Get(nameof(PlanGuardado));

    /// <summary>«{0} quedó vinculado a tu cuenta.»</summary>
    public static string QuedoVinculadoATuCuenta => Get(nameof(QuedoVinculadoATuCuenta));

    /// <summary>«Recibimos tu solicitud. Te notificaremos por correo cuando un administrador la revise.»</summary>
    public static string RecibimosTuSolicitudTeNotificaremosPorCorreoCuando => Get(nameof(RecibimosTuSolicitudTeNotificaremosPorCorreoCuando));

    /// <summary>«Reclamación aprobada: la propiedad fue transferida.»</summary>
    public static string ReclamacionAprobadaLaPropiedadFueTransferida => Get(nameof(ReclamacionAprobadaLaPropiedadFueTransferida));

    /// <summary>«Reclamación rechazada.»</summary>
    public static string ReclamacionRechazada => Get(nameof(ReclamacionRechazada));

    /// <summary>«Reporte descartado.»</summary>
    public static string ReporteDescartado => Get(nameof(ReporteDescartado));

    /// <summary>«Reporte resuelto.»</summary>
    public static string ReporteResuelto => Get(nameof(ReporteResuelto));

    /// <summary>«Reseña ocultada.»</summary>
    public static string ResenaOcultada => Get(nameof(ResenaOcultada));

    /// <summary>«Reseña restaurada.»</summary>
    public static string ResenaRestaurada => Get(nameof(ResenaRestaurada));

    /// <summary>«Rol de administrador otorgado.»</summary>
    public static string RolDeAdministradorOtorgado => Get(nameof(RolDeAdministradorOtorgado));

    /// <summary>«Rol de administrador retirado.»</summary>
    public static string RolDeAdministradorRetirado => Get(nameof(RolDeAdministradorRetirado));

    /// <summary>«Se cerraron {0} sesión(es).»</summary>
    public static string SeCerraronSesionEs => Get(nameof(SeCerraronSesionEs));

    /// <summary>«Se {0} con sus créditos a la galería.»</summary>
    public static string SeConSusCreditosALaGaleria => Get(nameof(SeConSusCreditosALaGaleria));

    /// <summary>«{0} se desvinculó de tu cuenta.»</summary>
    public static string SeDesvinculoDeTuCuenta => Get(nameof(SeDesvinculoDeTuCuenta));

    /// <summary>«Te enviamos un nuevo correo de verificación. Revisa tu bandeja de entrada.»</summary>
    public static string TeEnviamosUnNuevoCorreoDeVerificacionRevisa => Get(nameof(TeEnviamosUnNuevoCorreoDeVerificacionRevisa));

    /// <summary>«Tu contraseña se actualizó y se cerraron tus otras sesiones.»</summary>
    public static string TuContrasenaSeActualizoYSeCerraronTus => Get(nameof(TuContrasenaSeActualizoYSeCerraronTus));

    /// <summary>«Tu contraseña se actualizó. Ya puedes ingresar.»</summary>
    public static string TuContrasenaSeActualizoYaPuedesIngresar => Get(nameof(TuContrasenaSeActualizoYaPuedesIngresar));

    /// <summary>«Tu cuenta y tus datos personales fueron eliminados.»</summary>
    public static string TuCuentaYTusDatosPersonalesFueronEliminados => Get(nameof(TuCuentaYTusDatosPersonalesFueronEliminados));

    /// <summary>«Tu galería ahora usa la plantilla {0}.»</summary>
    public static string TuGaleriaAhoraUsaLaPlantilla => Get(nameof(TuGaleriaAhoraUsaLaPlantilla));

    /// <summary>«¡Tu negocio ya está publicado! Completa horarios, fotos y servicios para destacar.»</summary>
    public static string TuNegocioYaEstaPublicadoCompletaHorariosFotos => Get(nameof(TuNegocioYaEstaPublicadoCompletaHorariosFotos));

    /// <summary>«Tu nombre se actualizó.»</summary>
    public static string TuNombreSeActualizo => Get(nameof(TuNombreSeActualizo));

    /// <summary>«Tu reseña se eliminó.»</summary>
    public static string TuResenaSeElimino => Get(nameof(TuResenaSeElimino));

    /// <summary>«Usuario bloqueado y sesiones cerradas.»</summary>
    public static string UsuarioBloqueadoYSesionesCerradas => Get(nameof(UsuarioBloqueadoYSesionesCerradas));

    /// <summary>«Usuario desbloqueado.»</summary>
    public static string UsuarioDesbloqueado => Get(nameof(UsuarioDesbloqueado));

    /// <summary>Completa una plantilla de mensaje con sus valores.</summary>
    /// <param name="template">Plantilla con marcadores <c>{0}</c>, <c>{1}</c>…</param>
    /// <param name="args">Valores de los marcadores.</param>
    /// <returns>El mensaje listo para mostrar.</returns>
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
