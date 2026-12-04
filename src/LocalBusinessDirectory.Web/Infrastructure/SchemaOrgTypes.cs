namespace LocalBusinessDirectory.Web.Infrastructure;

/// <summary>
/// Tipo de schema.org más específico para la categoría de un negocio (Bakery, Dentist, HairSalon…). Un tipo concreto
/// ayuda a Google y a los asistentes de IA a entender qué es el negocio mejor que el genérico <c>LocalBusiness</c>.
/// Las categorías que no están aquí (p. ej. creadas desde el admin) usan <c>LocalBusiness</c>.
/// Los tipos que no heredan de LocalBusiness (School, VeterinaryCare, EventVenue) se combinan con él para conservar
/// propiedades como horarios y calificación.
/// </summary>
public static class SchemaOrgTypes
{
    private static readonly Dictionary<string, string[]> ByCategorySlug = new(StringComparer.OrdinalIgnoreCase)
    {
        // Restaurantes y comida
        ["restaurantes-y-comida"] = ["FoodEstablishment"],
        ["restaurantes"] = ["Restaurant"],
        ["cafeterias-y-panaderias"] = ["Bakery"],
        ["comidas-rapidas"] = ["FastFoodRestaurant"],
        ["bares-y-discotecas"] = ["BarOrPub"],
        ["heladerias-y-postres"] = ["IceCreamShop"],
        ["comida-para-llevar"] = ["Restaurant"],
        ["domicilios"] = ["Restaurant"],
        ["lugares-de-moda"] = ["Restaurant"],
        ["restaurantes-nuevos"] = ["Restaurant"],
        ["desayunos-y-brunch"] = ["Restaurant"],
        ["almuerzos"] = ["Restaurant"],
        ["cenas"] = ["Restaurant"],
        ["pizzerias"] = ["Restaurant"],
        ["comida-china"] = ["Restaurant"],
        ["comida-mexicana"] = ["Restaurant"],
        ["comida-italiana"] = ["Restaurant"],
        ["food-trucks"] = ["FoodEstablishment"],
        ["bares-deportivos-y-pubs"] = ["BarOrPub"],
        // Salud
        ["salud"] = ["MedicalBusiness"],
        ["medicos-y-clinicas"] = ["MedicalClinic"],
        ["odontologia"] = ["Dentist"],
        ["farmacias-y-droguerias"] = ["Pharmacy"],
        ["opticas"] = ["Optician"],
        ["psicologia-y-terapias"] = ["MedicalBusiness"],
        // Belleza
        ["belleza-y-cuidado-personal"] = ["HealthAndBeautyBusiness"],
        ["peluquerias-y-barberias"] = ["HairSalon"],
        ["spa-y-estetica"] = ["DaySpa"],
        ["unas-y-manicura"] = ["NailSalon"],
        // Hogar y construcción
        ["hogar-y-construccion"] = ["HomeAndConstructionBusiness"],
        ["ferreterias"] = ["HardwareStore"],
        ["plomeria-y-electricidad"] = ["HomeAndConstructionBusiness"],
        ["muebles-y-decoracion"] = ["FurnitureStore"],
        ["materiales-de-construccion"] = ["HomeAndConstructionBusiness"],
        // Automotor
        ["automotor"] = ["AutomotiveBusiness"],
        ["talleres-mecanicos"] = ["AutoRepair"],
        ["lavaderos-de-autos"] = ["AutoWash"],
        ["repuestos-y-accesorios"] = ["AutoPartsStore"],
        ["concesionarios"] = ["AutoDealer"],
        // Educación
        ["educacion"] = ["LocalBusiness", "EducationalOrganization"],
        ["colegios"] = ["LocalBusiness", "School"],
        ["institutos-y-academias"] = ["LocalBusiness", "EducationalOrganization"],
        ["idiomas"] = ["LocalBusiness", "EducationalOrganization"],
        ["universidades"] = ["LocalBusiness", "CollegeOrUniversity"],
        // Tecnología
        ["tiendas-de-tecnologia"] = ["ElectronicsStore"],
        ["desarrollo-de-software"] = ["ProfessionalService"],
        // Turismo y hospedaje
        ["turismo-y-hospedaje"] = ["LodgingBusiness"],
        ["hoteles"] = ["Hotel"],
        ["hostales"] = ["Hostel"],
        ["agencias-de-viajes"] = ["TravelAgency"],
        // Servicios profesionales
        ["servicios-profesionales"] = ["ProfessionalService"],
        ["abogados"] = ["LegalService"],
        ["contadores"] = ["AccountingService"],
        ["inmobiliarias"] = ["RealEstateAgent"],
        ["publicidad-y-diseno"] = ["ProfessionalService"],
        // Comercio
        ["comercio"] = ["Store"],
        ["supermercados-y-tiendas"] = ["GroceryStore"],
        ["ropa-y-calzado"] = ["ClothingStore"],
        ["papelerias"] = ["Store"],
        ["joyerias-y-relojerias"] = ["JewelryStore"],
        // Mascotas
        ["veterinarias"] = ["LocalBusiness", "VeterinaryCare"],
        ["tiendas-para-mascotas"] = ["PetStore"],
        // Deportes y bienestar
        ["deportes-y-bienestar"] = ["SportsActivityLocation"],
        ["gimnasios"] = ["ExerciseGym"],
        ["tiendas-deportivas"] = ["SportingGoodsStore"],
        ["yoga-y-pilates"] = ["SportsActivityLocation"],
        // Eventos y entretenimiento
        ["eventos-y-entretenimiento"] = ["EntertainmentBusiness"],
        ["salones-de-eventos"] = ["LocalBusiness", "EventVenue"],
        ["fotografia-y-video"] = ["ProfessionalService"],
        ["musica-en-vivo"] = ["EntertainmentBusiness"],
        // Servicios generales
        ["lavanderias"] = ["DryCleaningOrLaundry"],
        ["cerrajerias"] = ["Locksmith"],
        ["mudanzas-y-transporte"] = ["MovingCompany"],
    };

    /// <summary>Valor para <c>@type</c>: una cadena si es un solo tipo, o una lista si se combinan.</summary>
    /// <param name="slug">Slug.</param>
    /// <returns>El valor calculado.</returns>
    public static object ForCategory(string? slug) =>
        slug is not null && ByCategorySlug.TryGetValue(slug, out var types) ? (types.Length == 1 ? types[0] : types) : "LocalBusiness";
}

/// <summary>Textos para metadatos SEO.</summary>
public static class SeoText
{
    private const int MaxDescription = 160;

    /// <summary>
    /// Meta descripción de una ficha de negocio. La descripción corta suele tener 60–80 caracteres; se completa con la
    /// categoría y la ubicación («Panadería en Centro, Cartagena de Indias…»), que es lo que la gente busca, hasta ~160.
    /// </summary>
    /// <param name="shortDescription">Descripción corta.</param>
    /// <param name="category">Categoría.</param>
    /// <param name="neighborhood">Barrio.</param>
    /// <param name="municipality">Municipio.</param>
    /// <param name="department">Departamento.</param>
    /// <returns>El texto resultante.</returns>
    public static string BusinessDescription(string shortDescription, string category, string? neighborhood, string municipality, string department)
    {
        var text = shortDescription.Trim();
        if (text.Length >= 120)
        {
            return Truncate(text);
        }

        var where = string.IsNullOrWhiteSpace(neighborhood) ? $"{municipality}, {department}" : $"{neighborhood}, {municipality}";
        var suffix = $"{category} en {where}: horarios, contacto y reseñas.";
        text = text.Length == 0 ? suffix : $"{text.TrimEnd('.')}. {suffix}";
        return Truncate(text);
    }

    private static string Truncate(string text)
    {
        if (text.Length <= MaxDescription)
        {
            return text;
        }

        var cut = text[..(MaxDescription - 1)];
        var space = cut.LastIndexOf(' ');
        return (space > 100 ? cut[..space] : cut).TrimEnd(',', ';', ':', ' ') + "…";
    }
}
