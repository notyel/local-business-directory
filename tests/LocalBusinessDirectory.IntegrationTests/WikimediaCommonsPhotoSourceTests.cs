using System.Text.Json;
using LocalBusinessDirectory.Infrastructure.Services;

namespace LocalBusinessDirectory.IntegrationTests;

/// <summary>Análisis de la respuesta de la API de Commons (sin red ni base de datos).</summary>
[TestClass]
public sealed class WikimediaCommonsPhotoSourceTests
{
    private const string Response = """
    {"query":{"pages":[
      {"index":2,"title":"File:Torre del Reloj, Cartagena 02.jpg","imageinfo":[{"width":2819,"height":4228,"mime":"image/jpeg",
        "thumburl":"https://upload.wikimedia.org/wikipedia/commons/thumb/a/ab/Torre.jpg/1280px-Torre.jpg","thumbwidth":1280,"thumbheight":1920,
        "url":"https://upload.wikimedia.org/wikipedia/commons/a/ab/Torre.jpg","descriptionurl":"https://commons.wikimedia.org/wiki/File:Torre.jpg",
        "extmetadata":{"Artist":{"value":"<a href=\"//commons.wikimedia.org/wiki/User:Bgag\">Bernard Gagnon</a>"},"LicenseShortName":{"value":"CC BY-SA 4.0"},"LicenseUrl":{"value":"https://creativecommons.org/licenses/by-sa/4.0"}}}]},
      {"index":1,"title":"File:Castillo 07.jpg","imageinfo":[{"width":5084,"height":3389,"mime":"image/jpeg",
        "thumburl":"https://thumb.wikimedia.org/wikipedia/commons/thumb/c/cd/Castillo.jpg/1280px-Castillo.jpg?utm_source=commons.wikimedia.org","thumbwidth":1280,"thumbheight":853,
        "descriptionurl":"https://commons.wikimedia.org/wiki/File:Castillo.jpg","extmetadata":{"LicenseShortName":{"value":"CC0"}}}]},
      {"index":3,"title":"File:Plano.svg","imageinfo":[{"width":2000,"height":2000,"mime":"image/svg+xml","thumburl":"https://upload.wikimedia.org/x.png","descriptionurl":"https://commons.wikimedia.org/wiki/File:Plano.svg"}]},
      {"index":4,"title":"File:Pequena.jpg","imageinfo":[{"width":640,"height":480,"mime":"image/jpeg","thumburl":"https://upload.wikimedia.org/p.jpg","descriptionurl":"https://commons.wikimedia.org/wiki/File:Pequena.jpg"}]},
      {"index":5,"title":"File:Externa.jpg","imageinfo":[{"width":3000,"height":2000,"mime":"image/jpeg","thumburl":"https://example.com/e.jpg","descriptionurl":"https://commons.wikimedia.org/wiki/File:Externa.jpg"}]}
    ]}}
    """;

    [TestMethod]
    public void Parses_candidates_in_relevance_order_and_drops_unusable_files()
    {
        using var json = JsonDocument.Parse(Response);
        var candidates = WikimediaCommonsPhotoSource.Parse(json.RootElement);

        CollectionAssert.AreEqual(new[] { "File:Castillo 07.jpg", "File:Torre del Reloj, Cartagena 02.jpg" }, candidates.Select(c => c.Id).ToArray());
        var torre = candidates[1];
        Assert.AreEqual("Bernard Gagnon", torre.Author);
        Assert.AreEqual("CC BY-SA 4.0", torre.License);
        Assert.AreEqual("Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons", torre.Credit);
        Assert.AreEqual("Torre del Reloj, Cartagena", torre.Caption);
        Assert.AreEqual("https://upload.wikimedia.org/wikipedia/commons/thumb/a/ab/Torre.jpg/330px-Torre.jpg", torre.ThumbnailUrl);
        Assert.AreEqual((1280, 1920), (torre.Width, torre.Height));
        Assert.AreEqual("Autor sin identificar", candidates[0].Author);
        Assert.AreEqual("https://thumb.wikimedia.org/wikipedia/commons/thumb/c/cd/Castillo.jpg/330px-Castillo.jpg?utm_source=commons.wikimedia.org", candidates[0].ThumbnailUrl);
    }
}
