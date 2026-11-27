using FluentAssertions;
using Gprojet.Backend.Infrastructure.Jobs;
using Gprojet.Backend.Orchestration.Reporting;
using Gprojet.Backend.Web.Jobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Quartz;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Rapports planifiés par e-mail (P8-T08) sur pg-test, dépôt .eml. Organigramme isolé par suffixe :
/// <code>
/// D (dir) ─ V1 (chefV1) ─ S1 (chefS1)      D2 (dir2) : autre direction
///         └ V2 (chefV2)
/// projet entité  (tous EN_COURS, fin prévue 2020-01-01 = en retard)
/// PS1 S1 · PV1 V1 · PV2 V2 · PD2 D2
/// </code>
/// Attendus : chefS1 → PS1 seul ; chefV1 → PS1 et PV1 ; chefV2 → PV2 seul ; dir → PS1, PV1, PV2 (pas PD2) ; dir2 → PD2 seul.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class RapportsPlanifiesTests(PgTestFixture pg)
{
    private static readonly string[] Tous = ["PS1", "PV1", "PV2", "PD2"];

    private string _chaine = null!;
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids.TryGetValue(cle, out var id) ? id : _ids[cle] = Guid.CreateVersion7();

    private string Mail(string chef) => $"{chef}{_sfx}@x.ma";

    private string CodeProjet(string cle) => $"{cle}-{_sfx}";

    private async Task SemerAsync()
    {
        _chaine = await pg.ChaineIsoleeAsync();
        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D", "DIRECTION", null, N("D"), "dir"),
            ("V1", "DIVISION", "D", $"{N("D")}.{N("V1")}", "chefV1"),
            ("V2", "DIVISION", "D", $"{N("D")}.{N("V2")}", "chefV2"),
            ("S1", "SERVICE", "V1", $"{N("D")}.{N("V1")}.{N("S1")}", "chefS1"),
            ("D2", "DIRECTION", null, N("D2"), "dir2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        sql += string.Concat(entites.Select(e =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(e.Chef)}', 'M{e.Chef}{_sfx}', 'N', 'P', '{Mail(e.Chef)}', '{Id(e.Cle)}');\n" +
            $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        sql += $"INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{Id("T")}', 'T{_sfx}', 'T');\n";
        sql += string.Concat(new[] { ("PS1", "S1"), ("PV1", "V1"), ("PV2", "V2"), ("PD2", "D2") }.Select(p =>
            $"INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, entite_porteuse_id, chemin_entite, statut, priorite, meteo, date_fin_prevue, avancement_pct) " +
            $"VALUES ('{Id(p.Item1)}', '{CodeProjet(p.Item1)}', 'Projet {p.Item1}', '{Id("T")}', '{Id("dir")}', '{Id(p.Item2)}', '{Id(p.Item2)}', '{entites.First(e => e.Cle == p.Item2).Chemin}', 'EN_COURS', 'HAUTE', 'ROUGE', '2020-01-01', 10);\n"));
        await using var c = new NpgsqlConnection(_chaine);
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private WebApplicationFactory<Program> Fabrique(string? dossier, bool jobs = false) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", _chaine);
            b.UseSetting(JobsServiceCollectionExtensions.CleActif, jobs ? "true" : "false");
            if (dossier is not null)
            {
                b.UseSetting("Courriel:DossierEml", dossier);
            }
        });

    [Fact]
    public async Task Un_eml_par_chef_ne_contient_que_les_projets_de_son_perimetre()
    {
        await SemerAsync();
        var dossier = Path.Combine(Path.GetTempPath(), "gp-eml-" + _sfx);
        try
        {
            using var f = Fabrique(dossier);
            using var scope = f.Services.CreateScope();
            var envoyes = await scope.ServiceProvider.GetRequiredService<RapportsPlanifiesOrchestrator>().EnvoyerAsync("hebdomadaire");

            envoyes.Should().BeGreaterThanOrEqualTo(5);
            var mails = Directory.GetFiles(dossier, "*.eml").Select(f => File.ReadAllText(f).Replace("=\r\n", "", StringComparison.Ordinal)).Where(t => t.Contains(_sfx + "@x.ma", StringComparison.Ordinal)).ToList();
            mails.Should().HaveCount(5, "un seul .eml par chef");

            string[] Projets(string chef) => Tous
                .Where(p => mails.Single(m => m.Contains($"To: {Mail(chef)}", StringComparison.OrdinalIgnoreCase)).Contains(CodeProjet(p), StringComparison.Ordinal)).ToArray();

            Projets("chefS1").Should().Equal("PS1");
            Projets("chefV1").Should().Equal("PS1", "PV1");
            Projets("chefV2").Should().Equal("PV2");
            Projets("dir").Should().Equal("PS1", "PV1", "PV2");
            Projets("dir2").Should().Equal("PD2");
            mails.Should().OnlyContain(m => m.Contains("Subject: Rapport hebdomadaire", StringComparison.Ordinal) && m.Contains(".xlsx", StringComparison.Ordinal));
        }
        finally
        {
            if (Directory.Exists(dossier))
            {
                Directory.Delete(dossier, true);
            }
        }
    }

    [Fact]
    public async Task Sans_envoi_configure_l_echec_est_isole_et_aucun_courriel_ne_part()
    {
        _chaine = await pg.ChaineIsoleeAsync();
        using var f = Fabrique(null);
        using var scope = f.Services.CreateScope();

        (await scope.ServiceProvider.GetRequiredService<RapportsPlanifiesOrchestrator>().EnvoyerAsync("mensuel")).Should().Be(0);
    }

    [Fact]
    public async Task Quartz_enregistre_les_rapports_hebdomadaire_lundi_8h_et_mensuel_le_1er_8h_Casablanca()
    {
        _chaine = await pg.ChaineIsoleeAsync();
        using var f = Fabrique(null, jobs: true);
        var planificateur = await f.Services.GetRequiredService<ISchedulerFactory>().GetScheduler();

        async Task<ICronTrigger> Declencheur(string nom)
        {
            ITrigger? t = null;
            for (var i = 0; i < 50 && t is null; i++)
            {
                t = await planificateur.GetTrigger(new TriggerKey(nom, "gprojet"));
                if (t is null)
                {
                    await Task.Delay(100);
                }
            }

            return t.Should().BeAssignableTo<ICronTrigger>().Subject;
        }

        var hebdo = await Declencheur("rapport-planifie-hebdomadaire");
        hebdo.CronExpressionString.Should().Be("0 0 8 ? * MON");
        hebdo.TimeZone.Id.Should().Be("Africa/Casablanca");
        hebdo.JobDataMap.GetString(RapportPlanifieJob.ClePeriodicite).Should().Be("hebdomadaire");
        (await Declencheur("rapport-planifie-mensuel")).CronExpressionString.Should().Be("0 0 8 1 * ?");
    }
}
