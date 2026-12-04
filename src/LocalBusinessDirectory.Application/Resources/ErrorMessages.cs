using System.Globalization;
using System.Resources;

namespace LocalBusinessDirectory.Application.Resources;

/// <summary>Mensajes de error y validación; los textos están en <c>ErrorMessages.resx</c>.</summary>
public static class ErrorMessages
{
    private static readonly ResourceManager _resourceManager = new("LocalBusinessDirectory.Application.Resources.ErrorMessages", typeof(ErrorMessages).Assembly);

    /// <summary>«Alcanzaste el límite de {0} negocios registrados en 24 horas.»</summary>
    public static string AlcanzasteElLimiteDeNegociosRegistradosEn24 => Get(nameof(AlcanzasteElLimiteDeNegociosRegistradosEn24));

    /// <summary>«Alcanzaste el límite de {0} reseñas nuevas en 24 horas.»</summary>
    public static string AlcanzasteElLimiteDeResenasNuevasEn24 => Get(nameof(AlcanzasteElLimiteDeResenasNuevasEn24));

    /// <summary>«Ámbito inválido.»</summary>
    public static string AmbitoInvalido => Get(nameof(AmbitoInvalido));

    /// <summary>«Cada intervalo debe tener hora de apertura y de cierre.»</summary>
    public static string CadaIntervaloDebeTenerHoraDeAperturaY => Get(nameof(CadaIntervaloDebeTenerHoraDeAperturaY));

    /// <summary>«Configure Analytics:VisitorHashKey.»</summary>
    public static string ConfigureAnalyticsVisitorHashKey => Get(nameof(ConfigureAnalyticsVisitorHashKey));

    /// <summary>«Confirma la contraseña.»</summary>
    public static string ConfirmaLaContrasena => Get(nameof(ConfirmaLaContrasena));

    /// <summary>«Confirma la nueva contraseña.»</summary>
    public static string ConfirmaLaNuevaContrasena => Get(nameof(ConfirmaLaNuevaContrasena));

    /// <summary>«Correo de contacto inválido.»</summary>
    public static string CorreoDeContactoInvalido => Get(nameof(CorreoDeContactoInvalido));

    /// <summary>«Correo inválido.»</summary>
    public static string CorreoInvalido => Get(nameof(CorreoInvalido));

    /// <summary>«Debe existir al menos un administrador activo.»</summary>
    public static string DebeExistirAlMenosUnAdministradorActivo => Get(nameof(DebeExistirAlMenosUnAdministradorActivo));

    /// <summary>«Debes aceptar los términos y la política de datos.»</summary>
    public static string DebesAceptarLosTerminosYLaPoliticaDe => Get(nameof(DebesAceptarLosTerminosYLaPoliticaDe));

    /// <summary>«Debes verificar tu correo antes de escribir reseñas.»</summary>
    public static string DebesVerificarTuCorreoAntesDeEscribirResenas => Get(nameof(DebesVerificarTuCorreoAntesDeEscribirResenas));

    /// <summary>«Debes verificar tu correo antes de reclamar un negocio.»</summary>
    public static string DebesVerificarTuCorreoAntesDeReclamarUn => Get(nameof(DebesVerificarTuCorreoAntesDeReclamarUn));

    /// <summary>«Debes verificar tu correo antes de registrar un negocio.»</summary>
    public static string DebesVerificarTuCorreoAntesDeRegistrarUn => Get(nameof(DebesVerificarTuCorreoAntesDeRegistrarUn));

    /// <summary>«Describe el motivo del reporte.»</summary>
    public static string DescribeElMotivoDelReporte => Get(nameof(DescribeElMotivoDelReporte));

    /// <summary>«Describe la evidencia que respalda tu solicitud.»</summary>
    public static string DescribeLaEvidenciaQueRespaldaTuSolicitud => Get(nameof(DescribeLaEvidenciaQueRespaldaTuSolicitud));

    /// <summary>«Día inválido.»</summary>
    public static string DiaInvalido => Get(nameof(DiaInvalido));

    /// <summary>«Dirección de correo inválida.»</summary>
    public static string DireccionDeCorreoInvalida => Get(nameof(DireccionDeCorreoInvalida));

    /// <summary>«Duración no permitida.»</summary>
    public static string DuracionNoPermitida => Get(nameof(DuracionNoPermitida));

    /// <summary>«El comentario debe tener entre 20 y 2.000 caracteres.»</summary>
    public static string ElComentarioDebeTenerEntre20Y2 => Get(nameof(ElComentarioDebeTenerEntre20Y2));

    /// <summary>«El detalle no puede superar 1.000 caracteres.»</summary>
    public static string ElDetalleNoPuedeSuperar1000Caracteres => Get(nameof(ElDetalleNoPuedeSuperar1000Caracteres));

    /// <summary>«El negocio no tiene propietario.»</summary>
    public static string ElNegocioNoTienePropietario => Get(nameof(ElNegocioNoTienePropietario));

    /// <summary>«El negocio no tiene propietario; debe reclamarse antes de publicarse.»</summary>
    public static string ElNegocioNoTienePropietarioDebeReclamarseAntes => Get(nameof(ElNegocioNoTienePropietarioDebeReclamarseAntes));

    /// <summary>«El negocio ya está publicado.»</summary>
    public static string ElNegocioYaEstaPublicado => Get(nameof(ElNegocioYaEstaPublicado));

    /// <summary>«El nombre de la categoría debe tener entre 2 y {0} caracteres.»</summary>
    public static string ElNombreDeLaCategoriaDebeTenerEntre => Get(nameof(ElNombreDeLaCategoriaDebeTenerEntre));

    /// <summary>«El nombre debe tener entre 2 y 100 caracteres.»</summary>
    public static string ElNombreDebeTenerEntre2Y100 => Get(nameof(ElNombreDebeTenerEntre2Y100));

    /// <summary>«El nombre debe tener entre 2 y 120 caracteres.»</summary>
    public static string ElNombreDebeTenerEntre2Y120 => Get(nameof(ElNombreDebeTenerEntre2Y120));

    /// <summary>«El nombre debe tener entre 2 y 80 caracteres.»</summary>
    public static string ElNombreDebeTenerEntre2Y80 => Get(nameof(ElNombreDebeTenerEntre2Y80));

    /// <summary>«El plan predeterminado no puede desactivarse.»</summary>
    public static string ElPlanPredeterminadoNoPuedeDesactivarse => Get(nameof(ElPlanPredeterminadoNoPuedeDesactivarse));

    /// <summary>«El plan seleccionado no está disponible.»</summary>
    public static string ElPlanSeleccionadoNoEstaDisponible => Get(nameof(ElPlanSeleccionadoNoEstaDisponible));

    /// <summary>«El proveedor no compartió un correo electrónico válido. Autoriza el acceso al correo e inténtalo de nuevo.»</summary>
    public static string ElProveedorNoCompartioUnCorreoElectronicoValido => Get(nameof(ElProveedorNoCompartioUnCorreoElectronicoValido));

    /// <summary>«El proveedor no está vinculado.»</summary>
    public static string ElProveedorNoEstaVinculado => Get(nameof(ElProveedorNoEstaVinculado));

    /// <summary>«El reporte ya fue atendido.»</summary>
    public static string ElReporteYaFueAtendido => Get(nameof(ElReporteYaFueAtendido));

    /// <summary>«El título SEO no puede superar 70 caracteres.»</summary>
    public static string ElTituloSEONoPuedeSuperar70Caracteres => Get(nameof(ElTituloSEONoPuedeSuperar70Caracteres));

    /// <summary>«El usuario debe verificar su correo antes de ser administrador.»</summary>
    public static string ElUsuarioDebeVerificarSuCorreoAntesDe => Get(nameof(ElUsuarioDebeVerificarSuCorreoAntesDe));

    /// <summary>«Elige al menos una foto para agregar.»</summary>
    public static string EligeAlMenosUnaFotoParaAgregar => Get(nameof(EligeAlMenosUnaFotoParaAgregar));

    /// <summary>«Entre 3 y 100 caracteres.»</summary>
    public static string Entre3Y100Caracteres => Get(nameof(Entre3Y100Caracteres));

    /// <summary>«Escribe {0} para confirmar.»</summary>
    public static string EscribeParaConfirmar => Get(nameof(EscribeParaConfirmar));

    /// <summary>«Escribe tu comentario.»</summary>
    public static string EscribeTuComentario => Get(nameof(EscribeTuComentario));

    /// <summary>«Espacio inválido.»</summary>
    public static string EspacioInvalido => Get(nameof(EspacioInvalido));

    /// <summary>«Esta categoría tiene subcategorías; no puede convertirse en subcategoría.»</summary>
    public static string EstaCategoriaTieneSubcategoriasNoPuedeConvertirseEn => Get(nameof(EstaCategoriaTieneSubcategoriasNoPuedeConvertirseEn));

    /// <summary>«Esta contraseña es demasiado común. Elige otra.»</summary>
    public static string EstaContrasenaEsDemasiadoComunEligeOtra => Get(nameof(EstaContrasenaEsDemasiadoComunEligeOtra));

    /// <summary>«Esta cuenta del proveedor ya está vinculada a otro usuario.»</summary>
    public static string EstaCuentaDelProveedorYaEstaVinculadaA => Get(nameof(EstaCuentaDelProveedorYaEstaVinculadaA));

    /// <summary>«Este negocio aún no tiene activas las reseñas con fotos. Puedes publicar tu reseña sin fotos.»</summary>
    public static string EsteNegocioAunNoTieneActivasLasResenas => Get(nameof(EsteNegocioAunNoTieneActivasLasResenas));

    /// <summary>«Este negocio está en revisión o suspendido; solo un administrador puede cambiar su estado.»</summary>
    public static string EsteNegocioEstaEnRevisionOSuspendidoSolo => Get(nameof(EsteNegocioEstaEnRevisionOSuspendidoSolo));

    /// <summary>«{0}: formato no permitido.»</summary>
    public static string FormatoNoPermitido => Get(nameof(FormatoNoPermitido));

    /// <summary>«Formato no permitido. Usa imágenes JPEG, PNG o WebP.»</summary>
    public static string FormatoNoPermitidoUsaImagenesJPEGPNGO => Get(nameof(FormatoNoPermitidoUsaImagenesJPEGPNGO));

    /// <summary>«Formato no permitido. Usa JPEG, PNG o WebP de máximo 5 MB.»</summary>
    public static string FormatoNoPermitidoUsaJPEGPNGOWebP => Get(nameof(FormatoNoPermitidoUsaJPEGPNGOWebP));

    /// <summary>«Indica el motivo de la suspensión.»</summary>
    public static string IndicaElMotivoDeLaSuspension => Get(nameof(IndicaElMotivoDeLaSuspension));

    /// <summary>«Indica el motivo del rechazo.»</summary>
    public static string IndicaElMotivoDelRechazo => Get(nameof(IndicaElMotivoDelRechazo));

    /// <summary>«Indica la fecha de inicio.»</summary>
    public static string IndicaLaFechaDeInicio => Get(nameof(IndicaLaFechaDeInicio));

    /// <summary>«Indica la fecha final.»</summary>
    public static string IndicaLaFechaFinal => Get(nameof(IndicaLaFechaFinal));

    /// <summary>«Indica la hora de apertura y cierre.»</summary>
    public static string IndicaLaHoraDeAperturaYCierre => Get(nameof(IndicaLaHoraDeAperturaYCierre));

    /// <summary>«Indica la ubicación en el mapa o escribe las coordenadas.»</summary>
    public static string IndicaLaUbicacionEnElMapaOEscribe => Get(nameof(IndicaLaUbicacionEnElMapaOEscribe));

    /// <summary>«Indica la vigencia.»</summary>
    public static string IndicaLaVigencia => Get(nameof(IndicaLaVigencia));

    /// <summary>«Indica tu cargo o relación con el negocio.»</summary>
    public static string IndicaTuCargoORelacionConElNegocio => Get(nameof(IndicaTuCargoORelacionConElNegocio));

    /// <summary>«Ingresa al menos un medio de contacto: teléfono, WhatsApp o correo.»</summary>
    public static string IngresaAlMenosUnMedioDeContactoTelefono => Get(nameof(IngresaAlMenosUnMedioDeContactoTelefono));

    /// <summary>«Ingresa el nombre.»</summary>
    public static string IngresaElNombre => Get(nameof(IngresaElNombre));

    /// <summary>«Ingresa el nombre del anunciante.»</summary>
    public static string IngresaElNombreDelAnunciante => Get(nameof(IngresaElNombreDelAnunciante));

    /// <summary>«Ingresa el nombre del servicio o producto.»</summary>
    public static string IngresaElNombreDelServicioOProducto => Get(nameof(IngresaElNombreDelServicioOProducto));

    /// <summary>«Ingresa el título.»</summary>
    public static string IngresaElTitulo => Get(nameof(IngresaElTitulo));

    /// <summary>«Ingresa la dirección.»</summary>
    public static string IngresaLaDireccion => Get(nameof(IngresaLaDireccion));

    /// <summary>«Ingresa la nueva contraseña.»</summary>
    public static string IngresaLaNuevaContrasena => Get(nameof(IngresaLaNuevaContrasena));

    /// <summary>«Ingresa la referencia del pago.»</summary>
    public static string IngresaLaReferenciaDelPago => Get(nameof(IngresaLaReferenciaDelPago));

    /// <summary>«Ingresa la URL de destino.»</summary>
    public static string IngresaLaURLDeDestino => Get(nameof(IngresaLaURLDeDestino));

    /// <summary>«Ingresa tu contraseña.»</summary>
    public static string IngresaTuContrasena => Get(nameof(IngresaTuContrasena));

    /// <summary>«Ingresa tu correo.»</summary>
    public static string IngresaTuCorreo => Get(nameof(IngresaTuCorreo));

    /// <summary>«Ingresa tu nombre.»</summary>
    public static string IngresaTuNombre => Get(nameof(IngresaTuNombre));

    /// <summary>«Ingresa un teléfono de contacto.»</summary>
    public static string IngresaUnTelefonoDeContacto => Get(nameof(IngresaUnTelefonoDeContacto));

    /// <summary>«Ingresa una contraseña.»</summary>
    public static string IngresaUnaContrasena => Get(nameof(IngresaUnaContrasena));

    /// <summary>«Ingresa una descripción corta.»</summary>
    public static string IngresaUnaDescripcionCorta => Get(nameof(IngresaUnaDescripcionCorta));

    /// <summary>«La calificación debe estar entre 1 y 5 estrellas.»</summary>
    public static string LaCalificacionDebeEstarEntre1Y5 => Get(nameof(LaCalificacionDebeEstarEntre1Y5));

    /// <summary>«La categoría padre no existe.»</summary>
    public static string LaCategoriaPadreNoExiste => Get(nameof(LaCategoriaPadreNoExiste));

    /// <summary>«La contraseña actual no es correcta.»</summary>
    public static string LaContrasenaActualNoEsCorrecta => Get(nameof(LaContrasenaActualNoEsCorrecta));

    /// <summary>«La contraseña debe tener al menos {0} caracteres.»</summary>
    public static string LaContrasenaDebeTenerAlMenosCaracteres => Get(nameof(LaContrasenaDebeTenerAlMenosCaracteres));

    /// <summary>«La contraseña no es correcta.»</summary>
    public static string LaContrasenaNoEsCorrecta => Get(nameof(LaContrasenaNoEsCorrecta));

    /// <summary>«La contraseña no puede ser igual a tu correo.»</summary>
    public static string LaContrasenaNoPuedeSerIgualATu => Get(nameof(LaContrasenaNoPuedeSerIgualATu));

    /// <summary>«La contraseña no puede superar {0} caracteres.»</summary>
    public static string LaContrasenaNoPuedeSuperarCaracteres => Get(nameof(LaContrasenaNoPuedeSuperarCaracteres));

    /// <summary>«La descripción corta debe tener entre 20 y 200 caracteres.»</summary>
    public static string LaDescripcionCortaDebeTenerEntre20Y => Get(nameof(LaDescripcionCortaDebeTenerEntre20Y));

    /// <summary>«La descripción no puede superar 4.000 caracteres.»</summary>
    public static string LaDescripcionNoPuedeSuperar4000Caracteres => Get(nameof(LaDescripcionNoPuedeSuperar4000Caracteres));

    /// <summary>«La descripción no puede superar 500 caracteres.»</summary>
    public static string LaDescripcionNoPuedeSuperar500Caracteres => Get(nameof(LaDescripcionNoPuedeSuperar500Caracteres));

    /// <summary>«La dirección debe tener entre 5 y 200 caracteres.»</summary>
    public static string LaDireccionDebeTenerEntre5Y200 => Get(nameof(LaDireccionDebeTenerEntre5Y200));

    /// <summary>«La evidencia debe tener entre 30 y 2.000 caracteres.»</summary>
    public static string LaEvidenciaDebeTenerEntre30Y2 => Get(nameof(LaEvidenciaDebeTenerEntre30Y2));

    /// <summary>«La fecha final debe ser posterior a la inicial.»</summary>
    public static string LaFechaFinalDebeSerPosteriorALa => Get(nameof(LaFechaFinalDebeSerPosteriorALa));

    /// <summary>«La fecha no puede estar en el pasado.»</summary>
    public static string LaFechaNoPuedeEstarEnElPasado => Get(nameof(LaFechaNoPuedeEstarEnElPasado));

    /// <summary>«La fecha no puede superar un año.»</summary>
    public static string LaFechaNoPuedeSuperarUnAno => Get(nameof(LaFechaNoPuedeSuperarUnAno));

    /// <summary>«La galería admite hasta {0} fotos; quedan {1} espacios.»</summary>
    public static string LaGaleriaAdmiteHastaFotosQuedanEspacios => Get(nameof(LaGaleriaAdmiteHastaFotosQuedanEspacios));

    /// <summary>«La historia no puede superar 8.000 caracteres.»</summary>
    public static string LaHistoriaNoPuedeSuperar8000Caracteres => Get(nameof(LaHistoriaNoPuedeSuperar8000Caracteres));

    /// <summary>«La hora de cierre debe ser distinta de la de apertura.»</summary>
    public static string LaHoraDeCierreDebeSerDistintaDe => Get(nameof(LaHoraDeCierreDebeSerDistintaDe));

    /// <summary>«La imagen debe pesar entre 1 byte y 5 MB.»</summary>
    public static string LaImagenDebePesarEntre1ByteY => Get(nameof(LaImagenDebePesarEntre1ByteY));

    /// <summary>«La imagen no puede superar 5 MB.»</summary>
    public static string LaImagenNoPuedeSuperar5MB => Get(nameof(LaImagenNoPuedeSuperar5MB));

    /// <summary>«La imagen supera el tamaño permitido.»</summary>
    public static string LaImagenSuperaElTamanoPermitido => Get(nameof(LaImagenSuperaElTamanoPermitido));

    /// <summary>«La información para visitantes no puede superar 3.000 caracteres.»</summary>
    public static string LaInformacionParaVisitantesNoPuedeSuperar3 => Get(nameof(LaInformacionParaVisitantesNoPuedeSuperar3));

    /// <summary>«La leyenda no puede superar 150 caracteres.»</summary>
    public static string LaLeyendaNoPuedeSuperar150Caracteres => Get(nameof(LaLeyendaNoPuedeSuperar150Caracteres));

    /// <summary>«La meta descripción no puede superar 160 caracteres.»</summary>
    public static string LaMetaDescripcionNoPuedeSuperar160Caracteres => Get(nameof(LaMetaDescripcionNoPuedeSuperar160Caracteres));

    /// <summary>«La oferta seleccionada no está disponible.»</summary>
    public static string LaOfertaSeleccionadaNoEstaDisponible => Get(nameof(LaOfertaSeleccionadaNoEstaDisponible));

    /// <summary>«La orden de cobro de la campaña debe estar pagada antes de activarla.»</summary>
    public static string LaOrdenDeCobroDeLaCampanaDebe => Get(nameof(LaOrdenDeCobroDeLaCampanaDebe));

    /// <summary>«La plantilla {0} no está incluida en tu plan {1}. Mejora tu plan para usarla.»</summary>
    public static string LaPlantillaNoEstaIncluidaEnTuPlan => Get(nameof(LaPlantillaNoEstaIncluidaEnTuPlan));

    /// <summary>«La solicitud ya fue resuelta.»</summary>
    public static string LaSolicitudYaFueResuelta => Get(nameof(LaSolicitudYaFueResuelta));

    /// <summary>«La URL de destino debe comenzar con https://»</summary>
    public static string LaURLDeDestinoDebeComenzarConHttps => Get(nameof(LaURLDeDestinoDebeComenzarConHttps));

    /// <summary>«La ubicación debe estar dentro de Colombia.»</summary>
    public static string LaUbicacionDebeEstarDentroDeColombia => Get(nameof(LaUbicacionDebeEstarDentroDeColombia));

    /// <summary>«La ubicación está a más de {0:0} km de {1}. Verifica el municipio o el punto en el mapa.»</summary>
    public static string LaUbicacionEstaAMasDeKmDe => Get(nameof(LaUbicacionEstaAMasDeKmDe));

    /// <summary>«La vigencia de la campaña ya terminó.»</summary>
    public static string LaVigenciaDeLaCampanaYaTermino => Get(nameof(LaVigenciaDeLaCampanaYaTermino));

    /// <summary>«Las contraseñas no coinciden.»</summary>
    public static string LasContrasenasNoCoinciden => Get(nameof(LasContrasenasNoCoinciden));

    /// <summary>«Las fotos de productos y servicios están disponibles en los planes de pago.»</summary>
    public static string LasFotosDeProductosYServiciosEstanDisponibles => Get(nameof(LasFotosDeProductosYServiciosEstanDisponibles));

    /// <summary>«Latitud inválida.»</summary>
    public static string LatitudInvalida => Get(nameof(LatitudInvalida));

    /// <summary>«Longitud inválida.»</summary>
    public static string LongitudInvalida => Get(nameof(LongitudInvalida));

    /// <summary>«Los lugares de interés no tienen propietario y no se pueden reclamar.»</summary>
    public static string LosLugaresDeInteresNoTienenPropietarioY => Get(nameof(LosLugaresDeInteresNoTienenPropietarioY));

    /// <summary>«Máximo 1.000 caracteres.»</summary>
    public static string Maximo1000Caracteres => Get(nameof(Maximo1000Caracteres));

    /// <summary>«Máximo 1.500 caracteres.»</summary>
    public static string Maximo1500Caracteres => Get(nameof(Maximo1500Caracteres));

    /// <summary>«Máximo 200 caracteres.»</summary>
    public static string Maximo200Caracteres => Get(nameof(Maximo200Caracteres));

    /// <summary>«Máximo 500 caracteres.»</summary>
    public static string Maximo500Caracteres => Get(nameof(Maximo500Caracteres));

    /// <summary>«Máximo 60 caracteres.»</summary>
    public static string Maximo60Caracteres => Get(nameof(Maximo60Caracteres));

    /// <summary>«No encontrado.»</summary>
    public static string NoEncontrado => Get(nameof(NoEncontrado));

    /// <summary>«No encontramos grupos repetidos en las descripciones de tus productos.»</summary>
    public static string NoEncontramosGruposRepetidosEnLasDescripcionesDe => Get(nameof(NoEncontramosGruposRepetidosEnLasDescripcionesDe));

    /// <summary>«{0}: no está disponible o su licencia no permite publicarla.»</summary>
    public static string NoEstaDisponibleOSuLicenciaNoPermite => Get(nameof(NoEstaDisponibleOSuLicenciaNoPermite));

    /// <summary>«No existe un negocio con ese slug.»</summary>
    public static string NoExisteUnNegocioConEseSlug => Get(nameof(NoExisteUnNegocioConEseSlug));

    /// <summary>«No fue posible consultar el banco de fotos libres. Intenta de nuevo en unos minutos.»</summary>
    public static string NoFuePosibleConsultarElBancoDeFotos => Get(nameof(NoFuePosibleConsultarElBancoDeFotos));

    /// <summary>«No puedes bloquear tu propia cuenta.»</summary>
    public static string NoPuedesBloquearTuPropiaCuenta => Get(nameof(NoPuedesBloquearTuPropiaCuenta));

    /// <summary>«No puedes desvincular tu único método de acceso. Crea primero una contraseña.»</summary>
    public static string NoPuedesDesvincularTuUnicoMetodoDeAcceso => Get(nameof(NoPuedesDesvincularTuUnicoMetodoDeAcceso));

    /// <summary>«No puedes quitarte el rol de administrador.»</summary>
    public static string NoPuedesQuitarteElRolDeAdministrador => Get(nameof(NoPuedesQuitarteElRolDeAdministrador));

    /// <summary>«No puedes reportar tu propia reseña.»</summary>
    public static string NoPuedesReportarTuPropiaResena => Get(nameof(NoPuedesReportarTuPropiaResena));

    /// <summary>«No puedes reportar tu propio negocio.»</summary>
    public static string NoPuedesReportarTuPropioNegocio => Get(nameof(NoPuedesReportarTuPropioNegocio));

    /// <summary>«No puedes reseñar tu propio negocio.»</summary>
    public static string NoPuedesResenarTuPropioNegocio => Get(nameof(NoPuedesResenarTuPropioNegocio));

    /// <summary>«{0}: no se pudo descargar.»</summary>
    public static string NoSePudoDescargar => Get(nameof(NoSePudoDescargar));

    /// <summary>«{0}: no se pudo descargar o supera 5 MB.»</summary>
    public static string NoSePudoDescargarOSupera5MB => Get(nameof(NoSePudoDescargarOSupera5MB));

    /// <summary>«No se pudo obtener la identidad del proveedor.»</summary>
    public static string NoSePudoObtenerLaIdentidadDelProveedor => Get(nameof(NoSePudoObtenerLaIdentidadDelProveedor));

    /// <summary>«No se puede desactivar: {0} negocio(s) publicados la usan como categoría principal. Reasígnalos primero.»</summary>
    public static string NoSePuedeDesactivarNegocioSPublicadosLa => Get(nameof(NoSePuedeDesactivarNegocioSPublicadosLa));

    /// <summary>«No tienes permiso para realizar esta acción.»</summary>
    public static string NoTienesPermisoParaRealizarEstaAccion => Get(nameof(NoTienesPermisoParaRealizarEstaAccion));

    /// <summary>«Número inválido. Usa 10 dígitos.»</summary>
    public static string NumeroInvalidoUsa10Digitos => Get(nameof(NumeroInvalidoUsa10Digitos));

    /// <summary>«Número inválido. Usa 10 dígitos: celular 3xx xxx xxxx o fijo 60x xxx xxxx.»</summary>
    public static string NumeroInvalidoUsa10DigitosCelular3xxXxx => Get(nameof(NumeroInvalidoUsa10DigitosCelular3xxXxx));

    /// <summary>«Otra persona procesó esta orden al mismo tiempo. Recarga la página para ver su estado.»</summary>
    public static string OtraPersonaProcesoEstaOrdenAlMismoTiempo => Get(nameof(OtraPersonaProcesoEstaOrdenAlMismoTiempo));

    /// <summary>«Precio inválido.»</summary>
    public static string PrecioInvalido => Get(nameof(PrecioInvalido));

    /// <summary>«Puedes adjuntar hasta {0} fotos por reseña.»</summary>
    public static string PuedesAdjuntarHastaFotosPorResena => Get(nameof(PuedesAdjuntarHastaFotosPorResena));

    /// <summary>«Puedes agregar hasta {0} fotos a la vez.»</summary>
    public static string PuedesAgregarHastaFotosALaVez => Get(nameof(PuedesAgregarHastaFotosALaVez));

    /// <summary>«Puedes elegir hasta {0} categorías secundarias.»</summary>
    public static string PuedesElegirHastaCategoriasSecundarias => Get(nameof(PuedesElegirHastaCategoriasSecundarias));

    /// <summary>«Selecciona al menos un producto o servicio.»</summary>
    public static string SeleccionaAlMenosUnProductoOServicio => Get(nameof(SeleccionaAlMenosUnProductoOServicio));

    /// <summary>«Selecciona el departamento.»</summary>
    public static string SeleccionaElDepartamento => Get(nameof(SeleccionaElDepartamento));

    /// <summary>«Selecciona el municipio.»</summary>
    public static string SeleccionaElMunicipio => Get(nameof(SeleccionaElMunicipio));

    /// <summary>«Selecciona la categoría principal.»</summary>
    public static string SeleccionaLaCategoriaPrincipal => Get(nameof(SeleccionaLaCategoriaPrincipal));

    /// <summary>«Selecciona la fecha.»</summary>
    public static string SeleccionaLaFecha => Get(nameof(SeleccionaLaFecha));

    /// <summary>«Selecciona un archivo.»</summary>
    public static string SeleccionaUnArchivo => Get(nameof(SeleccionaUnArchivo));

    /// <summary>«Selecciona un motivo.»</summary>
    public static string SeleccionaUnMotivo => Get(nameof(SeleccionaUnMotivo));

    /// <summary>«Selecciona un motivo válido.»</summary>
    public static string SeleccionaUnMotivoValido => Get(nameof(SeleccionaUnMotivoValido));

    /// <summary>«Selecciona un municipio válido.»</summary>
    public static string SeleccionaUnMunicipioValido => Get(nameof(SeleccionaUnMunicipioValido));

    /// <summary>«Selecciona una calificación.»</summary>
    public static string SeleccionaUnaCalificacion => Get(nameof(SeleccionaUnaCalificacion));

    /// <summary>«Selecciona una categoría principal válida.»</summary>
    public static string SeleccionaUnaCategoriaPrincipalValida => Get(nameof(SeleccionaUnaCategoriaPrincipalValida));

    /// <summary>«Sesión no encontrada.»</summary>
    public static string SesionNoEncontrada => Get(nameof(SesionNoEncontrada));

    /// <summary>«Solo los administradores pueden registrar lugares de interés.»</summary>
    public static string SoloLosAdministradoresPuedenRegistrarLugaresDeInteres => Get(nameof(SoloLosAdministradoresPuedenRegistrarLugaresDeInteres));

    /// <summary>«Solo los negocios publicados pueden destacarse.»</summary>
    public static string SoloLosNegociosPublicadosPuedenDestacarse => Get(nameof(SoloLosNegociosPublicadosPuedenDestacarse));

    /// <summary>«Solo se pueden anular órdenes pendientes.»</summary>
    public static string SoloSePuedenAnularOrdenesPendientes => Get(nameof(SoloSePuedenAnularOrdenesPendientes));

    /// <summary>«Solo se pueden confirmar órdenes pendientes.»</summary>
    public static string SoloSePuedenConfirmarOrdenesPendientes => Get(nameof(SoloSePuedenConfirmarOrdenesPendientes));

    /// <summary>«Tipo de imagen inválido.»</summary>
    public static string TipoDeImagenInvalido => Get(nameof(TipoDeImagenInvalido));

    /// <summary>«Tu correo ya está verificado.»</summary>
    public static string TuCorreoYaEstaVerificado => Get(nameof(TuCorreoYaEstaVerificado));

    /// <summary>«Tu menú ya tiene categorías. Asigna los productos desde la lista.»</summary>
    public static string TuMenuYaTieneCategoriasAsignaLosProductos => Get(nameof(TuMenuYaTieneCategoriasAsignaLosProductos));

    /// <summary>«Tu plan {0} no incluye categorías de productos.»</summary>
    public static string TuPlanNoIncluyeCategoriasDeProductos => Get(nameof(TuPlanNoIncluyeCategoriasDeProductos));

    /// <summary>«Tu plan {0} no incluye categorías de productos. Mejora tu plan para organizar tu menú.»</summary>
    public static string TuPlanNoIncluyeCategoriasDeProductosMejora => Get(nameof(TuPlanNoIncluyeCategoriasDeProductosMejora));

    /// <summary>«Tu plan {0} permite hasta {1} categorías.»</summary>
    public static string TuPlanPermiteHastaCategorias => Get(nameof(TuPlanPermiteHastaCategorias));

    /// <summary>«Tu plan {0} permite hasta {1} fotos. Mejora tu plan para agregar más.»</summary>
    public static string TuPlanPermiteHastaFotosMejoraTuPlan => Get(nameof(TuPlanPermiteHastaFotosMejoraTuPlan));

    /// <summary>«Tu plan {0} permite hasta {1} servicios. Mejora tu plan para agregar más.»</summary>
    public static string TuPlanPermiteHastaServiciosMejoraTuPlan => Get(nameof(TuPlanPermiteHastaServiciosMejoraTuPlan));

    /// <summary>«Tu plan {0} permite {1} por producto o servicio.»</summary>
    public static string TuPlanPermitePorProductoOServicio => Get(nameof(TuPlanPermitePorProductoOServicio));

    /// <summary>«Tu reseña fue ocultada por moderación y no puede editarse.»</summary>
    public static string TuResenaFueOcultadaPorModeracionYNo => Get(nameof(TuResenaFueOcultadaPorModeracionYNo));

    /// <summary>«Una categoría no puede ser su propio padre.»</summary>
    public static string UnaCategoriaNoPuedeSerSuPropioPadre => Get(nameof(UnaCategoriaNoPuedeSerSuPropioPadre));

    /// <summary>«Una de las categorías secundarias no es válida.»</summary>
    public static string UnaDeLasCategoriasSecundariasNoEsValida => Get(nameof(UnaDeLasCategoriasSecundariasNoEsValida));

    /// <summary>«Una subcategoría no puede tener subcategorías.»</summary>
    public static string UnaSubcategoriaNoPuedeTenerSubcategorias => Get(nameof(UnaSubcategoriaNoPuedeTenerSubcategorias));

    /// <summary>«Usa minúsculas, números y guiones.»</summary>
    public static string UsaMinusculasNumerosYGuiones => Get(nameof(UsaMinusculasNumerosYGuiones));

    /// <summary>«WhatsApp debe ser un número celular (3xx).»</summary>
    public static string WhatsAppDebeSerUnNumeroCelular3xx => Get(nameof(WhatsAppDebeSerUnNumeroCelular3xx));

    /// <summary>«Ya administras este negocio.»</summary>
    public static string YaAdministrasEsteNegocio => Get(nameof(YaAdministrasEsteNegocio));

    /// <summary>«{0}: ya está en la galería.»</summary>
    public static string YaEstaEnLaGaleria => Get(nameof(YaEstaEnLaGaleria));

    /// <summary>«Ya existe un plan con este código.»</summary>
    public static string YaExisteUnPlanConEsteCodigo => Get(nameof(YaExisteUnPlanConEsteCodigo));

    /// <summary>«Ya existe una categoría con este nombre en el mismo nivel.»</summary>
    public static string YaExisteUnaCategoriaConEsteNombreEn => Get(nameof(YaExisteUnaCategoriaConEsteNombreEn));

    /// <summary>«Ya existe una categoría con este slug.»</summary>
    public static string YaExisteUnaCategoriaConEsteSlug => Get(nameof(YaExisteUnaCategoriaConEsteSlug));

    /// <summary>«Ya existe una cuenta con este correo. Inicia sesión o recupera tu contraseña.»</summary>
    public static string YaExisteUnaCuentaConEsteCorreoInicia => Get(nameof(YaExisteUnaCuentaConEsteCorreoInicia));

    /// <summary>«Ya existe una excepción para esta fecha.»</summary>
    public static string YaExisteUnaExcepcionParaEstaFecha => Get(nameof(YaExisteUnaExcepcionParaEstaFecha));

    /// <summary>«Ya publicaste una reseña para este lugar. Recarga la página para editarla.»</summary>
    public static string YaPublicasteUnaResenaParaEsteLugarRecarga => Get(nameof(YaPublicasteUnaResenaParaEsteLugarRecarga));

    /// <summary>«Ya tienes un reporte abierto sobre esta reseña.»</summary>
    public static string YaTienesUnReporteAbiertoSobreEstaResena => Get(nameof(YaTienesUnReporteAbiertoSobreEstaResena));

    /// <summary>«Ya tienes un reporte abierto sobre este negocio. Lo revisaremos pronto.»</summary>
    public static string YaTienesUnReporteAbiertoSobreEsteNegocio => Get(nameof(YaTienesUnReporteAbiertoSobreEsteNegocio));

    /// <summary>«Ya tienes una categoría llamada «{0}».»</summary>
    public static string YaTienesUnaCategoriaLlamada => Get(nameof(YaTienesUnaCategoriaLlamada));

    /// <summary>«Ya tienes una cuenta de este proveedor vinculada.»</summary>
    public static string YaTienesUnaCuentaDeEsteProveedorVinculada => Get(nameof(YaTienesUnaCuentaDeEsteProveedorVinculada));

    /// <summary>«Ya tienes una orden de suscripción pendiente de pago para este negocio. Págala o anúlala antes de crear otra.»</summary>
    public static string YaTienesUnaOrdenDeSuscripcionPendienteDe => Get(nameof(YaTienesUnaOrdenDeSuscripcionPendienteDe));

    /// <summary>«Ya tienes una solicitud pendiente para este negocio.»</summary>
    public static string YaTienesUnaSolicitudPendienteParaEsteNegocio => Get(nameof(YaTienesUnaSolicitudPendienteParaEsteNegocio));

    /// <summary>«El campo {0} no puede estar vacío.»</summary>
    public static string ElValorNoPuedeEstarVacio => Get(nameof(ElValorNoPuedeEstarVacio));

    /// <summary>«No existe el plan con identificador {0}.»</summary>
    public static string NoExisteElPlan => Get(nameof(NoExisteElPlan));

    /// <summary>«No existe la oferta con identificador {0}.»</summary>
    public static string NoExisteLaOferta => Get(nameof(NoExisteLaOferta));

    /// <summary>«No existe la campaña con identificador {0}.»</summary>
    public static string NoExisteLaCampana => Get(nameof(NoExisteLaCampana));

    /// <summary>Completa una plantilla de mensaje con sus valores.</summary>
    /// <param name="template">Plantilla con marcadores <c>{0}</c>, <c>{1}</c>…</param>
    /// <param name="args">Valores de los marcadores.</param>
    /// <returns>El mensaje listo para mostrar.</returns>
    public static string Format(string template, params object?[] args) => string.Format(CultureInfo.CurrentCulture, template, args);

    private static string Get(string key) => _resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
