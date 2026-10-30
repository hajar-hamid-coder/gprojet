using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Services.Commun.Evenements;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Commentaires et mentions sur pg-test (P9-T01). D1 (chef dir ; a1 membre du projet, a2 non membre) porte le projet ;
/// D2 (chef hors) est hors périmètre. Les événements publiés sont capturés.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class CommentairesApiTests(PgTestFixture pg)
{
    private sealed class Capteur : IPublicateurEvenements
    {
        public List<AgentMentionne> Mentions { get; } = [];

        public Task PublierAsync(IEvenementDomaine evenement, CancellationToken ct = default)
        {
            if (evenement is AgentMentionne m)
            {
                Mentions.Add(m);
            }

            return Task.CompletedTask;
        }
    }

    private sealed record Monde(string Sfx, Guid Projet, Guid A1, Guid A2, Guid Dir, Guid Phase, Guid Tache, Guid Ticket);

    private async Task<Monde> SemerAsync()
    {
        var (d1, d2, dir, hors, a1, a2, type, projet) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var (phase, tache, ticket) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        var s = Guid.NewGuid().ToString("N")[..8];
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        await new NpgsqlCommand($"""
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d1}', 'C1{s}', 'D1', 'DIRECTION', '{d1:N}');
            INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, chemin) VALUES ('{d2}', 'C2{s}', 'D2', 'DIRECTION', '{d2:N}');
            INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id) VALUES
              ('{dir}', 'dir{s}', 'Dir', 'P', 'dir{s}@x.ma', '{d1}'),
              ('{hors}', 'hors{s}', 'Hors', 'P', 'hors{s}@x.ma', '{d2}'),
              ('{a1}', 'a1{s}', 'Un', 'P', 'a1{s}@x.ma', '{d1}'),
              ('{a2}', 'a2{s}', 'Deux', 'P', 'a2{s}@x.ma', '{d1}');
            UPDATE org.entite_organisationnelle SET responsable_id = '{dir}' WHERE id = '{d1}';
            UPDATE org.entite_organisationnelle SET responsable_id = '{hors}' WHERE id = '{d2}';
            INSERT INTO projet.type_projet (id, code, libelle) VALUES ('{type}', 'T{s}', 'T');
            INSERT INTO projet.projet (id, code, intitule, type_projet_id, createur_id, entite_creatrice_id, chemin_entite)
              VALUES ('{projet}', 'PC-{s}', 'Projet commentaires', '{type}', '{dir}', '{d1}', '{d1:N}');
            INSERT INTO projet.membre_projet (projet_id, agent_id) VALUES ('{projet}', '{a1}');
            INSERT INTO planif.phase (id, projet_id, nom, ordre) VALUES ('{phase}', '{projet}', 'Phase', 1);
            INSERT INTO planif.tache (id, phase_id, projet_id, code_wbs, titre, ordre, statut_id)
              VALUES ('{tache}', '{phase}', '{projet}', '1', 'Tâche', 1,
                (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TACHE' AND s.est_initial LIMIT 1));
            INSERT INTO planif.ticket (id, tache_id, projet_id, numero, type_ticket_id, statut_id, titre, rapporteur_id)
              VALUES ('{ticket}', '{tache}', '{projet}', 'T-{s}', (SELECT id FROM planif.type_ticket LIMIT 1),
                (SELECT s.id FROM planif.statut_workflow s JOIN planif.workflow w ON w.id = s.workflow_id WHERE w.type_element = 'TICKET' AND s.est_initial LIMIT 1), 'Ticket', '{dir}');
            """, c).ExecuteNonQueryAsync();
        return new Monde(s, projet, a1, a2, dir, phase, tache, ticket);
    }

    private static HttpClient Client(WebApplicationFactory<Program> f, string matricule)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, matricule);
        return c;
    }

    private WebApplicationFactory<Program> Fabrique(Capteur capteur) => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Development");
        b.UseSetting("ConnectionStrings:Gp", pg.Chaine);
        b.ConfigureServices(s => s.AddSingleton<IPublicateurEvenements>(capteur));
    });

    private static async Task<CommentaireDto> PosterAsync(HttpClient c, Guid projet, string contenu, Guid? parent = null)
    {
        var r = await c.PostAsJsonAsync("/api/commentaires", new SaisieCommentaireDto(TypeDeCibleCommentaire.Projet, projet, parent, contenu));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<CommentaireDto>())!;
    }

    [Fact]
    public async Task Element_hors_perimetre_ou_inexistant_donne_404_en_lecture_et_en_ecriture()
    {
        var m = await SemerAsync();
        await using var f = Fabrique(new Capteur());
        var hors = Client(f, "hors" + m.Sfx);

        (await hors.PostAsJsonAsync("/api/commentaires", new SaisieCommentaireDto(TypeDeCibleCommentaire.Projet, m.Projet, null, "x")))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.GetAsync($"/api/commentaires?typeCible=Projet&cibleId={m.Projet}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        // Vrais éléments (phase, tâche, ticket) d'un projet hors périmètre : GET et POST donnent 404.
        foreach (var (type, id) in new[] { (TypeDeCibleCommentaire.Phase, m.Phase), (TypeDeCibleCommentaire.Tache, m.Tache), (TypeDeCibleCommentaire.Ticket, m.Ticket) })
        {
            (await hors.PostAsJsonAsync("/api/commentaires", new SaisieCommentaireDto(type, id, null, "x"))).StatusCode.Should().Be(HttpStatusCode.NotFound, type.ToString());
            (await hors.GetAsync($"/api/commentaires?typeCible={type}&cibleId={id}")).StatusCode.Should().Be(HttpStatusCode.NotFound, type.ToString());
            (await Client(f, "dir" + m.Sfx).PostAsJsonAsync("/api/commentaires", new SaisieCommentaireDto(type, id, null, "ok"))).StatusCode.Should().Be(HttpStatusCode.Created, type.ToString());
            (await hors.PostAsJsonAsync("/api/commentaires", new SaisieCommentaireDto(type, Guid.CreateVersion7(), null, "x"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // Colonne type_cible stockée en majuscules, comme le schéma SQL de référence.
        await using var c = pg.Ouvrir();
        await c.OpenAsync();
        var bruts = new List<string>();
        await using (var lecteur = await new NpgsqlCommand($"SELECT type_cible FROM commun.commentaire WHERE cible_id IN ('{m.Phase}','{m.Tache}','{m.Ticket}') ORDER BY type_cible", c).ExecuteReaderAsync())
        {
            while (await lecteur.ReadAsync())
            {
                bruts.Add(lecteur.GetString(0));
            }
        }

        bruts.Should().Equal("PHASE", "TACHE", "TICKET");

        // Un commentaire existant reste invisible, et non modifiable, pour un agent hors périmètre : toujours 404, jamais 403.
        var existant = await PosterAsync(Client(f, "dir" + m.Sfx), m.Projet, "bonjour");
        (await hors.PutAsJsonAsync($"/api/commentaires/{existant.Id}", new ModifierCommentaireDto("pirate"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await hors.DeleteAsync($"/api/commentaires/{existant.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_fil_de_trois_niveaux_est_restitue_dans_l_ordre_de_lecture()
    {
        var m = await SemerAsync();
        await using var f = Fabrique(new Capteur());
        var dir = Client(f, "dir" + m.Sfx);
        var a1 = Client(f, "a1" + m.Sfx);

        var racine1 = await PosterAsync(dir, m.Projet, "racine 1");
        var racine2 = await PosterAsync(dir, m.Projet, "racine 2");
        var reponse = await PosterAsync(a1, m.Projet, "réponse", racine1.Id);
        var petite = await PosterAsync(dir, m.Projet, "réponse à la réponse", reponse.Id);

        var fil = (await dir.GetFromJsonAsync<List<CommentaireDto>>($"/api/commentaires?typeCible=Projet&cibleId={m.Projet}"))!;
        fil.Select(x => (x.Id, x.Profondeur)).Should().Equal(
            (racine1.Id, 0), (reponse.Id, 1), (petite.Id, 2), (racine2.Id, 0));

        // Une réponse doit viser un commentaire du même élément.
        var autre = await dir.PostAsJsonAsync("/api/commentaires", new SaisieCommentaireDto(TypeDeCibleCommentaire.Projet, m.Projet, Guid.CreateVersion7(), "orpheline"));
        autre.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Supprimer un parent emporte ses réponses.
        (await a1.DeleteAsync($"/api/commentaires/{reponse.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await dir.GetFromJsonAsync<List<CommentaireDto>>($"/api/commentaires?typeCible=Projet&cibleId={m.Projet}"))!
            .Select(x => x.Id).Should().Equal(racine1.Id, racine2.Id);
    }

    [Fact]
    public async Task Une_mention_cree_un_evenement_pour_un_membre_du_projet_seulement_et_l_edition_est_marquee()
    {
        var m = await SemerAsync();
        var capteur = new Capteur();
        await using var f = Fabrique(capteur);
        var dir = Client(f, "dir" + m.Sfx);

        var c = await PosterAsync(dir, m.Projet, $"Bonjour @a1{m.Sfx} et @a2{m.Sfx} et @inconnu{m.Sfx}");
        c.EstModifie.Should().BeFalse();
        capteur.Mentions.Should().ContainSingle();
        capteur.Mentions[0].Should().Be(new AgentMentionne(c.Id, Backend.Entities.Commun.TypeCibleCommentaire.Projet, m.Projet, m.Projet, m.A1, m.Dir));

        // Un autre que l'auteur ne peut pas modifier (403) ; l'auteur peut, ce qui marque le commentaire, sans renotifier l'ancienne mention.
        (await Client(f, "a1" + m.Sfx).PutAsJsonAsync($"/api/commentaires/{c.Id}", new ModifierCommentaireDto("vol")))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var r = await dir.PutAsJsonAsync($"/api/commentaires/{c.Id}", new ModifierCommentaireDto($"Corrigé @a1{m.Sfx}"));
        r.StatusCode.Should().Be(HttpStatusCode.OK);
        var modifie = (await r.Content.ReadFromJsonAsync<CommentaireDto>())!;
        modifie.EstModifie.Should().BeTrue();
        modifie.ModifieLe.Should().NotBeNull();
        capteur.Mentions.Should().ContainSingle();
    }
}
