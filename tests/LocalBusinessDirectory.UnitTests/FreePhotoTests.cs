using LocalBusinessDirectory.Application.Businesses;
using LocalBusinessDirectory.Application.Monetization;
using LocalBusinessDirectory.Domain.Businesses;

namespace LocalBusinessDirectory.UnitTests;

[TestClass]
public sealed class FreePhotoTests
{
    [TestMethod]
    [DataRow("CC BY-SA 4.0", true)]
    [DataRow("CC BY 2.0", true)]
    [DataRow("CC0", true)]
    [DataRow("Public domain", true)]
    [DataRow("CC BY-NC-SA 4.0", false)]
    [DataRow("CC BY-ND 3.0", false)]
    [DataRow("All rights reserved", false)]
    [DataRow("", false)]
    public void Only_licenses_that_allow_publishing_with_attribution_are_accepted(string license, bool allowed) =>
        Assert.AreEqual(allowed, FreePhotoText.IsAllowedLicense(license));

    [TestMethod]
    [DataRow("File:Castillo San Felipe de Barajas, Cartagena 07.jpg", "Castillo San Felipe de Barajas, Cartagena")]
    [DataRow("File:Torre_del_Reloj_(Cartagena).jpg", "Torre del Reloj (Cartagena)")]
    [DataRow("File:Puerta del Reloj - 2.png", "Puerta del Reloj")]
    [DataRow("File:Garita Castillo San Felipe de Barajas CTG 11 2019 3009.jpg", "Garita Castillo San Felipe de Barajas CTG")]
    [DataRow("File:San Felipe (141008667).jpeg", "San Felipe")]
    public void Caption_is_derived_from_the_file_name(string title, string caption) =>
        Assert.AreEqual(caption, FreePhotoText.CaptionFromTitle(title));

    [TestMethod]
    public void Author_html_is_reduced_to_plain_text()
    {
        Assert.AreEqual("Bernard Gagnon", FreePhotoText.PlainText("<a href=\"//commons.wikimedia.org/wiki/User:Bgag\" title=\"User:Bgag\">Bernard Gagnon</a>"));
        Assert.AreEqual("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", FreePhotoText.Credit("Bernard Gagnon", "CC BY-SA 4.0", "Wikimedia Commons"));
    }

    [TestMethod]
    public void Places_get_the_editorial_gallery_quota_and_every_layout()
    {
        var free = new PlanLimits(1, "free", "Gratis", 5, 5, false, 0, null) { GalleryLayouts = 1 };
        var place = free.ForListing(ListingKind.Place);
        Assert.AreEqual(PlaceGallery.MaxPhotos, place.MaxGalleryPhotos);
        Assert.AreEqual(GalleryLayouts.All.Length, place.GalleryLayouts);
        Assert.AreSame(free, free.ForListing(ListingKind.Business));
    }
}
