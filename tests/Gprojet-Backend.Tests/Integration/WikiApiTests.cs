using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Wiki;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Wiki de projet sur pg-test (P16-T01) : arborescence, versions, comparaison, restauration, modèles, liens et périmètre.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class WikiApiTests(PgTestFixture pg)
{
    [Fact]
    public async Task Versions_restauration_modeles_arborescence_et_droits()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, obs, type, projet, autre) = (N(), N(), N(), N(), N(), N(), N(), N());
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}'),
              ('{obs}', 'obs{s}', 'Obs', 'P', 'obs{s}@x.ma', '{d1}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PR-{s}', 'Projet wiki', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{autre}', 'PA-{s}', 'Projet autre', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{obs}', 'OBSERVATEUR');
            """);

        await using var f = Fabrique();
        var chef = Client(f, "dir" + s);
        var url = $"/api/projets/{projet}/wiki";

        // Modèles de pages.
        var modeles = (await chef.GetFromJsonAsync<List<ModeleWikiDto>>($"{url}/modeles"))!;
        modeles.Select(m => m.Code).Should().Contain(["COMPTE_RENDU", "DECISION", "PROCEDURE", "SPECIFICATION"]);

        // Création : racine, puis sous-page issue d'un modèle (contenu vide = contenu du modèle).
        var racine = await Creer(chef, url, new SaisiePageWikiDto(null, "Accueil", "# Accueil\nligne A\nligne B", 0, "Création", null));
        racine.NumeroVersion.Should().Be(1);
        var enfant = await Creer(chef, url, new SaisiePageWikiDto(racine.Id, "Décision 1", null, 0, null, "DECISION"));
        enfant.Contenu.Should().Contain("## Contexte");
        (await chef.PostAsJsonAsync(url + "/pages", new SaisiePageWikiDto(null, "X", null, 0, null, "INCONNU"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PostAsJsonAsync(url + "/pages", new SaisiePageWikiDto(null, "", "x", 0, null, null))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync(url + "/pages", new SaisiePageWikiDto(Guid.NewGuid(), "Orpheline", "x", 0, null, null))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.GetFromJsonAsync<List<PageWikiResumeDto>>(url + "/pages"))!.Select(p => (p.Id, p.ParentId)).Should().BeEquivalentTo([(racine.Id, (Guid?)null), (enfant.Id, (Guid?)racine.Id)]);

        // Versions 2 et 3 ; modification sans changement de texte (déplacement seul) : pas de version.
        var v2 = await Modifier(chef, url, racine.Id, new SaisiePageWikiDto(null, "Accueil", "# Accueil\nligne A modifiée\nligne B", 0, "Précision", null));
        v2.NumeroVersion.Should().Be(2);
        var v3 = await Modifier(chef, url, racine.Id, new SaisiePageWikiDto(null, "Accueil v3", "# Accueil\nligne A modifiée\nligne B\nligne C", 5, null, null));
        v3.NumeroVersion.Should().Be(3);
        (await Modifier(chef, url, racine.Id, new SaisiePageWikiDto(null, "Accueil v3", "# Accueil\nligne A modifiée\nligne B\nligne C", 7, null, null))).NumeroVersion.Should().Be(3);

        // Comparaison v1 -> v2.
        var cmp = (await chef.GetFromJsonAsync<ComparaisonWikiDto>($"{url}/pages/{racine.Id}/comparaison?de=1&vers=2"))!;
        cmp.Lignes.Where(l => l.Type != TypeDeLigneDiffWiki.Identique).Select(l => (l.Type, l.Texte)).Should()
            .Equal((TypeDeLigneDiffWiki.Supprimee, "ligne A"), (TypeDeLigneDiffWiki.Ajoutee, "ligne A modifiée"));
        (await chef.GetAsync($"{url}/pages/{racine.Id}/comparaison?de=1&vers=99")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Restauration de la version 1 : nouvelle version 4 au contenu de la 1, l'historique reste intact.
        var restauree = await chef.PostAsync($"{url}/pages/{racine.Id}/versions/1/restauration", null);
        restauree.StatusCode.Should().Be(HttpStatusCode.OK, await restauree.Content.ReadAsStringAsync());
        var page = (await restauree.Content.ReadFromJsonAsync<PageWikiDto>())!;
        page.Should().Match<PageWikiDto>(p => p.NumeroVersion == 4 && p.Titre == "Accueil" && p.Contenu == "# Accueil\nligne A\nligne B");
        (await chef.GetFromJsonAsync<PageWikiDto>($"{url}/pages/{racine.Id}"))!.Contenu.Should().Be(page.Contenu);
        var versions = (await chef.GetFromJsonAsync<List<VersionPageWikiDto>>($"{url}/pages/{racine.Id}/versions"))!;
        versions.Select(v => v.Numero).Should().Equal(4, 3, 2, 1);
        versions[0].Commentaire.Should().Be("Restauration de la version 1");
        versions[0].AuteurId.Should().Be(dir);
        versions.Single(v => v.Numero == 3).Contenu.Should().EndWith("ligne C");
        (await chef.PostAsync($"{url}/pages/{racine.Id}/versions/99/restauration", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Arborescence : boucle refusée (422), suppression d'une page parente refusée (409), puis feuille puis parent supprimés.
        (await chef.PutAsJsonAsync($"{url}/pages/{racine.Id}", new SaisiePageWikiDto(enfant.Id, "Accueil", page.Contenu, 0, null, null))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await chef.DeleteAsync($"{url}/pages/{racine.Id}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await chef.DeleteAsync($"{url}/pages/{enfant.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chef.GetAsync($"{url}/pages/{enfant.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.DeleteAsync($"{url}/pages/{racine.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Droits et périmètre : observateur (lecture seule), agent hors périmètre (404 partout), page d'un autre projet (404).
        var p2 = await Creer(chef, url, new SaisiePageWikiDto(null, "Page", "x", 0, null, null));
        var observateur = Client(f, "obs" + s);
        (await observateur.GetFromJsonAsync<PageWikiDto>($"{url}/pages/{p2.Id}"))!.Titre.Should().Be("Page");
        (await observateur.PostAsJsonAsync(url + "/pages", new SaisiePageWikiDto(null, "Non", "x", 0, null, null))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await observateur.PostAsync($"{url}/pages/{p2.Id}/versions/1/restauration", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var etranger = Client(f, "hors" + s);
        (await etranger.GetAsync(url + "/pages")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await etranger.GetAsync($"{url}/pages/{p2.Id}/versions")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.GetAsync($"/api/projets/{autre}/wiki/pages/{p2.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await chef.PutAsJsonAsync($"/api/projets/{autre}/wiki/pages/{p2.Id}", new SaisiePageWikiDto(null, "Vol", "x", 0, null, null))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Lien_vers_un_ticket_hors_perimetre_ne_revele_pas_son_titre()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, type, projet, secret, phase, phaseS, tache, tacheS) = (N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N());
        const string StatutTache = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1)";
        const string StatutTicket = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TICKET' AND s.est_initial LIMIT 1)";
        const string TypeTicket = "(SELECT id FROM planif.type_ticket ORDER BY code LIMIT 1)";
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PR-{s}', 'Projet visible', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{secret}', 'PS-{s}', 'Projet secret', '{type}', '{hors}', '{d2}', '{d2:N}');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Phase', 1), ('{phaseS}', '{secret}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id)
              VALUES ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1, {StatutTache}), ('{tacheS}', '{phaseS}', '{secret}', '1', 'Tâche', 1, {StatutTache});
            INSERT INTO planif.ticket (tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id) VALUES
              ('{tache}', '{projet}', 'PR-{s}-T1', {TypeTicket}, {StatutTicket}, 'Ticket visible', '{dir}'),
              ('{tacheS}', '{secret}', 'PS-{s}-T1', {TypeTicket}, {StatutTicket}, 'Titre confidentiel', '{hors}');
            """);

        await using var f = Fabrique();
        var chef = Client(f, "dir" + s);
        var contenu = $"Voir [[ticket:PR-{s}-T1]], [[ticket:PS-{s}-T1]], [[ticket:INCONNU-1]] et encore [[ticket:PR-{s}-T1]].";
        var page = await Creer(chef, $"/api/projets/{projet}/wiki", new SaisiePageWikiDto(null, "Liens", contenu, 0, null, null));

        page.Liens.Should().BeEquivalentTo(
        [
            new LienWikiDto("ticket", $"PR-{s}-T1", "Ticket visible"),
            new LienWikiDto("ticket", $"PS-{s}-T1", null),
            new LienWikiDto("ticket", "INCONNU-1", null),
        ], o => o.WithStrictOrdering());

        var relu = await chef.GetStringAsync($"/api/projets/{projet}/wiki/pages/{page.Id}");
        relu.Should().NotContain("Titre confidentiel");
        (await chef.GetFromJsonAsync<PageWikiDto>($"/api/projets/{projet}/wiki/pages/{page.Id}"))!.Liens
            .Single(l => l.Reference == $"PS-{s}-T1").Titre.Should().BeNull("un ticket hors périmètre est indiscernable d'un ticket inexistant");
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

    private static async Task<PageWikiDto> Creer(HttpClient c, string url, SaisiePageWikiDto dto)
    {
        var r = await c.PostAsJsonAsync(url + "/pages", dto);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PageWikiDto>())!;
    }

    private static async Task<PageWikiDto> Modifier(HttpClient c, string url, Guid id, SaisiePageWikiDto dto)
    {
        var r = await c.PutAsJsonAsync($"{url}/pages/{id}", dto);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<PageWikiDto>())!;
    }
}
