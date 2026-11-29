using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.UnitTests;

public sealed class FreePhotoTests
{
    [Theory]
    [InlineData("CC BY-SA 4.0", true)]
    [InlineData("CC BY 2.0", true)]
    [InlineData("CC0", true)]
    [InlineData("Public domain", true)]
    [InlineData("CC BY-NC-SA 4.0", false)]
    [InlineData("CC BY-ND 3.0", false)]
    [InlineData("All rights reserved", false)]
    [InlineData("", false)]
    public void Only_licenses_that_allow_publishing_with_attribution_are_accepted(string license, bool allowed) =>
        Assert.Equal(allowed, FreePhotoText.IsAllowedLicense(license));

    [Theory]
    [InlineData("File:Castillo San Felipe de Barajas, Cartagena 07.jpg", "Castillo San Felipe de Barajas, Cartagena")]
    [InlineData("File:Torre_del_Reloj_(Cartagena).jpg", "Torre del Reloj (Cartagena)")]
    [InlineData("File:Puerta del Reloj - 2.png", "Puerta del Reloj")]
    [InlineData("File:Garita Castillo San Felipe de Barajas CTG 11 2019 3009.jpg", "Garita Castillo San Felipe de Barajas CTG")]
    [InlineData("File:San Felipe (141008667).jpeg", "San Felipe")]
    public void Caption_is_derived_from_the_file_name(string title, string caption) =>
        Assert.Equal(caption, FreePhotoText.CaptionFromTitle(title));

    [Fact]
    public void Author_html_is_reduced_to_plain_text()
    {
        Assert.Equal("Bernard Gagnon", FreePhotoText.PlainText("<a href=\"//commons.wikimedia.org/wiki/User:Bgag\" title=\"User:Bgag\">Bernard Gagnon</a>"));
        Assert.Equal("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", FreePhotoText.Credit("Bernard Gagnon", "CC BY-SA 4.0", "Wikimedia Commons"));
    }

    [Fact]
    public void Places_get_the_editorial_gallery_quota_and_every_layout()
    {
        var free = new PlanLimits(1, "free", "Gratis", 5, 5, false, 0, null) { GalleryLayouts = 1 };
        var place = free.ForListing(ListingKind.Place);
        Assert.Equal(PlaceGallery.MaxPhotos, place.MaxGalleryPhotos);
        Assert.Equal(GalleryLayouts.All.Length, place.GalleryLayouts);
        Assert.Same(free, free.ForListing(ListingKind.Business));
    }
}
