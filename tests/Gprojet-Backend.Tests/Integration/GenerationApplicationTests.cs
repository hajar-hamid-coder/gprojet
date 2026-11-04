using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Tests.Architecture;
using Gprojet.Backend.Tests.Unitaires.Generation;
using NetArchTest.Rules;
using Npgsql;
using Xunit.Abstractions;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Test de validation de P11-T03 : l'application complète générée pour le modèle d'exemple (couches P11-T02 + socle P11-T03) est écrite dans un
/// dossier temporaire puis
/// <list type="number">
/// <item>sa solution compile avec <c>-warnaserror</c> (vrais .slnx, .csproj et Directory.*.props générés) ;</item>
/// <item>les règles de couches passent sur la DLL produite (<see cref="ReglesDeCouches"/>) et dans ses propres tests générés (<c>dotnet test</c>) ;</item>
/// <item>son script <c>database/01-schema.sql</c> s'applique sur une base vierge dédiée de pg-test (nom unique, supprimée à la fin) ;</item>
/// <item>son API, démarrée en processus sur un port libre (Development + mode développement explicite, chaîne de connexion par variable
/// d'environnement), répond 200 sur <c>/health</c> et sur une liste, crée puis relit un enseignant ;</item>
/// <item>sans configuration d'authentification, en Production, elle refuse de démarrer (jamais d'API ouverte par défaut).</item>
/// </list>
/// Seule ressource externe : la restauration NuGet. Processus, base et dossier sont nettoyés dans tous les cas.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Generation")]
public sealed class GenerationApplicationTests(PgTestFixture pg, ITestOutputHelper sortie)
{
    private const string Racine = "Ecole";

    [Fact]
    public async Task Application_generee_compile_applique_son_schema_et_repond()
    {
        var resultat = MoteurGeneration.Generer(ModeleExempleBackend.Construire(Racine), MoteurGenerationTests.Types, null, TemplatesEmbarques.Tous);
        resultat.Erreurs.Should().BeEmpty();

        var dossier = Directory.CreateTempSubdirectory("gp-application-").FullName;
        var admin = new NpgsqlConnectionStringBuilder(pg.Chaine) { Database = "postgres", Pooling = false }.ConnectionString;
        var nomBase = "gp_gen_" + Guid.NewGuid().ToString("N")[..12];
        Process? api = null;
        try
        {
            foreach (var f in resultat.Fichiers)
            {
                var chemin = Path.Combine(dossier, f.Chemin);
                Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
                await File.WriteAllBytesAsync(chemin, f.EnOctets());
            }

            // 1. Compilation de la solution générée, sans avertissement.
            var (code, journal) = await GenerationBackendCompileTests.DotnetAsync(dossier, "build", $"{Racine}.slnx", "-warnaserror", "-nologo", "-v", "q",
                "-nodeReuse:false", "-p:UseSharedCompilation=false", "-c", "Release");
            sortie.WriteLine(journal);
            code.Should().Be(0, "la solution générée doit compiler sans erreur ni avertissement :\n{0}", journal);

            // 2. Règles de couches : sur la DLL (règles du dépôt) et par les tests d'architecture générés.
            var dll = Path.Combine(dossier, $"src/{Racine}-Backend/bin/Release/net10.0/{Racine}-Backend.dll");
            ReglesDeCouches.Toutes
                .Select(r => (Regle: r.Key, Resultat: r.Value(() => Types.FromFile(dll), $"{Racine}.Backend")))
                .Where(r => !r.Resultat.IsSuccessful)
                .Select(r => $"{r.Regle} : {string.Join(", ", r.Resultat.FailingTypeNames ?? [])}")
                .Should().BeEmpty();
            (code, journal) = await GenerationBackendCompileTests.DotnetAsync(dossier, "test", $"tests/{Racine}-Backend.Tests", "--no-build", "-c", "Release",
                "-nologo");
            sortie.WriteLine(journal);
            code.Should().Be(0, "les tests d'architecture générés doivent passer :\n{0}", journal);
            journal.Should().MatchRegex(@"(?i)(ussite|passed)[^\d\n]*13\b");

            // 2 bis. Front généré : ses tests bUnit (page Liste de chaque entité : tableau, état vide, erreur, pagination) passent.
            (code, journal) = await GenerationBackendCompileTests.DotnetAsync(dossier, "test", $"tests/{Racine}-Front.Tests", "--no-build", "-c", "Release",
                "-nologo");
            sortie.WriteLine(journal);
            code.Should().Be(0, "les tests bUnit générés du front doivent passer :\n{0}", journal);
            journal.Should().MatchRegex(@"(?i)(ussite|passed)[^\d\n]*12\b");

            // 3. Schéma SQL généré sur une base vierge dédiée.
            await ExecuterAsync(admin, $"CREATE DATABASE {nomBase}");
            var chaine = new NpgsqlConnectionStringBuilder(admin) { Database = nomBase }.ConnectionString;
            await ExecuterAsync(chaine, await File.ReadAllTextAsync(Path.Combine(dossier, "database/01-schema.sql")));

            // 4. API démarrée en mode développement explicite.
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var port = PortLibre();
            http.BaseAddress = new Uri($"http://127.0.0.1:{port}");
            api = Demarrer(dll, port, new()
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Development",
                ["ConnectionStrings__Base"] = chaine,
                ["Authentification__ModeDeveloppement"] = "true",
            });
            await AttendreSanteAsync(http, api);

            (await http.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);

            // Le backend sert le front Blazor WebAssembly (même origine) : page d'accueil, routes du front en repli, fichiers du framework ; l'API inconnue reste en 404.
            var accueil = await http.GetAsync("/");
            accueil.StatusCode.Should().Be(HttpStatusCode.OK);
            (await accueil.Content.ReadAsStringAsync()).Should().Contain("blazor.webassembly.js").And.Contain("css/app.css");
            (await http.GetAsync("/scolarite/etudiants/nouveau")).Content.Headers.ContentType!.MediaType.Should().Be("text/html");
            (await http.GetAsync("/_framework/blazor.webassembly.js")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await http.GetAsync("/css/app.css")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await http.GetAsync("/api/inconnu")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            var liste = await http.GetAsync("/api/scolarite/etudiants");
            liste.StatusCode.Should().Be(HttpStatusCode.OK);
            liste.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
            (await liste.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength().Should().Be(0);

            var creation = await http.PostAsJsonAsync("/api/personnel/enseignants", new { nomComplet = "Ada Lovelace" });
            creation.StatusCode.Should().Be(HttpStatusCode.Created, await creation.Content.ReadAsStringAsync());
            var lu = await http.GetFromJsonAsync<JsonElement>(creation.Headers.Location);
            lu.GetProperty("nomComplet").GetString().Should().Be("Ada Lovelace");
            Guid.Parse(lu.GetProperty("id").GetString()!).Should().NotBeEmpty();
            (await http.GetFromJsonAsync<JsonElement>("/api/personnel/enseignants")).GetArrayLength().Should().Be(1);
            (await http.PostAsJsonAsync("/api/personnel/enseignants", new { nomComplet = "" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            Arreter(api);
            api = null;

            // 5. Sûr par défaut : sans autorité ni audience OIDC, l'API refuse de démarrer.
            api = Demarrer(dll, PortLibre(), new() { ["ASPNETCORE_ENVIRONMENT"] = "Production", ["ConnectionStrings__Base"] = chaine });
            using var delai = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            await api.WaitForExitAsync(delai.Token);
            api.ExitCode.Should().NotBe(0);
        }
        finally
        {
            if (api is not null)
            {
                Arreter(api);
            }

            await ExecuterAsync(admin, $"DROP DATABASE IF EXISTS {nomBase} WITH (FORCE)");
            GenerationBackendCompileTests.Supprimer(dossier);
        }
    }

    internal static async Task ExecuterAsync(string chaine, string sql)
    {
        await using var connexion = new NpgsqlConnection(chaine);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand(sql, connexion);
        await commande.ExecuteNonQueryAsync();
    }

    internal static int PortLibre()
    {
        using var ecoute = new TcpListener(IPAddress.Loopback, 0);
        ecoute.Start();
        return ((IPEndPoint)ecoute.LocalEndpoint).Port;
    }

    /// <summary>API générée en processus : environnement réduit (aucune variable MSBuild, de test ni chaîne de connexion héritée), sorties absorbées.</summary>
    internal static Process Demarrer(string dll, int port, Dictionary<string, string> variables)
    {
        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(dll)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add(dll);
        info.ArgumentList.Add("--urls");
        info.ArgumentList.Add($"http://127.0.0.1:{port}");
        foreach (var cle in info.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase)
                                                             || k.StartsWith("VSTEST", StringComparison.OrdinalIgnoreCase)
                                                             || k.StartsWith("ConnectionStrings", StringComparison.OrdinalIgnoreCase)
                                                             || k.StartsWith("ASPNETCORE_", StringComparison.OrdinalIgnoreCase)
                                                             || k.StartsWith("DOTNET_ENVIRONMENT", StringComparison.OrdinalIgnoreCase)
                                                             || k.StartsWith("Authentification", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            info.Environment.Remove(cle);
        }

        foreach (var (cle, valeur) in variables)
        {
            info.Environment[cle] = valeur;
        }

        var processus = Process.Start(info)!;
        processus.OutputDataReceived += (_, _) => { };
        processus.ErrorDataReceived += (_, _) => { };
        processus.BeginOutputReadLine();
        processus.BeginErrorReadLine();
        return processus;
    }

    internal static async Task AttendreSanteAsync(HttpClient http, Process api)
    {
        var limite = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < limite)
        {
            api.HasExited.Should().BeFalse("l'API générée ne doit pas s'arrêter au démarrage (code {0})", api.HasExited ? api.ExitCode : 0);
            try
            {
                if ((await http.GetAsync("/health")).IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // pas encore à l'écoute
            }

            await Task.Delay(300);
        }

        throw new TimeoutException("L'API générée n'a pas répondu sur /health en 90 s.");
    }

    internal static void Arreter(Process api)
    {
        if (!api.HasExited)
        {
            api.Kill(entireProcessTree: true);
            api.WaitForExit(10_000);
        }

        api.Dispose();
    }
}
