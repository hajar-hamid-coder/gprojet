using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Conception;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Gprojet.Backend.Repositories.Generation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Conception des écrans sur pg-test (P14-T05). D1 → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur, a3 hors équipe), S2 (chefS2 ; b1).
/// Numérotation ECR continue, héritage des contraintes (obligatoire hérité, relâchement 422), ordre des champs dense, création depuis une entité
/// (ordre du modèle, idempotente), cohérence de projet (attribut d'un autre projet refusé), parcours, périmètre (404) et droits (403).
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class EcransApiTests(PgTestFixture pg) : IAsyncLifetime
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
        string[] agents = ["dir", "chefV", "chefS", "chefS2", "a1", "a2", "a3", "b1"];
        foreach (var k in agents.Concat(["D1", "V1", "S1", "S2"]))
        {
            _ids[k] = Guid.CreateVersion7();
        }

        var entites = new (string Cle, string Niveau, string? Parent, string Chemin, string Chef)[]
        {
            ("D1", "DIRECTION", null, Chemin("D1"), "dir"),
            ("V1", "DIVISION", "D1", Chemin("D1", "V1"), "chefV"),
            ("S1", "SERVICE", "V1", Chemin("D1", "V1", "S1"), "chefS"),
            ("S2", "SERVICE", "V1", Chemin("D1", "V1", "S2"), "chefS2"),
        };
        var sql = string.Concat(entites.Select(e =>
            $"INSERT INTO org.entite_organisationnelle (id, code, libelle, niveau, parent_id, chemin) VALUES ('{Id(e.Cle)}', '{e.Cle}{_sfx}', 'E {e.Cle}', '{e.Niveau}', {(e.Parent is null ? "NULL" : $"'{Id(e.Parent)}'")}, '{e.Chemin}');\n"));
        var rattachement = entites.ToDictionary(e => e.Chef, e => e.Cle);
        foreach (var a in new[] { "a1", "a2", "a3" })
        {
            rattachement[a] = "S1";
        }

        rattachement["b1"] = "S2";
        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}');\n"));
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

    private async Task<Guid> ProjetAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet écrans", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        return p;
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static string Ecr(Guid p, string suite = "") => $"/api/projets/{p}/conception/ecrans{suite}";

    private static async Task<T> LireAsync<T>(HttpResponseMessage r, HttpStatusCode attendu = HttpStatusCode.OK)
    {
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task Attendre(Task<HttpResponseMessage> appel, HttpStatusCode attendu)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
    }

    private static async Task<FicheEcranDto> EcranAsync(HttpClient c, Guid p, string nom = "Écran", Guid? entiteId = null, string? module = null) =>
        await LireAsync<FicheEcranDto>(await c.PostAsJsonAsync(Ecr(p), new SaisieEcranDto(nom, ModuleFonctionnel: module, EntiteId: entiteId)), HttpStatusCode.Created);

    /// <summary>Modèle du projet : une entité « personne » dont les attributs ont un ordre du modèle différent de l'ordre alphabétique : z(2, obligatoire), a(3), m(4, texte long).</summary>
    private sealed record Modele(Guid Entite, AttributDto Z, AttributDto A, AttributDto M, AttributDto Id);

    private static async Task<Modele> ModeleAsync(HttpClient c, Guid p)
    {
        var racine = $"/api/projets/{p}/modeles";
        var m = await LireAsync<ModeleDto>(await c.PostAsJsonAsync(racine, new SaisieModeleDto("Modèle", "Acme.Domaine")), HttpStatusCode.Created);
        var mod = await LireAsync<ModuleDto>(await c.PostAsJsonAsync($"{racine}/{m.Id}/modules", new SaisieModuleDto("REF", "Réf", "ref", "Acme.Domaine.Ref")), HttpStatusCode.Created);
        var e = await LireAsync<EntiteDto>(await c.PostAsJsonAsync($"{racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, "personne", "personne", "personnes")), HttpStatusCode.Created);
        Task<HttpResponseMessage> Attr(SaisieAttributDto a) => c.PostAsJsonAsync($"{racine}/{m.Id}/entites/{e.Id}/attributs", a);
        var id = await LireAsync<AttributDto>(await Attr(new("id", "id", TypeLogiqueDto.Uuid, EstIdentifiant: true, EstObligatoire: true, Ordre: 1)), HttpStatusCode.Created);
        var z = await LireAsync<AttributDto>(await Attr(new("Zone z", "z", TypeLogiqueDto.Texte, Longueur: 40, EstObligatoire: true, Ordre: 2)), HttpStatusCode.Created);
        var a = await LireAsync<AttributDto>(await Attr(new("Age", "a", TypeLogiqueDto.Entier, Ordre: 3)), HttpStatusCode.Created);
        var texte = await LireAsync<AttributDto>(await Attr(new("Mémo", "m", TypeLogiqueDto.TexteLong, Ordre: 4)), HttpStatusCode.Created);
        return new Modele(e.Id, z, a, texte, id);
    }

    private static SaisieChampEcranDto Champ(string nom, Guid? attribut = null, bool? obligatoire = null) => new(nom, nom, attribut, EstObligatoire: obligatoire);

    [Fact]
    public async Task Numerotation_ECR_continue_crud_filtre_droits_et_perimetre()
    {
        await using var f = Fabrique();
        var p1 = await ProjetAsync(f);
        var p2 = await ProjetAsync(f);
        var chef = Client(f, "chefS");

        var a = await EcranAsync(chef, p1, "Accueil", module: "Portail");
        var b = await EcranAsync(chef, p1, "Liste des dossiers", module: "Dossiers");
        var c = await EcranAsync(chef, p1, "Détail du dossier", module: "Dossiers");
        new[] { a.Ecran.Numero, b.Ecran.Numero, c.Ecran.Numero }.Should().Equal(1, 2, 3);
        c.Ecran.Code.Should().Be("ECR-003");
        (await EcranAsync(chef, p2)).Ecran.Numero.Should().Be(1, "numérotation propre à chaque projet");
        var paralleles = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => EcranAsync(chef, p2, $"Parallèle {i}")));
        paralleles.Select(e => e.Ecran.Numero).Order().Should().Equal(Enumerable.Range(2, 6));

        // Une suppression ne libère pas le numéro (pas de doublon) : le suivant est 4.
        await Attendre(chef.DeleteAsync(Ecr(p1, $"/{c.Ecran.Id}")), HttpStatusCode.NoContent);
        (await EcranAsync(chef, p1, "Quatrième")).Ecran.Numero.Should().Be(4);

        // Inventaire : filtres et pagination.
        var tous = await chef.GetFromJsonAsync<PageDto<EcranDto>>(Ecr(p1));
        tous!.Elements.Select(e => e.Numero).Should().Equal(1, 2, 4);
        (await chef.GetFromJsonAsync<PageDto<EcranDto>>(Ecr(p1, "?module=Dossiers")))!.Elements.Should().ContainSingle(e => e.Numero == 2);
        (await chef.GetFromJsonAsync<PageDto<EcranDto>>(Ecr(p1, "?q=accu")))!.Elements.Should().ContainSingle(e => e.Numero == 1);
        (await chef.GetFromJsonAsync<PageDto<EcranDto>>(Ecr(p1, "?taille=1&page=2")))!.Elements.Should().ContainSingle(e => e.Numero == 2);

        // Modification.
        var modif = await LireAsync<FicheEcranDto>(await chef.PutAsJsonAsync(Ecr(p1, $"/{a.Ecran.Id}"),
            new SaisieEcranDto("Accueil V2", TypeDeEcran.TableauDeBord, StatutDeEcran.AValider, "Portail", "Page d'accueil")));
        (modif.Ecran.Nom, modif.Ecran.TypeEcran, modif.Ecran.Statut).Should().Be(("Accueil V2", TypeDeEcran.TableauDeBord, StatutDeEcran.AValider));
        await Attendre(chef.PostAsJsonAsync(Ecr(p1), new SaisieEcranDto("")), HttpStatusCode.BadRequest);

        // Droits : l'observateur lit mais n'écrit pas (403) ; un agent hors équipe du service voit (périmètre) selon le projet ; un autre service : 404.
        var observateur = Client(f, "a2");
        await Attendre(observateur.GetAsync(Ecr(p1)), HttpStatusCode.OK);
        await Attendre(observateur.PostAsJsonAsync(Ecr(p1), new SaisieEcranDto("Interdit")), HttpStatusCode.Forbidden);
        await Attendre(observateur.DeleteAsync(Ecr(p1, $"/{a.Ecran.Id}")), HttpStatusCode.Forbidden);
        var autreService = Client(f, "b1");
        await Attendre(autreService.GetAsync(Ecr(p1)), HttpStatusCode.NotFound);
        await Attendre(autreService.PostAsJsonAsync(Ecr(p1), new SaisieEcranDto("Fuite")), HttpStatusCode.NotFound);

        // Un écran d'un autre projet est introuvable par l'identifiant de ce projet.
        await Attendre(chef.GetAsync(Ecr(p2, $"/{a.Ecran.Id}")), HttpStatusCode.NotFound);
        await Attendre(chef.GetAsync(Ecr(p1, $"/{Guid.CreateVersion7()}")), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Champ_lie_a_un_attribut_obligatoire_herite_la_contrainte_et_ne_peut_pas_la_relacher()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var m = await ModeleAsync(chef, p);
        var ecran = (await EcranAsync(chef, p, "Fiche", m.Entite)).Ecran;

        // Hérité : obligatoire absent => obligatoire, avec longueur et composant par défaut de l'attribut.
        var fiche = await LireAsync<FicheEcranDto>(await chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("z", m.Z.Id)));
        var z = fiche.Champs.Single();
        z.EstObligatoire.Should().BeTrue();
        (z.Contraintes.Obligatoire, z.Contraintes.ObligatoireHerite, z.Contraintes.LongueurMax, z.Contraintes.ComposantParDefaut).Should().Be((true, true, 40, TypeDeChamp.Texte));

        // Relâcher (facultatif explicite) : 422. Plus strict que l'attribut : accepté.
        await Attendre(chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("z2", m.Z.Id, obligatoire: false)), HttpStatusCode.UnprocessableEntity);
        var fiche2 = await LireAsync<FicheEcranDto>(await chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("a", m.A.Id, obligatoire: true)));
        var age = fiche2.Champs.Single(x => x.NomTechnique == "a");
        (age.EstObligatoire, age.Contraintes.ObligatoireHerite, age.TypeChamp).Should().Be((true, false, TypeDeChamp.Nombre));
        var memo = (await LireAsync<FicheEcranDto>(await chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("m", m.M.Id)))).Champs.Single(x => x.NomTechnique == "m");
        (memo.EstObligatoire, memo.TypeChamp).Should().Be((false, TypeDeChamp.ZoneTexte));

        // Modification : relâcher le champ hérité est refusé aussi.
        await Attendre(chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/{z.Id}"), Champ("z", m.Z.Id, obligatoire: false)), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/{z.Id}"), Champ("z", m.Z.Id, obligatoire: true)), HttpStatusCode.OK);

        // Champ libre : aucun héritage, facultatif par défaut ; nom technique unique sur l'écran (409).
        var libre = (await LireAsync<FicheEcranDto>(await chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("libre")))).Champs.Single(x => x.NomTechnique == "libre");
        (libre.EstObligatoire, libre.Contraintes.ObligatoireHerite, libre.Contraintes.LongueurMax).Should().Be((false, false, null));
        await Attendre(chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("libre")), HttpStatusCode.Conflict);

        // Observateur : lecture seulement.
        await Attendre(Client(f, "a2").PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("x")), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Champ_lie_a_un_attribut_d_un_autre_projet_est_refuse()
    {
        await using var f = Fabrique();
        var p1 = await ProjetAsync(f);
        var p2 = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var m1 = await ModeleAsync(chef, p1);
        var m2 = await ModeleAsync(chef, p2);
        var ecran = (await EcranAsync(chef, p1, "Fiche", m1.Entite)).Ecran;

        await Attendre(chef.PostAsJsonAsync(Ecr(p1, $"/{ecran.Id}/champs"), Champ("x", m2.Z.Id)), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PostAsJsonAsync(Ecr(p1, $"/{ecran.Id}/champs"), Champ("x", Guid.CreateVersion7())), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PostAsJsonAsync(Ecr(p1), new SaisieEcranDto("Autre", EntiteId: m2.Entite)), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PostAsync(Ecr(p1, $"/{ecran.Id}/champs/depuis-entite/{m2.Entite}"), null), HttpStatusCode.UnprocessableEntity);
        (await LireAsync<FicheEcranDto>(await chef.GetAsync(Ecr(p1, $"/{ecran.Id}")))).Champs.Should().BeEmpty();
    }

    [Fact]
    public async Task Ordre_des_champs_dense_apres_reordonnancement_suppression_et_concurrence()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var ecran = (await EcranAsync(chef, p)).Ecran;
        FicheEcranDto fiche = null!;
        foreach (var n in new[] { "c1", "c2", "c3", "c4" })
        {
            fiche = await LireAsync<FicheEcranDto>(await chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ(n)));
        }

        fiche.Champs.Select(c => c.Ordre).Should().Equal(1, 2, 3, 4);
        var par = fiche.Champs.ToDictionary(c => c.NomTechnique, c => c.Id);

        fiche = await LireAsync<FicheEcranDto>(await chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/ordre"), new ReordonnerChampsDto([par["c4"], par["c2"], par["c1"], par["c3"]])));
        fiche.Champs.Select(c => c.NomTechnique).Should().Equal("c4", "c2", "c1", "c3");
        fiche.Champs.Select(c => c.Ordre).Should().Equal(1, 2, 3, 4);

        // Ordre incomplet, doublon ou inconnu : 422 et rien ne change.
        await Attendre(chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/ordre"), new ReordonnerChampsDto([par["c1"], par["c2"]])), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/ordre"), new ReordonnerChampsDto([par["c1"], par["c1"], par["c2"], par["c3"]])), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/ordre"), new ReordonnerChampsDto([par["c1"], par["c2"], par["c3"], Guid.CreateVersion7()])), HttpStatusCode.UnprocessableEntity);
        await Attendre(Client(f, "a2").PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/ordre"), new ReordonnerChampsDto([par["c1"], par["c2"], par["c3"], par["c4"]])), HttpStatusCode.Forbidden);

        // Suppression au milieu : ordre toujours 1..n sans trou.
        fiche = await LireAsync<FicheEcranDto>(await chef.DeleteAsync(Ecr(p, $"/{ecran.Id}/champs/{par["c2"]}")));
        fiche.Champs.Select(c => c.NomTechnique).Should().Equal("c4", "c1", "c3");
        fiche.Champs.Select(c => c.Ordre).Should().Equal(1, 2, 3);
        (await ScalarAsync($"SELECT string_agg(ordre::text, ',' ORDER BY ordre) FROM conception.champ_ecran WHERE ecran_id = '{ecran.Id}' AND NOT est_supprime")).Should().Be("1,2,3");

        // Ajouts concurrents : ordre dense, sans doublon.
        await Task.WhenAll(Enumerable.Range(0, 6).Select(async i =>
            (await chef.PostAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs"), Champ("p" + i))).EnsureSuccessStatusCode()));
        (await ScalarAsync($"SELECT string_agg(ordre::text, ',' ORDER BY ordre) FROM conception.champ_ecran WHERE ecran_id = '{ecran.Id}' AND NOT est_supprime")).Should().Be("1,2,3,4,5,6,7,8,9");
    }

    [Fact]
    public async Task Creation_des_champs_depuis_l_entite_suit_l_ordre_du_modele_et_est_idempotente()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var m = await ModeleAsync(chef, p);
        var ecran = (await EcranAsync(chef, p, "Fiche", m.Entite)).Ecran;

        var fiche = await LireAsync<FicheEcranDto>(await chef.PostAsync(Ecr(p, $"/{ecran.Id}/champs/depuis-entite/{m.Entite}"), null));
        // Ordre du modèle (z, a, m ; pas l'identifiant), pas l'ordre alphabétique (a, m, z).
        fiche.Champs.Select(c => c.NomTechnique).Should().Equal("z", "a", "m");
        fiche.Champs.Select(c => c.Ordre).Should().Equal(1, 2, 3);
        fiche.Champs.Select(c => c.EstObligatoire).Should().Equal(true, false, false);
        fiche.Champs.Select(c => c.TypeChamp).Should().Equal(TypeDeChamp.Texte, TypeDeChamp.Nombre, TypeDeChamp.ZoneTexte);
        fiche.Champs[0].Contraintes.Should().Match<ContraintesChampDto>(k => k.ObligatoireHerite && k.LongueurMax == 40);

        var encore = await LireAsync<FicheEcranDto>(await chef.PostAsync(Ecr(p, $"/{ecran.Id}/champs/depuis-entite/{m.Entite}"), null));
        encore.Champs.Select(c => c.Id).Should().Equal(fiche.Champs.Select(c => c.Id), "l'opération est idempotente");
    }

    [Fact]
    public async Task Parcours_arborescence_et_cible_dans_le_meme_projet()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var p2 = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var liste = (await EcranAsync(chef, p, "Liste", module: "Dossiers")).Ecran;
        var detail = (await EcranAsync(chef, p, "Détail", module: "Dossiers")).Ecran;
        var accueil = (await EcranAsync(chef, p, "Accueil")).Ecran;
        var etranger = (await EcranAsync(chef, p2, "Ailleurs")).Ecran;

        var fiche = await LireAsync<FicheEcranDto>(await chef.PostAsJsonAsync(Ecr(p, $"/{liste.Id}/actions"),
            new SaisieActionEcranDto("Ouvrir", TypeDeAction.Naviguer, EcranCibleId: detail.Id)));
        fiche.Actions.Single().Ordre.Should().Be(1);
        await Attendre(chef.PostAsJsonAsync(Ecr(p, $"/{liste.Id}/actions"), new SaisieActionEcranDto("Fuite", TypeDeAction.Naviguer, EcranCibleId: etranger.Id)), HttpStatusCode.UnprocessableEntity);
        await Attendre(chef.PostAsJsonAsync(Ecr(p, $"/{liste.Id}/actions"), new SaisieActionEcranDto("", TypeDeAction.Creer)), HttpStatusCode.BadRequest);
        await Attendre(Client(f, "a2").PostAsJsonAsync(Ecr(p, $"/{liste.Id}/actions"), new SaisieActionEcranDto("X", TypeDeAction.Creer)), HttpStatusCode.Forbidden);
        await chef.PostAsJsonAsync(Ecr(p, $"/{accueil.Id}/actions"), new SaisieActionEcranDto("Aller aux dossiers", TypeDeAction.Naviguer, EcranCibleId: liste.Id));
        // Parcours en boucle (détail -> liste) : permis, un parcours n'est pas une arborescence.
        await chef.PostAsJsonAsync(Ecr(p, $"/{detail.Id}/actions"), new SaisieActionEcranDto("Retour", TypeDeAction.Naviguer, EcranCibleId: liste.Id));

        var arbo = (await chef.GetFromJsonAsync<ArborescenceEcransDto>(Ecr(p, "/arborescence")))!;
        arbo.Modules.Select(x => x.Module).Should().Equal("Dossiers", null);
        var dossiers = arbo.Modules[0].Ecrans;
        dossiers.Select(e => e.Nom).Should().Equal("Liste", "Détail");
        dossiers[0].Liens.Should().ContainSingle(l => l.EcranCibleId == detail.Id && l.Libelle == "Ouvrir");
        arbo.Modules[1].Ecrans.Single().Liens.Should().ContainSingle(l => l.EcranCibleId == liste.Id);
        await Attendre(Client(f, "b1").GetAsync(Ecr(p, "/arborescence")), HttpStatusCode.NotFound);

        // Suppression d'un écran : les parcours qui y menaient perdent leur cible ; la fiche reste cohérente.
        await Attendre(chef.DeleteAsync(Ecr(p, $"/{detail.Id}")), HttpStatusCode.NoContent);
        var apres = await LireAsync<FicheEcranDto>(await chef.GetAsync(Ecr(p, $"/{liste.Id}")));
        apres.Actions.Single().EcranCibleId.Should().BeNull();

        // Modification et suppression d'une action ; ordre dense.
        var actionId = apres.Actions.Single().Id;
        var modif = await LireAsync<FicheEcranDto>(await chef.PutAsJsonAsync(Ecr(p, $"/{liste.Id}/actions/{actionId}"),
            new SaisieActionEcranDto("Créer", TypeDeAction.Creer, "POST /api/dossiers", "Dossier créé")));
        modif.Actions.Single().Should().Match<ActionEcranDto>(a => a.TypeAction == TypeDeAction.Creer && a.EndpointApi == "POST /api/dossiers");
        (await LireAsync<FicheEcranDto>(await chef.DeleteAsync(Ecr(p, $"/{liste.Id}/actions/{actionId}")))).Actions.Should().BeEmpty();
    }

    [Fact]
    public async Task Le_generateur_lit_les_fiches_dans_l_ordre_avec_l_attribut_lie()
    {
        await using var f = Fabrique();
        var p = await ProjetAsync(f);
        var chef = Client(f, "chefS");
        var m = await ModeleAsync(chef, p);
        var ecran = (await EcranAsync(chef, p, "Fiche", m.Entite)).Ecran;
        await EcranAsync(chef, p, "Sans entité");
        var fiche = await LireAsync<FicheEcranDto>(await chef.PostAsync(Ecr(p, $"/{ecran.Id}/champs/depuis-entite/{m.Entite}"), null));
        var par = fiche.Champs.ToDictionary(c => c.NomTechnique, c => c.Id);
        await chef.PutAsJsonAsync(Ecr(p, $"/{ecran.Id}/champs/ordre"), new ReordonnerChampsDto([par["m"], par["z"], par["a"]]));

        using var scope = f.Services.CreateScope();
        var fiches = await scope.ServiceProvider.GetRequiredService<IGenerationRepository>().ListerEcransAsync(p);
        var lue = fiches.Should().ContainSingle("seuls les écrans liés à une entité alimentent le générateur").Subject;
        lue.EntiteId.Should().Be(m.Entite);
        lue.Champs.Select(c => c.NomTechnique).Should().Equal("m", "z", "a");
        lue.Champs.Should().OnlyContain(c => c.Attribut != null);
    }
}
