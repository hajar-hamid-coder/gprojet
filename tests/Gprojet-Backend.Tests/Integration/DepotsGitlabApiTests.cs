using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>Création de projet avec l'option GitLab (P12-T02) sur pg-test, client GitLab simulé : liens enregistrés, échec partiel conservé (502).</summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class DepotsGitlabApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Guid _direction = Guid.CreateVersion7();
    private readonly Guid _agent = Guid.CreateVersion7();
    private Guid _dev;

    private string Matricule => "dir" + _sfx;

    public async Task InitializeAsync()
    {
        var jour = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30);
        await ExecuterAsync(
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{_direction}', 'D{_sfx}', 'Direction', 'DIRECTION', '{_direction:N}');" +
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{_agent}', '{Matricule}', 'Nom', 'Prenom', 'dir{_sfx}@x.ma', '{_direction}', true);" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{_agent}', '{_direction}', '{jour:yyyy-MM-dd}');" +
            $"UPDATE org.entite_organisationnelle SET responsable_id = '{_agent}' WHERE id = '{_direction}';");
        _dev = Guid.Parse((await ScalaireAsync("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime"))!);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task ExecuterAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand(sql, c).ExecuteNonQueryAsync();
    }

    private async Task<string?> ScalaireAsync(string sql)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        return (await new NpgsqlCommand(sql, c).ExecuteScalarAsync())?.ToString();
    }

    private sealed class GitlabFictif(int echecAuDepot = 0) : IClientGitlab
    {
        private long _dernier = 100;
        public int Depots { get; private set; }

        public bool EstConfigure => true;

        public Task<IReadOnlyList<GitlabProjet>> ListerProjetsAsync(CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabIssue>> ListerIssuesAsync(long projetId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabGroupe> CreerGroupeAsync(string nom, string chemin, CancellationToken ct = default) => Task.FromResult(new GitlabGroupe(7, chemin, "http://gl/" + chemin));

        public Task<GitlabProjet> CreerDepotAsync(long groupeId, string nom, string chemin, string description, CancellationToken ct = default)
        {
            if (++Depots == echecAuDepot)
            {
                throw new GitlabException("Accès GitLab refusé (403) : droits insuffisants du jeton.", 403);
            }

            return Task.FromResult(new GitlabProjet(++_dernier, $"g/{chemin}", $"http://gl/g/{chemin}"));
        }

        public Task ProtegerBrancheAsync(long depotId, string branche, CancellationToken ct = default) => Task.CompletedTask;

        public Task CreerFichierAsync(long depotId, string branche, string chemin, string contenu, string messageCommit, CancellationToken ct = default) => Task.CompletedTask;

        public Task<IReadOnlyList<GitlabEntreeArbre>> ListerArbreAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerBrancheAsync(long depotId, string branche, string depuis, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CommiterAsync(long depotId, string branche, string message, IReadOnlyList<GitlabActionFichier> actions, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMergeRequest> CreerMergeRequestAsync(long depotId, string source, string cible, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabBranche>> ListerBranchesAsync(long depotId, string prefixe, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabCommit>> ListerCommitsDeBrancheAsync(long depotId, string branche, string reference, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDeBrancheAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabPipeline> CreerPipelineAsync(long depotId, string reference, IReadOnlyDictionary<string, string> variables, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabPipeline?> DernierPipelineAsync(long depotId, string branche, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabTag>> ListerTagsAsync(long depotId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerTagAsync(long depotId, string tag, string reference, CancellationToken ct = default) => throw new NotSupportedException();

        public Task CreerReleaseAsync(long depotId, string tag, string titre, string description, IReadOnlyList<string> milestones, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMergeRequestResume>> ListerMergeRequestsDuCommitAsync(long depotId, string commit, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<GitlabMilestone>> ListerMilestonesAsync(long depotId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<GitlabMilestone> CreerMilestoneAsync(long depotId, string titre, string description, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private HttpClient Client(GitlabFictif gitlab, out WebApplicationFactory<Program> fabrique)
    {
        fabrique = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
            b.ConfigureServices(s => s.AddSingleton<IClientGitlab>(gitlab));
        });
        var c = fabrique.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Matricule);
        return c;
    }

    [Fact]
    public async Task Creation_avec_option_lie_les_trois_depots_au_projet_et_sans_option_n_appelle_pas_GitLab()
    {
        var gitlab = new GitlabFictif();
        using var client = Client(gitlab, out var fabrique);
        using var _ = fabrique;

        var sans = await client.PostAsJsonAsync("/api/projets", new CreerProjetDto("Sans GitLab", _dev));
        sans.StatusCode.Should().Be(HttpStatusCode.Created);
        gitlab.Depots.Should().Be(0);

        var r = await client.PostAsJsonAsync("/api/projets", new CreerProjetDto("Avec GitLab", _dev, CreerDepotsGitlab: true));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var id = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;

        (await ScalaireAsync($"SELECT string_agg(type_depot || ':' || groupe_gitlab_id, ',' ORDER BY type_depot) FROM projet.depot_gitlab WHERE projet_id = '{id}'"))
            .Should().Be("BACKEND:7,FRONTEND:7,INFRA:7");
    }

    [Fact]
    public async Task Echec_GitLab_au_deuxieme_depot_renvoie_502_sans_jeton_et_garde_projet_et_premier_lien()
    {
        using var client = Client(new GitlabFictif(echecAuDepot: 2), out var fabrique);
        using var _ = fabrique;

        var r = await client.PostAsJsonAsync("/api/projets", new CreerProjetDto("GitLab en panne", _dev, CreerDepotsGitlab: true));

        r.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await r.Content.ReadAsStringAsync()).Should().Contain("403");
        (await ScalaireAsync("SELECT count(*) FROM projet.projet WHERE intitule = 'GitLab en panne'")).Should().Be("1");
        (await ScalaireAsync("SELECT string_agg(d.type_depot, ',') FROM projet.depot_gitlab d JOIN projet.projet p ON p.id = d.projet_id WHERE p.intitule = 'GitLab en panne'")).Should().Be("BACKEND");
    }
}
