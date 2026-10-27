using System.Globalization;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Infrastructure.Jobs;
using Gprojet.Backend.Orchestration.Projets;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets.Evenements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Quartz;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Alerte de non-affectation (P5-T10, H-087) sur pg-test : logique de l'orchestrateur avec horloge simulée, puis câblage Quartz.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AlerteNonAffectationTests(PgTestFixture pg)
{
    private static readonly DateTimeOffset Maintenant = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private sealed class Capteur : IPublicateurEvenements
    {
        public List<AlerteNonAffectation> Alertes { get; } = [];

        public Task PublierAsync(IEvenementDomaine evenement, CancellationToken ct = default)
        {
            if (evenement is AlerteNonAffectation a)
            {
                Alertes.Add(a);
            }

            return Task.CompletedTask;
        }
    }

    private async Task ExecuterAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    /// <summary>Projet d'une direction avec une affectation vers la division (chef) déposée <paramref name="joursAvant"/> jours avant l'horloge de test.</summary>
    private async Task<(Guid Projet, Guid Affectation, Guid Cible, Guid Chef)> SemerAsync(int joursAvant, string statut = "EN_ATTENTE", bool avecChef = true)
    {
        var (projet, affectation, source, cible, chef, type) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var s = projet.ToString("N")[^12..];
        var date = Maintenant.AddDays(-joursAvant).ToString("o", CultureInfo.InvariantCulture);
        await ExecuterAsync($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{source}', 'AD{s}', 'D', 'DIRECTION', '{source:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{cible}', 'AV{s}', 'V', 'DIVISION', '{source}', '{source:N}.{cible:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{chef}', 'AC{s}', 'Chef', 'P', 'c{s}@x.ma', '{cible}');
            {(avecChef ? $"UPDATE org.entite_organisationnelle SET responsable_id = '{chef}' WHERE id = '{cible}';" : "")}
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PA-{s}', 'Projet en attente', '{type}', '{chef}', '{source}', '{source:N}');
            INSERT INTO projet.affectation_projet (id, projet_id, entite_source_id, entite_cible_id, niveau_cible, statut, motif_reponse, affecte_par_id, date_affectation)
              VALUES ('{affectation}', '{projet}', '{source}', '{cible}', 'DIVISION', '{statut}', {(statut == "RENVOYEE" ? "'non'" : "NULL")}, '{chef}', '{date}');
            """);
        return (projet, affectation, cible, chef);
    }

    private async Task<List<AlerteNonAffectation>> AlerterAsync(Guid projet, int? seuil = null)
    {
        if (seuil is { } n)
        {
            await ExecuterAsync($"UPDATE commun.parametre SET valeur = '{n}' WHERE cle = 'alerte.delai_affectation_jours'");
        }

        try
        {
            var capteur = new Capteur();
            await using var db = pg.Contexte();
            await new AlertesAffectationOrchestrator(new ProjetRepository(db), new HorlogeFactice { Maintenant = Maintenant }, capteur).AlerterAsync();
            return [.. capteur.Alertes.Where(a => a.ProjetId == projet)];
        }
        finally
        {
            if (seuil is not null)
            {
                await ExecuterAsync("UPDATE commun.parametre SET valeur = '5' WHERE cle = 'alerte.delai_affectation_jours'");
            }
        }
    }

    [Fact]
    public async Task Affectation_vieille_de_6_jours_avec_seuil_5_donne_une_alerte_au_chef_de_la_cible()
    {
        var (projet, affectation, cible, chef) = await SemerAsync(6);

        var alertes = await AlerterAsync(projet);

        alertes.Should().ContainSingle().Which.Should().Be(new AlerteNonAffectation(projet, affectation, cible, chef, 6));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public async Task Affectation_de_4_ou_5_jours_avec_seuil_5_ne_donne_aucune_alerte(int jours)
    {
        var (projet, _, _, _) = await SemerAsync(jours);

        (await AlerterAsync(projet)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("ACCEPTEE")]
    [InlineData("RENVOYEE")]
    [InlineData("ANNULEE")]
    public async Task Affectation_deja_repondue_ne_donne_aucune_alerte(string statut)
    {
        var (projet, _, _, _) = await SemerAsync(30, statut);

        (await AlerterAsync(projet)).Should().BeEmpty();
    }

    [Fact]
    public async Task Le_parametre_alerte_delai_affectation_jours_est_pris_en_compte()
    {
        var (projet, _, _, _) = await SemerAsync(4);

        (await AlerterAsync(projet, seuil: 3)).Should().ContainSingle();
        (await AlerterAsync(projet, seuil: 4)).Should().BeEmpty();
    }

    [Fact]
    public async Task Sans_responsable_l_alerte_porte_quand_meme_l_entite_cible()
    {
        var (projet, _, cible, _) = await SemerAsync(9, avecChef: false);

        (await AlerterAsync(projet)).Should().ContainSingle().Which.Should().Match<AlerteNonAffectation>(a => a.ResponsableId == null && a.EntiteCibleId == cible);
    }

    [Fact]
    public async Task Pas_de_deduplication_une_alerte_par_execution()
    {
        var (projet, _, _, _) = await SemerAsync(6);

        (await AlerterAsync(projet)).Should().HaveCount(1);
        (await AlerterAsync(projet)).Should().HaveCount(1);
    }

    private WebApplicationFactory<Program> Fabrique(bool actif) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            b.UseSetting(JobsServiceCollectionExtensions.CleActif, actif ? "true" : "false");
        });

    [Fact]
    public async Task Quartz_enregistre_le_job_et_son_declencheur_quotidien_a_7h_Casablanca()
    {
        using var f = Fabrique(actif: true);
        var planificateur = await f.Services.GetRequiredService<ISchedulerFactory>().GetScheduler();

        ITrigger? declencheur = null;
        for (var i = 0; i < 50 && declencheur is null; i++)
        {
            declencheur = await planificateur.GetTrigger(new TriggerKey("alerte-non-affectation-quotidien", "gprojet"));
            if (declencheur is null)
            {
                await Task.Delay(100);
            }
        }

        var cron = declencheur.Should().BeAssignableTo<ICronTrigger>().Subject;
        cron.CronExpressionString.Should().Be("0 0 7 * * ?");
        cron.TimeZone.Id.Should().Be("Africa/Casablanca");
        cron.JobKey.Should().Be(new JobKey("alerte-non-affectation", "gprojet"));
        (await planificateur.GetJobDetail(cron.JobKey)).Should().NotBeNull();
        (await planificateur.GetTriggerState(cron.Key)).Should().Be(TriggerState.Normal);
    }

    [Fact]
    public void Sans_Jobs_Actif_aucun_planificateur_n_est_enregistre()
    {
        using var f = Fabrique(actif: false);

        f.Services.GetService<ISchedulerFactory>().Should().BeNull();
    }
}
