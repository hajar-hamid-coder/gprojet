using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Services.Planification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Workflows configurables sur pg-test (P6-T01, H-088) : validité, droits d'administration, PeutTransiter.</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class WorkflowsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private const string Base = "/api/planification/workflows";
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Guid _entite = Guid.CreateVersion7();
    private readonly Guid _dir = Guid.CreateVersion7();
    private readonly Guid _chefProjet = Guid.CreateVersion7();
    private readonly Guid _membre = Guid.CreateVersion7();
    private readonly Guid _projet = Guid.CreateVersion7();

    private string Mat(string a) => a + _sfx;

    public async Task InitializeAsync()
    {
        await Executer($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{_entite}', 'W{_sfx}', 'Direction', 'DIRECTION', '{_entite:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{_dir}', '{Mat("dir")}', 'Dir', 'P', 'dir{_sfx}@x.ma', '{_entite}'),
              ('{_chefProjet}', '{Mat("cp")}', 'Cp', 'P', 'cp{_sfx}@x.ma', '{_entite}'),
              ('{_membre}', '{Mat("mb")}', 'Mb', 'P', 'mb{_sfx}@x.ma', '{_entite}');
            INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES
              ('{_dir}', '{_entite}', current_date - 30), ('{_chefProjet}', '{_entite}', current_date - 30), ('{_membre}', '{_entite}', current_date - 30);
            UPDATE org.entite_organisationnelle SET responsable_id = '{_dir}' WHERE id = '{_entite}';
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              SELECT '{_projet}', 'PW{_sfx}', 'Projet workflow', id, '{_dir}', '{_entite}', '{_entite:N}' FROM projet.type_projet WHERE NOT est_supprime LIMIT 1;
            INSERT INTO projet.membre_projet (projet_id, agent_id, role_projet) VALUES
              ('{_projet}', '{_chefProjet}', 'CHEF_PROJET'), ('{_projet}', '{_membre}', 'MEMBRE');
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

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

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static async Task<T> LireAsync<T>(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<T>())!;

    private async Task<WorkflowDto> CreerAsync(HttpClient admin) =>
        await LireAsync<WorkflowDto>(await admin.PostAsJsonAsync(Base, new CreerWorkflowDto("W" + _sfx.ToUpperInvariant(), "Test", TypeDElement.Tache)));

    private static async Task<WorkflowDto> StatutAsync(HttpClient admin, Guid wf, string code, CategorieDeStatut cat, bool initial = false, short ordre = 1) =>
        await LireAsync<WorkflowDto>(await admin.PostAsJsonAsync($"{Base}/{wf}/statuts", new SaisieStatutDto(code, code, cat, "#112233", ordre, initial, 0)));

    [Fact]
    public async Task Workflow_sans_statut_termine_est_invalide_et_ne_peut_pas_etre_defaut()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var wf = await CreerAsync(admin);
        wf = await StatutAsync(admin, wf.Id, "A", CategorieDeStatut.AFaire, initial: true);
        wf.Anomalies.Should().ContainSingle().Which.Should().Contain("TERMINE");

        var defaut = await admin.PutAsJsonAsync($"{Base}/{wf.Id}", new ModifierWorkflowDto("Test", true, wf.Version));
        defaut.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        wf = await StatutAsync(admin, wf.Id, "T", CategorieDeStatut.Termine, ordre: 2);
        wf.Anomalies.Should().BeEmpty();

        // Un workflow valide ne peut plus perdre son dernier statut TERMINE.
        var termine = wf.Statuts.Single(s => s.Code == "T");
        (await admin.DeleteAsync($"{Base}/{wf.Id}/statuts/{termine.Id}")).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Seuls_les_chefs_administrent_les_workflows()
    {
        await using var f = Fabrique();
        var reponse = await Client(f, "mb").PostAsJsonAsync(Base, new CreerWorkflowDto("X" + _sfx.ToUpperInvariant(), "Non", TypeDElement.Ticket));
        reponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Client(f, "mb").GetAsync(Base)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PeutTransiter_refuse_transition_non_declaree_et_transition_reservee_au_chef_de_projet()
    {
        await using var f = Fabrique();
        var admin = Client(f, "dir");
        var wf = await CreerAsync(admin);
        wf = await StatutAsync(admin, wf.Id, "A", CategorieDeStatut.AFaire, initial: true, ordre: 1);
        wf = await StatutAsync(admin, wf.Id, "E", CategorieDeStatut.EnCours, ordre: 2);
        wf = await StatutAsync(admin, wf.Id, "T", CategorieDeStatut.Termine, ordre: 3);
        var (a, e, t) = (wf.Statuts[0].Id, wf.Statuts[1].Id, wf.Statuts[2].Id);

        // A -> E ouverte à tous ; E -> T réservée au chef de projet ; A -> T non déclarée.
        (await admin.PostAsJsonAsync($"{Base}/{wf.Id}/transitions", new SaisieTransitionDto(a, e, "Démarrer", [], 0))).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"{Base}/{wf.Id}/transitions", new SaisieTransitionDto(e, t, "Terminer", ["CHEF_PROJET"], 0))).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"{Base}/{wf.Id}/transitions", new SaisieTransitionDto(a, e, null, [], 0))).StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var scope = f.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IWorkflowService>();

        (await service.PeutTransiterAsync(_projet, a, t, _chefProjet)).Autorise.Should().BeFalse("transition non déclarée");
        (await service.PeutTransiterAsync(_projet, a, e, _membre)).Autorise.Should().BeTrue();
        (await service.PeutTransiterAsync(_projet, e, t, _membre)).Autorise.Should().BeFalse("réservée à CHEF_PROJET");
        (await service.PeutTransiterAsync(_projet, e, t, _chefProjet)).Autorise.Should().BeTrue();
        (await service.PeutTransiterAsync(_projet, e, t, _dir)).Autorise.Should().BeFalse("non membre du projet");
    }
}
