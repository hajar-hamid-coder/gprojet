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
}
