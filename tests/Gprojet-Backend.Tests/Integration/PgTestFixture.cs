using System.Diagnostics;
using Gprojet.Backend.Common;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Audit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

[CollectionDefinition(Nom)]
public sealed class PgTestGroupe : ICollectionFixture<PgTestFixture>
{
    public const string Nom = "pg-test";
}

/// <summary>
/// Base jetable dédiée aux tests, créée sur l'instance <c>pg-test</c> (port 55432, jamais <c>gprojet</c>) puis migrée par EF.
/// Si l'instance n'est pas démarrée, la fixture lance <c>python scripts/pg-test.py demarrer --vide</c> et l'arrête à la fin ;
/// si elle l'est déjà (<c>python scripts/pg-test.py demarrer --vide</c> lancé à la main), elle la laisse en place.
/// Si <c>GP_TEST_CONNECTION</c> est définie (serveur fourni par la CI), pg-test.py n'est jamais lancé.
/// </summary>
public sealed class PgTestFixture : IAsyncLifetime
{
    private static readonly string Port = Environment.GetEnvironmentVariable("PG_TEST_PORT") ?? "55432";
    private readonly string _base = "gp_it_" + Guid.NewGuid().ToString("N")[..12];
    private readonly NpgsqlConnectionStringBuilder _admin;
    private readonly bool _fournie;
    private readonly Lazy<Task<string>> _demo;
    private readonly Lazy<Task<string>> _isolee;
    private bool _demarreeParNous;
    private string _script = null!;

    public PgTestFixture()
    {
        _demo = new(CreerBaseDemoAsync);
        _isolee = new(CreerBaseIsoleeAsync);
        var fournie = Environment.GetEnvironmentVariable("GP_TEST_CONNECTION");
        _fournie = !string.IsNullOrWhiteSpace(fournie);
        // GP_TEST_CONNECTION = serveur fourni par la CI : seule la base jetable gp_it_* est migrée, jamais la base désignée ; Database=gprojet refusée (base de dev).
        _admin = _fournie
            ? new NpgsqlConnectionStringBuilder(fournie) { Database = "postgres", Pooling = false }
            : new NpgsqlConnectionStringBuilder($"Host=localhost;Port={Port};Database=postgres;Username=postgres;Pooling=false");
        if (_fournie && string.Equals(new NpgsqlConnectionStringBuilder(fournie).Database, "gprojet", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("GP_TEST_CONNECTION ne doit jamais cibler la base de développement 'gprojet'.");
        }
    }

    public string Chaine => ChainePour(_base);

    /// <summary>Connexion superutilisateur à la base de test (manipulations SQL directes).</summary>
    public NpgsqlConnection Ouvrir() => new(Chaine);

    public GpDbContext Contexte(ICurrentUser? utilisateur = null, IHorloge? horloge = null) =>
        new(new DbContextOptionsBuilder<GpDbContext>().UseNpgsql(Chaine)
            .AddInterceptors(new AuditInterceptor(utilisateur ?? new UtilisateurFactice(), horloge ?? new HorlogeFactice(), new ContexteRequete()))
            .Options);

    private WebApplicationFactory<Program>? _standard;
    private readonly object _verrou = new();

    /// <summary>
    /// Application unique partagée par toutes les classes dont la configuration est la configuration standard (Development + base de test) :
    /// le démarrage d'un hôte (≈ 3 s) n'est payé qu'une fois. Ne jamais la disposer ; l'isolation des données reste le suffixe aléatoire de chaque test.
    /// </summary>
    public WebApplicationFactory<Program> FabriqueStandard()
    {
        lock (_verrou)
        {
            return _standard ??= new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Development");
                b.UseSetting("ConnectionStrings:Gp", Chaine);
            });
        }
    }

    public async Task InitializeAsync()
    {
        if (!_fournie)
        {
            _script = Path.Combine(RacineDepot(), "scripts", "pg-test.py");

            if (!await InstanceJoignableAsync())
            {
                Python("demarrer", "--vide");
                _demarreeParNous = true;
            }
        }

        await CreerEtMigrerAsync(_base);
    }

    /// <summary>
    /// Seconde base jetable, migrée puis chargée avec <c>database/04-donnees-demo.sql</c> (ids et codes fixes :
    /// isolée de la base partagée pour ne pas entrer en collision avec les autres tests). Créée au premier appel.
    /// </summary>
    public Task<string> ChaineDemoAsync() => _demo.Value;

    /// <summary>
    /// Troisième base jetable, migrée et vide, pour les tests qui parcourent TOUTES les données (rapports planifiés : un courriel par chef de la base) :
    /// sur la base partagée, leur durée croît avec le volume laissé par les autres classes. Créée au premier appel.
    /// </summary>
    public Task<string> ChaineIsoleeAsync() => _isolee.Value;

    private async Task<string> CreerBaseIsoleeAsync()
    {
        await CreerEtMigrerAsync(_base + "_iso");
        return ChainePour(_base + "_iso");
    }

    private async Task<string> CreerBaseDemoAsync()
    {
        var chaine = ChainePour(_base + "_demo");
        await CreerEtMigrerAsync(_base + "_demo");
        await using var c = new NpgsqlConnection(chaine);
        await c.OpenAsync();
        await using var cmd = new NpgsqlCommand(await File.ReadAllTextAsync(Path.Combine(RacineDepot(), "database", "04-donnees-demo.sql")), c);
        await cmd.ExecuteNonQueryAsync();
        return chaine;
    }

    // Pooling actif sur les bases de test (la chaîne d'administration l'a désactivé) : sans lui, chaque commande EF ouvre une connexion PostgreSQL neuve
    // (processus serveur + authentification, 30 à 100 ms sous Windows), soit l'essentiel des 0,3 à 0,6 s mesurées par requête HTTP.
    private string ChainePour(string nom) => new NpgsqlConnectionStringBuilder(_admin.ConnectionString) { Database = nom, Pooling = true }.ConnectionString;

    private static string RacineDepot()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "scripts", "pg-test.py")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt (scripts/pg-test.py) introuvable.");
    }

    private async Task CreerEtMigrerAsync(string nom)
    {
        await using (var admin = new NpgsqlConnection(_admin.ConnectionString))
        {
            await admin.OpenAsync();
            await using var cmd = new NpgsqlCommand($"CREATE DATABASE {nom}", admin);
            await cmd.ExecuteNonQueryAsync();
        }

        await using var db = new GpDbContext(new DbContextOptionsBuilder<GpDbContext>().UseNpgsql(ChainePour(nom)).Options);
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        _standard?.Dispose();
        if (_demarreeParNous)
        {
            Python("arreter");
        }
        else
        {
            using var admin = new NpgsqlConnection(_admin.ConnectionString);
            admin.Open();
            foreach (var nom in new[] { _base, _base + "_demo", _base + "_iso" })
            {
                using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS {nom} WITH (FORCE)", admin);
                cmd.ExecuteNonQuery();
            }
        }

        return Task.CompletedTask;
    }

    private async Task<bool> InstanceJoignableAsync()
    {
        try
        {
            await using var c = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(_admin.ConnectionString) { Timeout = 3 }.ConnectionString);
            await c.OpenAsync();
            return true;
        }
        catch (NpgsqlException)
        {
            return false;
        }
    }

    private void Python(params string[] args)
    {
        var psi = new ProcessStartInfo("python") { RedirectStandardOutput = true, RedirectStandardError = true };
        psi.ArgumentList.Add(_script);
        foreach (var a in args)
        {
            psi.ArgumentList.Add(a);
        }

        using var p = Process.Start(psi)!;
        var sortie = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            throw new InvalidOperationException($"pg-test.py {string.Join(' ', args)} a échoué : {sortie}");
        }
    }
}

public sealed class UtilisateurFactice : ICurrentUser
{
    public Guid Id { get; init; } = Guid.Parse("00000000-0000-7000-8000-000000000001");

    public string Matricule => "T001";

    public Guid EntiteId => Guid.Empty;

    public IReadOnlyCollection<string> Roles => [];
}

public sealed class HorlogeFactice : IHorloge
{
    public DateTimeOffset Maintenant { get; set; } = new DateTimeOffset(2026, 10, 16, 12, 30, 45, 123, TimeSpan.Zero).AddTicks(4560);

    public DateOnly Aujourdhui => DateDe(Maintenant);

    public DateOnly DateDe(DateTimeOffset instant) => DateOnly.FromDateTime(instant.UtcDateTime);
}
