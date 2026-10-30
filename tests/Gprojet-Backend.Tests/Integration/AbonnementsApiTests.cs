using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Services.Commun.Evenements;
using Gprojet.Backend.Services.Projets.Evenements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Abonnements sur pg-test (P9-T04). D1 (dir) → V1 (chefV), V2 (chefV2). Le projet, créé par dir et accepté par chefV, relève de dir et chefV
/// mais pas de chefV2 : s'abonner y est idempotent, un projet étranger est un 404, et un changement de statut notifie l'abonné
/// (sauf l'acteur, un type désactivé ou un destinataire direct déjà notifié).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class AbonnementsApiTests(PgTestFixture pg)
{
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];

    private Guid Id(string cle) => _ids.TryGetValue(cle, out var id) ? id : _ids[cle] = Guid.CreateVersion7();

    private string Mat(string agent) => agent + _sfx;

    private async Task SemerAsync()
    {
        string N(string k) => Id(k).ToString("N");
        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, N("D1"), "dir"),
            ("V1", "DIVISION", "D1", $"{N("D1")}.{N("V1")}", "chefV"),
            ("V2", "DIVISION", "D1", $"{N("D1")}.{N("V2")}", "chefV2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        sql += string.Concat(entites.Select(e =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES ('{Id(e.Chef)}', '{Mat(e.Chef)}', 'N', 'P', '{e.Chef}{_sfx}@x.ma', '{Id(e.Cle)}');\n" +
            $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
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

    /// <summary>Projet créé par dir, affecté à V1 puis accepté par chefV.</summary>
    private async Task<(Guid Projet, Guid Affectation)> ProjetAccepteAsync(WebApplicationFactory<Program> f)
    {
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var dev = Guid.Parse((await new NpgsqlCommand("SELECT id FROM projet.type_projet WHERE code = 'DEV' AND NOT est_supprime", c).ExecuteScalarAsync())!.ToString()!);
        var cree = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet suivi", dev));
        cree.StatusCode.Should().Be(HttpStatusCode.Created, await cree.Content.ReadAsStringAsync());
        var projet = (await cree.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        var affectation = await Client(f, "dir").PostAsJsonAsync($"/api/projets/{projet}/affectations", new AffecterProjetDto(Id("V1")));
        affectation.StatusCode.Should().Be(HttpStatusCode.Created, await affectation.Content.ReadAsStringAsync());
        var affectationId = (await affectation.Content.ReadFromJsonAsync<AffectationDto>())!.Id;
        var accepte = await Client(f, "chefV").PostAsync($"/api/projets/{projet}/affectations/{affectationId}/acceptation", null);
        accepte.StatusCode.Should().Be(HttpStatusCode.OK, await accepte.Content.ReadAsStringAsync());
        return (projet, affectationId);
    }

    private static async Task PublierAsync(WebApplicationFactory<Program> f, IEvenementDomaine evenement)
    {
        using var scope = f.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IPublicateurEvenements>().PublierAsync(evenement);
    }

    private static async Task<List<NotificationDto>> NotificationsAsync(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<PageDto<NotificationDto>>("/api/notifications"))!.Elements];

    [Fact]
    public async Task S_abonner_est_idempotent_limite_au_perimetre_et_se_defait_sans_erreur()
    {
        await SemerAsync();
        using var f = Fabrique();
        var (projet, _) = await ProjetAccepteAsync(f);
        var dir = Client(f, "dir");
        var chefV2 = Client(f, "chefV2");

        (await dir.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await dir.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NoContent, "idempotent");
        (await dir.GetFromJsonAsync<List<AbonnementDto>>("/api/abonnements"))!.Should().ContainSingle(a => a.CibleId == projet && a.TypeCible == TypeDeCibleCommentaire.Projet);

        (await chefV2.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound, "hors périmètre : 404, jamais 403");
        (await dir.PutAsync($"/api/abonnements/Ticket/{Guid.NewGuid()}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound, "élément inexistant");
        (await chefV2.GetFromJsonAsync<List<AbonnementDto>>("/api/abonnements"))!.Should().BeEmpty();

        (await dir.DeleteAsync($"/api/abonnements/Projet/{projet}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await dir.DeleteAsync($"/api/abonnements/Projet/{projet}")).StatusCode.Should().Be(HttpStatusCode.NoContent, "idempotent");
        (await dir.GetFromJsonAsync<List<AbonnementDto>>("/api/abonnements"))!.Should().BeEmpty();
        (await dir.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NoContent, "réabonnement possible");
    }

    [Fact]
    public async Task Un_changement_de_statut_notifie_les_abonnes_sauf_l_acteur_et_respecte_les_preferences()
    {
        await SemerAsync();
        using var f = Fabrique();
        var (projet, _) = await ProjetAccepteAsync(f);
        var dir = Client(f, "dir");
        var chefV = Client(f, "chefV");
        var chefV2 = Client(f, "chefV2");
        (await dir.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await chefV.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var avant = (await NotificationsAsync(dir)).Count;

        await PublierAsync(f, new StatutElementModifie(TypeCibleCommentaire.Projet, projet, projet, Id("chefV")));

        var recues = await NotificationsAsync(dir);
        recues.Should().HaveCount(avant + 1).And.Contain(n => n.Type == "STATUT_ELEMENT_SUIVI" && n.Lien == $"/projets/{projet}");
        recues.Single(n => n.Type == "STATUT_ELEMENT_SUIVI").Titre.Should().NotContain("Projet suivi");
        (await NotificationsAsync(chefV)).Should().NotContain(n => n.Type == "STATUT_ELEMENT_SUIVI", "l'acteur n'est pas notifié");
        (await NotificationsAsync(chefV2)).Should().BeEmpty("non abonné");

        (await dir.PutAsJsonAsync("/api/notifications/preferences/STATUT_ELEMENT_SUIVI", new ModifierPreferenceNotificationDto(false))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await PublierAsync(f, new StatutElementModifie(TypeCibleCommentaire.Projet, projet, projet, Id("chefV")));
        (await NotificationsAsync(dir)).Count(n => n.Type == "STATUT_ELEMENT_SUIVI").Should().Be(1, "type désactivé : rien de nouveau");

        (await dir.DeleteAsync($"/api/abonnements/Projet/{projet}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await dir.PutAsJsonAsync("/api/notifications/preferences/STATUT_ELEMENT_SUIVI", new ModifierPreferenceNotificationDto(true))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await PublierAsync(f, new StatutElementModifie(TypeCibleCommentaire.Projet, projet, projet, Id("chefV")));
        (await NotificationsAsync(dir)).Count(n => n.Type == "STATUT_ELEMENT_SUIVI").Should().Be(1, "désabonné : rien de nouveau");
    }

    [Fact]
    public async Task Un_abonne_deja_destinataire_direct_ne_recoit_qu_une_notification()
    {
        await SemerAsync();
        using var f = Fabrique();
        var (projet, affectation) = await ProjetAccepteAsync(f);
        var dir = Client(f, "dir");
        (await dir.PutAsync($"/api/abonnements/Projet/{projet}", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var avant = await NotificationsAsync(dir);

        // dir est le chef source : destinataire direct d'AFFECTATION_REPONSE, il ne reçoit pas en plus la notification d'abonnement.
        await PublierAsync(f, new AffectationAcceptee(projet, affectation, Id("D1"), Id("V1"), Id("chefV")));

        var apres = await NotificationsAsync(dir);
        apres.Should().HaveCount(avant.Count + 1);
        apres.Where(n => avant.All(a => a.Id != n.Id)).Should().ContainSingle(n => n.Type == "AFFECTATION_REPONSE");
    }
}
