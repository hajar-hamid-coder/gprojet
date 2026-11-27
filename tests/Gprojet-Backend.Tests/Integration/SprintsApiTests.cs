using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Mode Scrum sur pg-test (P16-T03) : sprints, capacité, backlog, planning poker, cycle de vie, vélocité, rétrospective et périmètre.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class SprintsApiTests(PgTestFixture pg)
{
    private const string StatutTicketTermine = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TICKET' AND s.categorie = 'TERMINE' LIMIT 1)";
    private const string StatutTicketInitial = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TICKET' AND s.est_initial LIMIT 1)";
    private const string StatutTache = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1)";
    private const string TypeTicket = "(SELECT id FROM planif.type_ticket ORDER BY code LIMIT 1)";

    [Fact]
    public async Task Cycle_complet_d_un_sprint_capacite_poker_velocite_retrospective_et_perimetre()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, m1, m2, obs, hors, type, projet, autre, phase, phaseAutre, tache) = (N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N());
        var (t1, t2, t3, tAutre, tacheAutre) = (N(), N(), N(), N(), N());
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{m1}', 'm1{s}', 'Un', 'P', 'm1{s}@x.ma', '{d1}'),
              ('{m2}', 'm2{s}', 'Deux', 'P', 'm2{s}@x.ma', '{d1}'),
              ('{obs}', 'obs{s}', 'Obs', 'P', 'obs{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PR-{s}', 'Projet scrum', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{autre}', 'PA-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}');
            UPDATE projet.projet SET prochain_numero_ticket = 10 WHERE id = '{projet}';
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES
              ('{projet}', '{dir}', 'CHEF_PROJET'), ('{projet}', '{m1}', 'MEMBRE'), ('{projet}', '{m2}', 'MEMBRE'), ('{projet}', '{obs}', 'OBSERVATEUR');
            INSERT INTO org.absence (agent_id, date_debut, date_fin, type) VALUES ('{m2}', '2032-03-03', '2032-03-04', 'CONGE');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Développement', 1), ('{phaseAutre}', '{autre}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id) VALUES
              ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1, {StatutTache}),
              ('{tacheAutre}', '{phaseAutre}', '{autre}', '1', 'Tâche', 1, {StatutTache});
            INSERT INTO planif.ticket (id, tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id) VALUES
              ('{t1}', '{tache}', '{projet}', 'PR-{s}-T1', {TypeTicket}, {StatutTicketInitial}, 'Ticket 1', '{dir}'),
              ('{t2}', '{tache}', '{projet}', 'PR-{s}-T2', {TypeTicket}, {StatutTicketInitial}, 'Ticket 2', '{dir}'),
              ('{t3}', '{tache}', '{projet}', 'PR-{s}-T3', {TypeTicket}, {StatutTicketInitial}, 'Ticket 3', '{dir}'),
              ('{tAutre}', '{tacheAutre}', '{autre}', 'PA-{s}-T1', {TypeTicket}, {StatutTicketInitial}, 'Autre', '{dir}');
            """);

        await using var f = Fabrique();
        var chef = Client(f, "dir" + s);
        var membre1 = Client(f, "m1" + s);
        var observateur = Client(f, "obs" + s);
        var etranger = Client(f, "hors" + s);
        var url = $"/api/projets/{projet}/sprints";

        // Création : numérotation, dates incohérentes (400), chevauchement dans la phase (422), phase d'un autre projet (404).
        var sprint1 = await Creer(chef, url, new SaisieSprintDto(phase, "Sprint 1", new DateOnly(2032, 3, 1), new DateOnly(2032, 3, 12), "Objectif"));
        sprint1.Should().Match<SprintDto>(x => x.Numero == 1 && x.Statut == StatutDeSprint.Planifie && x.CapaciteJh == 0m && x.PointsEngages == 0m);
        (await chef.PostAsJsonAsync(url, new SaisieSprintDto(phase, "Inverse", new DateOnly(2032, 3, 12), new DateOnly(2032, 3, 1)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(url, new SaisieSprintDto(phase, "Chevauche", new DateOnly(2032, 3, 10), new DateOnly(2032, 3, 20)))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.PostAsJsonAsync(url, new SaisieSprintDto(phaseAutre, "Autre phase", new DateOnly(2032, 4, 1), new DateOnly(2032, 4, 9)))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var sprint2 = await Creer(chef, url, new SaisieSprintDto(phase, "Sprint 2", new DateOnly(2032, 3, 15), new DateOnly(2032, 3, 26)));
        sprint2.Numero.Should().Be(2);

        // Capacité = somme des disponibilités : 8,5 + 7,5 + disponibilité par défaut de m2 (10 jours ouvrés - 2 jours d'absence = 8) = 24.
        (await chef.PutAsJsonAsync($"{url}/{sprint1.Id}/membres", new SaisieMembresSprintDto([new(m1, 8.5m), new(m2)]))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Lister(chef, url)).Single(x => x.Id == sprint1.Id).CapaciteJh.Should().Be(16.5m);
        var equipe = await chef.PutAsJsonAsync($"{url}/{sprint1.Id}/membres", new SaisieMembresSprintDto([new(m1, 8.5m), new(m2), new(dir, 7.5m)]));
        var detail = await LireJson<SprintDetailDto>(equipe);
        detail.Membres.Should().BeEquivalentTo([new SprintMembreDto(m1, 8.5m), new SprintMembreDto(m2, 8m), new SprintMembreDto(dir, 7.5m)]);
        detail.Sprint.CapaciteJh.Should().Be(24m);
        detail.Membres.Sum(m => m.DisponibiliteJh).Should().Be(detail.Sprint.CapaciteJh);
        (await chef.PutAsJsonAsync($"{url}/{sprint1.Id}/membres", new SaisieMembresSprintDto([new(hors, 5m)]))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PutAsJsonAsync($"{url}/{sprint1.Id}/membres", new SaisieMembresSprintDto([new(m1, 1m), new(m1, 2m)]))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Backlog : ajout, doublon (409), ticket d'un autre projet (404), ticket déjà dans un autre sprint non clôturé (409).
        foreach (var t in new[] { t1, t2, t3 })
        {
            (await chef.PostAsJsonAsync($"{url}/{sprint1.Id}/tickets", new SaisieSprintTicketDto(t))).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        (await chef.PostAsJsonAsync($"{url}/{sprint1.Id}/tickets", new SaisieSprintTicketDto(t1))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PostAsJsonAsync($"{url}/{sprint1.Id}/tickets", new SaisieSprintTicketDto(tAutre))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PostAsJsonAsync($"{url}/{sprint2.Id}/tickets", new SaisieSprintTicketDto(t1))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Planning poker sur t1 : votes cachés jusqu'à la révélation.
        var poker = $"{url}/{sprint1.Id}/tickets/{t1}/poker";
        (await chef.PutAsJsonAsync($"{poker}/vote", new SaisieVotePokerDto(4m))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await membre1.PutAsJsonAsync($"{poker}/vote", new SaisieVotePokerDto(5m))).StatusCode.Should().Be(HttpStatusCode.OK);
        var vueChef = await LireJson<PokerDto>(await chef.PutAsJsonAsync($"{poker}/vote", new SaisieVotePokerDto(8m)));
        vueChef.Revele.Should().BeFalse();
        vueChef.Votes.Should().BeEquivalentTo([new VotePokerDto(m1, null), new VotePokerDto(dir, 8m)]);
        vueChef.Minimum.Should().BeNull();
        (await chef.PutAsJsonAsync($"{poker}/points", new SaisieVotePokerDto(5m))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var revele = await LireJson<PokerDto>(await chef.PostAsync($"{poker}/revelation", null));
        revele.Should().Match<PokerDto>(p => p.Revele && p.Minimum == 5m && p.Maximum == 8m && p.Moyenne == 6.5m && p.Mediane == 6.5m);
        revele.Votes.Should().BeEquivalentTo([new VotePokerDto(m1, 5m), new VotePokerDto(dir, 8m)]);
        (await chef.PutAsJsonAsync($"{poker}/vote", new SaisieVotePokerDto(3m))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await LireJson<PokerDto>(await chef.PutAsJsonAsync($"{poker}/points", new SaisieVotePokerDto(5m)))).Points.Should().Be(5m);
        var tour = await LireJson<PokerDto>(await chef.PostAsync($"{poker}/nouveau-tour", null));
        tour.Should().Match<PokerDto>(p => !p.Revele && p.Votes.Count == 0 && p.Points == 5m);
        (await observateur.PutAsJsonAsync($"{poker}/vote", new SaisieVotePokerDto(1m))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await observateur.GetAsync(poker)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PostAsync($"{url}/{sprint1.Id}/tickets/{t2}/poker/revelation", null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "aucun vote à révéler");

        foreach (var (t, points) in new[] { (t2, 3m), (t3, 8m) })
        {
            var p = $"{url}/{sprint1.Id}/tickets/{t}/poker";
            await chef.PutAsJsonAsync($"{p}/vote", new SaisieVotePokerDto(points));
            await chef.PostAsync($"{p}/revelation", null);
            (await chef.PutAsJsonAsync($"{p}/points", new SaisieVotePokerDto(points))).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        (await Lister(chef, url)).Single(x => x.Id == sprint1.Id).PointsEngages.Should().Be(16m);

        // Retrait d'un ticket d'un sprint planifié (t3 : 8 points) ; engagés = 5 + 3.
        var sans = await LireJson<SprintDetailDto>(await chef.DeleteAsync($"{url}/{sprint1.Id}/tickets/{t3}"));
        sans.Tickets.Select(t => t.TicketId).Should().BeEquivalentTo([t1, t2]);
        sans.Sprint.PointsEngages.Should().Be(8m);

        // Cycle de vie : un seul sprint en cours, dates figées, retrait et suppression refusés une fois démarré.
        (await chef.PostAsync($"{url}/{sprint1.Id}/demarrage", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.PostAsync($"{url}/{sprint2.Id}/demarrage", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.PutAsJsonAsync($"{url}/{sprint1.Id}", new SaisieSprintDto(phase, "Sprint 1 renommé", new DateOnly(2032, 3, 2), new DateOnly(2032, 3, 12)))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.PutAsJsonAsync($"{url}/{sprint1.Id}", new SaisieSprintDto(phase, "Sprint 1 renommé", new DateOnly(2032, 3, 1), new DateOnly(2032, 3, 12), "Nouvel objectif"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await chef.DeleteAsync($"{url}/{sprint1.Id}/tickets/{t2}")).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.DeleteAsync($"{url}/{sprint1.Id}")).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.PostAsync($"{url}/{sprint2.Id}/cloture", null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Clôture : t1 (5 points) est terminé, t2 (3 points) non -> engagés 8, terminés 5 ; vélocité du projet.
        await Executer($"UPDATE planif.ticket SET statut_id = {StatutTicketTermine} WHERE id = '{t1}';");
        var clos = await LireJson<SprintDetailDto>(await chef.PostAsync($"{url}/{sprint1.Id}/cloture", null));
        clos.Sprint.Should().Match<SprintDto>(x => x.Statut == StatutDeSprint.Termine && x.PointsEngages == 8m && x.PointsTermines == 5m && x.CapaciteJh == 24m);
        (await chef.PostAsJsonAsync($"{url}/{sprint1.Id}/tickets", new SaisieSprintTicketDto(t3))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var velocite = (await chef.GetFromJsonAsync<VelociteDto>($"{url}/velocite"))!;
        velocite.Sprints.Should().BeEquivalentTo([new VelociteSprintDto(sprint1.Id, 1, "Sprint 1 renommé", 8m, 5m)]);
        velocite.Moyenne.Should().Be(5m);

        // Suivi : un jour ouvré par ligne (10), ligne idéale de 8 à 0 (périmètre initial = 8 points), mesures sur chaque jour d'un sprint clôturé.
        var suivi = (await chef.GetFromJsonAsync<SuiviSprintDto>($"{url}/{sprint1.Id}/suivi"))!;
        suivi.Jours.Should().HaveCount(10);
        suivi.Jours.Select(j => j.Jour.Day).Should().Equal(1, 2, 3, 4, 5, 8, 9, 10, 11, 12);
        (suivi.Jours[0].Ideal, suivi.Jours[^1].Ideal).Should().Be((8m, 0m));
        suivi.Jours.Should().OnlyContain(j => j.Portee == 8m && j.Restant == j.AFaire + j.EnCours);

        // Un ticket non terminé peut rejoindre le sprint suivant.
        (await chef.PostAsJsonAsync($"{url}/{sprint2.Id}/tickets", new SaisieSprintTicketDto(t2))).StatusCode.Should().Be(HttpStatusCode.OK);

        // Rétrospective : points, action -> ticket (une seule fois, actions seulement).
        var retro = $"{url}/{sprint1.Id}/retrospective";
        (await chef.PostAsJsonAsync(retro, new SaisiePointRetrospectiveDto(TypeDePointRetrospective.Bien, ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var bien = await LireJson<PointRetrospectiveDto>(await chef.PostAsJsonAsync(retro, new SaisiePointRetrospectiveDto(TypeDePointRetrospective.Bien, "Daily efficaces")));
        var action = await LireJson<PointRetrospectiveDto>(await membre1.PostAsJsonAsync(retro, new SaisiePointRetrospectiveDto(TypeDePointRetrospective.Action, "Automatiser les tests")));
        action.AuteurId.Should().Be(m1);
        (await chef.GetFromJsonAsync<List<PointRetrospectiveDto>>(retro))!.Select(p => p.Texte).Should().Equal("Daily efficaces", "Automatiser les tests");
        (await chef.PostAsJsonAsync($"{retro}/{bien.Id}/ticket", new ActionVersTicketDto(tache))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.PostAsJsonAsync($"{retro}/{action.Id}/ticket", new ActionVersTicketDto(tacheAutre))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var lie = await LireJson<PointRetrospectiveDto>(await chef.PostAsJsonAsync($"{retro}/{action.Id}/ticket", new ActionVersTicketDto(tache)));
        lie.TicketId.Should().NotBeNull();
        (await Scalaire($"SELECT titre || '|' || tache_id || '|' || projet_id FROM planif.ticket WHERE id = '{lie.TicketId}'")).Should().Be($"Automatiser les tests|{tache}|{projet}");
        (await chef.PostAsJsonAsync($"{retro}/{action.Id}/ticket", new ActionVersTicketDto(tache))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.DeleteAsync($"{retro}/{bien.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetFromJsonAsync<List<PointRetrospectiveDto>>(retro))!.Should().ContainSingle();

        // Suppression d'un sprint planifié ; son numéro n'est pas réutilisé.
        (await chef.DeleteAsync($"{url}/{sprint2.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetAsync($"{url}/{sprint2.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Creer(chef, url, new SaisieSprintDto(phase, "Sprint 3", new DateOnly(2032, 4, 5), new DateOnly(2032, 4, 16)))).Numero.Should().Be(3);

        // Droits et périmètre : observateur en lecture seule, agent hors périmètre (404), sprint d'un autre projet (404).
        (await observateur.GetFromJsonAsync<List<SprintDto>>(url))!.Should().HaveCount(2);
        (await observateur.PostAsJsonAsync(url, new SaisieSprintDto(phase, "Non", new DateOnly(2032, 5, 3), new DateOnly(2032, 5, 7)))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await observateur.PostAsync($"{url}/{sprint1.Id}/demarrage", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        foreach (var chemin in new[] { url, $"{url}/velocite", $"{url}/{sprint1.Id}", $"{url}/{sprint1.Id}/suivi", $"{url}/{sprint1.Id}/retrospective", $"{url}/{sprint1.Id}/tickets/{t1}/poker" })
        {
            (await etranger.GetAsync(chemin)).StatusCode.Should().Be(HttpStatusCode.NotFound, chemin);
        }

        (await chef.GetAsync($"/api/projets/{autre}/sprints/{sprint1.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PostAsync($"/api/projets/{autre}/sprints/{sprint1.Id}/demarrage", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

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

    private static async Task<T> LireJson<T>(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<SprintDto> Creer(HttpClient c, string url, SaisieSprintDto dto) => await LireJson<SprintDto>(await c.PostAsJsonAsync(url, dto));

    private static async Task<List<SprintDto>> Lister(HttpClient c, string url) => (await c.GetFromJsonAsync<List<SprintDto>>(url))!;
}
