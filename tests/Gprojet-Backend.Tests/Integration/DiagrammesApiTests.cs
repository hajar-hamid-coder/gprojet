using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// API des diagrammes MCD / classes sur pg-test (P10-T07) : flux de l'éditeur (lien = association + 2 pattes, déplacement limité à la
/// position), une même entité sur deux vues, droits, statut du modèle et périmètre. D1 → V1 (chefV) → S1 (chefS ; a2 observateur) ;
/// D2 (dir2) est un autre périmètre.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class DiagrammesApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private Guid _dev;

    private Guid Id(string cle) => _ids[cle];

    private string Mat(string agent) => agent + _sfx;

    private string Chemin(params string[] cles) => string.Join('.', cles.Select(c => Id(c).ToString("N")));

    public async Task InitializeAsync()
    {
        string[] agents = ["dir", "chefV", "chefS", "a2", "dir2"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "D2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("D2", "DIRECTION", null, Chemin("D2"), "dir2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        rattachement["a2"] = "S1";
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

    private WebApplicationFactory<Program> Fabrique() => new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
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

    /// <summary>Projet P (S1), modèle avec un module et deux entités ; <see cref="Url"/> = racine des diagrammes du modèle.</summary>
    private sealed record Ctx(Guid Projet, HttpClient Chef, HttpClient Observateur, string Racine, ModeleDto Modele, EntiteDto Client, EntiteDto Facture)
    {
        public string Url => $"{Racine}/{Modele.Id}/diagrammes";
    }

    private async Task<Ctx> ContexteAsync(WebApplicationFactory<Program> f)
    {
        var p = (await CreerAsync<ProjetDto>(Client(f, "dir"), "/api/projets", new CreerProjetDto("Projet diagrammes", _dev))).Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        (await chef.PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id("a2"), RoleDeProjet.Observateur))).StatusCode.Should().Be(HttpStatusCode.Created);
        var racine = $"/api/projets/{p}/modeles";
        var m = await CreerAsync<ModeleDto>(chef, racine, new SaisieModeleDto("Modèle", "Acme.Domaine"));
        var mod = await CreerAsync<ModuleDto>(chef, $"{racine}/{m.Id}/modules", new SaisieModuleDto("VEN", "Ventes", "ventes", "Acme.Domaine.Ventes"));
        var client = await CreerAsync<EntiteDto>(chef, $"{racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, "Client", "client", "clients"));
        var facture = await CreerAsync<EntiteDto>(chef, $"{racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, "Facture", "facture", "factures"));
        return new Ctx(p, chef, Client(f, "a2"), racine, m, client, facture);
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var aff = await CreerAsync<AffectationDto>(Client(f, acteur), $"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<T> CreerAsync<T>(HttpClient c, string url, object dto)
    {
        var r = await c.PostAsJsonAsync(url, dto);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task Attendre(Task<HttpResponseMessage> appel, HttpStatusCode attendu)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
    }

    private static Task<DiagrammeDto> NouveauDiagrammeAsync(Ctx c, TypeDiagrammeDto type, string nom) =>
        CreerAsync<DiagrammeDto>(c.Chef, c.Url, new SaisieDiagrammeDto(type, nom));

    private static Task<ElementDiagrammeDto> PlacerAsync(Ctx c, DiagrammeDto d, EntiteDto e, decimal x, decimal y) =>
        CreerAsync<ElementDiagrammeDto>(c.Chef, $"{c.Url}/{d.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, e.Id, x, y));

    private static SaisieLienDiagrammeDto Lien(Ctx c, string nom) => new(
        new SaisieAssociationDto(nom, nom),
        new SaisiePatteDto(c.Client.Id, 0, CardinaliteMaxDto.N, Ordre: 1),
        new SaisiePatteDto(c.Facture.Id, 1, CardinaliteMaxDto.Un, Ordre: 2),
        150, 80);

    [Fact]
    public async Task Lien_cree_dans_l_editeur_cree_l_association_et_ses_deux_pattes_en_base()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var d = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Mcd, "Ventes");
        await PlacerAsync(c, d, c.Client, 10, 20);
        await PlacerAsync(c, d, c.Facture, 300, 20);

        var lien = await CreerAsync<LienDiagrammeDto>(c.Chef, $"{c.Url}/{d.Id}/liens", Lien(c, "passe"));

        lien.Association.Pattes.Should().HaveCount(2);
        lien.Element.TypeElement.Should().Be(TypeElementDiagrammeDto.Association);
        lien.Element.ElementId.Should().Be(lien.Association.Id);
        (lien.Element.X, lien.Element.Y).Should().Be((150m, 80m));
        // En base : deux pattes, avec les cardinalités choisies dans le formulaire.
        (await ScalarAsync($"SELECT string_agg(entite_id || ':' || card_min || ':' || card_max, ',' ORDER BY ordre) FROM modelisation.patte WHERE association_id = '{lien.Association.Id}' AND NOT est_supprime"))
            .Should().Be($"{c.Client.Id}:0:N,{c.Facture.Id}:1:1");
        var relu = (await c.Chef.GetFromJsonAsync<DiagrammeDto>($"{c.Url}/{d.Id}"))!;
        relu.Elements.Select(e => e.TypeElement).Should().BeEquivalentTo([TypeElementDiagrammeDto.Entite, TypeElementDiagrammeDto.Entite, TypeElementDiagrammeDto.Association]);

        // Lien invalide (rôles absents sur une réflexive, nom déjà pris) : rien n'est créé (transaction unique).
        var reflexive = new SaisieLienDiagrammeDto(new SaisieAssociationDto("Parrain", "parrain"),
            new SaisiePatteDto(c.Client.Id, 0, CardinaliteMaxDto.N), new SaisiePatteDto(c.Client.Id, 0, CardinaliteMaxDto.Un), 0, 0);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{d.Id}/liens", reflexive), HttpStatusCode.UnprocessableEntity);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.association WHERE nom_technique = 'parrain' AND modele_id = '{c.Modele.Id}'")).Should().Be("0");
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{d.Id}/liens", Lien(c, "passe")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{d.Id}/liens", Lien(c, "Pas-Snake")), HttpStatusCode.BadRequest);
        // Réflexive avec rôles : acceptée.
        var roles = reflexive with
        {
            Source = reflexive.Source with { Role = "parrain" },
            Cible = reflexive.Cible with { Role = "filleul", Ordre = 2 },
        };
        (await CreerAsync<LienDiagrammeDto>(c.Chef, $"{c.Url}/{d.Id}/liens", roles)).Association.Pattes.Should().HaveCount(2);
    }

    [Fact]
    public async Task Deplacer_un_element_ne_modifie_que_sa_position()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var d = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Mcd, "Ventes");
        var element = await PlacerAsync(c, d, c.Client, 10, 20);
        var etatEntite = $"SELECT row_to_json(e)::text || xmin::text FROM modelisation.entite e WHERE id = '{c.Client.Id}'";
        var historiqueEntite = $"SELECT count(*) FROM commun.historique WHERE cible_id = '{c.Client.Id}'";
        var avant = await ScalarAsync(etatEntite);
        var historiqueAvant = await ScalarAsync(historiqueEntite);

        var r = await c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(420.5m, 130.25m, 180, 90, element.Version));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var deplace = (await r.Content.ReadFromJsonAsync<ElementDiagrammeDto>())!;

        (deplace.X, deplace.Y, deplace.Largeur, deplace.Hauteur).Should().Be((420.5m, 130.25m, 180m, 90m));
        (deplace.ElementId, deplace.TypeElement).Should().Be((c.Client.Id, TypeElementDiagrammeDto.Entite));
        (await ScalarAsync(etatEntite)).Should().Be(avant, "l'entité sémantique (colonnes, audit, xmin) reste intacte");
        (await ScalarAsync(historiqueEntite)).Should().Be(historiqueAvant, "aucun historique n'est écrit pour l'entité");
        (await c.Chef.GetFromJsonAsync<EntiteDto>($"{c.Racine}/{c.Modele.Id}/entites/{c.Client.Id}")).Should().BeEquivalentTo(c.Client);

        // Jeton périmé : 409 ; position hors bornes : 400 ; élément inconnu : 404.
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(1, 1, Version: element.Version)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(1e9m, 1, Version: deplace.Version)), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{Guid.NewGuid()}/position", new PositionElementDto(1, 1, Version: deplace.Version)), HttpStatusCode.NotFound);

        // Retirer l'élément du diagramme ne supprime pas l'entité.
        await Attendre(c.Chef.DeleteAsync($"{c.Url}/{d.Id}/elements/{element.Id}"), HttpStatusCode.NoContent);
        (await c.Chef.GetFromJsonAsync<DiagrammeDto>($"{c.Url}/{d.Id}"))!.Elements.Should().BeEmpty();
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{c.Modele.Id}/entites/{c.Client.Id}"), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Une_entite_figure_dans_un_diagramme_MCD_et_un_diagramme_de_classes()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var mcd = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Mcd, "Vue MCD");
        var classes = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Classes, "Vue classes");
        var dansMcd = await PlacerAsync(c, mcd, c.Client, 10, 10);
        var dansClasses = await PlacerAsync(c, classes, c.Client, 500, 400);

        dansMcd.Id.Should().NotBe(dansClasses.Id);
        dansMcd.ElementId.Should().Be(dansClasses.ElementId);
        var liste = await c.Chef.GetFromJsonAsync<List<DiagrammeDto>>(c.Url);
        liste!.Select(x => x.Type).Should().BeEquivalentTo([TypeDiagrammeDto.Mcd, TypeDiagrammeDto.Classes]);
        liste.Should().OnlyContain(x => x.Elements.Count == 1 && x.Elements[0].ElementId == c.Client.Id);

        // Déplacer dans une vue ne déplace pas dans l'autre.
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{mcd.Id}/elements/{dansMcd.Id}/position", new PositionElementDto(99, 99, Version: dansMcd.Version)), HttpStatusCode.OK);
        var relu = (await c.Chef.GetFromJsonAsync<DiagrammeDto>($"{c.Url}/{classes.Id}"))!.Elements.Single();
        (relu.X, relu.Y).Should().Be((500m, 400m));

        // Une seule fois par diagramme ; type non plaçable, élément inconnu ou d'un autre modèle : refusés.
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, c.Client.Id, 0, 0)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Note, c.Client.Id, 0, 0)), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, Guid.NewGuid(), 0, 0)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Association, c.Client.Id, 0, 0)), HttpStatusCode.UnprocessableEntity);

        // Types documentaires refusés ici ; renommer ; supprimer le diagramme laisse l'entité.
        await Attendre(c.Chef.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Mld, "MLD")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "")), HttpStatusCode.BadRequest);
        var r = await c.Chef.PutAsJsonAsync($"{c.Url}/{mcd.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "Renommé", mcd.Version));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        (await r.Content.ReadFromJsonAsync<DiagrammeDto>())!.Nom.Should().Be("Renommé");
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{mcd.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "Périmé", mcd.Version)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.DeleteAsync($"{c.Url}/{mcd.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.GetAsync($"{c.Url}/{mcd.Id}"), HttpStatusCode.NotFound);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.element_diagramme WHERE diagramme_id = '{mcd.Id}' AND NOT est_supprime")).Should().Be("0");
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{c.Modele.Id}/entites/{c.Client.Id}"), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Droits_observateur_et_statut_du_modele()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var d = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Mcd, "Ventes");
        var element = await PlacerAsync(c, d, c.Client, 10, 20);

        // L'observateur lit, n'écrit pas (403).
        (await c.Observateur.GetFromJsonAsync<List<DiagrammeDto>>(c.Url)).Should().ContainSingle();
        await Attendre(c.Observateur.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "X")), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(1, 1, Version: element.Version)), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.PostAsJsonAsync($"{c.Url}/{d.Id}/liens", Lien(c, "intrus")), HttpStatusCode.Forbidden);

        // Modèle validé : la sémantique est gelée (lien = 422), la mise en page reste possible.
        await Executer($"UPDATE modelisation.modele_domaine SET statut = 'VALIDE' WHERE id = '{c.Modele.Id}'");
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{d.Id}/liens", Lien(c, "tardif")), HttpStatusCode.UnprocessableEntity);
        var r = await c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(50, 60, Version: element.Version));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var deplace = (await r.Content.ReadFromJsonAsync<ElementDiagrammeDto>())!;

        // Modèle figé : plus rien, pas même la mise en page (422).
        await Executer($"UPDATE modelisation.modele_domaine SET statut = 'FIGE' WHERE id = '{c.Modele.Id}'");
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(1, 1, Version: deplace.Version)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Classes, "Tard")), HttpStatusCode.UnprocessableEntity);
        (await c.Chef.GetFromJsonAsync<DiagrammeDto>($"{c.Url}/{d.Id}"))!.Elements.Single().X.Should().Be(50m);
    }

    [Fact]
    public async Task Perimetre_diagramme_d_un_autre_perimetre_est_introuvable()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var d = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Mcd, "Ventes");
        var element = await PlacerAsync(c, d, c.Client, 10, 20);
        var dehors = Client(f, "dir2");

        // dir2 (autre direction) ne voit pas P : 404 partout, lecture comme écriture.
        await Attendre(dehors.GetAsync(c.Url), HttpStatusCode.NotFound);
        await Attendre(dehors.GetAsync($"{c.Url}/{d.Id}"), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "Intrus")), HttpStatusCode.NotFound);
        await Attendre(dehors.PutAsJsonAsync($"{c.Url}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(1, 1, Version: element.Version)), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsJsonAsync($"{c.Url}/{d.Id}/liens", Lien(c, "intrus")), HttpStatusCode.NotFound);
        await Attendre(dehors.DeleteAsync($"{c.Url}/{d.Id}"), HttpStatusCode.NotFound);

        // dir2 a son vrai projet Q avec son vrai modèle : le diagramme de P n'y est pas adressable, ni l'inverse.
        var q = (await CreerAsync<ProjetDto>(dehors, "/api/projets", new CreerProjetDto("Projet Q", _dev))).Id;
        var mq = await CreerAsync<ModeleDto>(dehors, $"/api/projets/{q}/modeles", new SaisieModeleDto("Modèle Q", "Q.Domaine"));
        var urlQ = $"/api/projets/{q}/modeles/{mq.Id}/diagrammes";
        (await dehors.GetFromJsonAsync<List<DiagrammeDto>>(urlQ)).Should().BeEmpty();
        await Attendre(dehors.GetAsync($"{urlQ}/{d.Id}"), HttpStatusCode.NotFound);
        await Attendre(dehors.PutAsJsonAsync($"{urlQ}/{d.Id}/elements/{element.Id}/position", new PositionElementDto(1, 1, Version: element.Version)), HttpStatusCode.NotFound);
        var dq = await CreerAsync<DiagrammeDto>(dehors, urlQ, new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "Q"));
        await Attendre(dehors.PostAsJsonAsync($"{urlQ}/{dq.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, c.Client.Id, 0, 0)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.GetAsync($"/api/projets/{q}/modeles/{mq.Id}/diagrammes/{dq.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Url}/{dq.Id}"), HttpStatusCode.NotFound);
        (await ScalarAsync($"SELECT x::text FROM modelisation.element_diagramme WHERE id = '{element.Id}'")).Should().Be("10.00");
    }

    /// <summary>Un ticket (phase, tâche, ticket) créé par l'API dans le projet de <paramref name="c"/>.</summary>
    private async Task<Guid> TicketAsync(Ctx c)
    {
        var url = $"/api/projets/{c.Projet}";
        await Executer($"UPDATE planif.phase SET est_supprime = true WHERE projet_id = '{c.Projet}'");
        var phase = await CreerAsync<PhaseDto>(c.Chef, $"{url}/phases", new SaisiePhaseDto("Réalisation"));
        var tache = await CreerAsync<TacheDto>(c.Chef, $"{url}/taches", new SaisieTacheDto("Tâche", phase.Id));
        var type = Guid.Parse((await ScalarAsync("SELECT id FROM planif.type_ticket WHERE code = 'BUG' AND NOT est_supprime"))!);
        return (await CreerAsync<TicketDto>(c.Chef, $"{url}/tickets", new SaisieTicketDto("Anomalie", tache.Id, type))).Id;
    }

    [Fact]
    public async Task Diagramme_documentaire_crud_texte_borne_et_liens_de_tickets()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var ticket = await TicketAsync(c);
        var lien = new CibleLienDiagrammeDto(TypeCibleLienDiagrammeDto.Ticket, ticket);

        // Création : texte Mermaid par défaut, lien vers un ticket du projet.
        var d = await CreerAsync<DiagrammeDto>(c.Chef, c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Connexion", SourceTexte: "sequenceDiagram\n A->>B: salut", Liens: [lien]));
        d.Langage.Should().Be(LangageDiagrammeDto.Mermaid);
        d.SourceTexte.Should().Contain("sequenceDiagram");
        d.Liens.Should().ContainSingle().Which.Id.Should().Be(ticket);
        (await ScalarAsync($"SELECT source_texte FROM modelisation.diagramme WHERE id = '{d.Id}'")).Should().StartWith("sequenceDiagram");

        // Lecture, modification (jeton de version), puis lien retiré.
        var lu = (await c.Observateur.GetFromJsonAsync<DiagrammeDto>($"{c.Url}/{d.Id}"))!;
        lu.Liens.Should().ContainSingle();
        var r = await c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Connexion 2", d.Version, "sequenceDiagram\n A->>C: x", LangageDiagrammeDto.PlantUml, []));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var maj = (await r.Content.ReadFromJsonAsync<DiagrammeDto>())!;
        maj.Langage.Should().Be(LangageDiagrammeDto.PlantUml);
        maj.Liens.Should().BeEmpty();
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{d.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Périmé", d.Version)), HttpStatusCode.Conflict);

        // Frontière de confiance : texte trop long (400), MCD avec texte (400), type MCD → documentaire (422), éléments du modèle refusés (422).
        await Attendre(c.Chef.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Activite, "Long", SourceTexte: new string('x', ReglesDiagramme.TailleMaxSource + 1))), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "MCD texte", SourceTexte: "graph TD")), HttpStatusCode.BadRequest);
        var mcd = await NouveauDiagrammeAsync(c, TypeDiagrammeDto.Mcd, "Ventes");
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Url}/{mcd.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Etats, "Ventes", mcd.Version)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Url}/{d.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, c.Client.Id, 0, 0)), HttpStatusCode.UnprocessableEntity);

        // Types documentaires : tous acceptés, y compris BPMN en texte.
        foreach (var type in new[] { TypeDiagrammeDto.CasUtilisation, TypeDiagrammeDto.Composants, TypeDiagrammeDto.Deploiement, TypeDiagrammeDto.C4, TypeDiagrammeDto.Bpmn })
        {
            await CreerAsync<DiagrammeDto>(c.Chef, c.Url, new SaisieDiagrammeDto(type, type.ToString(), SourceTexte: "graph TD"));
        }

        await Attendre(c.Chef.DeleteAsync($"{c.Url}/{d.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.GetAsync($"{c.Url}/{d.Id}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Diagramme_documentaire_liens_hors_perimetre_observateur_et_hors_perimetre_de_projet()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var dehors = Client(f, "dir2");
        var q = (await CreerAsync<ProjetDto>(dehors, "/api/projets", new CreerProjetDto("Projet Q", _dev))).Id;
        var mq = await CreerAsync<ModeleDto>(dehors, $"/api/projets/{q}/modeles", new SaisieModeleDto("Modèle Q", "Q.Domaine"));
        var ctxQ = c with { Projet = q, Chef = dehors, Racine = $"/api/projets/{q}/modeles", Modele = mq };
        var ticketQ = await TicketAsync(ctxQ);
        var ticketP = await TicketAsync(c);

        // Ticket d'un autre projet / inexistant / exigence : 422 identique (aucune existence révélée).
        foreach (var cible in new[] { new CibleLienDiagrammeDto(TypeCibleLienDiagrammeDto.Ticket, ticketQ), new(TypeCibleLienDiagrammeDto.Ticket, Guid.NewGuid()), new(TypeCibleLienDiagrammeDto.Exigence, Guid.NewGuid()) })
        {
            await Attendre(c.Chef.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Lien", SourceTexte: "x", Liens: [cible])), HttpStatusCode.UnprocessableEntity);
        }

        var d = await CreerAsync<DiagrammeDto>(c.Chef, c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Seq", SourceTexte: "x", Liens: [new(TypeCibleLienDiagrammeDto.Ticket, ticketP)]));

        // Observateur : lecture, pas d'écriture (403). Autre périmètre : 404 (modèle réel, projet réel).
        await Attendre(c.Observateur.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "X", SourceTexte: "x")), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.PutAsJsonAsync($"{c.Url}/{d.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "X", d.Version)), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.DeleteAsync($"{c.Url}/{d.Id}"), HttpStatusCode.Forbidden);
        await Attendre(dehors.GetAsync($"{c.Url}/{d.Id}"), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsJsonAsync(c.Url, new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Intrus", SourceTexte: "x")), HttpStatusCode.NotFound);
        await Attendre(dehors.PutAsJsonAsync($"{c.Url}/{d.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Intrus", d.Version)), HttpStatusCode.NotFound);
        await Attendre(dehors.GetAsync($"/api/projets/{q}/modeles/{mq.Id}/diagrammes/{d.Id}"), HttpStatusCode.NotFound);
    }
}
