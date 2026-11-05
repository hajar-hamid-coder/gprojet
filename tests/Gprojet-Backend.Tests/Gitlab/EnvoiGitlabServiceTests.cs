using System.Reflection;
using System.Text.Json;
using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Infrastructure.Gitlab;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Projets;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Gprojet.Backend.Tests.Gitlab;

/// <summary>P12-T03 : envoi d'une génération vers GitLab (serveur simulé) : un commit, une branche, une merge request.</summary>
public sealed class EnvoiGitlabServiceTests : IDisposable
{
    private const string Jeton = "glpat-secret-de-test";
    private readonly WireMockServer _serveur = WireMockServer.Start();

    public void Dispose() => _serveur.Dispose();

    private sealed class DepotsFictifs(params DepotGitlab[] existants) : IDepotGitlabRepository
    {
        public Task<IReadOnlyList<DepotGitlab>> ListerAsync(Guid projetId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DepotGitlab>>(existants);

        public void Ajouter(DepotGitlab depot) => throw new NotSupportedException();
    }

    private sealed class GenerationFictive(ResultatGeneration resultat) : IGenerationService
    {
        public Task<ResultatGeneration> GenererAsync(ModeleDomaine complet, CancellationToken ct = default) => Task.FromResult(resultat);
    }

    /// <summary>Suivi de projet minimal : seul PeutEcrireAsync est utilisé par le contrôle de droit.</summary>
#pragma warning disable CA1852 // DispatchProxy dérive du type
    private class SuiviProxy : DispatchProxy
    {
        public bool Autorise { get; set; } = true;

        protected override object? Invoke(MethodInfo? cible, object?[]? args) =>
            cible!.Name == nameof(ISuiviProjetService.PeutEcrireAsync) ? Task.FromResult(Autorise) : throw new NotSupportedException(cible.Name);
    }

    private EnvoiGitlabService Service(ResultatGeneration resultat, bool depotLie = true, bool autorise = true)
    {
        var suivi = DispatchProxy.Create<ISuiviProjetService, SuiviProxy>();
        ((SuiviProxy)(object)suivi).Autorise = autorise;
        DepotGitlab[] depots = depotLie ? [new() { TypeDepot = TypeDepotGitlab.Backend, GroupeGitlabId = 10, DepotGitlabId = 21, Chemin = "g/backend", UrlWeb = "u" }] : [];
        return new(new GenerationFictive(resultat), new ClientGitlab(new HttpClient(), Options.Create(new GitlabOptions { Url = _serveur.Url!, Jeton = Jeton })),
            new DepotsFictifs(depots), suivi);
    }

    private static ContexteEcriture Contexte() => new(new Projet { Code = "PRJ-2026-0001", Intitule = "Portail" }, null, Guid.NewGuid(), new DateOnly(2026, 11, 5));

    private static ModeleDomaine Modele() => new() { NamespaceRacine = "Portail", Version = 3 };

    private static ResultatGeneration Fichiers(params FichierGenere[] f) => new(f, []);

    private void Simuler()
    {
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/21/repository/tree").UsingGet()).RespondWith(Response.Create().WithStatusCode(200)
            .WithHeader("Content-Type", "application/json").WithBody("""[{"path":"src","type":"tree"},{"path":"src/Existant.cs","type":"blob"},{"path":"Une.cs","type":"blob"}]"""));
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/21/repository/branches").UsingPost()).RespondWith(Response.Create().WithStatusCode(201)
            .WithHeader("Content-Type", "application/json").WithBody("""{"name":"b"}"""));
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/21/repository/commits").UsingPost()).RespondWith(Response.Create().WithStatusCode(201)
            .WithHeader("Content-Type", "application/json").WithBody("""{"id":"abc"}"""));
        _serveur.Given(Request.Create().WithPath("/api/v4/projects/21/merge_requests").UsingPost()).RespondWith(Response.Create().WithStatusCode(201)
            .WithHeader("Content-Type", "application/json").WithBody("""{"iid":5,"web_url":"http://gl/g/backend/-/merge_requests/5"}"""));
    }

    [Fact]
    public async Task Un_seul_commit_avec_tous_les_fichiers_branche_et_MR_creees()
    {
        Simuler();
        var resultat = Fichiers(new FichierGenere("src/Existant.cs", "a", "t"), new FichierGenere("src/Nouveau.cs", "b", "t"), new FichierGenere("Une.cs", "c", "t", GenereUneSeuleFois: true), new FichierGenere("Autre.cs", "d", "t", GenereUneSeuleFois: true));

        var url = await Service(resultat).EnvoyerAsync(Contexte(), Modele());

        url.Should().Be("http://gl/g/backend/-/merge_requests/5");
        var posts = _serveur.LogEntries.Where(e => e.RequestMessage!.Method == "POST").ToList();
        posts.Select(e => e.RequestMessage!.Path.Split('/')[^1]).Should().Equal("branches", "commits", "merge_requests");
        _serveur.LogEntries.Should().OnlyContain(e => e.RequestMessage!.Headers!["PRIVATE-TOKEN"].Contains(Jeton));

        var branche = JsonDocument.Parse(posts[0].RequestMessage!.Body!).RootElement;
        var nom = branche.GetProperty("branch").GetString()!;
        nom.Should().StartWith("generation/v3-");
        branche.GetProperty("ref").GetString().Should().Be("main");
        var commit = JsonDocument.Parse(posts[1].RequestMessage!.Body!).RootElement;
        commit.GetProperty("branch").GetString().Should().Be(nom);
        // « une seule fois » déjà présent (Une.cs) est ignoré ; existant = update ; absent = create.
        commit.GetProperty("actions").EnumerateArray().Select(a => (a.GetProperty("action").GetString(), a.GetProperty("file_path").GetString()))
            .Should().Equal(("update", "src/Existant.cs"), ("create", "src/Nouveau.cs"), ("create", "Autre.cs"));
        var mr = JsonDocument.Parse(posts[2].RequestMessage!.Body!).RootElement;
        (mr.GetProperty("source_branch").GetString(), mr.GetProperty("target_branch").GetString()).Should().Be((nom, "main"));
    }

    [Fact]
    public async Task Chemin_dangereux_est_refuse_sans_aucun_appel_GitLab()
    {
        var act = () => Service(Fichiers(new FichierGenere("../evil.cs", "x", "t"))).EnvoyerAsync(Contexte(), Modele());

        await act.Should().ThrowAsync<RegleMetierException>();
        _serveur.LogEntries.Should().BeEmpty();
    }

    [Fact]
    public async Task Sans_depot_lie_generation_en_erreur_ou_sans_droit_rien_n_est_envoye()
    {
        var f = Fichiers(new FichierGenere("a.cs", "x", "t"));
        await ((Func<Task>)(() => Service(f, depotLie: false).EnvoyerAsync(Contexte(), Modele()))).Should().ThrowAsync<RegleMetierException>();
        await ((Func<Task>)(() => Service(new ResultatGeneration([], [new ErreurGeneration("t", null, "m")])).EnvoyerAsync(Contexte(), Modele()))).Should().ThrowAsync<RegleMetierException>();
        await ((Func<Task>)(() => Service(f, autorise: false).EnvoyerAsync(Contexte(), Modele()))).Should().ThrowAsync<AccesRefuseException>();
        _serveur.LogEntries.Should().BeEmpty();
    }
}
