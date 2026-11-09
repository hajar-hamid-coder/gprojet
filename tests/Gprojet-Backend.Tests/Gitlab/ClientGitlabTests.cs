using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Infrastructure.Gitlab;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Gprojet.Backend.Tests.Gitlab;

public sealed class ClientGitlabTests : IDisposable
{
    private const string Jeton = "glpat-secret-de-test";
    private readonly WireMockServer _serveur = WireMockServer.Start();

    public void Dispose() => _serveur.Dispose();

    private ClientGitlab Client(string jeton = Jeton) => new(new HttpClient(),
        Options.Create(new GitlabOptions { Url = _serveur.Url!, Jeton = jeton, DelaiParDefaut = TimeSpan.FromMilliseconds(10) }));

    private void Page(string page, string? suivante, string corps) =>
        _serveur.Given(Request.Create().WithPath("/api/v4/projects").WithParam("page", page).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json")
                .WithHeader("X-Next-Page", suivante ?? "").WithBody(corps));

    [Fact]
    public async Task Pagination_sur_3_pages_agrege_tout_et_envoie_le_jeton()
    {
        Page("1", "2", """[{"id":1,"path_with_namespace":"a/b","web_url":"u1"}]""");
        Page("2", "3", """[{"id":2,"path_with_namespace":"a/c","web_url":"u2"}]""");
        Page("3", null, """[{"id":3,"path_with_namespace":"a/d","web_url":"u3"}]""");

        var projets = await Client().ListerProjetsAsync();

        projets.Select(p => p.Id).Should().Equal(1, 2, 3);
        _serveur.LogEntries.Should().HaveCount(3).And.OnlyContain(e => e.RequestMessage!.Headers!["PRIVATE-TOKEN"].Contains(Jeton));
    }

    [Fact]
    public async Task Code_429_declenche_une_nouvelle_tentative()
    {
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/7/issues").UsingGet()).InScenario("rl")
            .WillSetStateTo("ok").RespondWith(Response.Create().WithStatusCode(429));
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/7/issues").UsingGet()).InScenario("rl").WhenStateIs("ok")
            .RespondWith(Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json")
                .WithBody("""[{"iid":4,"title":"t","state":"opened"}]"""));

        var issues = await Client().ListerIssuesAsync(7);

        issues.Should().ContainSingle().Which.Iid.Should().Be(4);
        _serveur.LogEntries.Should().HaveCount(2);
    }

    [Fact]
    public async Task Code_401_leve_une_erreur_explicite_sans_le_jeton()
    {
        _serveur.Given(Request.Create().WithPath("/api/v4/projects").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(401));

        var act = () => Client().ListerProjetsAsync();

        var e = (await act.Should().ThrowAsync<GitlabException>()).Which;
        e.CodeHttp.Should().Be(401);
        e.Message.Should().Contain("401").And.NotContain(Jeton);
    }

    [Fact]
    public async Task Sans_jeton_configure_l_erreur_est_explicite()
    {
        var act = () => Client("").ListerProjetsAsync();

        await act.Should().ThrowAsync<GitlabException>().WithMessage("*configuré*");
        _serveur.LogEntries.Should().BeEmpty();
    }

    private void Repondre(string chemin, string corps) =>
        _serveur.Given(Request.Create().WithPath("/api/v4/" + chemin).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithHeader("Content-Type", "application/json").WithBody(corps));

    [Fact]
    public async Task Vues_de_ticket_lisent_branches_commits_merge_requests_et_dernier_pipeline()
    {
        Repondre("projects/9/repository/branches", """[{"name":"feature/p-t1-x","web_url":"http://gl/b"}]""");
        Repondre("projects/9/repository/compare", """{"commits":[{"id":"abc123","title":"Corrige","author_name":"A","web_url":"http://gl/c"}]}""");
        Repondre("projects/9/merge_requests", """[{"iid":4,"title":"MR","state":"opened","web_url":"http://gl/m"}]""");
        Repondre("projects/9/pipelines", """[{"id":77,"status":"failed","web_url":"http://gl/p"}]""");
        var c = Client();

        c.EstConfigure.Should().BeTrue();
        (await c.ListerBranchesAsync(9, "feature/p-t1-")).Should().ContainSingle().Which.Name.Should().Be("feature/p-t1-x");
        _serveur.LogEntries[^1].RequestMessage!.Query!["search"][0].Should().Be("^feature/p-t1-");
        (await c.ListerCommitsDeBrancheAsync(9, "feature/p-t1-x", "main")).Should().ContainSingle().Which.AuthorName.Should().Be("A");
        (await c.ListerMergeRequestsDeBrancheAsync(9, "feature/p-t1-x")).Should().ContainSingle().Which.State.Should().Be("opened");
        (await c.DernierPipelineAsync(9, "feature/p-t1-x"))!.Status.Should().Be("failed");
    }

    [Fact]
    public async Task Sans_pipeline_le_dernier_pipeline_est_nul_et_sans_jeton_EstConfigure_est_faux()
    {
        Repondre("projects/9/pipelines", "[]");

        (await Client().DernierPipelineAsync(9, "b")).Should().BeNull();
        Client("").EstConfigure.Should().BeFalse();
    }

    [Fact]
    public async Task Tags_releases_et_milestones_appellent_les_bonnes_routes_avec_segments_encodes()
    {
        void Simuler(string chemin, bool post, string corps) =>
            _serveur.Given(Request.Create().WithPath(chemin).UsingMethod(post ? "POST" : "GET"))
                .RespondWith(Response.Create().WithStatusCode(post ? 201 : 200).WithHeader("Content-Type", "application/json").WithBody(corps));
        Simuler("/api/v4/projects/5/repository/tags", false, """[{"name":"v1.0"}]""");
        Simuler("/api/v4/projects/5/repository/tags", true, """{"name":"v2.0"}""");
        Simuler("/api/v4/projects/5/releases", true, """{"tag_name":"v2.0"}""");
        Simuler("/api/v4/projects/5/milestones", false, """[{"id":3,"title":"P1 - Etude"}]""");
        Simuler("/api/v4/projects/5/milestones", true, """{"id":4,"title":"P2"}""");
        Simuler("/api/v4/projects/5/repository/commits/*/merge_requests", false, """[{"iid":2,"title":"t","state":"merged","web_url":"u"}]""");
        var client = Client();

        (await client.ListerTagsAsync(5)).Should().ContainSingle().Which.Name.Should().Be("v1.0");
        await client.CreerTagAsync(5, "v2.0", "main");
        await client.CreerReleaseAsync(5, "v2.0", "Version 2", "notes", ["P1 - Etude"]);
        (await client.ListerMilestonesAsync(5)).Should().ContainSingle().Which.Id.Should().Be(3);
        (await client.CreerMilestoneAsync(5, "P2", "")).Id.Should().Be(4);
        (await client.ListerMergeRequestsDuCommitAsync(5, "a/b")).Should().ContainSingle().Which.State.Should().Be("merged");

        var release = _serveur.LogEntries.Single(e => e.RequestMessage!.Path.EndsWith("/releases", StringComparison.Ordinal)).RequestMessage!.Body!;
        release.Should().Contain("\"tag_name\"").And.Contain("\"milestones\"").And.Contain("P1 - Etude");
        _serveur.LogEntries.Should().OnlyContain(e => e.RequestMessage!.Headers!["PRIVATE-TOKEN"].Contains(Jeton));
    }

    [Fact]
    public async Task Creation_de_pipeline_envoie_la_reference_et_les_variables_et_lit_le_pipeline()
    {
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/5/pipeline").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(201).WithHeader("Content-Type", "application/json")
                .WithBody("""{"id":901,"status":"created","web_url":"http://gl/g/p/-/pipelines/901"}"""));

        var pipeline = await Client().CreerPipelineAsync(5, "v2.0", new Dictionary<string, string> { ["DEPLOY_ENV"] = "recette" });

        pipeline.Should().Be(new GitlabPipeline(901, "created", "http://gl/g/p/-/pipelines/901"));
        var corps = _serveur.LogEntries.Single().RequestMessage!.Body!;
        corps.Should().Contain("\"ref\":\"v2.0\"").And.Contain("\"key\":\"DEPLOY_ENV\"").And.Contain("\"value\":\"recette\"");
    }
}
