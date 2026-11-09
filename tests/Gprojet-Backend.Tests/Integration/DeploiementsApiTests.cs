using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Déclenchement des déploiements (P13-T02) sur pg-test, client GitLab simulé. D1 → V1 → S1 (chefS ; a1 membre, a2 observateur) et une direction D2
/// étrangère (ext). Pipeline créé sur le tag avec DEPLOY_ENV ; le webhook pipeline (même secret que WebhooksGitlabApiTests) fait passer EN_COURS à REUSSI.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class DeploiementsApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private const string Secret = "secret-de-test";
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

    private sealed class GitlabFictif : IClientGitlab
    {
        private static long _pipelines = 9000 + Random.Shared.Next(0, 100_000);

        public bool EstConfigure { get; set; } = true;

        public bool PipelineEnErreur { get; set; }

        public List<string> Appels { get; } = [];

        public List<GitlabCommit> Commits { get; } = [];

        public Dictionary<string, List<GitlabMergeRequestResume>> MrParCommit { get; } = [];

        public long DernierPipeline { get; private set; }

        public Task<GitlabPipeline> CreerPipelineAsync(long depotId, string reference, IReadOnlyDictionary<string, string> variables, CancellationToken ct = default)
        {
            depotId.Should().Be(4242);
            Appels.Add($"pipeline:{reference}:{string.Join(',', variables.OrderBy(v => v.Key).Select(v => $"{v.Key}={v.Value}"))}");
            if (PipelineEnErreur)
            {
                throw new GitlabException("Erreur GitLab (500).", 500);
            }

            DernierPipeline = Interlocked.Increment(ref _pipelines);
            return Task.FromResult(new GitlabPipeline(DernierPipeline, "created", $"http://gl/g/backend/-/pipelines/{DernierPipeline}"));
        }

        public Task<IReadOnlyList<GitlabCommit>> ListerCommitsDeBrancheAsync(long depotId, string branche, string reference, CancellationToken ct = default)
        {
            Appels.Add($"compare:{reference}..{branche}");
            return Task.FromResult<IReadOnlyList<GitlabCommit>>(Commits);
        }

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDuCommitAsync(long depotId, string commit, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GitlabMergeRequestResume>>(MrParCommit.TryGetValue(commit, out var l) ? l : []);

        public Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabGroupe> CreerGroupeAsync(string nom, string chemin, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabProjet> CreerDepotAsync(long groupeId, string nom, string chemin, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task ProtegerBrancheAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerFichierAsync(long depotId, string branche, string chemin, string contenu, string messageCommit, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabEntreeArbre>> ListerArbreAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerBrancheAsync(long depotId, string branche, string depuis, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CommiterAsync(long depotId, string branche, string message, IReadOnlyList<GitlabActionFichier> actions, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMergeRequest> CreerMergeRequestAsync(long depotId, string source, string cible, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabBranche>> ListerBranchesAsync(long depotId, string prefixe, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDeBrancheAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabPipeline?> DernierPipelineAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabTag>> ListerTagsAsync(long depotId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerTagAsync(long depotId, string tag, string reference, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerReleaseAsync(long depotId, string tag, string titre, string description, IReadOnlyList<string> milestones, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMilestone>> ListerMilestonesAsync(long depotId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMilestone> CreerMilestoneAsync(long depotId, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private WebApplicationFactory<Program> Fabrique(GitlabFictif gitlab) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        b.UseSetting("Gitlab:SecretWebhook", Secret);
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

    /// <summary>Projet porté par S1 (a1 membre, a2 observateur), avec une tâche pour créer des tickets ; un dépôt GitLab lié si demandé.</summary>
    private async Task<(Guid Projet, Guid Tache)> ProjetAsync(WebApplicationFactory<Program> f, bool avecDepot = true)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet déployé", _dev));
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
        var tache = (await rt.Content.ReadFromJsonAsync<TacheDto>())!.Id;
        if (avecDepot)
        {
            await Executer($"INSERT INTO projet.depot_gitlab (projet_id, type_depot, groupe_gitlab_id, depot_gitlab_id, chemin, url_web) VALUES ('{p}', 'BACKEND', 1, 4242, 'g/backend', 'http://gl/g/backend')");
        }

        return (p, tache);
    }

    private async Task<TicketDto> TicketAsync(HttpClient chef, Guid p, Guid tache, string titre)
    {
        var typeId = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        var r = await chef.PostAsJsonAsync($"/api/projets/{p}/tickets", new SaisieTicketDto(titre, tache, typeId));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private async Task<Guid> EnvironnementAsync(WebApplicationFactory<Program> f, Guid p, TypeDeEnvironnement type)
    {
        var r = await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/environnements", new SaisieEnvironnementDto(type, type.ToString()));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<EnvironnementDto>())!.Id;
    }

    private static Task<HttpResponseMessage> Declencher(HttpClient c, Guid p, string version, Guid env) =>
        c.PostAsJsonAsync($"/api/projets/{p}/deploiements", new DeclencherDeploiementDto(version, env));

    private static async Task<DeploiementDto> LireAsync(HttpResponseMessage r)
    {
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<DeploiementDto>())!;
    }

    private static async Task<HttpResponseMessage> WebhookPipelineAsync(HttpClient c, long id, string statut)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/gitlab")
        {
            Content = new StringContent(
                "{\"object_kind\":\"pipeline\",\"object_attributes\":{\"id\":" + id + ",\"status\":\"" + statut + "\",\"ref\":\"v1.0\"},"
                + "\"project\":{\"id\":4242,\"web_url\":\"http://gl/g/backend\"},\"commit\":{\"message\":\"x\",\"author\":{\"email\":\"inconnu@x.ma\"}}}",
                System.Text.Encoding.UTF8, "application/json"),
        };
        requete.Headers.Add("X-Gitlab-Token", Secret);
        return await c.SendAsync(requete);
    }

    private static GitlabCommit Commit(string sha, string titre) => new(sha, titre, "Agent", "http://gl/c/" + sha);

    [Fact]
    public async Task Declenchement_cree_EN_COURS_et_le_pipeline_puis_le_webhook_success_donne_REUSSI_sans_regression()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, _) = await ProjetAsync(f);
        var env = await EnvironnementAsync(f, p, TypeDeEnvironnement.Recette);
        var membre = Client(f, "a1");

        var d = await LireAsync(await Declencher(membre, p, "v1.0", env));

        d.Statut.Should().Be(StatutDuDeploiement.EnCours);
        d.Version.Should().Be("v1.0");
        d.TypeEnvironnement.Should().Be(TypeDeEnvironnement.Recette);
        d.DeployeParId.Should().Be(Id("a1"));
        d.DebutLe.Should().NotBeNull();
        d.PipelineUrl.Should().Be($"http://gl/g/backend/-/pipelines/{gitlab.DernierPipeline}");
        d.TicketsInclus.Should().BeEmpty();
        gitlab.Appels.Should().Equal("pipeline:v1.0:DEPLOY_ENV=recette,DEPLOY_VERSION=v1.0");
        (await ScalarAsync($"SELECT statut FROM deploiement.execution_deploiement WHERE id = '{d.Id}'")).Should().Be("EN_COURS");

        var hook = f.CreateClient();
        (await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "running")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ScalarAsync($"SELECT statut FROM deploiement.execution_deploiement WHERE id = '{d.Id}'")).Should().Be("EN_COURS");

        (await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "success")).StatusCode.Should().Be(HttpStatusCode.OK);
        var apres = (await Client(f, "a2").GetFromJsonAsync<DeploiementDto>($"/api/projets/{p}/deploiements/{d.Id}"))!;
        apres.Statut.Should().Be(StatutDuDeploiement.Reussi);
        apres.FinLe.Should().NotBeNull();
        apres.DeployeParLibelle.Should().Be("Prenom Noma1");

        // Rejeu et événement tardif contraire : un statut final ne bouge plus.
        (await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "success")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "failed")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ScalarAsync($"SELECT statut FROM deploiement.execution_deploiement WHERE id = '{d.Id}'")).Should().Be("REUSSI");
        (await WebhookPipelineAsync(hook, 123456789, "success")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Pipeline_en_echec_ou_annule_donne_ECHEC_ou_ANNULE_et_libere_l_environnement()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, _) = await ProjetAsync(f);
        var env = await EnvironnementAsync(f, p, TypeDeEnvironnement.Dev);
        var chef = Client(f, "chefS");
        var hook = f.CreateClient();

        var d1 = await LireAsync(await Declencher(chef, p, "v1.0", env));
        await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "failed");
        var apres1 = (await chef.GetFromJsonAsync<DeploiementDto>($"/api/projets/{p}/deploiements/{d1.Id}"))!;
        apres1.Statut.Should().Be(StatutDuDeploiement.Echec);
        apres1.Commentaire.Should().Contain("échoué");

        var d2 = await LireAsync(await Declencher(chef, p, "v1.1", env));
        await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "canceled");
        (await chef.GetFromJsonAsync<DeploiementDto>($"/api/projets/{p}/deploiements/{d2.Id}"))!.Statut.Should().Be(StatutDuDeploiement.Annule);
    }

    [Fact]
    public async Task Tickets_inclus_sont_ceux_du_projet_fusionnes_entre_la_derniere_version_reussie_et_la_nouvelle()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, tache) = await ProjetAsync(f);
        var env = await EnvironnementAsync(f, p, TypeDeEnvironnement.Recette);
        var chef = Client(f, "chefS");
        var t1 = await TicketAsync(chef, p, tache, "Premier");
        var t2 = await TicketAsync(chef, p, tache, "Deuxième");
        var t3 = await TicketAsync(chef, p, tache, "Jamais fusionné");
        var (autre, tacheAutre) = await ProjetAsync(f, avecDepot: false);
        var etranger = await TicketAsync(chef, autre, tacheAutre, "Autre projet");
        var hook = f.CreateClient();

        var d1 = await LireAsync(await Declencher(chef, p, "v1.0", env));
        d1.TicketsInclus.Should().BeEmpty("aucune version précédente réussie : rien à comparer");
        await WebhookPipelineAsync(hook, gitlab.DernierPipeline, "success");

        gitlab.Commits.AddRange([
            Commit("c1", $"Merge branch 'feature/{t1.Numero.ToLowerInvariant()}-x' into 'main'"),
            Commit("c2", "Autre commit sans ticket"),
            Commit("c3", $"Cite {etranger.Numero} d'un autre projet"),
        ]);
        gitlab.MrParCommit["c2"] = [new(7, $"{t2.Numero} : livraison", "merged", "u"), new(8, $"{t3.Numero} en cours", "opened", "u")];

        var d2 = await LireAsync(await Declencher(chef, p, "v2.0", env));

        d2.TicketsInclus.Should().Equal(new[] { t1.Numero, t2.Numero }.Order(StringComparer.Ordinal));
        gitlab.Appels.Should().Contain("compare:v1.0..v2.0");
        var historique = (await chef.GetFromJsonAsync<PageDto<DeploiementDto>>($"/api/projets/{p}/deploiements"))!;
        historique.Elements.Select(e => e.Version).Should().Equal("v2.0", "v1.0");
        historique.Elements[0].TicketsInclus.Should().Equal(d2.TicketsInclus);
    }

    [Fact]
    public async Task Echec_GitLab_donne_502_ECHEC_visible_avec_message_sans_jeton_et_l_environnement_se_libere()
    {
        var gitlab = new GitlabFictif { PipelineEnErreur = true };
        await using var f = Fabrique(gitlab);
        var (p, _) = await ProjetAsync(f);
        var env = await EnvironnementAsync(f, p, TypeDeEnvironnement.Recette);
        var chef = Client(f, "chefS");

        var r = await Declencher(chef, p, "v1.0", env);

        r.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        var liste = (await chef.GetFromJsonAsync<PageDto<DeploiementDto>>($"/api/projets/{p}/deploiements?environnementId={env}"))!;
        var d = liste.Elements.Should().ContainSingle().Subject;
        d.Statut.Should().Be(StatutDuDeploiement.Echec);
        d.Commentaire.Should().Be("Erreur GitLab (500).");
        d.FinLe.Should().NotBeNull();

        gitlab.PipelineEnErreur = false;
        (await Declencher(chef, p, "v1.0", env)).StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Un_seul_deploiement_en_cours_par_environnement_409_mais_un_autre_environnement_reste_libre()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, _) = await ProjetAsync(f);
        var recette = await EnvironnementAsync(f, p, TypeDeEnvironnement.Recette);
        var dev = await EnvironnementAsync(f, p, TypeDeEnvironnement.Dev);
        var chef = Client(f, "chefS");

        await LireAsync(await Declencher(chef, p, "v1.0", recette));
        (await Declencher(chef, p, "v1.1", recette)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Declencher(chef, p, "v1.1", dev)).StatusCode.Should().Be(HttpStatusCode.Created);
        gitlab.Appels.Should().HaveCount(2);

        var filtre = (await chef.GetFromJsonAsync<PageDto<DeploiementDto>>($"/api/projets/{p}/deploiements?environnementId={dev}"))!;
        filtre.Elements.Should().ContainSingle().Which.Version.Should().Be("v1.1");
        (await chef.GetFromJsonAsync<PageDto<DeploiementDto>>($"/api/projets/{p}/deploiements?taille=1"))!.Total.Should().Be(2);
    }

    [Fact]
    public async Task Droits_perimetre_et_regles_403_404_422_400()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (p, _) = await ProjetAsync(f);
        var recette = await EnvironnementAsync(f, p, TypeDeEnvironnement.Recette);
        var prod = await EnvironnementAsync(f, p, TypeDeEnvironnement.Prod);
        var (autre, _) = await ProjetAsync(f);
        var envAutre = await EnvironnementAsync(f, autre, TypeDeEnvironnement.Preprod);

        (await Declencher(Client(f, "a2"), p, "v1.0", recette)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "observateur");
        (await Declencher(Client(f, "a1"), p, "v1.0", prod)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "PROD réservé aux chefs");
        (await Declencher(Client(f, "ext"), p, "v1.0", recette)).StatusCode.Should().Be(HttpStatusCode.NotFound, "hors périmètre");
        (await Declencher(Client(f, "chefS"), p, "v1.0", envAutre)).StatusCode.Should().Be(HttpStatusCode.NotFound, "environnement d'un autre projet");
        (await Declencher(Client(f, "chefS"), p, "v1.0", Guid.NewGuid())).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Declencher(Client(f, "chefS"), p, "a..b", recette)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Declencher(Client(f, "chefS"), p, "", recette)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        gitlab.Appels.Should().BeEmpty();

        var d = await LireAsync(await Declencher(Client(f, "chefS"), p, "v1.0", prod));
        d.TypeEnvironnement.Should().Be(TypeDeEnvironnement.Prod);
        (await Client(f, "ext").GetAsync($"/api/projets/{p}/deploiements/{d.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "ext").GetAsync($"/api/projets/{p}/deploiements")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Client(f, "chefS").GetAsync($"/api/projets/{autre}/deploiements/{d.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound, "déploiement d'un autre projet");

        await Executer($"UPDATE projet.projet SET statut = 'CLOTURE' WHERE id = '{p}'");
        (await Declencher(Client(f, "chefS"), p, "v1.1", recette)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, "projet clos");
    }

    [Fact]
    public async Task GitLab_non_configure_ou_sans_depot_422()
    {
        var gitlab = new GitlabFictif();
        await using var f = Fabrique(gitlab);
        var (sansDepot, _) = await ProjetAsync(f, avecDepot: false);
        var envSans = await EnvironnementAsync(f, sansDepot, TypeDeEnvironnement.Recette);
        var (p, _) = await ProjetAsync(f);
        var env = await EnvironnementAsync(f, p, TypeDeEnvironnement.Recette);
        var chef = Client(f, "chefS");

        (await Declencher(chef, sansDepot, "v1.0", envSans)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        gitlab.EstConfigure = false;
        (await Declencher(chef, p, "v1.0", env)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        gitlab.Appels.Should().BeEmpty();
        (await ScalarAsync($"SELECT count(*) FROM deploiement.execution_deploiement WHERE environnement_id IN ('{env}', '{envSans}')")).Should().Be("0");
    }
}
