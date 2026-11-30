using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Playwright;

namespace Gprojet.E2E.Tests;

/// <summary>
/// Hôte E2E : instance PostgreSQL jetable <c>pg-test</c> avec données de démonstration (jamais <c>gprojet</c>), backend lancé en
/// Development (authentification de développement, front servi par le BFF) sur un port libre, et Chromium Playwright.
/// Prérequis hors dépôt : <c>pwsh tests/Gprojet-E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium</c>.
/// </summary>
public sealed class HoteE2E : IAsyncLifetime
{
    /// <summary>Collection xUnit : une seule instance de l'hôte (PostgreSQL + backend + Chromium) partagée par toutes les classes E2E, exécutées en série.</summary>
    public const string Collection = "E2E";

    private const string PortPg = "55432";
    private Process? _backend;
    private bool _pgDemarree;
    private string _racine = null!;

    public string Url { get; private set; } = null!;
    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Navigateur { get; private set; } = null!;
    public Guid ProjetId { get; private set; }

    public async Task InitializeAsync()
    {
        _racine = RacineDepot();
        if (!PgJoignable())
        {
            Python("demarrer", "--demo");
            _pgDemarree = true;
        }

        var port = PortLibre();
        Url = $"http://127.0.0.1:{port}";
        DemarrerBackend();
        await AttendreBackendAsync();

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        Navigateur = await Playwright.Chromium.LaunchAsync(new() { Headless = true });
        ProjetId = await CreerProjetAsync();
    }

    public async Task DisposeAsync()
    {
        if (Navigateur is not null)
        {
            await Navigateur.CloseAsync();
        }

        Playwright?.Dispose();
        if (_backend is { HasExited: false })
        {
            _backend.Kill(entireProcessTree: true);
        }

        if (_pgDemarree)
        {
            Python("arreter");
        }
    }

    /// <summary>Contexte navigateur déjà connecté (formulaire de connexion de développement) avec le matricule donné.</summary>
    public async Task<IBrowserContext> ContexteConnecteAsync(string matricule, string locale = "fr-FR", bool accueilDejaVu = true)
    {
        var ctx = await Navigateur.NewContextAsync(new() { BaseURL = Url, Locale = locale, ViewportSize = new() { Width = 1366, Height = 900 } });
        // La langue de l'application vient du cookie gp.culture (liste blanche), pas de la locale du navigateur.
        if (locale is "ar-MA" or "en")
        {
            await ctx.AddCookiesAsync([new() { Name = "gp.culture", Value = locale, Url = Url }]);
        }

        // Parcours d'accueil (une fois par utilisateur) pré-marqué comme vu : sinon il recouvre l'écran et intercepte les clics.
        // Seul le test du parcours lui-même démarre dans un contexte vierge (accueilDejaVu : false).
        if (accueilDejaVu)
        {
            await ctx.AddInitScriptAsync("(() => { const lire = Storage.prototype.getItem; Storage.prototype.getItem = function (k) { return typeof k === 'string' && k.startsWith('gp.accueil.') ? '1' : lire.call(this, k); }; })();");
        }

        var page = await ctx.NewPageAsync();
        await page.GotoAsync("/connexion");
        await page.FillAsync("#matricule", matricule);
        await page.ClickAsync("button[type=submit]");
        await page.WaitForURLAsync(u => !u.Contains("/connexion"));
        await page.CloseAsync();
        return ctx;
    }

    /// <summary>Identifiant d'un type de ticket de référence (aucune API ne les liste) : lecture seule via <c>pg-test.py sql</c> sur l'instance jetable.</summary>
    public Guid TypeTicketId(string code)
    {
        var psi = new ProcessStartInfo("python") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        psi.ArgumentList.Add(Path.Combine(_racine, "scripts", "pg-test.py"));
        psi.ArgumentList.Add("sql");
        psi.ArgumentList.Add($"SELECT id FROM planif.type_ticket WHERE code = '{code}';");
        using var p = Process.Start(psi)!;
        var sortie = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        var m = System.Text.RegularExpressions.Regex.Match(sortie, "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}");
        return m.Success ? Guid.Parse(m.Value) : throw new InvalidOperationException($"Type de ticket {code} introuvable : {sortie}");
    }

    private async Task<Guid> CreerProjetAsync()
    {
        using var http = new HttpClient { BaseAddress = new Uri(Url) };
        http.DefaultRequestHeaders.Add("X-Dev-Matricule", "A0008"); // chef du service SRV-APP-WEB
        var types = await http.GetFromJsonAsync<JsonElement>("/api/projets/types-projet");
        var typeId = types.EnumerateArray().First().GetProperty("id").GetGuid();
        var rep = await http.PostAsJsonAsync("/api/projets", new { intitule = "Projet audit accessibilité", typeProjetId = typeId });
        rep.EnsureSuccessStatusCode();
        return (await rep.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private void DemarrerBackend()
    {
        var dll = Path.Combine(_racine, "src", "Gprojet-Backend", "bin", Configuration(), "net10.0", "Gprojet-Backend.dll");
        var psi = new ProcessStartInfo("dotnet", $"\"{dll}\"")
        {
            WorkingDirectory = Path.Combine(_racine, "src", "Gprojet-Backend"),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        psi.Environment["ASPNETCORE_URLS"] = Url;
        psi.Environment["ConnectionStrings__Gp"] = $"Host=localhost;Port={PortPg};Database=gp_test;Username=postgres";
        psi.Environment["Serilog__MinimumLevel__Default"] = "Warning";
        _backend = Process.Start(psi) ?? throw new InvalidOperationException("Backend non démarré.");
        // Vider les tubes pour ne jamais bloquer le processus.
        _backend.OutputDataReceived += (_, _) => { };
        _backend.ErrorDataReceived += (_, _) => { };
        _backend.BeginOutputReadLine();
        _backend.BeginErrorReadLine();
    }

    private async Task AttendreBackendAsync()
    {
        using var http = new HttpClient();
        for (var i = 0; i < 90; i++)
        {
            if (_backend!.HasExited)
            {
                throw new InvalidOperationException("Le backend s'est arrêté au démarrage.");
            }

            try
            {
                if ((await http.GetAsync(Url + "/api/health")).StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Backend injoignable après 90 s.");
    }

    // Configuration (Debug/Release) déduite du dossier de sortie des tests : bin/<Configuration>/net10.0/.
    private static string Configuration() => new DirectoryInfo(AppContext.BaseDirectory.TrimEnd('\\', '/')).Parent!.Name;

    private static int PortLibre()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    private static bool PgJoignable()
    {
        try
        {
            using var c = new TcpClient();
            return c.ConnectAsync("localhost", int.Parse(PortPg, System.Globalization.CultureInfo.InvariantCulture)).Wait(1000);
        }
        catch (Exception e) when (e is SocketException or AggregateException)
        {
            return false;
        }
    }

    private void Python(params string[] args)
    {
        var psi = new ProcessStartInfo("python") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        psi.ArgumentList.Add(Path.Combine(_racine, "scripts", "pg-test.py"));
        foreach (var a in args)
        {
            psi.ArgumentList.Add(a);
        }

        using var p = Process.Start(psi)!;
        p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException($"pg-test.py {string.Join(' ', args)} a échoué.");
        }
    }

    private static string RacineDepot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Gprojet.slnx")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new DirectoryNotFoundException("Racine du dépôt introuvable.");
    }
}

[CollectionDefinition(HoteE2E.Collection)]
public sealed class CollectionE2E : ICollectionFixture<HoteE2E>;
