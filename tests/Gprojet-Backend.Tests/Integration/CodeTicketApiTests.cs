using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Onglet « Code » d'un ticket (P12-T05) sur pg-test, client GitLab simulé. D1 → V1 → S1 (chefS ; a1 membre, a2 observateur) et une direction D2
/// étrangère (ext). Périmètre : 404 hors périmètre ; écriture : 403 observateur ; états sans GitLab ou sans dépôt.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class CodeTicketApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2", "ext"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "D2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("S1", "SERVICE", "V1", $"{N("D1")}.{N("V1")}.{N("S1")}", "chefS"),
            ("D2", "DIRECTION", null, N("D2"), "ext"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a1"] = rattachement["a2"] = "S1";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        await Executer(sql);
        _dev = Guid.Parse((await ScalarAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task Executer(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalarAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    private sealed class GitlabFictif(bool configure = true) : IClientGitlab
    {
        public bool EstConfigure => configure;

        public List<string> BranchesCreees { get; } = [];

        public Task<IReadOnlyList<GitlabBranche>> ListerBranchesAsync(long depotId, string prefixe, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GitlabBranche>>([.. BranchesCreees.Where(b => b.StartsWith(prefixe, StringComparison.Ordinal)).Select(b => new GitlabBranche(b, "http://gl/b/" + b))]);

        public Task CreerBrancheAsync(long depotId, string branche, string depuis, CancellationToken ct = default)
        {
            depuis.Should().Be("main");
            depotId.Should().Be(4242);
            BranchesCreees.Add(branche);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<GitlabCommit>> ListerCommitsDeBrancheAsync(long depotId, string branche, string reference, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GitlabCommit>>([new GitlabCommit("abcdef1234567890", "Corrige", "Agent", "http://gl/c/1")]);

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDeBrancheAsync(long depotId, string branche, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GitlabMergeRequestResume>>([new GitlabMergeRequestResume(3, "MR", "opened", "http://gl/m/3")]);

        public Task<GitlabPipeline> CreerPipelineAsync(long depotId, string reference, IReadOnlyDictionary<string, string> variables, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabPipeline?> DernierPipelineAsync(long depotId, string branche, CancellationToken ct = default) =>
            Task.FromResult<GitlabPipeline?>(new GitlabPipeline(1, "failed", "http://gl/p/1"));

        public Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabGroupe> CreerGroupeAsync(string nom, string chemin, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabProjet> CreerDepotAsync(long groupeId, string nom, string chemin, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task ProtegerBrancheAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerFichierAsync(long depotId, string branche, string chemin, string contenu, string messageCommit, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabEntreeArbre>> ListerArbreAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CommiterAsync(long depotId, string branche, string message, IReadOnlyList<GitlabActionFichier> actions, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMergeRequest> CreerMergeRequestAsync(long depotId, string source, string cible, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabTag>> ListerTagsAsync(long depotId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerTagAsync(long depotId, string tag, string reference, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerReleaseAsync(long depotId, string tag, string titre, string description, IReadOnlyList<string> milestones, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDuCommitAsync(long depotId, string commit, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMilestone>> ListerMilestonesAsync(long depotId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMilestone> CreerMilestoneAsync(long depotId, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private WebApplicationFactory<Program> Fabrique(GitlabFictif gitlab) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        b.ConfigureServices(s => s.AddSingleton<IClientGitlab>(gitlab));
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>Projet porté par S1 (a1 membre, a2 observateur) avec un ticket « Corriger l'accès » ; un dépôt GitLab lié si demandé.</summary>
    private async Task<(Guid Projet, TicketDto Ticket)> TicketAsync(WebApplicationFactory<Program> f, bool avecDepot)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet code", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await chef.PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{p}'");
        var ph = await chef.PostAsJsonAsync($"/api/projets/{p}/phases", new SaisiePhaseDto("Réalisation"));
        var phaseId = (await ph.Content.ReadFromJsonAsync<PhaseDto>())!.Id;
        var rt = await chef.PostAsJsonAsync($"/api/projets/{p}/taches", new SaisieTacheDto("A", phaseId));
        var tacheId = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        var typeId = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var rk = await chef.PostAsJsonAsync($"/api/projets/{p}/tickets", new SaisieTicketDto("Corriger l'accès", tacheId, typeId));
        rk.StatusCode.Should().Be(HttpStatusCode.Created, await rk.Content.ReadAsStringAsync());
        if (avecDepot)
        {
            await Executer($"INSERT INTO projet.depot_gitlab (projet_id, type_depot, groupe_gitlab_id, depot_gitlab_id, chemin, url_web) VALUES ('{p}', 'BACKEND', 1, 4242, 'g/backend', 'http://gl/g/backend')");
        }

        return (p, (await rk.Content.ReadFromJsonAsync<TicketDto>())!);
    }

    private static string Url(Guid p, TicketDto t, string suite = "") => $"/api/projets/{p}/tickets/{t.Id}/gitlab{suite}";

    [Fact]
    public async Task Gitlab_non_configure_ou_sans_depot_donne_un_etat_vide_explicite()
    {
        var gitlab = new GitlabFictif(configure: false);
        await using var f = Fabrique(gitlab);
        var (p, t) = await TicketAsync(f, avecDepot: true);
        var (p2, t2) = await TicketAsync(f, avecDepot: false);
        var chef = Client(f, "chefS");

        (await chef.GetFromJsonAsync<CodeTicketDto>(Url(p, t)))!.Etat.Should().Be(EtatDuCode.NonConfigure);
        (await chef.PostAsync(Url(p, t, "/branche"), null)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        await using var f2 = Fabrique(new GitlabFictif());
        var code = (await Client(f2, "chefS").GetFromJsonAsync<CodeTicketDto>(Url(p2, t2)))!;
        code.Etat.Should().Be(EtatDuCode.SansDepot);
        code.BrancheSuggeree.Should().Be($"feature/{t2.Numero.ToLowerInvariant()}-corriger-l-acces");
        code.Branches.Should().BeEmpty();
    }

    [Fact]
    public async Task Creation_de_branche_par_un_membre_puis_lecture_avec_pipeline_commits_et_merge_requests_et_doublon_409()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, t) = await TicketAsync(f, avecDepot: true);
        var membre = Client(f, "a1");

        var avant = (await membre.GetFromJsonAsync<CodeTicketDto>(Url(p, t)))!;
        (avant.Etat, avant.PeutCreerBranche).Should().Be((EtatDuCode.Disponible, true));
        avant.Branches.Should().BeEmpty();

        var r = await membre.PostAsync(Url(p, t, "/branche"), null);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        gitlab.BranchesCreees.Should().ContainSingle().Which.Should().Be(avant.BrancheSuggeree);

        var apres = (await membre.GetFromJsonAsync<CodeTicketDto>(Url(p, t)))!;
        apres.Branches.Should().ContainSingle().Which.Should().Be(new BrancheGitlabDto(avant.BrancheSuggeree, "http://gl/b/" + avant.BrancheSuggeree, "failed", "http://gl/p/1"));
        apres.Commits.Should().ContainSingle().Which.Titre.Should().Be("Corrige");
        apres.MergeRequests.Should().ContainSingle().Which.Etat.Should().Be("opened");

        (await membre.PostAsync(Url(p, t, "/branche"), null)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        gitlab.BranchesCreees.Should().HaveCount(1);
    }

    [Fact]
    public async Task Observateur_lit_mais_ne_cree_pas_de_branche_403_et_hors_perimetre_404()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, t) = await TicketAsync(f, avecDepot: true);
        var observateur = Client(f, "a2");

        var code = (await observateur.GetFromJsonAsync<CodeTicketDto>(Url(p, t)))!;
        (code.Etat, code.PeutCreerBranche).Should().Be((EtatDuCode.Disponible, false));
        (await observateur.PostAsync(Url(p, t, "/branche"), null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var etranger = Client(f, "ext");
        (await etranger.GetAsync(Url(p, t))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await etranger.PostAsync(Url(p, t, "/branche"), null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").GetAsync(Url(p, t with { Id = Guid.NewGuid() }))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        gitlab.BranchesCreees.Should().BeEmpty();
    }
}
