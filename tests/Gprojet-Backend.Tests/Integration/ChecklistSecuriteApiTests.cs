using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Checklists de sécurité, menaces STRIDE et garde-fou de validation de phase sur pg-test (P15-T05).</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ChecklistSecuriteApiTests(PgTestFixture pg)
{
    private const string Cle = "securite.checklist_obligatoire_phase";

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private Task Parametre(bool exige) =>
        Executer($"DELETE FROM commun.parametre WHERE cle = '{Cle}'; INSERT INTO commun.parametre (cle, valeur, type_valeur) VALUES ('{Cle}', '{(exige ? "true" : "false")}', 'BOOLEEN');");

    [Fact]
    public async Task Checklist_incomplete_empeche_la_validation_de_la_phase_si_le_parametre_l_exige()
    {
        var s = Guid.NewGuid().ToString("N")[..8];
        Guid N() => Guid.CreateVersion7();
        var (d1, d2, dir, hors, obs, type, projet, autre, phase, phaseB, phaseAutre, modele, diagramme, modeleAutre, diagrammeAutre) =
            (N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N(), N());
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
              VALUES ('{projet}', 'PR-{s}', 'Projet sécurité', '{type}', '{dir}', '{d1}', '{d1:N}'),
                     ('{autre}', 'PA-{s}', 'Autre projet', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES ('{projet}', '{obs}', 'OBSERVATEUR');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Conception', 1), ('{phaseB}', '{projet}', 'Réalisation', 2), ('{phaseAutre}', '{autre}', 'Phase', 1);
            INSERT INTO modelisation.modele_domaine (id, projet_id, nom, namespace_racine) VALUES ('{modele}', '{projet}', 'M', 'Gp.A'), ('{modeleAutre}', '{autre}', 'M', 'Gp.B');
            INSERT INTO modelisation.diagramme (id, modele_id, type, nom) VALUES ('{diagramme}', '{modele}', 'COMPOSANTS', 'Architecture'), ('{diagrammeAutre}', '{modeleAutre}', 'COMPOSANTS', 'Autre');
            """);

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
        var url = $"/api/projets/{projet}/checklists-securite";
        try
        {
            // Paramètre faux : la phase est soumise sans checklist.
            await Parametre(false);
            (await chef.PostAsync($"/api/projets/{autre}/phases/{phaseAutre}/demarrage", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await chef.PostAsync($"/api/projets/{autre}/phases/{phaseAutre}/soumission", null)).StatusCode.Should().Be(HttpStatusCode.OK);

            // Paramètre vrai : refus 409 sans checklist, puis avec checklist incomplète.
            await Parametre(true);
            (await chef.PostAsync($"/api/projets/{projet}/phases/{phase}/demarrage", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            var sansChecklist = await chef.PostAsync($"/api/projets/{projet}/phases/{phase}/soumission", null);
            sansChecklist.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await sansChecklist.Content.ReadAsStringAsync()).Should().Contain("Checklist de sécurité incomplète");

            (await chef.PostAsJsonAsync(url, new SaisieChecklistSecuriteDto(ReferentielDeSecurite.Autre, null, null))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await chef.PostAsJsonAsync(url, new SaisieChecklistSecuriteDto(ReferentielDeSecurite.Asvs, phaseAutre, null))).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client("obs" + s).PostAsJsonAsync(url, new SaisieChecklistSecuriteDto(ReferentielDeSecurite.OwaspTop10, phase, null))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await Client("hors" + s).PostAsJsonAsync(url, new SaisieChecklistSecuriteDto(ReferentielDeSecurite.OwaspTop10, phase, null))).StatusCode.Should().Be(HttpStatusCode.NotFound);

            var creee = await chef.PostAsJsonAsync(url, new SaisieChecklistSecuriteDto(ReferentielDeSecurite.OwaspTop10, phase, null));
            creee.StatusCode.Should().Be(HttpStatusCode.OK, await creee.Content.ReadAsStringAsync());
            var checklist = (await creee.Content.ReadFromJsonAsync<ChecklistSecuriteDto>())!;
            checklist.Should().Match<ChecklistSecuriteDto>(c => c.Points.Count == 10 && c.Statut == StatutDeChecklistSecurite.EnCours && c.PhaseId == phase);
            checklist.Points[0].Code.Should().Be("A01:2021");

            (await chef.PostAsync($"/api/projets/{projet}/phases/{phase}/soumission", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);

            // Verdicts : un non-conforme sans commentaire est refusé ; la checklist est terminée quand plus aucun point n'est à vérifier.
            var pointUrl = (Guid p) => $"{url}/{checklist.Id}/points/{p}";
            (await chef.PutAsJsonAsync(pointUrl(checklist.Points[0].Id), new DeciderPointControleDto(StatutDePointControle.NonConforme, null))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            ChecklistSecuriteDto? courante = null;
            foreach (var point in checklist.Points)
            {
                var r = await chef.PutAsJsonAsync(pointUrl(point.Id), new DeciderPointControleDto(StatutDePointControle.Conforme, null));
                r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
                courante = await r.Content.ReadFromJsonAsync<ChecklistSecuriteDto>();
                if (point != checklist.Points[^1])
                {
                    courante!.Statut.Should().Be(StatutDeChecklistSecurite.EnCours);
                    (await chef.PostAsync($"/api/projets/{projet}/phases/{phase}/soumission", null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
                }
            }

            courante!.Statut.Should().Be(StatutDeChecklistSecurite.Terminee);
            courante.Points.Should().OnlyContain(p => p.VerifieParId == dir && p.VerifieLe != null);
            (await chef.PostAsync($"/api/projets/{projet}/phases/{phase}/soumission", null)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await chef.GetFromJsonAsync<List<ChecklistSecuriteDto>>(url))!.Should().ContainSingle().Which.Statut.Should().Be(StatutDeChecklistSecurite.Terminee);

            // Menaces STRIDE liées à un diagramme du projet, avec niveau de risque.
            var urlMenaces = $"/api/projets/{projet}/menaces";
            var saisie = new SaisieMenaceDto("Usurpation de session", "Vol de jeton", CategorieDeStride.Usurpation, "BFF → API", diagramme, 4, 5, "Cookies HttpOnly", StatutDeMenace.Identifiee);
            var m1 = (await (await chef.PostAsJsonAsync(urlMenaces, saisie)).Content.ReadFromJsonAsync<MenaceDto>())!;
            m1.Should().Match<MenaceDto>(m => m.Numero == 1 && m.Score == 20 && m.Niveau == NiveauDeRisque.Critique && m.DiagrammeId == diagramme);
            var m2 = (await (await chef.PostAsJsonAsync(urlMenaces, saisie with { Probabilite = null, Titre = "Déni de service", CategorieStride = CategorieDeStride.DeniDeService })).Content.ReadFromJsonAsync<MenaceDto>())!;
            m2.Should().Match<MenaceDto>(m => m.Numero == 2 && m.Score == null && m.Niveau == null);
            var modifiee = await chef.PutAsJsonAsync($"{urlMenaces}/{m2.Id}", saisie with { Probabilite = 1, Impact = 2, Statut = StatutDeMenace.Attenuee });
            (await modifiee.Content.ReadFromJsonAsync<MenaceDto>())!.Should().Match<MenaceDto>(m => m.Numero == 2 && m.Niveau == NiveauDeRisque.Faible && m.Statut == StatutDeMenace.Attenuee);
            (await chef.GetFromJsonAsync<List<MenaceDto>>(urlMenaces))!.Select(m => m.Numero).Should().Equal(1, 2);

            (await chef.PostAsJsonAsync(urlMenaces, saisie with { DiagrammeId = diagrammeAutre })).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await chef.PostAsJsonAsync(urlMenaces, saisie with { Impact = 6 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await Client("obs" + s).PostAsJsonAsync(urlMenaces, saisie)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await Client("hors" + s).GetAsync(urlMenaces)).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Client("hors" + s).PutAsJsonAsync($"{urlMenaces}/{m1.Id}", saisie)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
        finally
        {
            await Executer($"DELETE FROM commun.parametre WHERE cle = '{Cle}'");
        }
    }
}
