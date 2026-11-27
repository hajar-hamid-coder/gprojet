using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Orchestration.Planification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Moteur d'automatisation sur pg-test (P16-T04) avec horloge simulée : règle temporelle « ticket bloqué depuis plus de 3 jours → notifier le chef »,
/// règles qui se déclenchent mutuellement (arrêt à la limite de profondeur + alerte), déclencheur de création, droits, périmètre et validation.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AutomatisationApiTests(PgTestFixture pg)
{
    private static readonly DateTimeOffset T0 = new(2032, 3, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly HorlogeFactice _horloge = new() { Maintenant = T0 };

    private static string Statut(string code) =>
        $"(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.code = 'WF_TICKET' AND s.code = '{code}')";

    private const string TypeTicket = "(SELECT tt.id FROM planif.type_ticket tt JOIN planif.workflow w ON w.id = tt.workflow_id WHERE w.code = 'WF_TICKET' ORDER BY tt.code LIMIT 1)";
    private const string StatutTache = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1)";

    private sealed record Contexte(string S, Guid Projet, Guid Autre, Guid Tache, Guid Chef, Guid Membre, Guid Hors, Guid Bloque, Guid NonBloquant, Guid BloqueTermine);

    [Fact]
    public async Task Ticket_bloque_depuis_plus_de_3_jours_notifie_le_chef_au_bon_moment_une_fois_par_sejour_dans_le_statut()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var url = $"/api/projets/{x.Projet}/automatisations";

        var regle = await LireJson<RegleAutomatisationDto>(await chef.PostAsJsonAsync(url, new SaisieRegleAutomatisationDto(
            "Escalade d'un ticket bloqué", DeclencheurDeRegle.TicketInactif, [new(ActionDeRegle.Notifier, Destinataire: DestinataireDeRegle.ChefProjet)],
            SiBloquant: true, SiJoursInactif: 3)));
        regle.Should().Match<RegleAutomatisationDto>(r => r.EstActive && r.SiJoursInactif == 3 && r.Actions.Count == 1);

        // J+3 : pas encore « plus de 3 jours ».
        await ExecuterJobAsync(f, T0.AddDays(3));
        (await CompterAsync($"SELECT count(*) FROM planif.execution_automatisation WHERE projet_id = '{x.Projet}'")).Should().Be(0);
        (await NotificationsAsync(x.Chef)).Should().Be(0);

        // J+4 : seul le ticket bloqué non terminé déclenche la règle ; le chef est notifié.
        await ExecuterJobAsync(f, T0.AddDays(4));
        (await Journal(chef, url)).Should().ContainSingle().Which.Should()
            .Match<ExecutionAutomatisationDto>(e => e.TicketId == x.Bloque && e.RegleId == regle.Id && e.Resultat == ResultatDeRegle.Succes && e.Profondeur == 0);
        (await NotificationsAsync(x.Chef)).Should().Be(1);

        // J+5 : le ticket est toujours bloqué dans le même statut, il n'est pas re-signalé chaque jour.
        await ExecuterJobAsync(f, T0.AddDays(5));
        (await Journal(chef, url)).Should().HaveCount(1);
        (await NotificationsAsync(x.Chef)).Should().Be(1);

        // J+6 : changement de statut (toujours bloquant, non terminé) => nouveau séjour ; J+9 trop tôt, J+10 nouvelle notification.
        _horloge.Maintenant = T0.AddDays(6);
        (await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/tickets/{x.Bloque}/transition", new TransiterTicketDto(await StatutIdAsync("EN_COURS"), await VersionAsync(x.Bloque))))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        await ExecuterJobAsync(f, T0.AddDays(9));
        (await Journal(chef, url)).Should().HaveCount(1);
        await ExecuterJobAsync(f, T0.AddDays(10));
        (await Journal(chef, url)).Should().HaveCount(2).And.OnlyContain(e => e.TicketId == x.Bloque);
        (await NotificationsAsync(x.Chef)).Should().Be(2);

        // Règle désactivée : plus rien, même après un nouveau séjour dans un autre statut.
        (await chef.PutAsJsonAsync($"{url}/{regle.Id}", new SaisieRegleAutomatisationDto(
            "Escalade d'un ticket bloqué", DeclencheurDeRegle.TicketInactif, [new(ActionDeRegle.Notifier, Destinataire: DestinataireDeRegle.ChefProjet)],
            EstActive: false, SiBloquant: true, SiJoursInactif: 3))).StatusCode.Should().Be(HttpStatusCode.OK);
        _horloge.Maintenant = T0.AddDays(11);
        (await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/tickets/{x.Bloque}/transition", new TransiterTicketDto(await StatutIdAsync("EN_REVUE"), await VersionAsync(x.Bloque))))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        await ExecuterJobAsync(f, T0.AddDays(30));
        (await Journal(chef, url)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Deux_regles_qui_se_declenchent_mutuellement_sont_arretees_a_la_limite_et_le_chef_est_alerte()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var url = $"/api/projets/{x.Projet}/automatisations";
        var (enCours, enRevue) = (await StatutIdAsync("EN_COURS"), await StatutIdAsync("EN_REVUE"));
        var regleA = await LireJson<RegleAutomatisationDto>(await chef.PostAsJsonAsync(url, new SaisieRegleAutomatisationDto(
            "En cours -> revue", DeclencheurDeRegle.TicketStatutModifie, [new(ActionDeRegle.ChangerStatut, StatutId: enRevue)], SiStatutId: enCours)));
        var regleB = await LireJson<RegleAutomatisationDto>(await chef.PostAsJsonAsync(url, new SaisieRegleAutomatisationDto(
            "Revue -> en cours", DeclencheurDeRegle.TicketStatutModifie, [new(ActionDeRegle.ChangerStatut, StatutId: enCours)], SiStatutId: enRevue)));

        // Un agent passe le ticket EN_COURS : A, B, A, B, A s'appliquent (profondeurs 0 à 4), B est arrêtée à la profondeur 5.
        (await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/tickets/{x.NonBloquant}/transition", new TransiterTicketDto(enCours, await VersionAsync(x.NonBloquant))))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var journal = (await Journal(chef, url)).OrderBy(e => e.Profondeur).ToList();
        journal.Select(e => (e.RegleId, e.Profondeur, e.Resultat)).Should().Equal(
            (regleA.Id, 0, ResultatDeRegle.Succes), (regleB.Id, 1, ResultatDeRegle.Succes), (regleA.Id, 2, ResultatDeRegle.Succes),
            (regleB.Id, 3, ResultatDeRegle.Succes), (regleA.Id, 4, ResultatDeRegle.Succes), (regleB.Id, LimitesAutomatisation.ProfondeurMax, ResultatDeRegle.Boucle));
        journal[^1].Detail.Should().Contain("limite");
        (await Scalaire($"SELECT s.code FROM planif.ticket t JOIN planif.statut_workflow s ON s.id = t.statut_id WHERE t.id = '{x.NonBloquant}'")).Should().Be("EN_REVUE");
        (await CompterAsync($"SELECT count(*) FROM commun.notification WHERE destinataire_id = '{x.Chef}' AND type = 'AUTOMATISATION' AND titre LIKE '%boucle%'")).Should().Be(1);
    }

    [Fact]
    public async Task Creation_de_ticket_droits_perimetre_et_validation_du_jeu_ferme()
    {
        var x = await SemerAsync();
        await using var f = Fabrique();
        var chef = Client(f, "dir" + x.S);
        var membre = Client(f, "m1" + x.S);
        var etranger = Client(f, "hors" + x.S);
        var url = $"/api/projets/{x.Projet}/automatisations";

        // Déclencheur TICKET_CREE : un ticket critique est assigné au membre et escaladé (déjà critique : la priorité reste CRITIQUE).
        var regle = await LireJson<RegleAutomatisationDto>(await chef.PostAsJsonAsync(url, new SaisieRegleAutomatisationDto(
            "Critique -> m1", DeclencheurDeRegle.TicketCree, [new(ActionDeRegle.Assigner, AgentId: x.Membre), new(ActionDeRegle.Escalader)],
            SiPriorite: PrioriteProjet.Critique)));
        regle.Actions.Select(a => a.Type).Should().Equal(ActionDeRegle.Assigner, ActionDeRegle.Escalader);
        var critique = await CreerTicket(await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/tickets",
            new SaisieTicketDto("Panne", x.Tache, await TypeTicketIdAsync(), Priorite: PrioriteProjet.Critique)));
        var normal = await CreerTicket(await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/tickets",
            new SaisieTicketDto("Évolution", x.Tache, await TypeTicketIdAsync())));
        (await Scalaire($"SELECT assigne_id::text FROM planif.ticket WHERE id = '{critique.Id}'")).Should().Be(x.Membre.ToString());
        (await Scalaire($"SELECT coalesce(assigne_id::text, '') FROM planif.ticket WHERE id = '{normal.Id}'")).Should().BeEmpty();

        // Membre retiré de l'équipe : la règle est refusée à l'exécution (ECHEC journalisé), le ticket reste créé et inchangé.
        await Executer($"UPDATE projet.membre_projet SET est_supprime = true WHERE projet_id = '{x.Projet}' AND agent_id = '{x.Membre}'");
        var orphelin = await CreerTicket(await chef.PostAsJsonAsync($"/api/projets/{x.Projet}/tickets",
            new SaisieTicketDto("Panne 2", x.Tache, await TypeTicketIdAsync(), Priorite: PrioriteProjet.Critique)));
        (await Scalaire($"SELECT coalesce(assigne_id::text, '') FROM planif.ticket WHERE id = '{orphelin.Id}'")).Should().BeEmpty();
        (await Journal(chef, url)).Should().ContainSingle(e => e.TicketId == orphelin.Id).Which.Resultat.Should().Be(ResultatDeRegle.Echec);
        await Executer($"UPDATE projet.membre_projet SET est_supprime = false WHERE projet_id = '{x.Projet}' AND agent_id = '{x.Membre}'");

        // Jeu fermé : paramètre incohérent ou absent (400), assigné hors équipe (400), statut d'un workflow de tâches (400).
        var notifier = new ActionAutomatisationDto(ActionDeRegle.Notifier, Destinataire: DestinataireDeRegle.ChefProjet);
        foreach (var invalide in new[]
        {
            new SaisieRegleAutomatisationDto("Sans durée", DeclencheurDeRegle.TicketInactif, [notifier]),
            new SaisieRegleAutomatisationDto("Durée hors déclencheur", DeclencheurDeRegle.TicketCree, [notifier], SiJoursInactif: 2),
            new SaisieRegleAutomatisationDto("Sans action", DeclencheurDeRegle.TicketCree, []),
            new SaisieRegleAutomatisationDto("Assigner sans agent", DeclencheurDeRegle.TicketCree, [new(ActionDeRegle.Assigner)]),
            new SaisieRegleAutomatisationDto("Notifier avec agent", DeclencheurDeRegle.TicketCree, [new(ActionDeRegle.Notifier, AgentId: x.Membre, Destinataire: DestinataireDeRegle.Assigne)]),
            new SaisieRegleAutomatisationDto("Hors équipe", DeclencheurDeRegle.TicketCree, [new(ActionDeRegle.Assigner, AgentId: x.Hors)]),
            new SaisieRegleAutomatisationDto("Statut de tâche", DeclencheurDeRegle.TicketCree, [new(ActionDeRegle.ChangerStatut, StatutId: await StatutTacheIdAsync())]),
        })
        {
            (await chef.PostAsJsonAsync(url, invalide)).StatusCode.Should().Be(HttpStatusCode.BadRequest, invalide.Nom);
        }

        // Droits : un membre lit mais ne gère pas (403) ; périmètre : agent hors périmètre (404), règle d'un autre projet (404).
        (await membre.GetFromJsonAsync<List<RegleAutomatisationDto>>(url))!.Should().ContainSingle();
        (await membre.PostAsJsonAsync(url, new SaisieRegleAutomatisationDto("Non", DeclencheurDeRegle.TicketCree, [notifier]))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await membre.DeleteAsync($"{url}/{regle.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await etranger.GetAsync(url)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await etranger.GetAsync($"{url}/executions")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PutAsJsonAsync($"/api/projets/{x.Autre}/automatisations/{regle.Id}", new SaisieRegleAutomatisationDto("Non", DeclencheurDeRegle.TicketCree, [notifier])))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.DeleteAsync($"/api/projets/{x.Autre}/automatisations/{regle.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Une règle de ce projet n'agit jamais sur un ticket d'un autre projet, même si l'événement le désigne.
        using (var scope = f.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AutomatisationOrchestrator>()
                .DeclencherAsync(Entities.Planification.DeclencheurAutomatisation.TicketCree, x.Projet, await TicketDAutreProjetAsync(x), 0, Guid.Empty);
        }

        (await Journal(chef, url)).Should().NotContain(e => e.TicketId != critique.Id && e.TicketId != orphelin.Id);

        // Suppression (logique) : la règle disparaît de la liste.
        (await chef.DeleteAsync($"{url}/{regle.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetFromJsonAsync<List<RegleAutomatisationDto>>(url))!.Should().BeEmpty();
    }

    /// <summary>
    /// Direction D1 (dir : chef de l'entité et chef de projet, m1 membre) et D2 (hors) ; projet P de D1 et projet A ; trois tickets créés à T0 dans P :
    /// bloquant ouvert, non bloquant ouvert, bloquant terminé.
    /// </summary>
    private async Task<Contexte> SemerAsync()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, m1, hors, type, projet, autre, phase, phaseAutre, tache, tacheAutre) = (N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N());
        var (bloque, nonBloquant, termine, ticketAutre) = (N(), N(), N(), N());
        var t0 = T0.ToString("o", CultureInfo.InvariantCulture);
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'U1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'U2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{m1}', 'm1{s}', 'Un', 'P', 'm1{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite, chef_projet_id)
              VALUES ('{projet}', 'AU-{s}', 'Projet automatisé', '{type}', '{dir}', '{d1}', '{d1:N}', '{dir}'),
                     ('{autre}', 'AA-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}', '{dir}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{dir}', 'CHEF_PROJET'), ('{projet}', '{m1}', 'MEMBRE');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Réalisation', 1), ('{phaseAutre}', '{autre}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id) VALUES
              ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1, {StatutTache}),
              ('{tacheAutre}', '{phaseAutre}', '{autre}', '1', 'Tâche', 1, {StatutTache});
            UPDATE projet.projet SET prochain_numero_ticket = 10 WHERE id = '{projet}';
            INSERT INTO planif.ticket (id, tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id, est_bloquant, cree_le, rang) VALUES
              ('{bloque}', '{tache}', '{projet}', 'AU-{s}-T1', {TypeTicket}, {Statut("OUVERT")}, 'Bloqué', '{dir}', true, '{t0}', 1),
              ('{nonBloquant}', '{tache}', '{projet}', 'AU-{s}-T2', {TypeTicket}, {Statut("OUVERT")}, 'Non bloquant', '{dir}', false, '{t0}', 2),
              ('{termine}', '{tache}', '{projet}', 'AU-{s}-T3', {TypeTicket}, {Statut("TERMINE")}, 'Bloquant terminé', '{dir}', true, '{t0}', 3),
              ('{ticketAutre}', '{tacheAutre}', '{autre}', 'AA-{s}-T1', {TypeTicket}, {Statut("OUVERT")}, 'Autre', '{dir}', true, '{t0}', 1);
            """);
        return new(s, projet, autre, tache, dir, m1, hors, bloque, nonBloquant, termine);
    }

    private async Task ExecuterJobAsync(WebApplicationFactory<Program> f, DateTimeOffset quand)
    {
        _horloge.Maintenant = quand;
        using var scope = f.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AutomatisationOrchestrator>().ExecuterReglesTemporellesAsync();
    }

    private Task<long> NotificationsAsync(Guid agent) =>
        CompterAsync($"SELECT count(*) FROM commun.notification WHERE destinataire_id = '{agent}' AND type = 'AUTOMATISATION'");

    private static async Task<List<ExecutionAutomatisationDto>> Journal(HttpClient c, string url) =>
        (await c.GetFromJsonAsync<List<ExecutionAutomatisationDto>>($"{url}/executions"))!;

    private async Task<Guid> StatutIdAsync(string code) => Guid.Parse(await Scalaire($"SELECT {Statut(code)}::text"));

    private async Task<Guid> StatutTacheIdAsync() => Guid.Parse(await Scalaire($"SELECT {StatutTache}::text"));

    private async Task<Guid> TypeTicketIdAsync() => Guid.Parse(await Scalaire($"SELECT {TypeTicket}::text"));

    private async Task<Guid> TicketDAutreProjetAsync(Contexte x) => Guid.Parse(await Scalaire($"SELECT id::text FROM planif.ticket WHERE projet_id = '{x.Autre}'"));

    private async Task<uint> VersionAsync(Guid ticket) => uint.Parse(await Scalaire($"SELECT xmin::text FROM planif.ticket WHERE id = '{ticket}'"), CultureInfo.InvariantCulture);

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string> Scalaire(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (string)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    private async Task<long> CompterAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (long)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    private WebApplicationFactory<Program> Fabrique() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            b.ConfigureServices(s => s.AddSingleton<IHorloge>(_horloge));
        });

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    private static async Task<TicketDto> CreerTicket(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private static async Task<T> LireJson<T>(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }
}
