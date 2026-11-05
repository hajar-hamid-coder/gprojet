using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Infrastructure.Gitlab;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets;
using Microsoft.Extensions.Options;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Gprojet.Backend.Tests.Gitlab;

/// <summary>P12-T02 : séquence d'appels GitLab (serveur simulé) pour le groupe et les trois dépôts d'un projet.</summary>
public sealed class DepotsGitlabServiceTests : IDisposable
{
    private const string Jeton = "glpat-secret-de-test";
    private readonly WireMockServer _serveur = WireMockServer.Start();

    public void Dispose() => _serveur.Dispose();

    private sealed class DepotsFictifs(params DepotGitlab[] existants) : IDepotGitlabRepository
    {
        public Task<IReadOnlyList<DepotGitlab>> ListerAsync(Guid projetId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DepotGitlab>>(existants);

        public void Ajouter(DepotGitlab depot) => throw new NotSupportedException();
    }

    private DepotsGitlabService Service(params DepotGitlab[] existants) => new(
        new ClientGitlab(new HttpClient(), Options.Create(new GitlabOptions { Url = _serveur.Url!, Jeton = Jeton })), new DepotsFictifs(existants));

    private void Repondre(string chemin, int statut, string corps) =>
        _serveur.Given(Request.Create().WithPath(new WildcardMatcher(chemin)).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(statut).WithHeader("Content-Type", "application/json").WithBody(corps));

    private void SimulerGitlab()
    {
        Repondre("/api/v4/groups", 201, """{"id":10,"full_path":"prj-2026-0001","web_url":"http://gl/groups/prj-2026-0001"}""");
        Repondre("/api/v4/projects", 201, """{"id":21,"path_with_namespace":"prj-2026-0001/x","web_url":"http://gl/prj-2026-0001/x"}""");
        Repondre("/api/v4/projects/21/protected_branches", 201, """{"name":"main"}""");
        Repondre("/api/v4/projects/21/repository/files/*", 201, """{"file_path":"f","branch":"main"}""");
    }

    private static Projet UnProjet() => new() { Code = "PRJ-2026-0001", Intitule = "Portail" };

    [Fact]
    public async Task Sequence_groupe_puis_pour_chaque_depot_creation_protection_et_modele_de_MR()
    {
        SimulerGitlab();
        var projet = UnProjet();
        var liens = new List<DepotGitlab>();

        await Service().ProvisionnerAsync(projet, (d, _) => { liens.Add(d); return Task.CompletedTask; });

        var appels = _serveur.LogEntries.Select(e => $"{e.RequestMessage!.Method} {e.RequestMessage.Path}").ToList();
        string[] depot = ["POST /api/v4/projects", "POST /api/v4/projects/21/protected_branches", "POST /api/v4/projects/21/repository/files/.gitlab/merge_request_templates/Default.md"];
        appels.Should().Equal(["POST /api/v4/groups", .. depot, .. depot, .. depot]);
        _serveur.LogEntries.Should().OnlyContain(e => e.RequestMessage!.Headers!["PRIVATE-TOKEN"].Contains(Jeton));

        var groupe = JsonDocument.Parse(_serveur.LogEntries[0].RequestMessage!.Body!).RootElement;
        groupe.GetProperty("path").GetString().Should().Be("prj-2026-0001");
        var creations = _serveur.LogEntries.Where(e => e.RequestMessage!.Path == "/api/v4/projects").Select(e => JsonDocument.Parse(e.RequestMessage!.Body!).RootElement).ToList();
        creations.Select(c => c.GetProperty("path").GetString()).Should().Equal("backend", "frontend", "infra");
        creations.Should().OnlyContain(c => c.GetProperty("namespace_id").GetInt64() == 10 && c.GetProperty("initialize_with_readme").GetBoolean());
        var protection = JsonDocument.Parse(_serveur.LogEntries.First(e => e.RequestMessage!.Path.EndsWith("protected_branches", StringComparison.Ordinal)).RequestMessage!.Body!).RootElement;
        (protection.GetProperty("name").GetString(), protection.GetProperty("push_access_level").GetInt32()).Should().Be(("main", 0));

        liens.Select(l => (l.TypeDepot, l.GroupeGitlabId, l.DepotGitlabId, l.Chemin, l.UrlWeb)).Should().Equal(
            Enumerable.Range(0, 3).Select(i => ((TypeDepotGitlab)i, 10L, 21L, "prj-2026-0001/x", "http://gl/prj-2026-0001/x")));
    }

    [Fact]
    public async Task Reprise_ne_recree_ni_le_groupe_ni_les_depots_deja_lies()
    {
        SimulerGitlab();
        var projet = UnProjet();
        var existant = new DepotGitlab { ProjetId = projet.Id, TypeDepot = TypeDepotGitlab.Backend, GroupeGitlabId = 10, DepotGitlabId = 5, Chemin = "a/b", UrlWeb = "u" };
        var liens = new List<DepotGitlab>();

        await Service(existant).ProvisionnerAsync(projet, (d, _) => { liens.Add(d); return Task.CompletedTask; });

        _serveur.LogEntries.Should().NotContain(e => e.RequestMessage!.Path == "/api/v4/groups").And.HaveCount(6);
        liens.Select(l => l.TypeDepot).Should().Equal(TypeDepotGitlab.Frontend, TypeDepotGitlab.Infra);
    }

    [Fact]
    public async Task Branche_deja_protegee_409_est_acceptee()
    {
        SimulerGitlab();
        Repondre("/api/v4/projects/21/protected_branches", 409, """{"message":"Protected branch 'main' already exists"}""");

        var act = () => Service().ProvisionnerAsync(UnProjet(), (_, _) => Task.CompletedTask);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Echec_GitLab_sur_un_depot_garde_les_liens_deja_crees_et_ne_fuit_pas_le_jeton()
    {
        Repondre("/api/v4/groups", 201, """{"id":10,"full_path":"g","web_url":"u"}""");
        _serveur.Given(Request.Create().WithPath("/api/v4/projects").UsingPost()).InScenario("s").WillSetStateTo("2")
            .RespondWith(Response.Create().WithStatusCode(201).WithHeader("Content-Type", "application/json").WithBody("""{"id":21,"path_with_namespace":"g/a","web_url":"u"}"""));
        _serveur.Given(Request.Create().WithPath("/api/v4/projects").UsingPost()).InScenario("s").WhenStateIs("2")
            .RespondWith(Response.Create().WithStatusCode(403));
        Repondre("/api/v4/projects/21/protected_branches", 201, "{}");
        Repondre("/api/v4/projects/21/repository/files/*", 201, "{}");
        var liens = new List<DepotGitlab>();

        var act = () => Service().ProvisionnerAsync(UnProjet(), (d, _) => { liens.Add(d); return Task.CompletedTask; });

        (await act.Should().ThrowAsync<Gprojet.Backend.Common.Gitlab.GitlabException>()).Which.Message.Should().NotContain(Jeton);
        liens.Should().ContainSingle().Which.TypeDepot.Should().Be(TypeDepotGitlab.Backend);
    }
}
