using System.Net;
using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Tests.Integration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Gprojet.Backend.Tests.Documentation;

/// <summary>
/// Garde de la documentation du module Organisation : chaque endpoint <c>/api/organisation/*</c> de l'OpenAPI
/// doit figurer dans le tableau de <c>docs/modules/organisation.md</c>, et réciproquement.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class DocumentationOrganisationTests(PgTestFixture pg)
{
    private const string Prefixe = "/api/organisation";
    private static readonly string[] Verbes = ["get", "post", "put", "delete", "patch", "head", "options", "trace"];

    [Fact]
    public async Task Le_tableau_des_endpoints_correspond_exactement_a_lopenapi()
    {
        var document = Path.Combine(RacineDepot(), "docs", "modules", "organisation.md");
        File.Exists(document).Should().BeTrue($"le document {document} doit exister");

        using var f = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        });
        var reponse = await f.CreateClient().GetAsync("/openapi/v1.json");
        reponse.StatusCode.Should().Be(HttpStatusCode.OK, "l'OpenAPI doit être exposée en Development");

        var attendus = EndpointsOpenApi(await reponse.Content.ReadAsStringAsync());
        attendus.Should().NotBeEmpty("aucun endpoint /api/organisation dans l'OpenAPI");
        var documentes = EndpointsDocumentes(await File.ReadAllLinesAsync(document));

        var manquants = attendus.Except(documentes).ToList();
        var enTrop = documentes.Except(attendus).ToList();
        var erreurs = new List<string>();
        if (manquants.Count > 0)
        {
            erreurs.Add("Endpoints absents de docs/modules/organisation.md : " + string.Join(", ", manquants));
        }

        if (enTrop.Count > 0)
        {
            erreurs.Add("Lignes du tableau sans endpoint correspondant dans l'OpenAPI : " + string.Join(", ", enTrop));
        }

        erreurs.Should().BeEmpty(string.Join(Environment.NewLine, erreurs));
    }

    // Paires « VERBE /chemin » de l'OpenAPI, limitées au module.
    private static SortedSet<string> EndpointsOpenApi(string json)
    {
        var resultat = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var chemin in JsonDocument.Parse(json).RootElement.GetProperty("paths").EnumerateObject())
        {
            if (!chemin.Name.StartsWith(Prefixe, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var operation in chemin.Value.EnumerateObject().Where(o => Verbes.Contains(o.Name)))
            {
                resultat.Add($"{operation.Name.ToUpperInvariant()} {chemin.Name}");
            }
        }

        return resultat;
    }

    // Lignes « | Verbe | Route | Autorisation | Description | » du document ; l'en-tête et les séparateurs sont ignorés.
    private static SortedSet<string> EndpointsDocumentes(IEnumerable<string> lignes)
    {
        var resultat = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var ligne in lignes.Select(l => l.Trim()).Where(l => l.StartsWith('|')))
        {
            var cellules = ligne.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
            if (cellules.Length != 4 || !Verbes.Contains(cellules[0].ToLowerInvariant()))
            {
                continue;
            }

            resultat.Add($"{cellules[0].ToUpperInvariant()} {cellules[1].Trim('`')}");
        }

        return resultat;
    }

    private static string RacineDepot()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "scripts", "pg-test.py")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt (scripts/pg-test.py) introuvable.");
    }
}
