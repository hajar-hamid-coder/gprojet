using System.Net;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using FluentAssertions;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using UglyToad.PdfPig;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Livrables documentaires sur pg-test (P16-T02) : dictionnaire de la dernière version du modèle, six livrables en Word valide et PDF, périmètre.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class LivrablesApiTests(PgTestFixture pg)
{
    [Fact]
    public async Task Livrables_generes_depuis_les_donnees_du_projet_visible_seulement()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, type, projet, v1, v2, mod1, mod2, mod0) = (N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N());
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'Direction des études', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PR-{s}', 'Projet livrables', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO exigences.exigence (projet_id, numero, type_exigence, titre) VALUES ('{projet}', 1, 'FONCTIONNELLE', 'Exigence témoin');
            INSERT INTO modelisation.modele_domaine (id, projet_id, nom, version, namespace_racine) VALUES ('{v1}', '{projet}', 'Ancien', 1, 'App'), ('{v2}', '{projet}', 'Courant', 2, 'App');
            INSERT INTO modelisation.module (id, modele_id, code, nom, schema_bd, namespace) VALUES
              ('{mod0}', '{v1}', 'OLD', 'Ancien', 'old', 'Old'), ('{mod1}', '{v2}', 'PRJ', 'Projets', 'projet', 'Projets'), ('{mod2}', '{v2}', 'REF', 'Référentiel', 'ref', 'Ref');
            INSERT INTO modelisation.entite (module_id, nom, nom_technique, nom_pluriel) VALUES
              ('{mod0}', 'EntiteObsolete', 'obsolete', 'Obsoletes'),
              ('{mod1}', 'Dossier', 'dossier', 'Dossiers'), ('{mod1}', 'Pièce', 'piece', 'Pièces'), ('{mod2}', 'Nature', 'nature', 'Natures');
            """);

        await using var f = Fabrique();
        var chef = Client(f, "dir" + s);
        var url = $"/api/projets/{projet}/livrables";

        // Dictionnaire de données : toutes les entités de la dernière version du modèle, aucune de l'ancienne.
        var dico = await chef.GetAsync($"{url}/DictionnaireDonnees?format=word");
        dico.StatusCode.Should().Be(HttpStatusCode.OK, await dico.Content.ReadAsStringAsync());
        dico.Content.Headers.ContentType!.MediaType.Should().Be("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        var (titres2, texte) = Word(await dico.Content.ReadAsByteArrayAsync());
        foreach (var entite in new[] { "Dossier", "Pièce", "Nature" })
        {
            titres2.Should().Contain(t => t.StartsWith(entite + " (", StringComparison.Ordinal));
        }

        texte.Should().NotContain("EntiteObsolete").And.Contain("Direction des études").And.Contain($"PR-{s} - Projet livrables");

        // Les six livrables, dans les deux formats.
        foreach (var livrable in new[] { "Sfg", "Sfd", "DossierConception", "Dat", "DictionnaireDonnees", "CahierRecette" })
        {
            var w = await chef.GetAsync($"{url}/{livrable}");
            w.StatusCode.Should().Be(HttpStatusCode.OK, livrable);
            var (_, t) = Word(await w.Content.ReadAsByteArrayAsync());
            if (livrable == "Sfg")
            {
                t.Should().Contain("Exigence témoin");
            }

            var p = await chef.GetAsync($"{url}/{livrable}?format=pdf");
            p.StatusCode.Should().Be(HttpStatusCode.OK, livrable);
            p.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
            using var pdf = PdfDocument.Open(await p.Content.ReadAsByteArrayAsync());
            pdf.NumberOfPages.Should().BeGreaterThan(1);
        }

        (await chef.GetAsync($"{url}/Inconnu")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client(f, "hors" + s).GetAsync($"{url}/DictionnaireDonnees")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static (List<string> Titres2, string Texte) Word(byte[] contenu)
    {
        using var doc = WordprocessingDocument.Open(new MemoryStream(contenu), false);
        new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(doc).Should().BeEmpty();
        var corps = doc.MainDocumentPart!.Document.Body!;
        return ([.. corps.Elements<Paragraph>().Where(p => p.ParagraphProperties?.ParagraphStyleId?.Val?.Value == "Heading2").Select(p => p.InnerText)],
            corps.InnerText + doc.MainDocumentPart.HeaderParts.Single().Header.InnerText);
    }

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private WebApplicationFactory<Program> Fabrique() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }
}
