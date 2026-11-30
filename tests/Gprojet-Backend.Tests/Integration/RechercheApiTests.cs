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
/// Recherche globale (P17-T01) : racinisation française, bornage par le périmètre. Organigramme : D1 (dir) et D2 (dir2), deux directions disjointes.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class RechercheApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private WebApplicationFactory<Program> _f = null!;
    private Guid _dev;
    private Guid _projet1, _projet2, _tache1, _tache2;

    public async Task InitializeAsync()
    {
        var (d1, d2, dir, dir2) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var jour = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var sql = $"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES
              ('{d1}', 'D1{_sfx}', 'E D1', 'DIRECTION', NULL, '{d1:N}'), ('{d2}', 'D2{_sfx}', 'E D2', 'DIRECTION', NULL, '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES
              ('{dir}', '{Mat("dir")}', 'Alaoui{_sfx}', 'Directeur', 'dir{_sfx}@x.ma', '{d1}', true),
              ('{dir2}', '{Mat("dir2")}', 'Bennani{_sfx}', 'Directrice', 'dir2{_sfx}@x.ma', '{d2}', true);
            INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{dir}', '{d1}', '{jour}'), ('{dir2}', '{d2}', '{jour}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir2}' WHERE id = '{d2}';
            """;
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
        _dev = (Guid)(await new NpgsqlCommand("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime", c).ExecuteScalarAsync())!;

        _f = pg.FabriqueStandard();
        _projet1 = await CreerProjetAsync("dir", $"Affecter les ressources {_sfx}");
        _projet2 = await CreerProjetAsync("dir2", $"Affecter les moyens secrets {_sfx}");
        _tache1 = await CreerTacheAsync("dir", _projet1, $"Planifier {_sfx}", "Revoir l'affectation des agents");
        _tache2 = await CreerTacheAsync("dir2", _projet2, $"Planifier secret {_sfx}", "Revoir l'affectation des agents");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private string Mat(string agent) => agent + _sfx;

    private HttpClient Client(string agent)
    {
        var c = _f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task<Guid> CreerProjetAsync(string acteur, string intitule)
    {
        var r = await Client(acteur).PostAsJsonAsync("/api/projets", new CreerProjetDto(intitule, _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
    }

    private async Task<Guid> CreerTacheAsync(string acteur, Guid projet, string titre, string description)
    {
        var phase = await Client(acteur).PostAsJsonAsync($"/api/projets/{projet}/phases", new SaisiePhaseDto("Phase"));
        phase.StatusCode.Should().Be(HttpStatusCode.Created, await phase.Content.ReadAsStringAsync());
        var phaseId = (await phase.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var r = await Client(acteur).PostAsJsonAsync($"/api/projets/{projet}/taches", new SaisieTacheDto(titre, phaseId, description));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TacheDto>())!.Id;
    }

    private async Task<IReadOnlyList<ResultatRechercheDto>> RechercherAsync(string acteur, string q)
    {
        var r = await Client(acteur).GetAsync($"/api/recherche?q={Uri.EscapeDataString(q)}&limite=20");
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<List<ResultatRechercheDto>>())!;
    }

    [Fact]
    public async Task Affectation_trouve_affecter_par_racinisation()
    {
        var resultats = await RechercherAsync("dir", "affectation");

        resultats.Should().Contain(r => r.Type == "PROJET" && r.Id == _projet1, "« affecter » et « affectation » ont la même racine en français");
        resultats.Should().Contain(r => r.Type == "TACHE" && r.Id == _tache1 && r.ProjetId == _projet1);
        resultats.Single(r => r.Id == _tache1).Extrait.Should().Contain("affectation");
    }

    [Fact]
    public async Task Aucun_resultat_hors_perimetre()
    {
        var dir = await RechercherAsync("dir", "affectation");
        var dir2 = await RechercherAsync("dir2", "affectation");

        dir.Select(r => r.Id).Should().NotContain([_projet2, _tache2]);
        dir.Should().NotContain(r => r.Titre.Contains("secret", StringComparison.Ordinal) || (r.Extrait ?? "").Contains("secret", StringComparison.Ordinal));
        dir2.Select(r => r.Id).Should().Contain([_projet2, _tache2]).And.NotContain([_projet1, _tache1]);
        (await RechercherAsync("dir", $"Bennani{_sfx}")).Should().BeEmpty("un agent d'une autre direction n'est pas visible");
        (await RechercherAsync("dir", $"Alaoui{_sfx}")).Should().ContainSingle(r => r.Type == "AGENT");
    }

    [Fact]
    public async Task Requete_courte_vide_et_requete_trop_longue_refusee()
    {
        (await RechercherAsync("dir", "a")).Should().BeEmpty();
        (await RechercherAsync("dir", "   ")).Should().BeEmpty();
        (await Client("dir").GetAsync($"/api/recherche?q={new string('x', 101)}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _f.CreateClient().GetAsync("/api/recherche?q=affectation")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
