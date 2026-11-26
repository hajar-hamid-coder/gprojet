using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Import des rapports GitLab de sécurité sur pg-test (P15-T04) : tickets VULNERABILITE, dédoublonnage, SLA, périmètre et droits.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class VulnerabiliteApiTests(PgTestFixture pg)
{
    private const string Rapport = """
        {"scanner":{"name":"Trivy"},"vulnerabilities":[
          {"name":"Injection","severity":"Critical","identifiers":[{"type":"cwe","value":"89"}],"location":{"file":"src/A.cs","start_line":1},
           "cvss_vectors":[{"vector":"CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H"}]},
          {"name":"Lib ancienne","severity":"Medium","identifiers":[{"type":"cve","value":"CVE-2024-11111"}],"location":{"dependency":{"package":{"name":"lodash"},"version":"4.0.0"}}}]}
        """;

    private async Task<long> Compter(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (long)(await new NpgsqlCommand(sql, c).ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task Import_cree_les_tickets_une_seule_fois_avec_score_et_echeance()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, obs, type, projet, phase, tache, autre, phaseB, tacheB) = (N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N());
        const string Statut = "(SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1)";
        var sql = $"""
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
              VALUES ('{projet}', 'PR-{s}', 'Projet sécurité', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{autre}', 'PA-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{obs}', 'OBSERVATEUR');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Phase', 1), ('{phaseB}', '{autre}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id)
              VALUES ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1, {Statut}), ('{tacheB}', '{phaseB}', '{autre}', '1', 'Tâche', 1, {Statut});
            """;
        await using (var c = pg.Ouvrir())
        {
            await c.OpenAsync();
            await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
        }

        await using var f = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        });
        HttpClient Client(string matricule)
        {
            var c = f.CreateClient();
            c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
            return c;
        }

        var chef = Client("dir" + s);
        var url = $"/api/projets/{projet}/vulnerabilites";
        var dto = new ImporterRapportSecuriteDto(tache, SourceDeVulnerabilite.Dependances, Rapport);

        var premier = await chef.PostAsJsonAsync($"{url}/import", dto);
        premier.StatusCode.Should().Be(HttpStatusCode.OK, await premier.Content.ReadAsStringAsync());
        (await premier.Content.ReadFromJsonAsync<ResultatImportSecuriteDto>()).Should().Be(new ResultatImportSecuriteDto(2, 0));

        // Même rapport une seconde fois : aucun doublon.
        (await (await chef.PostAsJsonAsync($"{url}/import", dto)).Content.ReadFromJsonAsync<ResultatImportSecuriteDto>()).Should().Be(new ResultatImportSecuriteDto(0, 2));
        (await Compter($"SELECT count(*) FROM securite.vulnerabilite WHERE projet_id = '{projet}'")).Should().Be(2);
        (await Compter($"SELECT count(*) FROM planif.ticket t JOIN planif.type_ticket y ON y.id = t.type_ticket_id WHERE t.projet_id = '{projet}' AND y.code = 'VULNERABILITE'")).Should().Be(2);

        var liste = (await chef.GetFromJsonAsync<List<VulnerabiliteDto>>(url))!;
        liste.Should().HaveCount(2);
        liste[0].Should().Match<VulnerabiliteDto>(v => v.CvssScore == 9.8m && v.Criticite == CriticiteDeVulnerabilite.Critique && v.Cwe == "CWE-89" && v.EcheanceCorrection != null);
        liste[1].Should().Match<VulnerabiliteDto>(v => v.Cve == "CVE-2024-11111" && v.Criticite == CriticiteDeVulnerabilite.Moyenne && v.Source == SourceDeVulnerabilite.Dependances);
        (liste[0].EcheanceCorrection!.Value.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber).Should().BeInRange(6, 8);

        (await chef.PostAsJsonAsync($"{url}/import", dto with { Rapport = "pas du json" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync($"{url}/import", dto with { Source = SourceDeVulnerabilite.Manuelle })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await chef.PostAsJsonAsync($"{url}/import", dto with { TacheId = tacheB })).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client("obs" + s).PostAsJsonAsync($"{url}/import", dto)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client("hors" + s).PostAsJsonAsync($"{url}/import", dto)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
