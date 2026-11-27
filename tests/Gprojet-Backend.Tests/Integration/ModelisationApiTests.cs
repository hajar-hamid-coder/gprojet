using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FluentAssertions;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Infrastructure.Authentification;
using Gprojet.Backend.Infrastructure.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Tests.Unitaires.Entites;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// API du métamodèle sur pg-test (P10-T01) : chaque ressource (créer / lire / modifier / supprimer) et chaque règle de validation
/// (cas valides et invalides), droits, statut de modèle et périmètre. D1 → V1 (chefV) → S1 (chefS ; a1 membre, a2 observateur) ;
/// D2 (dir2) est un autre périmètre. P est affecté à V1 puis S1 ; Q appartient à dir2.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class ModelisationApiTests(PgTestFixture pg) : IAsyncLifetime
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
        string[] agents = ["dir", "chefV", "chefS", "a1", "a2", "dir2"];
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
        rattachement["a1"] = "S1";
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

    /// <summary>Contexte d'un test : fabrique, projet P en cours, clients et racine des URL du modèle.</summary>
    private sealed record Ctx(WebApplicationFactory<Program> F, Guid P, HttpClient Chef, HttpClient Observateur, string Racine);

    private async Task<Ctx> ContexteAsync(WebApplicationFactory<Program> f)
    {
        var r = await Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet modèle", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var p = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        foreach (var (agent, role) in new[] { ("a1", RoleDeProjet.Membre), ("a2", RoleDeProjet.Observateur) })
        {
            (await Client(f, "chefS").PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id(agent), role))).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        return new Ctx(f, p, Client(f, "chefS"), Client(f, "a2"), $"/api/projets/{p}/modeles");
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var r = await Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible)));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var aff = (await r.Content.ReadFromJsonAsync<AffectationDto>())!;
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<T> CreerAsync<T>(HttpClient c, string url, object dto)
    {
        var r = await c.PostAsJsonAsync(url, dto);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<T> ModifierAsync<T>(HttpClient c, string url, object dto)
    {
        var r = await c.PutAsJsonAsync(url, dto);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<List<T>> ListerAsync<T>(HttpClient c, string url) => (await c.GetFromJsonAsync<List<T>>(url))!;

    private static async Task Attendre(Task<HttpResponseMessage> appel, HttpStatusCode attendu)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
    }

    private static Task<ModeleDto> NouveauModeleAsync(Ctx c, string nom = "Modèle") =>
        CreerAsync<ModeleDto>(c.Chef, c.Racine, new SaisieModeleDto(nom, "Acme.Domaine"));

    private static Task<ModuleDto> NouveauModuleAsync(Ctx c, ModeleDto m, string code = "ref") =>
        CreerAsync<ModuleDto>(c.Chef, $"{c.Racine}/{m.Id}/modules", new SaisieModuleDto(code.ToUpperInvariant(), "Module " + code, code, "Acme.Domaine." + code));

    private static Task<EntiteDto> NouvelleEntiteAsync(Ctx c, ModeleDto m, ModuleDto mod, string nom, Guid? parent = null) =>
        CreerAsync<EntiteDto>(c.Chef, $"{c.Racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, nom, nom, nom + "s", EntiteParentId: parent));

    private static Task<AttributDto> NouvelAttributAsync(Ctx c, ModeleDto m, EntiteDto e, string nom, TypeLogiqueDto type = TypeLogiqueDto.Texte) =>
        CreerAsync<AttributDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{e.Id}/attributs", new SaisieAttributDto(nom, nom, type));

    [Fact]
    public async Task Modeles_versions_creer_lire_modifier_supprimer()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var v1 = await NouveauModeleAsync(c, "Premier");
        var v2 = await NouveauModeleAsync(c, "Second");
        v1.NumeroVersion.Should().Be(1);
        v2.NumeroVersion.Should().Be(2);
        v1.Statut.Should().Be(StatutModeleDto.Brouillon);
        (await ListerAsync<ModeleDto>(c.Chef, c.Racine)).Select(m => m.NumeroVersion).Should().Equal(1, 2);
        (await c.Chef.GetFromJsonAsync<ModeleDto>($"{c.Racine}/{v2.Id}"))!.Nom.Should().Be("Second");

        var modifie = await ModifierAsync<ModeleDto>(c.Chef, $"{c.Racine}/{v1.Id}", new SaisieModeleDto("Renommé", "Acme.Autre", "desc", v1.Version));
        modifie.Nom.Should().Be("Renommé");
        modifie.NumeroVersion.Should().Be(1);
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Racine}/{v1.Id}", new SaisieModeleDto("Périmé", "Acme.Autre", null, v1.Version)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(c.Racine, new SaisieModeleDto("", "Acme")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(c.Racine, new SaisieModeleDto("X", "1 invalide")), HttpStatusCode.BadRequest);

        await Attendre(c.Chef.DeleteAsync($"{c.Racine}/{v2.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{v2.Id}"), HttpStatusCode.NotFound);
        (await NouveauModeleAsync(c, "Reprise")).NumeroVersion.Should().Be(2, "la version supprimée est libérée");

        // Audit : créateur renseigné et ligne d'historique de création.
        (await ScalarAsync($"SELECT cree_par FROM modelisation.modele_domaine WHERE id = '{v1.Id}'")).Should().Be(Id("chefS").ToString());
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE type_cible = 'modele_domaine' AND cible_id = '{v1.Id}'")).Should().NotBe("0");
    }

    [Fact]
    public async Task Modules_creer_lire_modifier_supprimer_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var url = $"{c.Racine}/{m.Id}/modules";
        var mod = await NouveauModuleAsync(c, m, "org");
        (await ListerAsync<ModuleDto>(c.Chef, url)).Should().ContainSingle(x => x.Id == mod.Id);
        (await c.Chef.GetFromJsonAsync<ModuleDto>($"{url}/{mod.Id}"))!.SchemaBd.Should().Be("org");

        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieModuleDto("ORG", "Doublon", "autre", "A.B")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieModuleDto("X", "X", "Pas-Snake", "A.B")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieModuleDto("X", "X", "Majuscule", "A.B")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieModuleDto("X", "X", "ok", "A..B")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieModuleDto("X", "X", "ok", "A.B", Ordre: 0)), HttpStatusCode.BadRequest);

        var modifie = await ModifierAsync<ModuleDto>(c.Chef, $"{url}/{mod.Id}", new SaisieModuleDto("ORG", "Organisation", "org2", "Acme.Org", 2, mod.Version));
        (modifie.Nom, modifie.SchemaBd, modifie.Ordre).Should().Be(("Organisation", "org2", (short)2));
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{mod.Id}", new SaisieModuleDto("ORG", "Périmé", "org2", "Acme.Org", 2, mod.Version)), HttpStatusCode.Conflict);

        // Un module non vide ne se supprime pas ; un modèle non vide non plus.
        await NouvelleEntiteAsync(c, m, modifie, "client");
        await Attendre(c.Chef.DeleteAsync($"{url}/{mod.Id}"), HttpStatusCode.Conflict);
        await Attendre(c.Chef.DeleteAsync($"{c.Racine}/{m.Id}"), HttpStatusCode.Conflict);
        var vide = await NouveauModuleAsync(c, m, "vide");
        await Attendre(c.Chef.DeleteAsync($"{url}/{vide.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.GetAsync($"{url}/{vide.Id}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Enumerations_et_valeurs_creer_lire_modifier_supprimer_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var autre = await NouveauModeleAsync(c, "Autre");
        var mod = await NouveauModuleAsync(c, m);
        var modAutre = await NouveauModuleAsync(c, autre);
        var url = $"{c.Racine}/{m.Id}/enumerations";

        var statut = await CreerAsync<EnumerationDto>(c.Chef, url, new SaisieEnumerationDto(mod.Id, "Statut", "statut"));
        var niveau = await CreerAsync<EnumerationDto>(c.Chef, url, new SaisieEnumerationDto(mod.Id, "Niveau", "niveau", StockageEnumerationDto.Entier));
        (await ListerAsync<EnumerationDto>(c.Chef, url)).Select(e => e.NomTechnique).Should().Equal("niveau", "statut");
        (await ListerAsync<EnumerationDto>(c.Chef, $"{url}?moduleId={Guid.NewGuid()}")).Should().BeEmpty();
        (await c.Chef.GetFromJsonAsync<EnumerationDto>($"{url}/{statut.Id}"))!.Valeurs.Should().BeEmpty();

        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEnumerationDto(mod.Id, "Dup", "statut")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEnumerationDto(mod.Id, "Mauvais", "Mauvais-Nom")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEnumerationDto(modAutre.Id, "Ailleurs", "ailleurs")), HttpStatusCode.UnprocessableEntity);

        // Valeurs TEXTE : pas de valeur entière ; ENTIER : valeur obligatoire et distincte.
        var actif = await CreerAsync<ValeurEnumerationDto>(c.Chef, $"{url}/{statut.Id}/valeurs", new SaisieValeurEnumerationDto("ACTIF", "Actif"));
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{statut.Id}/valeurs", new SaisieValeurEnumerationDto("ACTIF", "Doublon")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{statut.Id}/valeurs", new SaisieValeurEnumerationDto("X", "X", 3)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{statut.Id}/valeurs", new SaisieValeurEnumerationDto("", "Vide")), HttpStatusCode.BadRequest);
        await CreerAsync<ValeurEnumerationDto>(c.Chef, $"{url}/{niveau.Id}/valeurs", new SaisieValeurEnumerationDto("BAS", "Bas", 1));
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{niveau.Id}/valeurs", new SaisieValeurEnumerationDto("HAUT", "Haut")), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{niveau.Id}/valeurs", new SaisieValeurEnumerationDto("HAUT", "Haut", 1)), HttpStatusCode.Conflict);

        var modifiee = await ModifierAsync<ValeurEnumerationDto>(c.Chef, $"{url}/{statut.Id}/valeurs/{actif.Id}", new SaisieValeurEnumerationDto("ACTIF", "Actif !", Version: actif.Version));
        modifiee.Libelle.Should().Be("Actif !");
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{statut.Id}/valeurs/{actif.Id}", new SaisieValeurEnumerationDto("ACTIF", "Périmé", Version: actif.Version)), HttpStatusCode.Conflict);
        (await c.Chef.GetFromJsonAsync<EnumerationDto>($"{url}/{statut.Id}"))!.Valeurs.Should().ContainSingle(v => v.Libelle == "Actif !");

        // Changer le stockage d'une énumération dont les valeurs ne suivent pas : refusé.
        var courante = (await c.Chef.GetFromJsonAsync<EnumerationDto>($"{url}/{niveau.Id}"))!;
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{niveau.Id}", new SaisieEnumerationDto(mod.Id, "Niveau", "niveau", StockageEnumerationDto.Texte, Version: courante.Version)), HttpStatusCode.UnprocessableEntity);
        var renommee = await ModifierAsync<EnumerationDto>(c.Chef, $"{url}/{statut.Id}", new SaisieEnumerationDto(mod.Id, "Statut 2", "statut", Version: statut.Version));
        renommee.Nom.Should().Be("Statut 2");

        // Utilisée par un attribut : non supprimable ; sinon supprimable avec ses valeurs.
        var e = await NouvelleEntiteAsync(c, m, mod, "dossier");
        await CreerAsync<AttributDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{e.Id}/attributs", new SaisieAttributDto("Statut", "statut", TypeLogiqueDto.Enum, EnumerationId: statut.Id));
        await Attendre(c.Chef.DeleteAsync($"{url}/{statut.Id}"), HttpStatusCode.Conflict);
        await Attendre(c.Chef.DeleteAsync($"{url}/{statut.Id}/valeurs/{actif.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.DeleteAsync($"{url}/{niveau.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.GetAsync($"{url}/{niveau.Id}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Entites_creer_lire_modifier_supprimer_heritage_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var autre = await NouveauModeleAsync(c, "Autre");
        var mod = await NouveauModuleAsync(c, m);
        var modAutre = await NouveauModuleAsync(c, autre);
        var url = $"{c.Racine}/{m.Id}/entites";

        var racine = await NouvelleEntiteAsync(c, m, mod, "personne");
        var fille = await NouvelleEntiteAsync(c, m, mod, "agent", racine.Id);
        var petite = await NouvelleEntiteAsync(c, m, mod, "stagiaire", fille.Id);
        var etrangere = await NouvelleEntiteAsync(c, autre, modAutre, "ailleurs");
        (await ListerAsync<EntiteDto>(c.Chef, url)).Should().HaveCount(3);
        (await ListerAsync<EntiteDto>(c.Chef, $"{url}?moduleId={mod.Id}")).Should().HaveCount(3);
        (await c.Chef.GetFromJsonAsync<EntiteDto>($"{url}/{fille.Id}"))!.EntiteParentId.Should().Be(racine.Id);

        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "Doublon", "personne", "Doublons")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "Mauvais", "Mauvais", "Mauvais")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "Sans pluriel", "sp", "")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEntiteDto(modAutre.Id, "Mauvais module", "mm", "mms")), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "Parent étranger", "pe", "pes", EntiteParentId: etrangere.Id)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "Libellé", "lib", "libs", AttributLibelleId: Guid.NewGuid())), HttpStatusCode.UnprocessableEntity);

        // Héritage : pas d'auto-héritage ni de cycle.
        SaisieEntiteDto Saisie(EntiteDto e, Guid? parent, Guid? libelle = null) =>
            new(e.ModuleId, e.Nom, e.NomTechnique, e.NomPluriel, EntiteParentId: parent, AttributLibelleId: libelle, Version: e.Version);
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{racine.Id}", Saisie(racine, racine.Id)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{racine.Id}", Saisie(racine, petite.Id)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{fille.Id}", Saisie(fille, etrangere.Id)), HttpStatusCode.UnprocessableEntity);

        // Libellé : doit être un attribut de l'entité.
        var attribut = await NouvelAttributAsync(c, m, racine, "nom");
        var autreAttr = await NouvelAttributAsync(c, m, fille, "matricule");
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{racine.Id}", Saisie(racine, null, autreAttr.Id)), HttpStatusCode.UnprocessableEntity);
        var avecLibelle = await ModifierAsync<EntiteDto>(c.Chef, $"{url}/{racine.Id}", Saisie(racine, null, attribut.Id));
        avecLibelle.AttributLibelleId.Should().Be(attribut.Id);
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{racine.Id}", Saisie(racine, null)), HttpStatusCode.Conflict); // version périmée

        // Suppression : refusée tant qu'elle est parent ; sinon en cascade (attributs).
        await Attendre(c.Chef.DeleteAsync($"{url}/{racine.Id}"), HttpStatusCode.Conflict);
        await Attendre(c.Chef.DeleteAsync($"{url}/{petite.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.DeleteAsync($"{url}/{fille.Id}"), HttpStatusCode.NoContent);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.attribut WHERE id = '{autreAttr.Id}' AND NOT est_supprime")).Should().Be("0");
        await Attendre(c.Chef.GetAsync($"{url}/{fille.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.DeleteAsync($"{url}/{racine.Id}"), HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Attributs_entite_et_association_types_proprietaire_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var autre = await NouveauModeleAsync(c, "Autre");
        var mod = await NouveauModuleAsync(c, m);
        var modAutre = await NouveauModuleAsync(c, autre);
        var e = await NouvelleEntiteAsync(c, m, mod, "facture");
        var a = await CreerAsync<AssociationDto>(c.Chef, $"{c.Racine}/{m.Id}/associations", new SaisieAssociationDto("Facture ligne", "facture_ligne"));
        var enumEtrangere = await CreerAsync<EnumerationDto>(c.Chef, $"{c.Racine}/{autre.Id}/enumerations", new SaisieEnumerationDto(modAutre.Id, "E", "e"));
        var urlE = $"{c.Racine}/{m.Id}/entites/{e.Id}/attributs";
        var urlA = $"{c.Racine}/{m.Id}/associations/{a.Id}/attributs";

        var montant = await CreerAsync<AttributDto>(c.Chef, urlE, new SaisieAttributDto("Montant", "montant", TypeLogiqueDto.Decimal, PrecisionNum: 12, Echelle: 2, EstObligatoire: true));
        var libelle = await CreerAsync<AttributDto>(c.Chef, urlE, new SaisieAttributDto("Libellé", "libelle", TypeLogiqueDto.Texte, Longueur: 200));
        montant.EntiteId.Should().Be(e.Id);
        montant.AssociationId.Should().BeNull();
        var surAssociation = await CreerAsync<AttributDto>(c.Chef, urlA, new SaisieAttributDto("Quantité", "quantite", TypeLogiqueDto.Entier));
        surAssociation.AssociationId.Should().Be(a.Id);
        surAssociation.EntiteId.Should().BeNull();
        (await ListerAsync<AttributDto>(c.Chef, urlE)).Select(x => x.NomTechnique).Should().BeEquivalentTo("montant", "libelle");
        (await ListerAsync<AttributDto>(c.Chef, urlA)).Should().ContainSingle();

        // Unicité chez le propriétaire seulement : le même nom existe sur l'association sans conflit.
        await Attendre(c.Chef.PostAsJsonAsync(urlE, new SaisieAttributDto("Montant 2", "montant", TypeLogiqueDto.Entier)), HttpStatusCode.Conflict);
        await CreerAsync<AttributDto>(c.Chef, urlA, new SaisieAttributDto("Montant", "montant", TypeLogiqueDto.Entier));

        // Validateurs : snake_case et cohérence des types.
        foreach (var invalide in new[]
        {
            new SaisieAttributDto("X", "Mauvais", TypeLogiqueDto.Texte),
            new SaisieAttributDto("X", "1abc", TypeLogiqueDto.Texte),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Entier, Longueur: 10),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Texte, Longueur: 0),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Decimal),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Decimal, PrecisionNum: 39),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Decimal, PrecisionNum: 5, Echelle: 6),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Texte, PrecisionNum: 5),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Enum),
            new SaisieAttributDto("X", "ok", TypeLogiqueDto.Texte, EnumerationId: Guid.NewGuid()),
        })
        {
            await Attendre(c.Chef.PostAsJsonAsync(urlE, invalide), HttpStatusCode.BadRequest);
        }

        // Règles de service : énumération hors modèle, regex invalide.
        await Attendre(c.Chef.PostAsJsonAsync(urlE, new SaisieAttributDto("E", "enum_etr", TypeLogiqueDto.Enum, EnumerationId: enumEtrangere.Id)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync(urlE, new SaisieAttributDto("R", "regex_ko", TypeLogiqueDto.Texte, RegexValidation: "([a-")), HttpStatusCode.UnprocessableEntity);
        await CreerAsync<AttributDto>(c.Chef, urlE, new SaisieAttributDto("R", "regex_ok", TypeLogiqueDto.Texte, RegexValidation: "^[A-Z]+$"));

        // Un attribut d'une autre entité est introuvable par la route de celle-ci.
        var autreEntite = await NouvelleEntiteAsync(c, m, mod, "devis");
        await Attendre(c.Chef.PutAsJsonAsync($"{c.Racine}/{m.Id}/entites/{autreEntite.Id}/attributs/{montant.Id}", new SaisieAttributDto("M", "montant", TypeLogiqueDto.Entier, Version: montant.Version)), HttpStatusCode.NotFound);
        await Attendre(c.Chef.DeleteAsync($"{urlA}/{montant.Id}"), HttpStatusCode.NotFound);

        var modifie = await ModifierAsync<AttributDto>(c.Chef, $"{urlE}/{libelle.Id}", new SaisieAttributDto("Libellé 2", "libelle", TypeLogiqueDto.Texte, Longueur: 300, Version: libelle.Version));
        modifie.Longueur.Should().Be(300);
        await Attendre(c.Chef.PutAsJsonAsync($"{urlE}/{libelle.Id}", new SaisieAttributDto("Périmé", "libelle", TypeLogiqueDto.Texte, Version: libelle.Version)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PutAsJsonAsync($"{urlE}/{libelle.Id}", new SaisieAttributDto("Dup", "montant", TypeLogiqueDto.Texte, Version: modifie.Version)), HttpStatusCode.Conflict);

        // Suppression : vide l'attribut libellé de l'entité et retire ses lignes d'index.
        var entiteCourante = (await c.Chef.GetFromJsonAsync<EntiteDto>($"{c.Racine}/{m.Id}/entites/{e.Id}"))!;
        await ModifierAsync<EntiteDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{e.Id}", new SaisieEntiteDto(mod.Id, e.Nom, e.NomTechnique, e.NomPluriel, AttributLibelleId: libelle.Id, Version: entiteCourante.Version));
        var index = await CreerAsync<IndexDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{e.Id}/index", new SaisieIndexDto("ix_facture_libelle"));
        await CreerAsync<IndexAttributDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{e.Id}/index/{index.Id}/attributs", new SaisieIndexAttributDto(libelle.Id));
        await Attendre(c.Chef.DeleteAsync($"{urlE}/{libelle.Id}"), HttpStatusCode.NoContent);
        (await c.Chef.GetFromJsonAsync<EntiteDto>($"{c.Racine}/{m.Id}/entites/{e.Id}"))!.AttributLibelleId.Should().BeNull();
        (await ListerAsync<IndexDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{e.Id}/index")).Single().Attributs.Should().BeEmpty();
        await Attendre(c.Chef.DeleteAsync($"{urlA}/{surAssociation.Id}"), HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Associations_et_pattes_reflexive_role_obligatoire_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var autre = await NouveauModeleAsync(c, "Autre");
        var mod = await NouveauModuleAsync(c, m);
        var modAutre = await NouveauModuleAsync(c, autre);
        var personne = await NouvelleEntiteAsync(c, m, mod, "personne");
        var service = await NouvelleEntiteAsync(c, m, mod, "service");
        var etrangere = await NouvelleEntiteAsync(c, autre, modAutre, "ailleurs");
        var url = $"{c.Racine}/{m.Id}/associations";

        var travaille = await CreerAsync<AssociationDto>(c.Chef, url, new SaisieAssociationDto("travaille dans", "travaille_dans", NatureAssociationDto.Association, RegleSuppressionDto.Cascade));
        (await ListerAsync<AssociationDto>(c.Chef, url)).Should().ContainSingle();
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieAssociationDto("Doublon", "travaille_dans")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieAssociationDto("Mauvais", "Mauvais Nom")), HttpStatusCode.BadRequest);

        // Binaire : pas de rôle exigé.
        var p1 = await CreerAsync<PatteDto>(c.Chef, $"{url}/{travaille.Id}/pattes", new SaisiePatteDto(personne.Id, 1, CardinaliteMaxDto.Un));
        var p2 = await CreerAsync<PatteDto>(c.Chef, $"{url}/{travaille.Id}/pattes", new SaisiePatteDto(service.Id, 0, CardinaliteMaxDto.N, Ordre: 2));
        (await c.Chef.GetFromJsonAsync<AssociationDto>($"{url}/{travaille.Id}"))!.Pattes.Should().HaveCount(2);

        // Validateurs de patte.
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{travaille.Id}/pattes", new SaisiePatteDto(service.Id, 2, CardinaliteMaxDto.N)), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{travaille.Id}/pattes", new SaisiePatteDto(service.Id, 0, CardinaliteMaxDto.N, Role: "Mauvais Rôle")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{travaille.Id}/pattes", new SaisiePatteDto(etrangere.Id, 0, CardinaliteMaxDto.N)), HttpStatusCode.UnprocessableEntity);

        // Réflexive : une entité sur deux pattes => rôle obligatoire sur chaque patte, distincts.
        var manage = await CreerAsync<AssociationDto>(c.Chef, url, new SaisieAssociationDto("encadre", "encadre"));
        var chef = await CreerAsync<PatteDto>(c.Chef, $"{url}/{manage.Id}/pattes", new SaisiePatteDto(personne.Id, 0, CardinaliteMaxDto.Un, Role: "chef"));
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{manage.Id}/pattes", new SaisiePatteDto(personne.Id, 0, CardinaliteMaxDto.N)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{manage.Id}/pattes", new SaisiePatteDto(personne.Id, 0, CardinaliteMaxDto.N, Role: "chef")), HttpStatusCode.UnprocessableEntity);
        var equipier = await CreerAsync<PatteDto>(c.Chef, $"{url}/{manage.Id}/pattes", new SaisiePatteDto(personne.Id, 0, CardinaliteMaxDto.N, Role: "equipier", Ordre: 2));
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{manage.Id}/pattes/{chef.Id}", new SaisiePatteDto(personne.Id, 0, CardinaliteMaxDto.Un, Role: null, Version: chef.Version)), HttpStatusCode.UnprocessableEntity);
        var renomme = await ModifierAsync<PatteDto>(c.Chef, $"{url}/{manage.Id}/pattes/{chef.Id}", new SaisiePatteDto(personne.Id, 1, CardinaliteMaxDto.Un, Role: "responsable", NomNavigation: "Responsable", Version: chef.Version));
        (renomme.Role, renomme.CardMin, renomme.NomNavigation).Should().Be(("responsable", (short)1, "Responsable"));
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{manage.Id}/pattes/{chef.Id}", new SaisiePatteDto(personne.Id, 1, CardinaliteMaxDto.Un, Role: "x", Version: chef.Version)), HttpStatusCode.Conflict);

        // Modifier association, supprimer patte puis association (cascade).
        var modifiee = await ModifierAsync<AssociationDto>(c.Chef, $"{url}/{manage.Id}", new SaisieAssociationDto("encadre 2", "encadre", NatureAssociationDto.Composition, RegleSuppressionDto.Cascade, "d", manage.Version));
        modifiee.Nature.Should().Be(NatureAssociationDto.Composition);
        await Attendre(c.Chef.DeleteAsync($"{url}/{manage.Id}/pattes/{equipier.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.DeleteAsync($"{url}/{manage.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.GetAsync($"{url}/{manage.Id}"), HttpStatusCode.NotFound);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.patte WHERE association_id = '{manage.Id}' AND NOT est_supprime")).Should().Be("0");
        await Attendre(c.Chef.DeleteAsync($"{url}/{travaille.Id}/pattes/{p2.Id}"), HttpStatusCode.NoContent);
        p1.EntiteId.Should().Be(personne.Id);
    }

    [Fact]
    public async Task Index_et_leurs_attributs_creer_modifier_supprimer_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var mod = await NouveauModuleAsync(c, m);
        var e = await NouvelleEntiteAsync(c, m, mod, "client");
        var autre = await NouvelleEntiteAsync(c, m, mod, "fournisseur");
        var nom = await NouvelAttributAsync(c, m, e, "nom");
        var email = await NouvelAttributAsync(c, m, e, "email");
        var etranger = await NouvelAttributAsync(c, m, autre, "raison");
        var url = $"{c.Racine}/{m.Id}/entites/{e.Id}/index";

        var index = await CreerAsync<IndexDto>(c.Chef, url, new SaisieIndexDto("ix_client_nom", true));
        (await ListerAsync<IndexDto>(c.Chef, url)).Should().ContainSingle(i => i.EstUnique);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieIndexDto("ix_client_nom")), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieIndexDto("Mauvais-Index")), HttpStatusCode.BadRequest);
        var modifie = await ModifierAsync<IndexDto>(c.Chef, $"{url}/{index.Id}", new SaisieIndexDto("ix_client_nom2", false, index.Version));
        (modifie.Nom, modifie.EstUnique).Should().Be(("ix_client_nom2", false));
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{index.Id}", new SaisieIndexDto("ix_perime", false, index.Version)), HttpStatusCode.Conflict);

        var l1 = await CreerAsync<IndexAttributDto>(c.Chef, $"{url}/{index.Id}/attributs", new SaisieIndexAttributDto(nom.Id));
        await CreerAsync<IndexAttributDto>(c.Chef, $"{url}/{index.Id}/attributs", new SaisieIndexAttributDto(email.Id, 2));
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{index.Id}/attributs", new SaisieIndexAttributDto(nom.Id, 3)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{index.Id}/attributs", new SaisieIndexAttributDto(etranger.Id, 3)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/{index.Id}/attributs", new SaisieIndexAttributDto(Guid.Empty)), HttpStatusCode.BadRequest);
        (await ListerAsync<IndexDto>(c.Chef, url)).Single().Attributs.Select(x => x.Ordre).Should().Equal(1, 2);

        var reordonne = await ModifierAsync<IndexAttributDto>(c.Chef, $"{url}/{index.Id}/attributs/{l1.Id}", new SaisieIndexAttributDto(nom.Id, 5, l1.Version));
        reordonne.Ordre.Should().Be(5);
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{index.Id}/attributs/{l1.Id}", new SaisieIndexAttributDto(nom.Id, 6, l1.Version)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.DeleteAsync($"{url}/{index.Id}/attributs/{l1.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.DeleteAsync($"{url}/{index.Id}"), HttpStatusCode.NoContent);
        (await ListerAsync<IndexDto>(c.Chef, url)).Should().BeEmpty();
        (await ScalarAsync($"SELECT count(*) FROM modelisation.index_attribut WHERE index_id = '{index.Id}' AND NOT est_supprime")).Should().Be("0");
    }

    [Fact]
    public async Task Methodes_et_parametres_creer_modifier_supprimer_et_regles()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var mod = await NouveauModuleAsync(c, m);
        var e = await NouvelleEntiteAsync(c, m, mod, "client");
        var url = $"{c.Racine}/{m.Id}/entites/{e.Id}/methodes";

        var calculer = await CreerAsync<MethodeDto>(c.Chef, url, new SaisieMethodeDto("CalculerSolde", "decimal", CoucheCible: CoucheCibleDto.Orchestration));
        (await ListerAsync<MethodeDto>(c.Chef, url)).Should().ContainSingle(x => x.CoucheCible == CoucheCibleDto.Orchestration);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieMethodeDto("1Invalide")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieMethodeDto("Avec espace")), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(url, new SaisieMethodeDto("Ok", "")), HttpStatusCode.BadRequest);
        var modifiee = await ModifierAsync<MethodeDto>(c.Chef, $"{url}/{calculer.Id}", new SaisieMethodeDto("CalculerSoldeNet", "decimal", EstAsync: false, Version: calculer.Version));
        (modifiee.Nom, modifiee.EstAsync).Should().Be(("CalculerSoldeNet", false));
        await Attendre(c.Chef.PutAsJsonAsync($"{url}/{calculer.Id}", new SaisieMethodeDto("Perime", Version: calculer.Version)), HttpStatusCode.Conflict);

        var pUrl = $"{url}/{calculer.Id}/parametres";
        var date = await CreerAsync<ParametreMethodeDto>(c.Chef, pUrl, new SaisieParametreMethodeDto("date", "DateOnly"));
        await Attendre(c.Chef.PostAsJsonAsync(pUrl, new SaisieParametreMethodeDto("date", "DateOnly", 2)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.PostAsJsonAsync(pUrl, new SaisieParametreMethodeDto("mauvais nom", "int", 2)), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(pUrl, new SaisieParametreMethodeDto("x", "", 2)), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.PostAsJsonAsync(pUrl, new SaisieParametreMethodeDto("x", "int", 2, false, "0")), HttpStatusCode.BadRequest);
        var devise = await CreerAsync<ParametreMethodeDto>(c.Chef, pUrl, new SaisieParametreMethodeDto("devise", "string", 2, true, "\"MAD\""));
        await Attendre(c.Chef.PostAsJsonAsync(pUrl, new SaisieParametreMethodeDto("taux", "decimal", 3)), HttpStatusCode.UnprocessableEntity);
        (await ListerAsync<MethodeDto>(c.Chef, url)).Single().Parametres.Select(x => x.Nom).Should().Equal("date", "devise");

        var modifie = await ModifierAsync<ParametreMethodeDto>(c.Chef, $"{pUrl}/{devise.Id}", new SaisieParametreMethodeDto("devise", "string", 2, true, "\"EUR\"", devise.Version));
        modifie.ValeurDefaut.Should().Be("\"EUR\"");
        await Attendre(c.Chef.PutAsJsonAsync($"{pUrl}/{devise.Id}", new SaisieParametreMethodeDto("devise", "string", 2, true, null, devise.Version)), HttpStatusCode.Conflict);
        await Attendre(c.Chef.DeleteAsync($"{pUrl}/{date.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.DeleteAsync($"{url}/{calculer.Id}"), HttpStatusCode.NoContent);
        (await ListerAsync<MethodeDto>(c.Chef, url)).Should().BeEmpty();
        (await ScalarAsync($"SELECT count(*) FROM modelisation.parametre_methode WHERE methode_id = '{calculer.Id}' AND NOT est_supprime")).Should().Be("0");
    }

    [Fact]
    public async Task Droits_observateur_lit_sans_ecrire_et_modele_fige_est_en_lecture_seule()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var mod = await NouveauModuleAsync(c, m);
        var membre = Client(f, "a1");

        // L'observateur (hors écriture) lit mais n'écrit pas : 403.
        (await ListerAsync<ModeleDto>(c.Observateur, c.Racine)).Should().ContainSingle();
        (await ListerAsync<ModuleDto>(c.Observateur, $"{c.Racine}/{m.Id}/modules")).Should().ContainSingle();
        await Attendre(c.Observateur.PostAsJsonAsync(c.Racine, new SaisieModeleDto("X", "A.B")), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.PostAsJsonAsync($"{c.Racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, "X", "x", "xs")), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.DeleteAsync($"{c.Racine}/{m.Id}/modules/{mod.Id}"), HttpStatusCode.Forbidden);

        // Un membre écrit.
        await CreerAsync<EntiteDto>(membre, $"{c.Racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, "Membre", "membre", "membres"));

        // Modèle validé : plus aucune écriture (422), lecture toujours possible.
        await Executer($"UPDATE modelisation.modele_domaine SET statut = 'VALIDE' WHERE id = '{m.Id}'");
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Racine}/{m.Id}/entites", new SaisieEntiteDto(mod.Id, "Tard", "tard", "tards")), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Racine}/{m.Id}/modules", new SaisieModuleDto("N", "N", "n", "A.B")), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.DeleteAsync($"{c.Racine}/{m.Id}"), HttpStatusCode.UnprocessableEntity);
        (await c.Chef.GetFromJsonAsync<ModeleDto>($"{c.Racine}/{m.Id}"))!.Statut.Should().Be(StatutModeleDto.Valide);

        // Projet clos : lecture seule (422).
        var m2 = await NouveauModeleAsync(c, "Avant clôture");
        await Executer($"UPDATE projet.projet SET statut = 'ARCHIVE' WHERE id = '{c.P}'");
        await Attendre(c.Chef.PostAsJsonAsync($"{c.Racine}/{m2.Id}/modules", new SaisieModuleDto("N", "N", "n", "A.B")), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Perimetre_modele_d_un_autre_perimetre_et_ressources_croisees_sont_introuvables()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var mod = await NouveauModuleAsync(c, m);
        var e = await NouvelleEntiteAsync(c, m, mod, "client");
        var enumeration = await CreerAsync<EnumerationDto>(c.Chef, $"{c.Racine}/{m.Id}/enumerations", new SaisieEnumerationDto(mod.Id, "Statut", "statut"));
        var association = await CreerAsync<AssociationDto>(c.Chef, $"{c.Racine}/{m.Id}/associations", new SaisieAssociationDto("a", "a"));
        var racine = $"{c.Racine}/{m.Id}";

        // dir2 (autre direction) ne voit pas P : 404 partout, y compris en écriture, sans rien révéler.
        var dehors = Client(f, "dir2");
        string[] lectures =
        [
            c.Racine, racine, $"{racine}/modules", $"{racine}/modules/{mod.Id}", $"{racine}/enumerations", $"{racine}/enumerations/{enumeration.Id}",
            $"{racine}/entites", $"{racine}/entites/{e.Id}", $"{racine}/entites/{e.Id}/attributs", $"{racine}/entites/{e.Id}/index",
            $"{racine}/entites/{e.Id}/methodes", $"{racine}/associations", $"{racine}/associations/{association.Id}", $"{racine}/associations/{association.Id}/attributs",
            $"{racine}/coherence",
        ];
        foreach (var url in lectures)
        {
            await Attendre(dehors.GetAsync(url), HttpStatusCode.NotFound);
        }

        await Attendre(dehors.PostAsJsonAsync(c.Racine, new SaisieModeleDto("Intrus", "A.B")), HttpStatusCode.NotFound);
        await Attendre(dehors.PutAsJsonAsync(racine, new SaisieModeleDto("Intrus", "A.B", Version: m.Version)), HttpStatusCode.NotFound);
        await Attendre(dehors.DeleteAsync(racine), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsJsonAsync($"{racine}/entites", new SaisieEntiteDto(mod.Id, "Intrus", "intrus", "intrus")), HttpStatusCode.NotFound);
        await Attendre(dehors.DeleteAsync($"{racine}/entites/{e.Id}"), HttpStatusCode.NotFound);

        // dir2 a son propre projet Q : le modèle de P (autre projet) n'y est pas adressable.
        var r = await dehors.PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet Q", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var q = (await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id;
        var racineQ = $"/api/projets/{q}/modeles";
        (await ListerAsync<ModeleDto>(dehors, racineQ)).Should().BeEmpty();
        await Attendre(dehors.GetAsync($"{racineQ}/{m.Id}"), HttpStatusCode.NotFound);
        await Attendre(dehors.GetAsync($"{racineQ}/{m.Id}/entites"), HttpStatusCode.NotFound);
        await Attendre(dehors.GetAsync($"{racineQ}/{m.Id}/coherence"), HttpStatusCode.NotFound);
        await Attendre(dehors.DeleteAsync($"{racineQ}/{m.Id}"), HttpStatusCode.NotFound);

        // Dans le même projet, une ressource d'un autre modèle n'est pas adressable par un modèle voisin.
        var voisin = await NouveauModeleAsync(c, "Voisin");
        var modVoisin = await NouveauModuleAsync(c, voisin, "voisin");
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{voisin.Id}/entites/{e.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{voisin.Id}/enumerations/{enumeration.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{voisin.Id}/associations/{association.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{voisin.Id}/modules/{mod.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{voisin.Id}/entites/{e.Id}/attributs"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.DeleteAsync($"{c.Racine}/{voisin.Id}/entites/{e.Id}"), HttpStatusCode.NotFound);
        modVoisin.ModeleId.Should().Be(voisin.Id);
    }

    /// <summary>Entité avec identifiant (<c>id</c> : UUID, sinon TEXTE ; null : aucun) et attribut libellé (null : aucun).</summary>
    private static async Task<EntiteDto> EntiteCompleteAsync(Ctx c, ModeleDto m, ModuleDto mod, string nom, string? identifiant = "code", string? libelle = "libelle",
        StereotypeDto stereotype = StereotypeDto.Entite)
    {
        var url = $"{c.Racine}/{m.Id}/entites";
        var e = await CreerAsync<EntiteDto>(c.Chef, url, new SaisieEntiteDto(mod.Id, nom, nom, nom + "s", Stereotype: stereotype));
        if (identifiant is not null)
        {
            await CreerAsync<AttributDto>(c.Chef, $"{url}/{e.Id}/attributs",
                new SaisieAttributDto(identifiant, identifiant, identifiant == "id" ? TypeLogiqueDto.Uuid : TypeLogiqueDto.Texte, EstIdentifiant: true));
        }

        if (libelle is null)
        {
            return e;
        }

        var lib = await CreerAsync<AttributDto>(c.Chef, $"{url}/{e.Id}/attributs", new SaisieAttributDto(libelle, libelle, TypeLogiqueDto.Texte));
        var courante = (await c.Chef.GetFromJsonAsync<EntiteDto>($"{url}/{e.Id}"))!;
        return await ModifierAsync<EntiteDto>(c.Chef, $"{url}/{e.Id}",
            new SaisieEntiteDto(mod.Id, nom, nom, nom + "s", Stereotype: stereotype, AttributLibelleId: lib.Id, Version: courante.Version));
    }

    /// <summary>Association et ses pattes (dans l'ordre), relue avec ses pattes.</summary>
    private static async Task<AssociationDto> AssociationAsync(Ctx c, ModeleDto m, string nom, params (EntiteDto E, short Min, CardinaliteMaxDto Max, string? Role)[] pattes)
    {
        var url = $"{c.Racine}/{m.Id}/associations";
        var a = await CreerAsync<AssociationDto>(c.Chef, url, new SaisieAssociationDto(nom, nom));
        short ordre = 1;
        foreach (var (e, min, max, role) in pattes)
        {
            await CreerAsync<PatteDto>(c.Chef, $"{url}/{a.Id}/pattes", new SaisiePatteDto(e.Id, min, max, role, Ordre: ordre++));
        }

        return (await c.Chef.GetFromJsonAsync<AssociationDto>($"{url}/{a.Id}"))!;
    }

    private static async Task<EnumerationDto> EnumerationAsync(Ctx c, ModeleDto m, ModuleDto mod, string nom, params string[] valeurs)
    {
        var url = $"{c.Racine}/{m.Id}/enumerations";
        var e = await CreerAsync<EnumerationDto>(c.Chef, url, new SaisieEnumerationDto(mod.Id, nom, nom));
        foreach (var v in valeurs)
        {
            await CreerAsync<ValeurEnumerationDto>(c.Chef, $"{url}/{e.Id}/valeurs", new SaisieValeurEnumerationDto(v, v));
        }

        return e;
    }

    [Fact]
    public async Task Coherence_modele_a_sept_defauts_rapport_exact()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var mod = await NouveauModuleAsync(c, m, "ref");
        var racine = $"{c.Racine}/{m.Id}";

        // (1) entité sans identifiant
        var sansId = await EntiteCompleteAsync(c, m, mod, "sans_id", identifiant: null, libelle: null);
        var alpha = await EntiteCompleteAsync(c, m, mod, "alpha");
        var beta = await EntiteCompleteAsync(c, m, mod, "beta");

        // (2) association à une seule patte ; (3) binaire (1,1)—(1,1)
        var orpheline = await AssociationAsync(c, m, "orpheline", (alpha, 0, CardinaliteMaxDto.N, null));
        var jumelle = await AssociationAsync(c, m, "jumelle", (alpha, 1, CardinaliteMaxDto.Un, null), (beta, 1, CardinaliteMaxDto.Un, null));

        // (4) héritage cyclique de longueur 3 : refusé par l'API, injecté en base (données héritées ou écritures concurrentes).
        var cycleA = await EntiteCompleteAsync(c, m, mod, "cycle_a");
        var cycleB = await NouvelleEntiteAsync(c, m, mod, "cycle_b", cycleA.Id);
        var cycleC = await NouvelleEntiteAsync(c, m, mod, "cycle_c", cycleB.Id);
        await Attendre(c.Chef.PutAsJsonAsync($"{racine}/entites/{cycleA.Id}", new SaisieEntiteDto(mod.Id, "cycle_a", "cycle_a", "cycle_as",
            EntiteParentId: cycleC.Id, AttributLibelleId: cycleA.AttributLibelleId, Version: cycleA.Version)), HttpStatusCode.UnprocessableEntity);
        await Executer($"UPDATE modelisation.entite SET entite_parent_id = '{cycleC.Id}' WHERE id = '{cycleA.Id}'");

        // (5) colonne en conflit : l'attribut client_id et la FK dérivée de la patte vers client
        var client = await EntiteCompleteAsync(c, m, mod, "client");
        var commande = await EntiteCompleteAsync(c, m, mod, "commande", libelle: null);
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{commande.Id}/attributs", new SaisieAttributDto("client_id", "client_id", TypeLogiqueDto.Uuid));
        var passe = await AssociationAsync(c, m, "passe", (commande, 1, CardinaliteMaxDto.Un, null), (client, 0, CardinaliteMaxDto.N, null));

        // (6) référentiel sans libellé ; (7) énumération vide (une énumération garnie à côté ne compte pas)
        var pays = await EntiteCompleteAsync(c, m, mod, "pays", libelle: null, stereotype: StereotypeDto.Referentiel);
        var vide = await EnumerationAsync(c, m, mod, "vide");
        await EnumerationAsync(c, m, mod, "statut", "ACTIF", "INACTIF");

        var rapport = await ListerAsync<DefautCoherenceDto>(c.Chef, $"{racine}/coherence");
        rapport.Select(d => (d.Code, d.Gravite, d.TypeElement, d.ElementId, d.NomTechnique)).Should().Equal(
            ("COH_ASSOCIATION_INCOMPLETE", GraviteDefautDto.Erreur, TypeElementModeleDto.Association, orpheline.Id, "orpheline"),
            ("COH_CARDINALITE", GraviteDefautDto.Erreur, TypeElementModeleDto.Association, jumelle.Id, "jumelle"),
            ("COH_CONFLIT_COLONNE", GraviteDefautDto.Erreur, TypeElementModeleDto.Patte, passe.Pattes.Single(p => p.EntiteId == client.Id).Id, "passe.client"),
            ("COH_ENTITE_SANS_IDENTIFIANT", GraviteDefautDto.Erreur, TypeElementModeleDto.Entite, sansId.Id, "sans_id"),
            ("COH_ENUMERATION_VIDE", GraviteDefautDto.Erreur, TypeElementModeleDto.Enumeration, vide.Id, "vide"),
            ("COH_HERITAGE_CYCLIQUE", GraviteDefautDto.Erreur, TypeElementModeleDto.Entite, cycleA.Id, "cycle_a"),
            ("COH_LIBELLE_ABSENT", GraviteDefautDto.Avertissement, TypeElementModeleDto.Entite, pays.Id, "pays"));
        rapport.Should().OnlyContain(d => d.Message.Length > 0);
        rapport.Single(d => d.Code == "COH_HERITAGE_CYCLIQUE").Message.Should().Contain("cycle_a → cycle_c → cycle_b → cycle_a");

        // Lecture : l'observateur lit le même rapport ; un modèle inconnu est introuvable.
        (await ListerAsync<DefautCoherenceDto>(c.Observateur, $"{racine}/coherence")).Should().Equal(rapport);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{Guid.NewGuid()}/coherence"), HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Modèle représentatif de la plateforme (aucune définition du vrai modèle n'existe encore dans le dépôt) : organigramme réflexif, agents,
    /// projets, membres (N—N porteuse), phases, tâches, tickets, énumérations, à l'image des tables de 01-schema.sql → 0 défaut.
    /// </summary>
    [Fact]
    public async Task Coherence_modele_representatif_de_la_plateforme_zero_defaut()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, _) = await ModeleRepresentatifAsync(c);
        (await ListerAsync<DefautCoherenceDto>(c.Chef, $"{c.Racine}/{m.Id}/coherence")).Should().BeEmpty();
    }

    /// <summary>Modèle représentatif de la plateforme (modules org, projet, planif) ; rend le modèle et le module planif.</summary>
    private static async Task<(ModeleDto M, ModuleDto Planif)> ModeleRepresentatifAsync(Ctx c)
    {
        var m = await NouveauModeleAsync(c, "GestionProjet");
        var org = await NouveauModuleAsync(c, m, "org");
        var prj = await NouveauModuleAsync(c, m, "projet");
        var planif = await NouveauModuleAsync(c, m, "planif");
        var racine = $"{c.Racine}/{m.Id}";

        var agent = await EntiteCompleteAsync(c, m, org, "agent", "matricule", "nom");
        var entite = await EntiteCompleteAsync(c, m, org, "entite_organisationnelle", "code", "libelle");
        await AssociationAsync(c, m, "hierarchie_entite", (entite, 0, CardinaliteMaxDto.Un, "enfant"), (entite, 0, CardinaliteMaxDto.N, "parent"));
        await AssociationAsync(c, m, "rattachement_agent", (agent, 1, CardinaliteMaxDto.Un, null), (entite, 0, CardinaliteMaxDto.N, "entite"));
        await AssociationAsync(c, m, "responsable_entite", (entite, 0, CardinaliteMaxDto.Un, null), (agent, 0, CardinaliteMaxDto.Un, "responsable"));

        var projet = await EntiteCompleteAsync(c, m, prj, "projet", "code", "intitule");
        var statut = await EnumerationAsync(c, m, prj, "statut_projet", "BROUILLON", "EN_COURS", "CLOTURE");
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{projet.Id}/attributs", new SaisieAttributDto("statut", "statut", TypeLogiqueDto.Enum, EnumerationId: statut.Id));
        await AssociationAsync(c, m, "chef_projet", (projet, 0, CardinaliteMaxDto.Un, null), (agent, 0, CardinaliteMaxDto.N, "chef_projet"));
        var membre = await AssociationAsync(c, m, "membre_projet", (projet, 0, CardinaliteMaxDto.N, null), (agent, 0, CardinaliteMaxDto.N, null));
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/associations/{membre.Id}/attributs", new SaisieAttributDto("role", "role", TypeLogiqueDto.Texte));

        var phase = await EntiteCompleteAsync(c, m, planif, "phase", "id", "nom");
        await AssociationAsync(c, m, "phase_projet", (phase, 1, CardinaliteMaxDto.Un, null), (projet, 0, CardinaliteMaxDto.N, null));
        var tache = await EntiteCompleteAsync(c, m, planif, "tache", "code_wbs", "titre");
        var priorite = await EnumerationAsync(c, m, planif, "priorite", "BASSE", "NORMALE", "HAUTE", "CRITIQUE");
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{tache.Id}/attributs", new SaisieAttributDto("priorite", "priorite", TypeLogiqueDto.Enum, EnumerationId: priorite.Id));
        await AssociationAsync(c, m, "tache_phase", (tache, 1, CardinaliteMaxDto.Un, null), (phase, 0, CardinaliteMaxDto.N, null));
        await AssociationAsync(c, m, "responsable_tache", (tache, 0, CardinaliteMaxDto.Un, null), (agent, 0, CardinaliteMaxDto.N, "responsable"));
        var ticket = await EntiteCompleteAsync(c, m, planif, "ticket", "numero", "titre");
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{ticket.Id}/attributs", new SaisieAttributDto("priorite", "priorite", TypeLogiqueDto.Enum, EnumerationId: priorite.Id));
        await AssociationAsync(c, m, "ticket_tache", (ticket, 1, CardinaliteMaxDto.Un, null), (tache, 0, CardinaliteMaxDto.N, null));
        await AssociationAsync(c, m, "assigne_ticket", (ticket, 0, CardinaliteMaxDto.Un, null), (agent, 0, CardinaliteMaxDto.N, "assigne"));
        await AssociationAsync(c, m, "rapporteur_ticket", (ticket, 1, CardinaliteMaxDto.Un, null), (agent, 0, CardinaliteMaxDto.N, "rapporteur"));
        return (m, planif);
    }

    /// <summary>Modèle cohérent du MLD (P10-T03) : client (code, libelle) ← commande (code, libelle, note) par « passe » (1,1)—(0,N).</summary>
    private static async Task<(ModeleDto M, EntiteDto Client, EntiteDto Commande, AssociationDto Passe)> ModeleMldAsync(Ctx c)
    {
        var m = await NouveauModeleAsync(c);
        var mod = await NouveauModuleAsync(c, m, "vente");
        var client = await EntiteCompleteAsync(c, m, mod, "client");
        var commande = await EntiteCompleteAsync(c, m, mod, "commande");
        await CreerAsync<AttributDto>(c.Chef, $"{c.Racine}/{m.Id}/entites/{commande.Id}/attributs", new SaisieAttributDto("note", "note", TypeLogiqueDto.TexteLong, Ordre: 3));
        var passe = await AssociationAsync(c, m, "passe", (commande, 1, CardinaliteMaxDto.Un, null), (client, 0, CardinaliteMaxDto.N, null));
        return (m, client, commande, passe);
    }

    private static async Task<MldDto> GenererMldAsync(HttpClient client, string racine)
    {
        var r = await client.PostAsync($"{racine}/mld/generer", null);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<MldDto>())!;
    }

    private static string[] Colonnes(MldDto mld, string table) =>
        [.. mld.Tables.Single(t => t.Nom == table).Colonnes.Select(c => $"{c.Nom} {c.TypePhysique}{(c.EstNullable ? "" : " NOT NULL")}")];

    [Fact]
    public async Task Mld_cycle_generer_lire_regenerer_idempotent_puis_modifier_le_mcd_et_suppression_logique()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, client, commande, passe) = await ModeleMldAsync(c);
        var racine = $"{c.Racine}/{m.Id}";

        // Jamais généré : MLD vide.
        (await c.Chef.GetFromJsonAsync<MldDto>($"{racine}/mld"))!.Tables.Should().BeEmpty();

        var mld = await GenererMldAsync(c.Chef, racine);
        string[] techniques = ["id uuid NOT NULL", "cree_le timestamptz NOT NULL", "cree_par uuid", "modifie_le timestamptz", "modifie_par uuid",
            "est_supprime boolean NOT NULL", "supprime_le timestamptz", "supprime_par uuid"];
        mld.Tables.Select(t => $"{t.SchemaBd}.{t.Nom}").Should().Equal("vente.client", "vente.commande");
        Colonnes(mld, "client").Should().Equal([.. techniques, "code varchar NOT NULL", "libelle varchar"]);
        Colonnes(mld, "commande").Should().Equal([.. techniques, "code varchar NOT NULL", "libelle varchar", "note text", "client_id uuid NOT NULL"]);
        var tableCommande = mld.Tables.Single(t => t.Nom == "commande");
        tableCommande.EntiteSourceId.Should().Be(commande.Id);
        tableCommande.ClesEtrangeres.Should().ContainSingle().Which.Should().Be(new CleEtrangereDto(tableCommande.ClesEtrangeres[0].Id, "fk_commande_client_id",
            "client_id", "vente", "client", "id", RegleSuppressionDto.Restrict, passe.Pattes.Single(p => p.EntiteId == client.Id).Id));
        mld.Contraintes.Select(x => $"{x.Table} {x.Type} {x.Nom}").Should().Equal("client Unique ux_client_code", "commande Unique ux_commande_code");
        mld.Conflits.Should().BeEmpty();

        // Lecture (observateur compris) = MLD généré.
        (await c.Observateur.GetFromJsonAsync<MldDto>($"{racine}/mld")).Should().BeEquivalentTo(mld);

        // Régénération d'un modèle inchangé : mêmes enregistrements, aucune mise à jour, aucun doublon.
        var compte = $"SELECT (SELECT count(*) FROM modelisation.table_bd WHERE modele_id = '{m.Id}') || '/' || "
            + $"(SELECT count(*) FROM modelisation.colonne x JOIN modelisation.table_bd t ON t.id = x.table_id WHERE t.modele_id = '{m.Id}') || '/' || "
            + $"(SELECT count(*) FROM modelisation.cle_etrangere x JOIN modelisation.table_bd t ON t.id = x.table_id WHERE t.modele_id = '{m.Id}') || '/' || "
            + $"(SELECT count(*) FROM modelisation.colonne x JOIN modelisation.table_bd t ON t.id = x.table_id WHERE t.modele_id = '{m.Id}' AND (x.modifie_le IS NOT NULL OR t.modifie_le IS NOT NULL))";
        (await ScalarAsync(compte)).Should().Be("2/22/1/0");
        (await GenererMldAsync(c.Chef, racine)).Should().BeEquivalentTo(mld);
        (await ScalarAsync(compte)).Should().Be("2/22/1/0");

        // Le MCD change : un attribut ajouté, un supprimé, l'association supprimée, une entité ajoutée.
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{client.Id}/attributs",
            new SaisieAttributDto("email", "email", TypeLogiqueDto.Texte, Longueur: 120, EstUnique: true, Ordre: 5));
        var note = (await ListerAsync<AttributDto>(c.Chef, $"{racine}/entites/{commande.Id}/attributs")).Single(a => a.NomTechnique == "note");
        await Attendre(c.Chef.DeleteAsync($"{racine}/entites/{commande.Id}/attributs/{note.Id}"), HttpStatusCode.NoContent);
        await Attendre(c.Chef.DeleteAsync($"{racine}/associations/{passe.Id}"), HttpStatusCode.NoContent);
        var mod = (await ListerAsync<ModuleDto>(c.Chef, $"{racine}/modules")).Single();
        await EntiteCompleteAsync(c, m, mod, "produit", identifiant: "id", libelle: null);

        var apres = await GenererMldAsync(c.Chef, racine);
        apres.Tables.Select(t => t.Nom).Should().Equal("client", "commande", "produit");
        Colonnes(apres, "client").Should().Equal([.. techniques, "code varchar NOT NULL", "libelle varchar", "email varchar(120)"]);
        Colonnes(apres, "commande").Should().Equal([.. techniques, "code varchar NOT NULL", "libelle varchar"]);
        Colonnes(apres, "produit").Should().Equal(techniques);
        apres.Tables.Single(t => t.Nom == "commande").ClesEtrangeres.Should().BeEmpty();
        apres.Tables.Single(t => t.Nom == "client").Id.Should().Be(mld.Tables.Single(t => t.Nom == "client").Id, "une table conservée garde son identifiant");
        apres.Contraintes.Should().Contain(x => x.Nom == "ux_client_email");

        // Disparus du MCD : supprimés logiquement (mêmes lignes, est_supprime), pas effacés.
        var anciennes = mld.Tables.Single(t => t.Nom == "commande").Colonnes.Where(x => x.Nom is "note" or "client_id").Select(x => $"'{x.Id}'");
        (await ScalarAsync($"SELECT count(*) FROM modelisation.colonne WHERE est_supprime AND id IN ({string.Join(",", anciennes)})")).Should().Be("2");
        (await ScalarAsync($"SELECT est_supprime FROM modelisation.cle_etrangere WHERE id = '{tableCommande.ClesEtrangeres[0].Id}'")).Should().Be("True");
    }

    [Fact]
    public async Task Mld_regeneration_apres_surcharge_conserve_la_surcharge_et_signale_le_conflit()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, client, _, _) = await ModeleMldAsync(c);
        var racine = $"{c.Racine}/{m.Id}";
        var mld = await GenererMldAsync(c.Chef, racine);
        var tableClient = mld.Tables.Single(t => t.Nom == "client");
        var libelle = tableClient.Colonnes.Single(x => x.Nom == "libelle");

        // Surcharges manuelles : table renommée, colonne renommée et retypée.
        await Executer($"UPDATE modelisation.table_bd SET nom = 'clients', est_surchargee = true WHERE id = '{tableClient.Id}';"
            + $"UPDATE modelisation.colonne SET nom = 'libelle_court', type_physique = 'varchar(20)', est_surchargee = true WHERE id = '{libelle.Id}';");

        // Le MCD change sous la surcharge : le libellé passe à 80 caractères.
        var attribut = (await ListerAsync<AttributDto>(c.Chef, $"{racine}/entites/{client.Id}/attributs")).Single(a => a.NomTechnique == "libelle");
        await ModifierAsync<AttributDto>(c.Chef, $"{racine}/entites/{client.Id}/attributs/{attribut.Id}",
            new SaisieAttributDto("libelle", "libelle", TypeLogiqueDto.Texte, Longueur: 80, Ordre: attribut.Ordre, Version: attribut.Version));

        var apres = await GenererMldAsync(c.Chef, racine);
        var clients = apres.Tables.Single(t => t.Id == tableClient.Id);
        clients.Nom.Should().Be("clients");
        clients.EstSurchargee.Should().BeTrue();
        clients.Colonnes.Single(x => x.Id == libelle.Id).Should().Match<ColonneDto>(x => x.Nom == "libelle_court" && x.TypePhysique == "varchar(20)" && x.EstSurchargee);
        apres.Conflits.Select(x => (x.Element, x.ElementId, x.Champ, x.ValeurSurchargee, x.ValeurRecalculee)).Should().BeEquivalentTo(new[]
        {
            ("TABLE", tableClient.Id, "nom", "clients", "client"),
            ("COLONNE", libelle.Id, "nom", "libelle_court", "libelle"),
            ("COLONNE", libelle.Id, "type_physique", "varchar(20)", "varchar(80)"),
        });

        // La FK de commande vise toujours la table surchargée (même ligne), sans doublon de table ni de colonne.
        apres.Tables.Single(t => t.Nom == "commande").ClesEtrangeres.Single().TableReferenceeNom.Should().Be("clients");
        apres.Tables.Should().HaveCount(2);
        clients.Colonnes.Should().HaveCount(tableClient.Colonnes.Count);

        // Seconde régénération : surcharge toujours conservée, mêmes conflits.
        (await GenererMldAsync(c.Chef, racine)).Conflits.Should().BeEquivalentTo(apres.Conflits);
    }

    [Fact]
    public async Task Mld_generation_refusee_si_erreur_de_coherence_droits_et_perimetre()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, _, _, _) = await ModeleMldAsync(c);
        var racine = $"{c.Racine}/{m.Id}";

        // Défaut ERREUR (entité sans identifiant) : 422 avec le rapport, rien n'est écrit.
        var mod = (await ListerAsync<ModuleDto>(c.Chef, $"{racine}/modules")).Single();
        var sansId = await EntiteCompleteAsync(c, m, mod, "sans_id", identifiant: null, libelle: null);
        var r = await c.Chef.PostAsync($"{racine}/mld/generer", null);
        r.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var corps = System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
        var defaut = corps.GetProperty("defauts").EnumerateArray().Should().ContainSingle().Subject;
        defaut.GetProperty("code").GetString().Should().Be("COH_ENTITE_SANS_IDENTIFIANT");
        defaut.GetProperty("elementId").GetGuid().Should().Be(sansId.Id);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.table_bd WHERE modele_id = '{m.Id}'")).Should().Be("0");
        await Attendre(c.Chef.DeleteAsync($"{racine}/entites/{sansId.Id}"), HttpStatusCode.NoContent);

        // Un avertissement seul ne bloque pas ; l'observateur lit mais ne génère pas (403).
        await EntiteCompleteAsync(c, m, mod, "pays", libelle: null, stereotype: StereotypeDto.Referentiel);
        await Attendre(c.Observateur.PostAsync($"{racine}/mld/generer", null), HttpStatusCode.Forbidden);
        await GenererMldAsync(c.Chef, racine);
        (await c.Observateur.GetFromJsonAsync<MldDto>($"{racine}/mld"))!.Tables.Should().HaveCount(3);

        // Hors périmètre (dir2) : 404 en lecture et en génération, y compris par son propre projet ; modèle inconnu : 404.
        var dehors = Client(f, "dir2");
        await Attendre(dehors.GetAsync($"{racine}/mld"), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsync($"{racine}/mld/generer", null), HttpStatusCode.NotFound);
        var q = await dehors.PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet Q", _dev));
        q.StatusCode.Should().Be(HttpStatusCode.Created, await q.Content.ReadAsStringAsync());
        var racineQ = $"/api/projets/{(await q.Content.ReadFromJsonAsync<ProjetDto>())!.Id}/modeles/{m.Id}";
        await Attendre(dehors.GetAsync($"{racineQ}/mld"), HttpStatusCode.NotFound);
        await Attendre(dehors.PostAsync($"{racineQ}/mld/generer", null), HttpStatusCode.NotFound);
        await Attendre(c.Chef.PostAsync($"{c.Racine}/{Guid.NewGuid()}/mld/generer", null), HttpStatusCode.NotFound);

        // Modèle validé : génération refusée (422), lecture possible.
        await Executer($"UPDATE modelisation.modele_domaine SET statut = 'VALIDE' WHERE id = '{m.Id}'");
        await Attendre(c.Chef.PostAsync($"{racine}/mld/generer", null), HttpStatusCode.UnprocessableEntity);
        (await c.Chef.GetFromJsonAsync<MldDto>($"{racine}/mld"))!.Tables.Should().HaveCount(3);
    }

    private static async Task<string> SqlAsync(HttpClient client, string racine)
    {
        var r = await client.GetAsync($"{racine}/mpd/sql");
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        r.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
        return await r.Content.ReadAsStringAsync();
    }

    /// <summary>Exécute <paramref name="action"/> sur une base vierge dédiée de l'instance de test, supprimée ensuite.</summary>
    private async Task SurBaseViergeAsync(Func<NpgsqlConnection, Task> action)
    {
        var nom = "gp_mpd_" + Guid.NewGuid().ToString("N")[..12];
        var admin = new NpgsqlConnectionStringBuilder(pg.Chaine) { Database = "postgres", Pooling = false };
        await using (var c = new NpgsqlConnection(admin.ConnectionString))
        {
            await c.OpenAsync();
            await new NpgsqlCommand($"CREATE DATABASE {nom}", c).ExecuteNonQueryAsync();
        }

        try
        {
            await using var c = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = nom }.ConnectionString);
            await c.OpenAsync();
            await action(c);
        }
        finally
        {
            await using var c = new NpgsqlConnection(admin.ConnectionString);
            await c.OpenAsync();
            await new NpgsqlCommand($"DROP DATABASE IF EXISTS {nom} WITH (FORCE)", c).ExecuteNonQueryAsync();
        }
    }

    private static async Task<List<string>> LignesAsync(NpgsqlConnection c, string sql)
    {
        var lignes = new List<string>();
        await using var lecteur = await new NpgsqlCommand(sql, c).ExecuteReaderAsync();
        while (await lecteur.ReadAsync())
        {
            lignes.Add(lecteur.GetString(0));
        }

        return lignes;
    }

    /// <summary>
    /// MPD (P10-T04) du modèle représentatif + héritage TPH et TPT : 422 tant que le MLD n'est pas généré, puis script identique d'un appel à l'autre,
    /// exécuté deux fois sans erreur sur une base vierge, et vérifié par information_schema (tables, colonnes, types, PK, FK, index, CHECK).
    /// </summary>
    [Fact]
    public async Task Mpd_script_sql_s_execute_sur_base_vierge_deux_fois_et_produit_le_schema_attendu()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, planif) = await ModeleRepresentatifAsync(c);
        var racine = $"{c.Racine}/{m.Id}";
        var livrable = await EntiteCompleteAsync(c, m, planif, "livrable", "code", "titre");
        await NouvelAttributAsync(c, m, await NouvelleEntiteAsync(c, m, planif, "livrable_document", livrable.Id), "url");
        var evenement = await CreerAsync<EntiteDto>(c.Chef, $"{racine}/entites",
            new SaisieEntiteDto(planif.Id, "evenement", "evenement", "evenements", StrategieHeritage: StrategieHeritageDto.Tpt));
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{evenement.Id}/attributs", new SaisieAttributDto("code", "code", TypeLogiqueDto.Texte, EstIdentifiant: true));
        await NouvelAttributAsync(c, m, await NouvelleEntiteAsync(c, m, planif, "reunion", evenement.Id), "lieu");

        // MLD jamais généré : 422.
        await Attendre(c.Chef.GetAsync($"{racine}/mpd/sql"), HttpStatusCode.UnprocessableEntity);
        await GenererMldAsync(c.Chef, racine);

        // Idempotence textuelle ; l'observateur lit le même script ; ?telecharger=true : pièce jointe, même contenu.
        var sql = await SqlAsync(c.Chef, racine);
        (await SqlAsync(c.Chef, racine)).Should().Be(sql);
        (await SqlAsync(c.Observateur, racine)).Should().Be(sql);
        var piece = await c.Chef.GetAsync($"{racine}/mpd/sql?telecharger=true");
        piece.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        piece.Content.Headers.ContentDisposition.FileName.Should().Be("mpd-v1.sql");
        (await piece.Content.ReadAsStringAsync()).Should().Be(sql);

        await SurBaseViergeAsync(async b =>
        {
            await new NpgsqlCommand(sql, b).ExecuteNonQueryAsync();
            await new NpgsqlCommand(sql, b).ExecuteNonQueryAsync();

            const string Schemas = "table_schema IN ('org', 'projet', 'planif')";
            (await LignesAsync(b, $"SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE {Schemas} ORDER BY 1")).Should().Equal(
                "org.agent", "org.entite_organisationnelle", "planif.evenement", "planif.livrable", "planif.phase", "planif.reunion", "planif.tache",
                "planif.ticket", "projet.membre_projet", "projet.projet");
            string[] techniques = ["id uuid NOT NULL uuidv7()", "cree_le timestamptz NOT NULL now()", "cree_par uuid", "modifie_le timestamptz", "modifie_par uuid",
                "est_supprime bool NOT NULL false", "supprime_le timestamptz", "supprime_par uuid"];
            var colonnes = "SELECT column_name || ' ' || udt_name || coalesce('(' || character_maximum_length || ')', '') || CASE WHEN is_nullable = 'NO' THEN ' NOT NULL' ELSE '' END"
                           + " || coalesce(' ' || column_default, '') FROM information_schema.columns WHERE table_schema = '{0}' AND table_name = '{1}' ORDER BY ordinal_position";
            (await LignesAsync(b, string.Format(CultureInfo.InvariantCulture, colonnes, "planif", "tache"))).Should().Equal(
                [.. techniques, "code_wbs varchar NOT NULL", "priorite varchar(30)", "titre varchar", "responsable_id uuid", "phase_id uuid NOT NULL"]);
            (await LignesAsync(b, string.Format(CultureInfo.InvariantCulture, colonnes, "projet", "membre_projet"))).Should().Equal(
                [.. techniques, "projet_id uuid NOT NULL", "agent_id uuid NOT NULL", "role varchar"]);
            (await LignesAsync(b, string.Format(CultureInfo.InvariantCulture, colonnes, "planif", "livrable"))).Should().Equal(
                [.. techniques, "discriminant varchar(63) NOT NULL", "code varchar NOT NULL", "titre varchar", "url varchar"]);
            (await LignesAsync(b, string.Format(CultureInfo.InvariantCulture, colonnes, "planif", "reunion"))).Should().Equal("id uuid NOT NULL", "lieu varchar");

            // PK : id de chaque table.
            (await LignesAsync(b, "SELECT DISTINCT k.column_name FROM information_schema.table_constraints t JOIN information_schema.key_column_usage k "
                                  + $"ON k.constraint_schema = t.constraint_schema AND k.constraint_name = t.constraint_name WHERE t.constraint_type = 'PRIMARY KEY' AND t.{Schemas}")).Should().Equal("id");
            (await LignesAsync(b, $"SELECT count(*)::text FROM information_schema.table_constraints WHERE constraint_type = 'PRIMARY KEY' AND {Schemas}")).Should().Equal("10");

            // FK : colonne → table référencée, règle de suppression.
            (await LignesAsync(b, "SELECT k.table_schema || '.' || k.table_name || '.' || k.column_name || ' -> ' || u.table_schema || '.' || u.table_name || '.' || u.column_name "
                                  + "|| ' ' || r.delete_rule FROM information_schema.referential_constraints r "
                                  + "JOIN information_schema.key_column_usage k ON k.constraint_schema = r.constraint_schema AND k.constraint_name = r.constraint_name "
                                  + "JOIN information_schema.constraint_column_usage u ON u.constraint_schema = r.constraint_schema AND u.constraint_name = r.constraint_name "
                                  + "ORDER BY 1")).Should().Equal(
                "org.agent.entite_id -> org.entite_organisationnelle.id RESTRICT",
                "org.agent.entite_organisationnelle_id -> org.entite_organisationnelle.id RESTRICT",
                "org.entite_organisationnelle.parent_id -> org.entite_organisationnelle.id RESTRICT",
                "planif.phase.projet_id -> projet.projet.id RESTRICT",
                "planif.reunion.id -> planif.evenement.id CASCADE",
                "planif.tache.phase_id -> planif.phase.id RESTRICT",
                "planif.tache.responsable_id -> org.agent.id RESTRICT",
                "planif.ticket.assigne_id -> org.agent.id RESTRICT",
                "planif.ticket.rapporteur_id -> org.agent.id RESTRICT",
                "planif.ticket.tache_id -> planif.tache.id RESTRICT",
                "projet.membre_projet.agent_id -> org.agent.id RESTRICT",
                "projet.membre_projet.projet_id -> projet.projet.id RESTRICT",
                "projet.projet.chef_projet_id -> org.agent.id RESTRICT");

            // Index uniques partiels (WHERE NOT est_supprime) et CHECK d'énumération (valeurs saisies au même ordre : triées par code, règle R9).
            (await LignesAsync(b, $"SELECT indexname || substring(indexdef FROM ' USING .*$') FROM pg_indexes WHERE schemaname = 'org' AND indexname LIKE 'ux%' ORDER BY 1"))
                .Should().Equal(
                    "ux_agent_entite_organisationnelle_id USING btree (entite_organisationnelle_id) WHERE (NOT est_supprime)",
                    "ux_agent_matricule USING btree (matricule) WHERE (NOT est_supprime)",
                    "ux_entite_organisationnelle_code USING btree (code) WHERE (NOT est_supprime)");
            (await LignesAsync(b, "SELECT count(*)::text FROM pg_indexes WHERE indexname = 'ux_membre_projet_projet_id_agent_id'")).Should().Equal("1");
            (await LignesAsync(b, "SELECT c.constraint_name || ' ' || c.check_clause FROM information_schema.check_constraints c JOIN information_schema.table_constraints t "
                                  + "ON t.constraint_schema = c.constraint_schema AND t.constraint_name = c.constraint_name WHERE c.constraint_name LIKE 'ck%' ORDER BY 1")).Should().Equal(
                "ck_livrable_discriminant ((discriminant)::text = ANY ((ARRAY['livrable'::character varying, 'livrable_document'::character varying])::text[]))",
                "ck_projet_statut ((statut)::text = ANY ((ARRAY['BROUILLON'::character varying, 'CLOTURE'::character varying, 'EN_COURS'::character varying])::text[]))",
                "ck_tache_priorite ((priorite)::text = ANY ((ARRAY['BASSE'::character varying, 'CRITIQUE'::character varying, 'HAUTE'::character varying, 'NORMALE'::character varying])::text[]))",
                "ck_ticket_priorite ((priorite)::text = ANY ((ARRAY['BASSE'::character varying, 'CRITIQUE'::character varying, 'HAUTE'::character varying, 'NORMALE'::character varying])::text[]))");

            // La liste des mots réservés du générateur couvre ceux de ce serveur (catégories R et T).
            (await LignesAsync(b, "SELECT word FROM pg_get_keywords() WHERE catcode IN ('R', 'T')")).Should().OnlyContain(w => Backend.Services.Modelisation.GenerateurMpdPostgres.Reserves.Contains(w));
        });
    }

    [Fact]
    public async Task Mpd_surcharge_reprise_refus_si_erreur_de_coherence_et_perimetre()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, _, _, _) = await ModeleMldAsync(c);
        var racine = $"{c.Racine}/{m.Id}";
        var mld = await GenererMldAsync(c.Chef, racine);

        // Surcharge persistée (table et colonne renommées, colonne retypée) : le script part du MLD persisté, l'index unique suit le nom surchargé.
        var client = mld.Tables.Single(t => t.Nom == "client");
        await Executer($"UPDATE modelisation.table_bd SET nom = 'clients', est_surchargee = true WHERE id = '{client.Id}';"
                       + $"UPDATE modelisation.colonne SET nom = 'code_client', type_physique = 'varchar(20)', est_surchargee = true WHERE id = '{client.Colonnes.Single(x => x.Nom == "code").Id}';");
        var sql = await SqlAsync(c.Chef, racine);
        sql.Should().Contain("CREATE TABLE IF NOT EXISTS vente.clients (").And.Contain("    code_client varchar(20) NOT NULL,\n")
            .And.Contain("CREATE UNIQUE INDEX IF NOT EXISTS ux_client_code ON vente.clients (code_client) WHERE NOT est_supprime;")
            .And.Contain("FOREIGN KEY (client_id) REFERENCES vente.clients (id) ON DELETE RESTRICT;");
        await SurBaseViergeAsync(async b => await new NpgsqlCommand(sql, b).ExecuteNonQueryAsync());

        // Défaut ERREUR : 422 avec le rapport.
        var mod = (await ListerAsync<ModuleDto>(c.Chef, $"{racine}/modules")).Single();
        var sansId = await EntiteCompleteAsync(c, m, mod, "sans_id", identifiant: null, libelle: null);
        var r = await c.Chef.GetAsync($"{racine}/mpd/sql");
        r.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var corps = System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
        corps.GetProperty("defauts").EnumerateArray().Should().ContainSingle().Which.GetProperty("elementId").GetGuid().Should().Be(sansId.Id);

        // Hors périmètre (dir2), y compris par son propre projet, et modèle inconnu : 404.
        var dehors = Client(f, "dir2");
        await Attendre(dehors.GetAsync($"{racine}/mpd/sql"), HttpStatusCode.NotFound);
        var q = await dehors.PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet Q", _dev));
        q.StatusCode.Should().Be(HttpStatusCode.Created, await q.Content.ReadAsStringAsync());
        await Attendre(dehors.GetAsync($"/api/projets/{(await q.Content.ReadFromJsonAsync<ProjetDto>())!.Id}/modeles/{m.Id}/mpd/sql"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{Guid.NewGuid()}/mpd/sql"), HttpStatusCode.NotFound);
    }

    private static async Task<byte[]> ExportAsync(HttpClient client, string racine)
    {
        var r = await client.GetAsync($"{racine}/export");
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        r.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        return await r.Content.ReadAsByteArrayAsync();
    }

    private static Task<HttpResponseMessage> ImportAsync(HttpClient client, string racineModeles, byte[] contenu) =>
        client.PostAsync($"{racineModeles}/import", new ByteArrayContent(contenu) { Headers = { ContentType = new("application/json") } });

    private static byte[] Fichier(ModeleEchangeDto m) => JsonSerializer.SerializeToUtf8Bytes(m, FormatEchangeModele.Options);

    /// <summary>422 et erreurs (chemin, message) d'un import refusé.</summary>
    private static async Task<List<(string Chemin, string Message)>> ErreursImportAsync(HttpResponseMessage r)
    {
        var corps = await r.Content.ReadAsStringAsync();
        r.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity, corps);
        return [.. JsonNode.Parse(corps)!["erreurs"]!.AsArray().Select(e => (e!["chemin"]!.GetValue<string>(), e["message"]!.GetValue<string>()))];
    }

    private static AttributEchangeDto AttributFichier(string nom, TypeLogiqueDto type = TypeLogiqueDto.Texte, bool identifiant = false, ReferenceElementDto? enumeration = null) =>
        new(nom, nom, type, identifiant, false, false, false, VisibiliteDto.Public, true, false, true, 1, Enumeration: enumeration);

    private static EntiteEchangeDto EntiteFichier(string nom, string? libelle = null, params AttributEchangeDto[] attributs) =>
        new(nom, nom, nom + "s", StereotypeDto.Entite, false, true, true, true, true, true, true,
            [AttributFichier("code", identifiant: true), .. attributs], [], [], AttributLibelle: libelle);

    private static ModeleEchangeDto ModeleFichier(IReadOnlyList<ModuleEchangeDto> modules, params AssociationEchangeDto[] associations) =>
        new(FormatEchangeModele.VersionCourante, "Importé", "Acme.Import", modules, associations);

    private static ModuleEchangeDto ModuleFichier(string code, params EntiteEchangeDto[] entites) =>
        new(code, "Module " + code, code.ToLowerInvariant(), "Acme.Import." + code, 1, [], entites);

    private static PatteEchangeDto PatteFichier(string module, string entite, CardinaliteMaxDto max, string? role = null, short ordre = 1) =>
        new(new ReferenceElementDto(module, entite), 0, max, true, ordre, role);

    /// <summary>
    /// Export / import (P10-T05) : modèle représentatif + héritage TPH et TPT, index et méthode à paramètres. Export → import (nouvelle version BROUILLON)
    /// → export identique octet par octet ; aucun identifiant dans le fichier ; pièce jointe ; l'observateur exporte mais n'importe pas (403).
    /// </summary>
    [Fact]
    public async Task Echange_export_import_export_identique_octet_par_octet()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var (m, planif) = await ModeleRepresentatifAsync(c);
        var racine = $"{c.Racine}/{m.Id}";
        var livrable = await EntiteCompleteAsync(c, m, planif, "livrable", "code", "titre");
        await NouvelAttributAsync(c, m, await NouvelleEntiteAsync(c, m, planif, "livrable_document", livrable.Id), "url");
        var evenement = await CreerAsync<EntiteDto>(c.Chef, $"{racine}/entites",
            new SaisieEntiteDto(planif.Id, "evenement", "evenement", "evenements", StrategieHeritage: StrategieHeritageDto.Tpt, Description: "Événement daté"));
        await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{evenement.Id}/attributs", new SaisieAttributDto("code", "code", TypeLogiqueDto.Texte, EstIdentifiant: true));
        var debut = await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{evenement.Id}/attributs",
            new SaisieAttributDto("debut", "debut", TypeLogiqueDto.DateHeure, EstObligatoire: true, ValeurDefaut: "now()", Ordre: 2));
        var montant = await CreerAsync<AttributDto>(c.Chef, $"{racine}/entites/{evenement.Id}/attributs",
            new SaisieAttributDto("montant", "montant", TypeLogiqueDto.Decimal, PrecisionNum: 10, Echelle: 2, Ordre: 3));
        await NouvelAttributAsync(c, m, await NouvelleEntiteAsync(c, m, planif, "reunion", evenement.Id), "lieu");
        var index = await CreerAsync<IndexDto>(c.Chef, $"{racine}/entites/{evenement.Id}/index", new SaisieIndexDto("ix_evenement_debut", true));
        await CreerAsync<IndexAttributDto>(c.Chef, $"{racine}/entites/{evenement.Id}/index/{index.Id}/attributs", new SaisieIndexAttributDto(debut.Id));
        await CreerAsync<IndexAttributDto>(c.Chef, $"{racine}/entites/{evenement.Id}/index/{index.Id}/attributs", new SaisieIndexAttributDto(montant.Id, 2));
        var methode = await CreerAsync<MethodeDto>(c.Chef, $"{racine}/entites/{evenement.Id}/methodes", new SaisieMethodeDto("Reporter", "Task<bool>"));
        await CreerAsync<ParametreMethodeDto>(c.Chef, $"{racine}/entites/{evenement.Id}/methodes/{methode.Id}/parametres", new SaisieParametreMethodeDto("jours", "int"));
        await CreerAsync<ParametreMethodeDto>(c.Chef, $"{racine}/entites/{evenement.Id}/methodes/{methode.Id}/parametres",
            new SaisieParametreMethodeDto("motif", "string", 2, true, "\"aucun\""));

        var export = await ExportAsync(c.Chef, racine);
        (await ExportAsync(c.Chef, racine)).Should().Equal(export);
        (await ExportAsync(c.Observateur, racine)).Should().Equal(export);
        var texte = Encoding.UTF8.GetString(export);
        texte.Should().StartWith("{\n  \"formatVersion\": 1,");
        Regex.IsMatch(texte, "[0-9a-f]{8}-[0-9a-f]{4}-").Should().BeFalse("le fichier référence les éléments par noms, jamais par identifiant");
        texte.Should().Contain("\"parent\": {").And.Contain("\"strategieHeritage\": \"Tpt\"").And.Contain("\"role\": \"parent\"")
            .And.Contain("ix_evenement_debut").And.Contain("\"Reporter\"").And.Contain("\"membre_projet\"");
        var piece = await c.Chef.GetAsync($"{racine}/export?telecharger=true");
        piece.Content.Headers.ContentDisposition!.FileName.Should().Be("modele-v1.json");
        (await piece.Content.ReadAsByteArrayAsync()).Should().Equal(export);

        await Attendre(ImportAsync(c.Observateur, c.Racine, export), HttpStatusCode.Forbidden);
        var r = await ImportAsync(c.Chef, c.Racine, export);
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var importe = (await r.Content.ReadFromJsonAsync<ModeleDto>())!;
        (importe.NumeroVersion, importe.Statut, importe.Nom).Should().Be((2, StatutModeleDto.Brouillon, "GestionProjet"));
        r.Headers.Location!.ToString().Should().Be($"{c.Racine}/{importe.Id}");

        var reexport = await ExportAsync(c.Chef, $"{c.Racine}/{importe.Id}");
        Encoding.UTF8.GetString(reexport).Should().Be(texte);
        reexport.Should().Equal(export);
        (await ListerAsync<DefautCoherenceDto>(c.Chef, $"{c.Racine}/{importe.Id}/coherence")).Should().BeEmpty();
    }

    /// <summary>Import refusé (422) avec la liste des erreurs et leur chemin JSON, sans rien créer ; version de format inconnue ; JSON non conforme ; 413.</summary>
    [Fact]
    public async Task Echange_import_invalide_422_sans_rien_creer_et_version_inconnue_refusee()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        await NouveauModeleAsync(c);
        async Task<int> NombreAsync() => (await ListerAsync<ModeleDto>(c.Chef, c.Racine)).Count;
        async Task<int> ModulesAsync() => int.Parse((await ScalarAsync(
            $"SELECT count(*) FROM modelisation.module mo JOIN modelisation.modele_domaine m ON m.id = mo.modele_id WHERE m.projet_id = '{c.P}'"))!, CultureInfo.InvariantCulture);

        // Erreurs du fichier : toutes rendues, chacune à son chemin.
        var invalide = ModeleFichier(
            [
                ModuleFichier("REF",
                    EntiteFichier("client", "absent", AttributFichier("statut", TypeLogiqueDto.Enum, enumeration: new ReferenceElementDto("REF", "inconnue"))),
                    EntiteFichier("Mauvais Nom"),
                    EntiteFichier("produit", null, AttributFichier("prix", TypeLogiqueDto.Decimal))),
                ModuleFichier("REF"),
            ],
            new AssociationEchangeDto("achete", "achete", NatureAssociationDto.Association, RegleSuppressionDto.Restrict,
                [PatteFichier("REF", "client", CardinaliteMaxDto.N), PatteFichier("REF", "fantome", CardinaliteMaxDto.N, ordre: 2)], []));
        var erreurs = await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine, Fichier(invalide)));
        erreurs.Select(e => e.Chemin).Should().BeEquivalentTo(
            "$.modules[1].code",
            "$.modules[0].entites[0].attributs[1].enumeration",
            "$.modules[0].entites[0].attributLibelle",
            "$.modules[0].entites[1].nomTechnique",
            "$.modules[0].entites[2].attributs[1].precisionNum",
            "$.associations[0].pattes[1].entite");
        erreurs.Should().OnlyContain(e => e.Message.Length > 0);
        erreurs.Single(e => e.Chemin.EndsWith(".enumeration", StringComparison.Ordinal)).Message.Should().Contain("REF.inconnue");

        // Règle vérifiée par un service à la création (réflexive sans rôle) : 422 au chemin de la patte, transaction annulée (ni modèle ni module).
        var reflexive = ModeleFichier([ModuleFichier("REF", EntiteFichier("noeud"))],
            new AssociationEchangeDto("arbre", "arbre", NatureAssociationDto.Association, RegleSuppressionDto.Restrict,
                [PatteFichier("REF", "noeud", CardinaliteMaxDto.N), PatteFichier("REF", "noeud", CardinaliteMaxDto.Un, ordre: 2)], []));
        var (avant, modulesAvant) = (await NombreAsync(), await ModulesAsync());
        var refus = await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine, Fichier(reflexive)));
        refus.Should().ContainSingle().Which.Should().Be(("$.associations[0].pattes[1]", "Association réflexive : chaque patte doit porter un rôle."));
        (await NombreAsync(), await ModulesAsync()).Should().Be((avant, modulesAvant));

        // Version de format inconnue, absente ; JSON invalide ; propriété inconnue ; null interdit.
        var valide = Encoding.UTF8.GetString(Fichier(ModeleFichier([ModuleFichier("REF", EntiteFichier("noeud"))])));
        var v2 = await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine, Encoding.UTF8.GetBytes(valide.Replace("\"formatVersion\": 1", "\"formatVersion\": 2", StringComparison.Ordinal))));
        v2.Should().ContainSingle().Which.Should().Be(("$.formatVersion", "Version de format 2 non prise en charge : seule la version 1 est acceptée."));
        (await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine, Encoding.UTF8.GetBytes("{\"nom\": \"x\"}")))).Single().Chemin.Should().Be("$.formatVersion");
        (await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine, Encoding.UTF8.GetBytes("{\"formatVersion\": 1,")))).Should().ContainSingle();
        var inconnue = await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine,
            Encoding.UTF8.GetBytes(valide.Replace("\"namespaceRacine\": \"Acme.Import\"", "\"namespaceRacine\": \"Acme.Import\", \"intrus\": 1", StringComparison.Ordinal))));
        inconnue.Should().ContainSingle();
        var nul = await ErreursImportAsync(await ImportAsync(c.Chef, c.Racine,
            Encoding.UTF8.GetBytes(valide.Replace("\"code\": \"REF\"", "\"code\": null", StringComparison.Ordinal))));
        nul.Single().Chemin.Should().Be("$.modules[0].code");
        await Attendre(ImportAsync(c.Chef, c.Racine, new byte[(int)FormatEchangeModele.TailleMaxOctets + 1]), HttpStatusCode.RequestEntityTooLarge);
        (await NombreAsync(), await ModulesAsync()).Should().Be((avant, modulesAvant));

        // Le fichier valide passe.
        await Attendre(ImportAsync(c.Chef, c.Racine, Encoding.UTF8.GetBytes(valide)), HttpStatusCode.Created);
        (await NombreAsync()).Should().Be(avant + 1);
    }

    /// <summary>Périmètre : un vrai projet hors périmètre (Q de dir2) ou le projet P vu de dir2 → 404 en export comme en import.</summary>
    [Fact]
    public async Task Echange_perimetre_404_hors_perimetre()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var m = await NouveauModeleAsync(c);
        var export = await ExportAsync(c.Chef, $"{c.Racine}/{m.Id}");
        var dehors = Client(f, "dir2");
        await Attendre(dehors.GetAsync($"{c.Racine}/{m.Id}/export"), HttpStatusCode.NotFound);
        await Attendre(ImportAsync(dehors, c.Racine, export), HttpStatusCode.NotFound);
        await Attendre(ImportAsync(dehors, c.Racine, Encoding.UTF8.GetBytes("pas du json")), HttpStatusCode.NotFound);

        var r = await dehors.PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet Q", _dev));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var racineQ = $"/api/projets/{(await r.Content.ReadFromJsonAsync<ProjetDto>())!.Id}/modeles";
        await Attendre(dehors.GetAsync($"{racineQ}/{m.Id}/export"), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{racineQ}/{m.Id}/export"), HttpStatusCode.NotFound);
        await Attendre(ImportAsync(c.Chef, racineQ, export), HttpStatusCode.NotFound);
        await Attendre(c.Chef.GetAsync($"{c.Racine}/{Guid.NewGuid()}/export"), HttpStatusCode.NotFound);
        (await ListerAsync<ModeleDto>(dehors, racineQ)).Should().BeEmpty();
    }

    /// <summary>Tables d'association N:N du schéma de référence (2 FK NOT NULL, table non référencée, paire unique ou aucune colonne métier).</summary>
    private static readonly string[] AssociationsReference =
        ["agent_competence", "baseline_tache", "dependance_tache", "entite_interface", "index_attribut", "sprint_membre", "vote_poker"];

    /// <summary>
    /// Rétro-ingénierie (P10-T05) de database/01-schema.sql chargé dans une base vierge dédiée : 101 tables reconnues (94 entités + 7 associations N:N),
    /// modèle sans défaut ERREUR dont le MLD redonne les mêmes 101 tables, importé par le chemin d'import (201) et toujours sans ERREUR.
    /// </summary>
    [Fact]
    public async Task Retro_ingenierie_du_schema_de_reference_64_tables_et_associations_N_N()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        IReadOnlyList<TableCatalogue> catalogue = [];
        await SurBaseViergeAsync(async b =>
        {
            await new NpgsqlCommand(await File.ReadAllTextAsync(SchemaSql.Chemin()), b).ExecuteNonQueryAsync();
            catalogue = await LecteurCataloguePostgres.LireAsync(b);
        });

        var attendues = SchemaSql.Tables().Select(t => $"{t.Schema}.{t.Table}").ToList();
        attendues.Should().HaveCount(101);
        catalogue.Select(t => $"{t.Schema}.{t.Nom}").Should().BeEquivalentTo(attendues);
        catalogue.Single(t => t.Nom == "entite_organisationnelle").ClesEtrangeres.Select(k => (k.Colonnes[0], k.TableCible, k.SurSuppression))
            .Should().BeEquivalentTo([("parent_id", "entite_organisationnelle", "RESTRICT"), ("responsable_id", "agent", "SET NULL")]);

        var modele = RetroIngenierieMcd.Transformer(catalogue, "Référence", "Gprojet.Domaine");
        var entites = modele.Modules.SelectMany(x => x.Entites).ToList();
        var nn = modele.Associations.Where(a => a.Pattes.Count == 2 && a.Pattes.All(p => p.CardMax == CardinaliteMax.N)).ToList();
        nn.Select(a => a.NomTechnique).Should().BeEquivalentTo(AssociationsReference);
        (entites.Count + nn.Count).Should().Be(101);
        var noms = entites.ToDictionary(e => e.Id, e => e.NomTechnique);
        nn.Single(a => a.NomTechnique == "entite_interface").Should().Match<Association>(a => a.Attributs.Count == 0);
        nn.Single(a => a.NomTechnique == "entite_interface").Pattes.Select(p => (noms[p.EntiteId], p.Role)).Should().Equal(("entite", "entite"), ("entite", "interface"));
        nn.Single(a => a.NomTechnique == "dependance_tache").Attributs.Select(a => a.NomTechnique).Should().Equal("type_lien", "delai_j");
        var ticket = entites.Single(e => e.NomTechnique == "ticket");
        ticket.Attributs.Single(a => a.NomTechnique == "priorite").TypeLogique.Should().Be(TypeLogique.Enum);
        modele.Associations.Should().Contain(a => a.NomTechnique == "fk_entite_organisationnelle_parent"
                                                  && a.Pattes.All(p => noms[p.EntiteId] == "entite_organisationnelle" && p.Role != null));

        ControleCoherence.Controler(modele).Where(d => d.Gravite == GraviteDefaut.Erreur).Should().BeEmpty();
        TransformationMcdMld.Calculer(modele).Select(t => $"{t.Schema}.{t.Nom}").Should().BeEquivalentTo(attendues);

        // Même chemin que l'import d'un fichier : nouveau modèle BROUILLON, rapport de cohérence sans ERREUR.
        var r = await ImportAsync(c.Chef, c.Racine, JsonSerializer.SerializeToUtf8Bytes(EchangeModeleMapper.VersEchange(modele), FormatEchangeModele.Options));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var importe = (await r.Content.ReadFromJsonAsync<ModeleDto>())!;
        importe.Statut.Should().Be(StatutModeleDto.Brouillon);
        (await ListerAsync<DefautCoherenceDto>(c.Chef, $"{c.Racine}/{importe.Id}/coherence")).Should().NotContain(d => d.Gravite == GraviteDefautDto.Erreur);
        (await ListerAsync<EntiteDto>(c.Chef, $"{c.Racine}/{importe.Id}/entites")).Should().HaveCount(entites.Count);
    }

    /// <summary>
    /// Dogfooding (P10-T06) : le modèle de la plateforme versionné (database/modele-plateforme.json, produit par <see cref="ModelePlateformeTests"/>)
    /// s'importe par l'API sans défaut ERREUR, et le MPD de la version importée (MLD persisté puis script SQL) est database/modele-plateforme.sql.
    /// </summary>
    [Fact]
    public async Task Modele_de_la_plateforme_du_depot_importe_sans_erreur_redonne_le_MPD_du_depot()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var dossier = Path.GetDirectoryName(SchemaSql.Chemin())!;
        var r = await ImportAsync(c.Chef, c.Racine, await File.ReadAllBytesAsync(Path.Combine(dossier, "modele-plateforme.json")));
        r.StatusCode.Should().Be(HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        var racine = $"{c.Racine}/{(await r.Content.ReadFromJsonAsync<ModeleDto>())!.Id}";
        (await ListerAsync<DefautCoherenceDto>(c.Chef, $"{racine}/coherence")).Should().NotContain(d => d.Gravite == GraviteDefautDto.Erreur);

        (await GenererMldAsync(c.Chef, racine)).Tables.Should().HaveCount(101);
        (await SqlAsync(c.Chef, racine)).Should().Be(await File.ReadAllTextAsync(Path.Combine(dossier, "modele-plateforme.sql")));
    }
}
