using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Vues enregistrées et filtres avancés (P17-T02) sur pg-test. Organigramme : D1 (dir, et m1 simple agent) et D2 (dir2), deux directions disjointes.
/// Projet P1 (D1) avec deux tickets (A : HAUTE, B : BASSE) ; projet P2 (D2) avec un ticket C : HAUTE.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class VuesApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private WebApplicationFactory<Program> _f = null!;
    private Guid _d1, _d2, _dir, _m1, _projet1, _projet2, _ticketA, _ticketB, _ticketC;

    public async Task InitializeAsync()
    {
        (_d1, _d2, _dir, _m1) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var dir2 = Guid.CreateVersion7();
        var jour = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var sql = $"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES
              ('{_d1}', 'D1{_sfx}', 'Direction un', 'DIRECTION', NULL, '{_d1:N}'), ('{_d2}', 'D2{_sfx}', 'Direction deux', 'DIRECTION', NULL, '{_d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES
              ('{_dir}', '{Mat("dir")}', 'Alaoui{_sfx}', 'Directeur', 'dir{_sfx}@x.ma', '{_d1}', true),
              ('{dir2}', '{Mat("dir2")}', 'Bennani{_sfx}', 'Directrice', 'dir2{_sfx}@x.ma', '{_d2}', true),
              ('{_m1}', '{Mat("m1")}', 'Chraibi{_sfx}', 'Agent', 'm1{_sfx}@x.ma', '{_d1}', true);
            INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{_dir}', '{_d1}', '{jour}'), ('{dir2}', '{_d2}', '{jour}'), ('{_m1}', '{_d1}', '{jour}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{_dir}' WHERE id = '{_d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir2}' WHERE id = '{_d2}';
            """;
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
        var dev = (Guid)(await new NpgsqlCommand("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime", c).ExecuteScalarAsync())!;
        var bug = (Guid)(await new NpgsqlCommand("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime", c).ExecuteScalarAsync())!;

        _f = pg.FabriqueStandard();
        _projet1 = await PosterAsync<ProjetDto>("dir", "/api/projets", new CreerProjetDto($"Alpha {_sfx}", dev), p => p.Id);
        _projet2 = await PosterAsync<ProjetDto>("dir2", "/api/projets", new CreerProjetDto($"Beta {_sfx}", dev), p => p.Id);
        _ticketA = await CreerTicketAsync("dir", _projet1, bug, $"Anomalie A {_sfx}", PrioriteProjet.Haute);
        _ticketB = await CreerTicketAsync("dir", _projet1, bug, $"Anomalie B {_sfx}", PrioriteProjet.Basse);
        _ticketC = await CreerTicketAsync("dir2", _projet2, bug, $"Anomalie C {_sfx}", PrioriteProjet.Haute);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private string Mat(string agent) => agent + _sfx;

    private HttpClient Client(string agent)
    {
        var c = _f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task<Guid> PosterAsync<T>(string acteur, string url, object corps, Func<T, Guid> id)
    {
        var r = await Client(acteur).PostAsJsonAsync(url, corps);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return id((await r.Content.ReadFromJsonAsync<T>())!);
    }

    private async Task<Guid> CreerTicketAsync(string acteur, Guid projet, Guid type, string titre, PrioriteProjet priorite)
    {
        var phase = await PosterAsync<PhaseDto>(acteur, $"/api/projets/{projet}/phases", new SaisiePhaseDto("Phase"), p => p.Id);
        var tache = await PosterAsync<TacheDto>(acteur, $"/api/projets/{projet}/taches", new SaisieTacheDto($"Tâche {titre}", phase), t => t.Id);
        return await PosterAsync<TicketDto>(acteur, $"/api/projets/{projet}/tickets", new SaisieTicketDto(titre, tache, type, Priorite: priorite), t => t.Id);
    }

    private async Task<IReadOnlyList<LigneVueDto>> ExecuterAsync(string acteur, CibleDeVue cible, string requete)
    {
        var r = await Client(acteur).PostAsJsonAsync("/api/vues/executer", new SaisieRequeteDto(cible, requete));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<List<LigneVueDto>>())!;
    }

    private async Task<VueDto> CreerVueAsync(string acteur, string nom, string requete, Guid? partage = null, CibleDeVue cible = CibleDeVue.Ticket)
    {
        var r = await Client(acteur).PostAsJsonAsync("/api/vues", new SaisieVueDto(nom, cible, requete, partage));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<VueDto>())!;
    }

    private async Task<IReadOnlyList<Guid>> ResultatsAsync(string acteur, Guid vue)
    {
        var r = await Client(acteur).GetAsync($"/api/vues/{vue}/resultats");
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return [.. (await r.Content.ReadFromJsonAsync<List<LigneVueDto>>())!.Select(l => l.Id)];
    }

    [Fact]
    public async Task Filtre_combine_priorite_texte_et_statut_traduit_en_SQL_et_borne_par_le_perimetre()
    {
        var requete = $"priorite >= HAUTE ET titre CONTIENT \"anomalie\" ET categorie != TERMINE ET numero CONTIENT \"-T\"";

        var dir = await ExecuterAsync("dir", CibleDeVue.Ticket, requete);
        var dir2 = await ExecuterAsync("dir2", CibleDeVue.Ticket, requete);

        dir.Select(l => l.Id).Should().Contain(_ticketA).And.NotContain([_ticketB, _ticketC]);
        dir2.Select(l => l.Id).Should().Contain(_ticketC).And.NotContain([_ticketA, _ticketB]);
        dir.Single(l => l.Id == _ticketA).Priorite.Should().Be("HAUTE");
        (await ExecuterAsync("dir", CibleDeVue.Ticket, $"priorite < HAUTE ET titre CONTIENT \"{_sfx}\"")).Select(l => l.Id).Should().Equal(_ticketB);
        (await ExecuterAsync("dir", CibleDeVue.Ticket, $"priorite DANS (BASSE, HAUTE) ET NON (titre CONTIENT \"A {_sfx}\") ET titre CONTIENT \"{_sfx}\"")).Select(l => l.Id).Should().Equal(_ticketB);
        (await ExecuterAsync("dir", CibleDeVue.Ticket, $"titre CONTIENT \"{_sfx}\" ET assigne = VIDE ET est_bloquant = FAUX")).Select(l => l.Id)
            .Should().BeEquivalentTo([_ticketA, _ticketB]);
    }

    [Fact]
    public async Task Projets_et_taches_se_filtrent_aussi_dans_le_perimetre()
    {
        (await ExecuterAsync("dir", CibleDeVue.Projet, $"intitule CONTIENT \"{_sfx}\" ET statut != ARCHIVE ET priorite = NORMALE")).Select(l => l.Id).Should().Equal(_projet1);
        (await ExecuterAsync("dir2", CibleDeVue.Projet, $"intitule CONTIENT \"{_sfx}\"")).Select(l => l.Id).Should().Equal(_projet2);
        var taches = await ExecuterAsync("dir", CibleDeVue.Tache, $"titre CONTIENT \"{_sfx}\" ET avancement >= 0 ET categorie = A_FAIRE");
        taches.Should().HaveCount(2).And.OnlyContain(l => l.ProjetId == _projet1);
    }

    [Fact]
    public async Task Vue_partagee_est_rejouee_dans_le_perimetre_de_chaque_lecteur()
    {
        var vue = await CreerVueAsync("dir", $"Hautes {_sfx}", $"priorite >= HAUTE ET titre CONTIENT \"{_sfx}\"", _d1);
        vue.EstProprietaire.Should().BeTrue();
        vue.PartageEntiteId.Should().Be(_d1);
        vue.PartageEntiteLibelle.Should().Be("Direction un");

        // Un agent de D1 la voit (sans en être propriétaire) mais n'a, pour l'instant, aucun projet : aucun résultat. Le propriétaire voit A.
        var chez = (await (await Client("m1").GetAsync("/api/vues?cible=Ticket")).Content.ReadFromJsonAsync<List<VueDto>>())!;
        chez.Should().ContainSingle(v => v.Id == vue.Id && !v.EstProprietaire).Which.ProprietaireNom.Should().Be($"Directeur Alaoui{_sfx}");
        (await ResultatsAsync("m1", vue.Id)).Should().BeEmpty("la vue partagée ne partage aucun résultat : m1 n'a pas P1 dans son périmètre");
        (await ResultatsAsync("dir", vue.Id)).Should().Equal(_ticketA);

        // Une fois membre de P1, m1 obtient les tickets de P1, pas ceux de P2 : la même définition, des résultats propres au lecteur.
        await using (var c = pg.Ouvrir())
        {
            await c.OpenAsync();
            await new NpgsqlCommand($"INSERT INTO projet.membre_projet (projet_id, agent_id) VALUES ('{_projet1}', '{_m1}')", c).ExecuteNonQueryAsync();
        }

        (await ResultatsAsync("m1", vue.Id)).Should().Equal(_ticketA);

        // D2 est hors du partage : la vue n'existe pas pour elle (liste, résultats, modification, suppression).
        (await (await Client("dir2").GetAsync("/api/vues")).Content.ReadFromJsonAsync<List<VueDto>>())!.Should().NotContain(v => v.Id == vue.Id);
        (await Client("dir2").GetAsync($"/api/vues/{vue.Id}/resultats")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client("dir2").DeleteAsync($"/api/vues/{vue.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Seul_le_proprietaire_modifie_ou_supprime_une_vue_et_le_partage_reste_dans_son_perimetre()
    {
        var vue = await CreerVueAsync("dir", $"A suivre {_sfx}", "priorite = HAUTE", _d1);
        var saisie = new SaisieVueDto($"Renommée {_sfx}", CibleDeVue.Ticket, "priorite = BASSE", _d1);

        (await Client("m1").PutAsJsonAsync($"/api/vues/{vue.Id}", saisie)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client("m1").DeleteAsync($"/api/vues/{vue.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var modifiee = await Client("dir").PutAsJsonAsync($"/api/vues/{vue.Id}", saisie);
        modifiee.StatusCode.Should().Be(HttpStatusCode.OK, await modifiee.Content.ReadAsStringAsync());
        (await modifiee.Content.ReadFromJsonAsync<VueDto>())!.Should().Match<VueDto>(v => v.Nom == $"Renommée {_sfx}" && v.Requete == "priorite = BASSE");

        // Partager avec une entité hors périmètre (D2) : refusé. Rendre la vue personnelle la retire aux autres.
        (await Client("dir").PutAsJsonAsync($"/api/vues/{vue.Id}", saisie with { PartageEntiteId = _d2 })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client("dir").PostAsJsonAsync("/api/vues", saisie with { Nom = "Autre", PartageEntiteId = _d2 })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await Client("dir").PutAsJsonAsync($"/api/vues/{vue.Id}", saisie with { PartageEntiteId = null });
        (await Client("m1").GetAsync($"/api/vues/{vue.Id}/resultats")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await Client("dir").DeleteAsync($"/api/vues/{vue.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client("dir").GetAsync($"/api/vues/{vue.Id}/resultats")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Requete_invalide_refusee_a_l_enregistrement_et_a_l_execution_avec_la_position()
    {
        var mauvaise = new SaisieRequeteDto(CibleDeVue.Ticket, "statut = EN_COURS ET couleur = rouge");

        var analyse = (await (await Client("dir").PostAsJsonAsync("/api/vues/analyse", mauvaise)).Content.ReadFromJsonAsync<AnalyseRequeteDto>())!;
        analyse.Valide.Should().BeFalse();
        analyse.Position.Should().Be(22);
        analyse.Message.Should().Contain("Champ inconnu « couleur »");
        (await (await Client("dir").PostAsJsonAsync("/api/vues/analyse", new SaisieRequeteDto(CibleDeVue.Ticket, "statut = EN_COURS"))).Content.ReadFromJsonAsync<AnalyseRequeteDto>())!.Valide.Should().BeTrue();

        var execution = await Client("dir").PostAsJsonAsync("/api/vues/executer", mauvaise);
        execution.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await execution.Content.ReadAsStringAsync()).Should().Contain("position 22");
        (await Client("dir").PostAsJsonAsync("/api/vues", new SaisieVueDto("Mauvaise", CibleDeVue.Ticket, mauvaise.Requete))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client("dir").PostAsJsonAsync("/api/vues", new SaisieVueDto("", CibleDeVue.Ticket, "statut = X"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client("dir").PostAsJsonAsync("/api/vues/executer", new SaisieRequeteDto(CibleDeVue.Ticket, new string('x', 501)))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Une injection reste un simple texte comparé : aucun résultat, aucune erreur serveur.
        (await ExecuterAsync("dir", CibleDeVue.Ticket, "titre = \"x'; DROP TABLE planif.ticket; --\"")).Should().BeEmpty();
        (await ExecuterAsync("dir", CibleDeVue.Ticket, $"titre CONTIENT \"{_sfx}\"")).Should().NotBeEmpty("la table est intacte");
    }

    [Fact]
    public async Task Deux_vues_de_meme_nom_pour_un_agent_et_une_cible_sont_refusees_et_les_champs_sont_documentes()
    {
        await CreerVueAsync("dir", $"Doublon {_sfx}", "priorite = HAUTE");

        (await Client("dir").PostAsJsonAsync("/api/vues", new SaisieVueDto($"Doublon {_sfx}", CibleDeVue.Ticket, "priorite = BASSE"))).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Client("dir2").PostAsJsonAsync("/api/vues", new SaisieVueDto($"Doublon {_sfx}", CibleDeVue.Ticket, "priorite = BASSE"))).StatusCode.Should().Be(HttpStatusCode.Created);

        var champs = (await Client("dir").GetFromJsonAsync<List<ChampVueDto>>("/api/vues/champs?cible=Ticket"))!;
        champs.Single(c => c.Nom == "priorite").Valeurs.Should().Equal("BASSE", "NORMALE", "HAUTE", "CRITIQUE");
        champs.Should().Contain(c => c.Nom == "assigne" && c.Type == "AGENT");
        (await Client("dir").GetAsync("/api/vues")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _f.CreateClient().GetAsync("/api/vues")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
