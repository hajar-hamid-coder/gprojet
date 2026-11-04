using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Tests.Architecture;
using Gprojet.Backend.Tests.Unitaires.Generation;
using NetArchTest.Rules;
using Npgsql;
using Xunit.Abstractions;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Test de validation de P11-T07 (dogfooding du générateur) : le squelette COMPLET (backend, front, socle) généré depuis le modèle de la plateforme
/// (database/modele-plateforme.json, chargé en mémoire) est écrit dans un dossier temporaire, puis
/// <list type="number">
/// <item>sa solution compile avec <c>-warnaserror</c> ; les règles de couches du dépôt passent sur sa DLL, ses tests d'architecture et bUnit générés aussi ;</item>
/// <item>son schéma SQL s'applique sur une base vierge dédiée de pg-test ; son API démarre et répond 200 sur <c>/health</c> et sur chaque liste ;</item>
/// <item>sa comparaison avec le code réel (<see cref="ComparateurDogfooding"/>) donne exactement docs/modules/generation.ecarts.txt ;</item>
/// <item>docs/modules/generation.md porte les chiffres de cette exécution et, pour chaque code d'écart, son nombre et sa décision.</item>
/// </list>
/// Régénérer la liste des écarts après une évolution voulue : variable GP_REGENERER_DOGFOODING=1, puis relire le diff et mettre le rapport à jour.
/// Processus, base et dossier sont nettoyés dans tous les cas.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Generation")]
public sealed partial class DogfoodingGenerationTests(PgTestFixture pg, ITestOutputHelper sortie)
{
    private const string Racine = "Gprojet";
    private static readonly bool Regenerer = Environment.GetEnvironmentVariable("GP_REGENERER_DOGFOODING") == "1";

    [GeneratedRegex(@"\[Route\(""(api/[^""]+)""\)\]")]
    private static partial Regex Route();

    [GeneratedRegex(@"(?i)(?:ussite|passed)[^\d\n:!]*:\s*(\d+)")]
    private static partial Regex Reussis();

    [GeneratedRegex(@"^\| `([A-Z-]+)` \| (\d+) \| (corrigé|assumé) \|", RegexOptions.Multiline)]
    private static partial Regex LigneEcart();

    [Fact]
    public async Task Squelette_de_la_plateforme_compile_demarre_et_ne_differe_du_code_reel_que_par_les_ecarts_du_rapport()
    {
        var modele = ModelePlateformeEnMemoire.Charger();
        modele.NamespaceRacine.Should().Be(Racine);
        ControleCoherence.Controler(modele).Where(d => d.Gravite == GraviteDefaut.Erreur).Should().BeEmpty();
        var resultat = MoteurGeneration.Generer(modele, MoteurGenerationTests.Types, null, TemplatesEmbarques.Tous);
        resultat.Erreurs.Should().BeEmpty();
        var chiffres = Repartition(resultat.Fichiers.Select(f => f.Chemin));

        var depot = GenerationBackendCompileTests.RacineDepot();
        var dossier = Directory.CreateTempSubdirectory("gp-dogfooding-").FullName;
        var admin = new NpgsqlConnectionStringBuilder(pg.Chaine) { Database = "postgres", Pooling = false }.ConnectionString;
        var nomBase = "gp_dog_" + Guid.NewGuid().ToString("N")[..12];
        Process? api = null;
        try
        {
            foreach (var f in resultat.Fichiers)
            {
                var chemin = Path.Combine(dossier, f.Chemin);
                Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
                await File.WriteAllBytesAsync(chemin, f.EnOctets());
            }

            // 1. Compilation sans erreur ni avertissement, règles de couches, tests générés.
            var (code, journal) = await GenerationBackendCompileTests.DotnetAsync(dossier, "build", $"{Racine}.slnx", "-warnaserror", "-nologo", "-v", "q",
                "-nodeReuse:false", "-p:UseSharedCompilation=false", "-c", "Release");
            sortie.WriteLine(journal);
            code.Should().Be(0, "le squelette généré doit compiler sans erreur ni avertissement :\n{0}", journal);
            chiffres["Compilation -warnaserror (erreurs / avertissements)"] = "0 / 0";

            var dll = Path.Combine(dossier, $"src/{Racine}-Backend/bin/Release/net10.0/{Racine}-Backend.dll");
            ReglesDeCouches.Toutes
                .Select(r => (Regle: r.Key, Resultat: r.Value(() => Types.FromFile(dll), $"{Racine}.Backend")))
                .Where(r => !r.Resultat.IsSuccessful)
                .Select(r => $"{r.Regle} : {string.Join(", ", r.Resultat.FailingTypeNames ?? [])}")
                .Should().BeEmpty();
            chiffres["Règles de couches du dépôt sur la DLL générée"] = $"{ReglesDeCouches.Toutes.Count} / {ReglesDeCouches.Toutes.Count}";
            foreach (var (projet, libelle) in new[] { ("Backend", "Tests d'architecture générés réussis"), ("Front", "Tests bUnit générés réussis") })
            {
                (code, journal) = await GenerationBackendCompileTests.DotnetAsync(dossier, "test", $"tests/{Racine}-{projet}.Tests", "--no-build", "-c", "Release", "-nologo");
                sortie.WriteLine(journal);
                code.Should().Be(0, "les tests générés ({0}) doivent passer :\n{1}", projet, journal);
                chiffres[libelle] = Reussis().Match(journal).Groups[1].Value;
            }

            // 2. Schéma SQL généré sur une base vierge, API démarrée en mode développement : santé et chaque liste.
            await GenerationApplicationTests.ExecuterAsync(admin, $"CREATE DATABASE {nomBase}");
            var chaine = new NpgsqlConnectionStringBuilder(admin) { Database = nomBase }.ConnectionString;
            await GenerationApplicationTests.ExecuterAsync(chaine, await File.ReadAllTextAsync(Path.Combine(dossier, "database/01-schema.sql")));
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var port = GenerationApplicationTests.PortLibre();
            http.BaseAddress = new Uri($"http://127.0.0.1:{port}");
            api = GenerationApplicationTests.Demarrer(dll, port, new()
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Development",
                ["ConnectionStrings__Base"] = chaine,
                ["Authentification__ModeDeveloppement"] = "true",
            });
            await GenerationApplicationTests.AttendreSanteAsync(http, api);
            (await http.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
            var routes = resultat.Fichiers.Where(f => f.Chemin.Contains("/Web/Controllers/", StringComparison.Ordinal))
                .Select(f => Route().Match(f.Contenu)).Where(m => m.Success).Select(m => m.Groups[1].Value).Order(StringComparer.Ordinal).ToList();
            var echecs = new List<string>();
            foreach (var route in routes)
            {
                var reponse = await http.GetAsync(new Uri("/" + route, UriKind.Relative));
                if (reponse.StatusCode != HttpStatusCode.OK)
                {
                    echecs.Add($"{route} : {(int)reponse.StatusCode} {await reponse.Content.ReadAsStringAsync()}");
                }
            }

            echecs.Should().BeEmpty();
            chiffres["Listes GET de l'API générée en 200 (base vierge)"] = $"{routes.Count} / {routes.Count}";

            // 3. Comparaison avec le code réel.
            var ecarts = ComparateurDogfooding.Comparer(depot, dossier, dll);
            var cheminEcarts = Path.Combine(depot, "docs/modules/generation.ecarts.txt");
            var contenuEcarts = string.Concat(ecarts.Select(e => e + "\n"));
            if (Regenerer)
            {
                await File.WriteAllBytesAsync(cheminEcarts, Encoding.UTF8.GetBytes(contenuEcarts));
            }

            Encoding.UTF8.GetString(await File.ReadAllBytesAsync(cheminEcarts)).Should()
                .Be(contenuEcarts, "docs/modules/generation.ecarts.txt doit être la comparaison réelle (régénérer avec GP_REGENERER_DOGFOODING=1)");
            chiffres["Écarts avec le code réel"] = ecarts.Count.ToString(CultureInfo.InvariantCulture);

            // 4. Le rapport porte ces chiffres et une décision par code d'écart, avec le bon nombre.
            var rapport = (await File.ReadAllTextAsync(Path.Combine(depot, "docs/modules/generation.md"))).ReplaceLineEndings("\n");
            foreach (var (libelle, valeur) in chiffres)
            {
                sortie.WriteLine($"| {libelle} | {valeur} |");
            }

            var parCode = ecarts.GroupBy(e => e[1..e.IndexOf(']', StringComparison.Ordinal)]).ToDictionary(g => g.Key, g => g.Count());
            foreach (var (c, n) in parCode.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                sortie.WriteLine($"| `{c}` | {n} |");
            }

            foreach (var (libelle, valeur) in chiffres)
            {
                rapport.Should().Contain($"\n| {libelle} | {valeur} |", "le rapport doit porter le chiffre réel « {0} »", libelle);
            }

            LigneEcart().Matches(rapport).Where(m => m.Groups[3].Value == "assumé")
                .ToDictionary(m => m.Groups[1].Value, m => int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))
                .Should().BeEquivalentTo(parCode, "chaque code d'écart restant est assumé dans le rapport, avec son nombre exact");
            LigneEcart().Matches(rapport).Where(m => m.Groups[3].Value == "corrigé").Should()
                .OnlyContain(m => !parCode.ContainsKey(m.Groups[1].Value), "un écart corrigé ne doit plus apparaître");
        }
        finally
        {
            if (api is not null)
            {
                GenerationApplicationTests.Arreter(api);
            }

            await GenerationApplicationTests.ExecuterAsync(admin, $"DROP DATABASE IF EXISTS {nomBase} WITH (FORCE)");
            GenerationBackendCompileTests.Supprimer(dossier);
        }
    }

    /// <summary>Fichiers générés par destination : couches du backend, front, tests, socle (racine, database, deploy), et total.</summary>
    private static Dictionary<string, string> Repartition(IEnumerable<string> chemins)
    {
        var liste = chemins.ToList();
        var backend = $"src/{Racine}-Backend/";
        string Destination(string c) =>
            c.StartsWith(backend, StringComparison.Ordinal) && c[backend.Length..].Contains('/', StringComparison.Ordinal) ? "Backend " + c[backend.Length..].Split('/')[0]
            : c.StartsWith(backend, StringComparison.Ordinal) ? "Backend (racine du projet)"
            : c.StartsWith($"src/{Racine}-Front/", StringComparison.Ordinal) ? "Front"
            : c.StartsWith("tests/", StringComparison.Ordinal) ? "Tests"
            : "Socle (racine, database, deploy)";
        var chiffres = liste.GroupBy(Destination).OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => $"Fichiers générés : {g.Key}", g => g.Count().ToString(CultureInfo.InvariantCulture));
        chiffres["Fichiers générés (total)"] = liste.Count.ToString(CultureInfo.InvariantCulture);
        return chiffres;
    }
}
