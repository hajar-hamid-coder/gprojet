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
using UglyToad.PdfPig;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Versions, comparaison, circuit de validation et exports des modèles sur pg-test (P10-T09). D1 → V1 (chefV) → S1 (chefS ; a2 membre, arch membre de fonction
/// ARCHITECTE, cp chef de projet, obs observateur) ; D2 (dir2) est un autre périmètre.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class VersionsModelesApiTests(PgTestFixture pg) : IAsyncLifetime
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
        string[] agents = ["dir", "chefV", "chefS", "a2", "arch", "cp", "obs", "dir2"];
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
        foreach (var a in new[] { "a2", "arch", "cp", "obs" })
        {
            rattachement[a] = "S1";
        }

        sql += string.Concat(agents.Select(a =>
            $"INSERT INTO org.agent (id, matricule, nom, prenom, email, entite_id, actif) VALUES ('{Id(a)}', '{Mat(a)}', 'Nom{a}', 'Prenom', '{a}{_sfx}@x.ma', '{Id(rattachement[a])}', true);\n" +
            $"INSERT INTO org.rattachement (agent_id, entite_id, date_debut) VALUES ('{Id(a)}', '{Id(rattachement[a])}', '{Aujourdhui.AddDays(-30):yyyy-MM-dd}');\n"));
        sql += string.Concat(entites.Select(e => $"UPDATE org.entite_organisationnelle SET responsable_id = '{Id(e.Chef)}' WHERE id = '{Id(e.Cle)}';\n"));
        sql += "INSERT INTO org.fonction (code, libelle) SELECT 'ARCHITECTE', 'Architecte' WHERE NOT EXISTS (SELECT 1 FROM org.fonction WHERE code = 'ARCHITECTE' AND NOT est_supprime);\n"
               + $"UPDATE org.agent SET fonction_id = (SELECT id FROM org.fonction WHERE code = 'ARCHITECTE' AND NOT est_supprime LIMIT 1) WHERE id = '{Id("arch")}';\n";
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

    private sealed record Ctx(
        Guid Projet, HttpClient Chef, HttpClient Observateur, HttpClient Membre, HttpClient Architecte, HttpClient ChefProjet, HttpClient Dehors,
        string Racine, ModeleDto Modele, ModuleDto Module, EntiteDto Client, EntiteDto Facture, AttributDto NomClient, EnumerationDto Statut,
        IndexDto Index, MethodeDto Methode, DiagrammeDto Mcd, DiagrammeDto Sequence, LienDiagrammeDto Lien)
    {
        public string Url(ModeleDto? m = null) => $"{Racine}/{(m ?? Modele).Id}";
    }

    /// <summary>Projet de S1 avec une équipe complète et un modèle cohérent contenant un exemplaire de chaque type d'élément et deux diagrammes.</summary>
    private async Task<Ctx> ContexteAsync(WebApplicationFactory<Program> f)
    {
        var p = (await CreerAsync<ProjetDto>(Client(f, "dir"), "/api/projets", new CreerProjetDto("Projet versions", _dev))).Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        await CreerAsync<MembreProjetDto>(chef, $"/api/projets/{p}/membres", new AjouterMembreDto(Id("a2"), RoleDeProjet.Membre));
        await CreerAsync<MembreProjetDto>(chef, $"/api/projets/{p}/membres", new AjouterMembreDto(Id("arch"), RoleDeProjet.Membre));
        await CreerAsync<MembreProjetDto>(chef, $"/api/projets/{p}/membres", new AjouterMembreDto(Id("cp"), RoleDeProjet.Membre));
        await CreerAsync<MembreProjetDto>(chef, $"/api/projets/{p}/membres", new AjouterMembreDto(Id("obs"), RoleDeProjet.Observateur));
        (await chef.PutAsJsonAsync($"/api/projets/{p}/chef-projet", new DesignerChefProjetDto(Id("cp")))).StatusCode.Should().Be(HttpStatusCode.OK);

        var racine = $"/api/projets/{p}/modeles";
        var m = await CreerAsync<ModeleDto>(chef, racine, new SaisieModeleDto("Modèle", "Acme.Domaine"));
        var u = $"{racine}/{m.Id}";
        var mod = await CreerAsync<ModuleDto>(chef, $"{u}/modules", new SaisieModuleDto("VEN", "Ventes", "ventes", "Acme.Domaine.Ventes"));
        var client = await CreerAsync<EntiteDto>(chef, $"{u}/entites", new SaisieEntiteDto(mod.Id, "Client", "client", "clients"));
        var facture = await CreerAsync<EntiteDto>(chef, $"{u}/entites", new SaisieEntiteDto(mod.Id, "Facture", "facture", "factures"));
        foreach (var e in new[] { client, facture })
        {
            await CreerAsync<AttributDto>(chef, $"{u}/entites/{e.Id}/attributs", new SaisieAttributDto("Id", "id", TypeLogiqueDto.Uuid, EstIdentifiant: true, EstObligatoire: true));
        }

        var nom = await CreerAsync<AttributDto>(chef, $"{u}/entites/{client.Id}/attributs", new SaisieAttributDto("Nom", "nom", TypeLogiqueDto.Texte, Ordre: 2));
        var statut = await CreerAsync<EnumerationDto>(chef, $"{u}/enumerations", new SaisieEnumerationDto(mod.Id, "Statut", "statut"));
        await CreerAsync<ValeurEnumerationDto>(chef, $"{u}/enumerations/{statut.Id}/valeurs", new SaisieValeurEnumerationDto("ACTIF", "Actif"));
        var index = await CreerAsync<IndexDto>(chef, $"{u}/entites/{client.Id}/index", new SaisieIndexDto("ix_client_nom"));
        await CreerAsync<IndexAttributDto>(chef, $"{u}/entites/{client.Id}/index/{index.Id}/attributs", new SaisieIndexAttributDto(nom.Id));
        var methode = await CreerAsync<MethodeDto>(chef, $"{u}/entites/{client.Id}/methodes", new SaisieMethodeDto("calculer", "int"));
        await CreerAsync<ParametreMethodeDto>(chef, $"{u}/entites/{client.Id}/methodes/{methode.Id}/parametres", new SaisieParametreMethodeDto("a", "int"));

        var mcd = await CreerAsync<DiagrammeDto>(chef, $"{u}/diagrammes", new SaisieDiagrammeDto(TypeDiagrammeDto.Mcd, "Schema"));
        await CreerAsync<ElementDiagrammeDto>(chef, $"{u}/diagrammes/{mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, client.Id, 10, 20));
        await CreerAsync<ElementDiagrammeDto>(chef, $"{u}/diagrammes/{mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Entite, facture.Id, 300, 20));
        var lien = await CreerAsync<LienDiagrammeDto>(chef, $"{u}/diagrammes/{mcd.Id}/liens", new SaisieLienDiagrammeDto(
            new SaisieAssociationDto("Passe", "passe"),
            new SaisiePatteDto(client.Id, 0, CardinaliteMaxDto.N, Ordre: 1),
            new SaisiePatteDto(facture.Id, 1, CardinaliteMaxDto.Un, Ordre: 2), 150, 80));
        var seq = await CreerAsync<DiagrammeDto>(chef, $"{u}/diagrammes", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Flux", SourceTexte: "sequenceDiagram\n A->>B: salut"));
        mcd = (await chef.GetFromJsonAsync<DiagrammeDto>($"{u}/diagrammes/{mcd.Id}"))!;
        return new Ctx(p, chef, Client(f, "obs"), Client(f, "a2"), Client(f, "arch"), Client(f, "cp"), Client(f, "dir2"), racine, m, mod, client, facture, nom, statut, index, methode, mcd, seq, lien);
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

    private static async Task<ModeleDto> TransitionnerAsync(HttpClient c, string url, StatutModeleDto cible, string? motif = null)
    {
        var r = await c.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(cible, motif));
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<ModeleDto>())!;
    }

    private static async Task<List<ChangementModeleDto>> ComparerAsync(HttpClient c, string racine, Guid de, Guid vers)
    {
        var r = await c.GetAsync($"{racine}/comparer?de={de}&vers={vers}");
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<List<ChangementModeleDto>>())!;
    }

    [Fact]
    public async Task Copie_profonde_puis_comparaison_liste_exactement_les_changements()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var v2 = await CreerAsync<ModeleDto>(c.Chef, $"{c.Url()}/versions", new { });
        v2.NumeroVersion.Should().Be(2);
        v2.Statut.Should().Be(StatutModeleDto.Brouillon);
        v2.Id.Should().NotBe(c.Modele.Id);
        (v2.Nom, v2.NamespaceRacine).Should().Be((c.Modele.Nom, c.Modele.NamespaceRacine));
        (await c.Chef.GetFromJsonAsync<List<ModeleDto>>(c.Racine))!.Select(m => m.NumeroVersion).Should().Equal(1, 2);

        // Mêmes éléments, identifiants différents.
        var entites1 = (await c.Chef.GetFromJsonAsync<List<EntiteDto>>($"{c.Url()}/entites"))!;
        var entites2 = (await c.Chef.GetFromJsonAsync<List<EntiteDto>>($"{c.Url(v2)}/entites"))!;
        entites2.Select(e => e.NomTechnique).Should().Equal(entites1.Select(e => e.NomTechnique));
        entites2.Select(e => e.Id).Should().NotIntersectWith(entites1.Select(e => e.Id));
        (await c.Chef.GetFromJsonAsync<List<AssociationDto>>($"{c.Url(v2)}/associations"))!.Should().ContainSingle().Which.Pattes.Should().HaveCount(2);

        // Diagrammes copiés, éléments remappés vers les nouvelles entités.
        var diagrammes2 = (await c.Chef.GetFromJsonAsync<List<DiagrammeDto>>($"{c.Url(v2)}/diagrammes"))!;
        diagrammes2.Select(d => (d.Type, d.Nom)).Should().BeEquivalentTo([(TypeDiagrammeDto.Mcd, "Schema"), (TypeDiagrammeDto.Sequence, "Flux")]);
        var mcd2 = diagrammes2.Single(d => d.Type == TypeDiagrammeDto.Mcd);
        mcd2.Id.Should().NotBe(c.Mcd.Id);
        mcd2.Elements.Should().HaveCount(3);
        mcd2.Elements.Where(e => e.TypeElement == TypeElementDiagrammeDto.Entite).Select(e => e.ElementId).Should().BeEquivalentTo(entites2.Select(e => e.Id));
        mcd2.Elements.Select(e => e.Id).Should().NotIntersectWith(c.Mcd.Elements.Select(e => e.Id));
        diagrammes2.Single(d => d.Type == TypeDiagrammeDto.Sequence).SourceTexte.Should().Be("sequenceDiagram\n A->>B: salut");

        // Copie fidèle : aucune différence.
        (await ComparerAsync(c.Chef, c.Racine, c.Modele.Id, v2.Id)).Should().BeEmpty();

        // Six modifications de la version 2 : la comparaison les liste exactement, triées.
        var e2 = entites2.Single(e => e.NomTechnique == "facture");
        (await c.Chef.PutAsJsonAsync($"{c.Url(v2)}/entites/{e2.Id}", new SaisieEntiteDto(e2.ModuleId, e2.Nom, e2.NomTechnique, "factures2", Version: e2.Version))).StatusCode.Should().Be(HttpStatusCode.OK);
        var client2 = entites2.Single(e => e.NomTechnique == "client");
        await CreerAsync<AttributDto>(c.Chef, $"{c.Url(v2)}/entites/{client2.Id}/attributs", new SaisieAttributDto("Age", "age", TypeLogiqueDto.Entier, Ordre: 3));
        var index2 = (await c.Chef.GetFromJsonAsync<List<IndexDto>>($"{c.Url(v2)}/entites/{client2.Id}/index"))!.Single();
        (await c.Chef.DeleteAsync($"{c.Url(v2)}/entites/{client2.Id}/index/{index2.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var enum2 = (await c.Chef.GetFromJsonAsync<List<EnumerationDto>>($"{c.Url(v2)}/enumerations"))!.Single();
        await CreerAsync<ValeurEnumerationDto>(c.Chef, $"{c.Url(v2)}/enumerations/{enum2.Id}/valeurs", new SaisieValeurEnumerationDto("INACTIF", "Inactif", Ordre: 2));
        var elementClient = mcd2.Elements.Single(e => e.ElementId == client2.Id);
        (await c.Chef.PutAsJsonAsync($"{c.Url(v2)}/diagrammes/{mcd2.Id}/elements/{elementClient.Id}/position", new PositionElementDto(100, 20, Version: elementClient.Version))).StatusCode.Should().Be(HttpStatusCode.OK);
        var seq2 = diagrammes2.Single(d => d.Type == TypeDiagrammeDto.Sequence);
        (await c.Chef.PutAsJsonAsync($"{c.Url(v2)}/diagrammes/{seq2.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Flux", seq2.Version, "sequenceDiagram\n A->>C: salut", seq2.Langage))).StatusCode.Should().Be(HttpStatusCode.OK);

        var attendu = new ChangementModeleDto[]
        {
            new(NatureChangementDto.Modification, TypeElementComparaisonDto.ElementDiagramme, "Mcd:Schema/Entite:VEN.client", "x", "10", "100"),
            new(NatureChangementDto.Modification, TypeElementComparaisonDto.Diagramme, "Sequence:Flux", "sourceTexte", "sequenceDiagram\n A->>B: salut", "sequenceDiagram\n A->>C: salut"),
            new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Attribut, "VEN/client/age"),
            new(NatureChangementDto.Suppression, TypeElementComparaisonDto.Index, "VEN/client/ix_client_nom"),
            new(NatureChangementDto.Modification, TypeElementComparaisonDto.Entite, "VEN/facture", "nomPluriel", "factures", "factures2"),
            new(NatureChangementDto.Ajout, TypeElementComparaisonDto.ValeurEnumeration, "VEN/statut/INACTIF"),
        };
        var liste = await ComparerAsync(c.Chef, c.Racine, c.Modele.Id, v2.Id);
        liste.Should().Equal(attendu);
        (await ComparerAsync(c.Observateur, c.Racine, c.Modele.Id, v2.Id)).Should().Equal(attendu, "la comparaison est en lecture");
        (await ComparerAsync(c.Chef, c.Racine, v2.Id, c.Modele.Id)).Select(x => x.Nature).Should().Equal(
            NatureChangementDto.Modification, NatureChangementDto.Modification, NatureChangementDto.Suppression, NatureChangementDto.Ajout, NatureChangementDto.Modification, NatureChangementDto.Suppression);

        // Modèle inconnu : 404 ; un observateur ne crée pas de version : 403.
        await Attendre(c.Chef.GetAsync($"{c.Racine}/comparer?de={c.Modele.Id}&vers={Guid.NewGuid()}"), HttpStatusCode.NotFound);
        await Attendre(c.Observateur.PostAsJsonAsync($"{c.Url()}/versions", new { }), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Copie_en_echec_ne_cree_aucune_version()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        // Une donnée héritée que le CHECK ne retiendrait plus : la copie échoue à mi-parcours et la transaction annule tout.
        var definition = (await ScalarAsync("SELECT pg_get_constraintdef(oid) FROM pg_constraint WHERE conname = 'module_schema_bd_check'"))!;
        await Executer("ALTER TABLE modelisation.module DROP CONSTRAINT module_schema_bd_check");
        try
        {
            await Executer($"UPDATE modelisation.module SET schema_bd = 'Mauvais Schema' WHERE id = '{c.Module.Id}'");
            await Attendre(c.Chef.PostAsJsonAsync($"{c.Url()}/versions", new { }), HttpStatusCode.UnprocessableEntity);
            (await c.Chef.GetFromJsonAsync<List<ModeleDto>>(c.Racine))!.Should().ContainSingle();
            (await ScalarAsync($"SELECT count(*) FROM modelisation.module WHERE modele_id <> '{c.Modele.Id}' AND modele_id IN (SELECT id FROM modelisation.modele_domaine WHERE projet_id = '{c.Projet}')")).Should().Be("0");
        }
        finally
        {
            await Executer($"UPDATE modelisation.module SET schema_bd = 'ventes' WHERE id = '{c.Module.Id}'; ALTER TABLE modelisation.module ADD CONSTRAINT module_schema_bd_check {definition}");
        }
    }

    [Fact]
    public async Task Circuit_de_validation_roles_coherence_trace_et_notifications()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var url = c.Url();
        var chemin = $"/api/projets/{c.Projet}/modeles";

        // Droits affichés : le chef de service écrit sans décider ; l'architecte et le chef de projet décident ; l'observateur ni l'un ni l'autre.
        (await c.Chef.GetFromJsonAsync<EtatValidationModeleDto>($"{url}/validation")).Should().Be(new EtatValidationModeleDto(true, false));
        (await c.Architecte.GetFromJsonAsync<EtatValidationModeleDto>($"{url}/validation")).Should().Be(new EtatValidationModeleDto(true, true));
        (await c.ChefProjet.GetFromJsonAsync<EtatValidationModeleDto>($"{url}/validation")).Should().Be(new EtatValidationModeleDto(true, true));
        (await c.Observateur.GetFromJsonAsync<EtatValidationModeleDto>($"{url}/validation")).Should().Be(new EtatValidationModeleDto(false, false));

        // Soumission : droit d'écriture (403), transition inconnue (422), cohérence sans ERREUR (422).
        await Attendre(c.Observateur.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.EnValidation)), HttpStatusCode.Forbidden);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Valide)), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Fige)), HttpStatusCode.UnprocessableEntity);
        var sansId = await CreerAsync<EntiteDto>(c.Chef, $"{url}/entites", new SaisieEntiteDto(c.Module.Id, "Orphelin", "orphelin", "orphelins"));
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.EnValidation)), HttpStatusCode.UnprocessableEntity);
        (await c.Chef.GetFromJsonAsync<ModeleDto>(url))!.Statut.Should().Be(StatutModeleDto.Brouillon);
        (await c.Chef.DeleteAsync($"{url}/entites/{sansId.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await TransitionnerAsync(c.Membre, url, StatutModeleDto.EnValidation)).Statut.Should().Be(StatutModeleDto.EnValidation);
        (await ScalarAsync($"SELECT string_agg(destinataire_id::text, ',' ORDER BY destinataire_id::text) FROM commun.notification WHERE type = 'VALIDATION_DEMANDEE' AND lien = '/projets/{c.Projet}/modelisation'"))
            .Should().Be(string.Join(',', new[] { Id("arch"), Id("cp") }.Select(g => g.ToString()).Order(StringComparer.Ordinal)), "les valideurs sont notifiés, pas le soumetteur");

        // En validation : plus de modification sémantique (422) ; seuls le chef de projet et l'architecte décident (403).
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/modules", new SaisieModuleDto("RH", "RH", "rh", "A.B")), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Valide)), HttpStatusCode.Forbidden);
        await Attendre(c.Membre.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Brouillon, "non")), HttpStatusCode.Forbidden);
        await Attendre(c.Observateur.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Valide)), HttpStatusCode.Forbidden);

        // Refus : motif obligatoire (400), tracé en commentaire du projet ; le chef de projet est notifié.
        await Attendre(c.Architecte.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Brouillon)), HttpStatusCode.BadRequest);
        await Attendre(c.Architecte.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.Brouillon, "   ")), HttpStatusCode.BadRequest);
        (await TransitionnerAsync(c.Architecte, url, StatutModeleDto.Brouillon, "Index manquant sur facture")).Statut.Should().Be(StatutModeleDto.Brouillon);
        (await ScalarAsync($"SELECT count(*) FROM commun.commentaire WHERE type_cible = 'PROJET' AND cible_id = '{c.Projet}' AND auteur_id = '{Id("arch")}' AND contenu LIKE '%Index manquant sur facture%'")).Should().Be("1");
        (await ScalarAsync($"SELECT count(*) FROM commun.notification WHERE destinataire_id = '{Id("cp")}' AND type = 'VALIDATION_RESULTAT' AND message = 'Index manquant sur facture'")).Should().Be("1");

        // Nouvelle soumission puis validation par le chef de projet : mise en page encore autorisée, sémantique refusée.
        await TransitionnerAsync(c.Chef, url, StatutModeleDto.EnValidation);
        (await TransitionnerAsync(c.ChefProjet, url, StatutModeleDto.Valide)).Statut.Should().Be(StatutModeleDto.Valide);
        var elementClient = c.Mcd.Elements.Single(e => e.ElementId == c.Client.Id);
        (await c.Chef.PutAsJsonAsync($"{url}/diagrammes/{c.Mcd.Id}/elements/{elementClient.Id}/position", new PositionElementDto(12, 22, Version: elementClient.Version))).StatusCode.Should().Be(HttpStatusCode.OK);
        await Attendre(c.Chef.PostAsJsonAsync($"{url}/entites", new SaisieEntiteDto(c.Module.Id, "Tard", "tard", "tards")), HttpStatusCode.UnprocessableEntity);

        // Gel par l'architecte : définitif.
        (await TransitionnerAsync(c.Architecte, url, StatutModeleDto.Fige)).Statut.Should().Be(StatutModeleDto.Fige);
        foreach (var cible in new[] { StatutModeleDto.Brouillon, StatutModeleDto.EnValidation, StatutModeleDto.Valide })
        {
            await Attendre(c.ChefProjet.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(cible, "x")), HttpStatusCode.UnprocessableEntity);
        }

        // Historique : cinq changements de statut tracés avec leur auteur.
        (await ScalarAsync($"SELECT string_agg(nouvelle_valeur, ',' ORDER BY id) FROM commun.historique WHERE cible_id = '{c.Modele.Id}' AND champ = 'statut'"))
            .Should().Be("EN_VALIDATION,BROUILLON,EN_VALIDATION,VALIDE,FIGE");
        (await ScalarAsync($"SELECT count(*) FROM commun.historique WHERE cible_id = '{c.Modele.Id}' AND champ = 'statut' AND agent_id = '{Id("arch")}'")).Should().Be("2");

        // Périmètre : un autre périmètre ne voit rien (404) sur un vrai modèle.
        await Attendre(c.Dehors.GetAsync($"{chemin}/comparer?de={c.Modele.Id}&vers={c.Modele.Id}"), HttpStatusCode.NotFound);
        await Attendre(c.Dehors.PostAsJsonAsync($"{url}/versions", new { }), HttpStatusCode.NotFound);
        await Attendre(c.Dehors.GetAsync($"{url}/validation"), HttpStatusCode.NotFound);
        await Attendre(c.Dehors.PostAsJsonAsync($"{url}/validation", new TransitionModeleDto(StatutModeleDto.EnValidation)), HttpStatusCode.NotFound);
        await Attendre(c.Dehors.GetAsync($"{url}/diagrammes/{c.Mcd.Id}/export?format=Pdf"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Modele_fige_refuse_toute_ecriture_sur_chaque_famille_de_routes()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var u = c.Url();
        var attrAssoc = await CreerAsync<AttributDto>(c.Chef, $"{u}/associations/{c.Lien.Association.Id}/attributs", new SaisieAttributDto("Date", "date_passe", TypeLogiqueDto.Date));
        await Executer($"UPDATE modelisation.modele_domaine SET statut = 'FIGE' WHERE id = '{c.Modele.Id}'");
        var assoc = c.Lien.Association;
        var pointDeDiagramme = c.Mcd.Elements[0];
        var tout = (await c.Chef.GetFromJsonAsync<List<EntiteDto>>($"{u}/entites"))!.Single(e => e.Id == c.Client.Id);
        var nomAttr = (await c.Chef.GetFromJsonAsync<List<AttributDto>>($"{u}/entites/{c.Client.Id}/attributs"))!.Single(a => a.NomTechnique == "nom");
        var patte = assoc.Pattes[0];
        var valeur = (await c.Chef.GetFromJsonAsync<EnumerationDto>($"{u}/enumerations/{c.Statut.Id}"))!.Valeurs[0];
        var ligneIndex = (await c.Chef.GetFromJsonAsync<List<IndexDto>>($"{u}/entites/{c.Client.Id}/index"))![0].Attributs[0];
        var parametre = (await c.Chef.GetFromJsonAsync<List<MethodeDto>>($"{u}/entites/{c.Client.Id}/methodes"))![0].Parametres[0];
        const HttpStatusCode Refus = HttpStatusCode.UnprocessableEntity;

        Func<Task<HttpResponseMessage>>[] ecritures =
        [
            // modèle et modules
            () => c.Chef.PutAsJsonAsync(u, new SaisieModeleDto("X", "A.B", Version: c.Modele.Version)),
            () => c.Chef.DeleteAsync(u),
            () => c.Chef.PostAsJsonAsync($"{u}/modules", new SaisieModuleDto("RH", "RH", "rh", "A.B")),
            () => c.Chef.PutAsJsonAsync($"{u}/modules/{c.Module.Id}", new SaisieModuleDto("VEN", "Autre", "ventes", "A.B", Version: c.Module.Version)),
            () => c.Chef.DeleteAsync($"{u}/modules/{c.Module.Id}"),
            // entités, attributs, index, méthodes
            () => c.Chef.PostAsJsonAsync($"{u}/entites", new SaisieEntiteDto(c.Module.Id, "Neuve", "neuve", "neuves")),
            () => c.Chef.PutAsJsonAsync($"{u}/entites/{c.Client.Id}", new SaisieEntiteDto(c.Module.Id, "Client", "client", "autres", Version: tout.Version)),
            () => c.Chef.DeleteAsync($"{u}/entites/{c.Facture.Id}"),
            () => c.Chef.PostAsJsonAsync($"{u}/entites/{c.Client.Id}/attributs", new SaisieAttributDto("Age", "age", TypeLogiqueDto.Entier)),
            () => c.Chef.PutAsJsonAsync($"{u}/entites/{c.Client.Id}/attributs/{nomAttr.Id}", new SaisieAttributDto("Nom", "nom", TypeLogiqueDto.Texte, EstObligatoire: true, Version: nomAttr.Version)),
            () => c.Chef.DeleteAsync($"{u}/entites/{c.Client.Id}/attributs/{nomAttr.Id}"),
            () => c.Chef.PostAsJsonAsync($"{u}/entites/{c.Client.Id}/index", new SaisieIndexDto("ix2")),
            () => c.Chef.PostAsJsonAsync($"{u}/entites/{c.Client.Id}/index/{c.Index.Id}/attributs", new SaisieIndexAttributDto(nomAttr.Id, 2)),
            () => c.Chef.DeleteAsync($"{u}/entites/{c.Client.Id}/index/{c.Index.Id}/attributs/{ligneIndex.Id}"),
            () => c.Chef.PostAsJsonAsync($"{u}/entites/{c.Client.Id}/methodes", new SaisieMethodeDto("autre", "int")),
            () => c.Chef.PostAsJsonAsync($"{u}/entites/{c.Client.Id}/methodes/{c.Methode.Id}/parametres", new SaisieParametreMethodeDto("b", "int", 2)),
            () => c.Chef.DeleteAsync($"{u}/entites/{c.Client.Id}/methodes/{c.Methode.Id}/parametres/{parametre.Id}"),
            // énumérations
            () => c.Chef.PostAsJsonAsync($"{u}/enumerations", new SaisieEnumerationDto(c.Module.Id, "Autre", "autre")),
            () => c.Chef.PostAsJsonAsync($"{u}/enumerations/{c.Statut.Id}/valeurs", new SaisieValeurEnumerationDto("X", "X", Ordre: 2)),
            () => c.Chef.DeleteAsync($"{u}/enumerations/{c.Statut.Id}/valeurs/{valeur.Id}"),
            // associations
            () => c.Chef.PostAsJsonAsync($"{u}/associations", new SaisieAssociationDto("Autre", "autre")),
            () => c.Chef.PutAsJsonAsync($"{u}/associations/{assoc.Id}", new SaisieAssociationDto("Passe", "passe", Description: "d", Version: assoc.Version)),
            () => c.Chef.PostAsJsonAsync($"{u}/associations/{assoc.Id}/pattes", new SaisiePatteDto(c.Client.Id, 0, CardinaliteMaxDto.N, Role: "r", Ordre: 3)),
            () => c.Chef.DeleteAsync($"{u}/associations/{assoc.Id}/pattes/{patte.Id}"),
            () => c.Chef.PostAsJsonAsync($"{u}/associations/{assoc.Id}/attributs", new SaisieAttributDto("Date", "date_x", TypeLogiqueDto.Date)),
            () => c.Chef.DeleteAsync($"{u}/associations/{assoc.Id}"),
            // diagrammes : création, texte documentaire, suppression, placement, position, retrait, lien
            () => c.Chef.PostAsJsonAsync($"{u}/diagrammes", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Neuf", SourceTexte: "x")),
            () => c.Chef.PutAsJsonAsync($"{u}/diagrammes/{c.Sequence.Id}", new SaisieDiagrammeDto(TypeDiagrammeDto.Sequence, "Flux", c.Sequence.Version, "autre texte", c.Sequence.Langage)),
            () => c.Chef.DeleteAsync($"{u}/diagrammes/{c.Sequence.Id}"),
            () => c.Chef.PostAsJsonAsync($"{u}/diagrammes/{c.Mcd.Id}/elements", new SaisieElementDiagrammeDto(TypeElementDiagrammeDto.Enumeration, c.Statut.Id, 1, 1)),
            () => c.Chef.PutAsJsonAsync($"{u}/diagrammes/{c.Mcd.Id}/elements/{pointDeDiagramme.Id}/position", new PositionElementDto(1, 1, Version: pointDeDiagramme.Version)),
            () => c.Chef.DeleteAsync($"{u}/diagrammes/{c.Mcd.Id}/elements/{pointDeDiagramme.Id}"),
            () => c.Chef.PostAsJsonAsync($"{u}/diagrammes/{c.Mcd.Id}/liens", new SaisieLienDiagrammeDto(new SaisieAssociationDto("Lien2", "lien2"),
                new SaisiePatteDto(c.Client.Id, 0, CardinaliteMaxDto.N, Ordre: 1), new SaisiePatteDto(c.Facture.Id, 1, CardinaliteMaxDto.Un, Ordre: 2), 5, 5)),
            // routes de modification restantes : index, énumération, patte, attribut d'association, méthode
            () => c.Chef.PutAsJsonAsync($"{u}/entites/{c.Client.Id}/index/{c.Index.Id}", new SaisieIndexDto("ix_client_nom", true, c.Index.Version)),
            () => c.Chef.DeleteAsync($"{u}/entites/{c.Client.Id}/index/{c.Index.Id}"),
            () => c.Chef.PutAsJsonAsync($"{u}/entites/{c.Client.Id}/index/{c.Index.Id}/attributs/{ligneIndex.Id}", new SaisieIndexAttributDto(nomAttr.Id, 3, ligneIndex.Version)),
            () => c.Chef.PutAsJsonAsync($"{u}/enumerations/{c.Statut.Id}", new SaisieEnumerationDto(c.Module.Id, "Statut", "statut", Description: "d", Version: c.Statut.Version)),
            () => c.Chef.DeleteAsync($"{u}/enumerations/{c.Statut.Id}"),
            () => c.Chef.PutAsJsonAsync($"{u}/enumerations/{c.Statut.Id}/valeurs/{valeur.Id}", new SaisieValeurEnumerationDto("ACTIF", "Autre", Version: valeur.Version)),
            () => c.Chef.PutAsJsonAsync($"{u}/associations/{assoc.Id}/pattes/{patte.Id}", new SaisiePatteDto(patte.EntiteId, 1, CardinaliteMaxDto.N, Ordre: patte.Ordre, Version: patte.Version)),
            () => c.Chef.PutAsJsonAsync($"{u}/associations/{assoc.Id}/attributs/{attrAssoc.Id}", new SaisieAttributDto("Date", "date_passe", TypeLogiqueDto.Date, EstObligatoire: true, Version: attrAssoc.Version)),
            () => c.Chef.DeleteAsync($"{u}/associations/{assoc.Id}/attributs/{attrAssoc.Id}"),
            () => c.Chef.PutAsJsonAsync($"{u}/entites/{c.Client.Id}/methodes/{c.Methode.Id}", new SaisieMethodeDto("calculer", "long", Version: c.Methode.Version)),
            () => c.Chef.DeleteAsync($"{u}/entites/{c.Client.Id}/methodes/{c.Methode.Id}"),
            () => c.Chef.PutAsJsonAsync($"{u}/entites/{c.Client.Id}/methodes/{c.Methode.Id}/parametres/{parametre.Id}", new SaisieParametreMethodeDto("a", "long", Version: parametre.Version)),
            // MLD
            () => c.Chef.PostAsync($"{u}/mld/generer", null),
        ];
        for (var i = 0; i < ecritures.Length; i++)
        {
            var reponse = await ecritures[i]();
            reponse.StatusCode.Should().Be(Refus, $"écriture n°{i} sur un modèle figé : {await reponse.Content.ReadAsStringAsync()}");
        }

        // L'import crée une NOUVELLE version brouillon sans toucher au modèle figé.
        var export = await c.Chef.GetByteArrayAsync($"{u}/export");
        var import = await c.Chef.PostAsync($"{c.Racine}/import", new ByteArrayContent(export) { Headers = { ContentType = new("application/json") } });
        import.StatusCode.Should().Be(HttpStatusCode.Created, await import.Content.ReadAsStringAsync());
        (await import.Content.ReadFromJsonAsync<ModeleDto>())!.Statut.Should().Be(StatutModeleDto.Brouillon);
        (await c.Chef.GetFromJsonAsync<ModeleDto>(u))!.Statut.Should().Be(StatutModeleDto.Fige);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.entite e JOIN modelisation.module m ON m.id = e.module_id WHERE m.modele_id = '{c.Modele.Id}' AND NOT e.est_supprime")).Should().Be("2");
    }

    [Fact]
    public async Task Exports_svg_et_pdf_lisibles_et_refus_des_cas_non_pris_en_charge()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        var u = $"{c.Url()}/diagrammes";

        var svg = await c.Observateur.GetAsync($"{u}/{c.Mcd.Id}/export?format=Svg");
        svg.StatusCode.Should().Be(HttpStatusCode.OK);
        svg.Content.Headers.ContentType!.MediaType.Should().Be("image/svg+xml");
        var texte = await svg.Content.ReadAsStringAsync();
        texte.Should().StartWith("<svg").And.Contain(">Client<").And.Contain(">Facture<").And.Contain(">Schema<").And.Contain(">0,N<").And.Contain(">1,1<").And.Contain(">Passe<").And.Contain("# id");
        System.Xml.Linq.XDocument.Parse(texte).Root!.Name.LocalName.Should().Be("svg", "le SVG est du XML bien formé");
        (await c.Chef.GetStringAsync($"{u}/{c.Mcd.Id}/export?format=Svg")).Should().Be(texte, "export déterministe");

        var pdf = await c.Chef.GetAsync($"{u}/{c.Mcd.Id}/export?format=Pdf&telecharger=true");
        pdf.StatusCode.Should().Be(HttpStatusCode.OK);
        pdf.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        pdf.Content.Headers.ContentDisposition!.FileName.Should().Be("Schema.pdf");
        TextePdf(await pdf.Content.ReadAsByteArrayAsync()).Should().Contain("Schema").And.Contain("Client").And.Contain("Facture").And.Contain("Passe");

        // Diagramme documentaire : PDF = titre + texte source ; SVG = rendu navigateur (422).
        TextePdf(await c.Chef.GetByteArrayAsync($"{u}/{c.Sequence.Id}/export?format=Pdf")).Should().Contain("Flux").And.Contain("sequenceDiagram").And.Contain("salut");
        await Attendre(c.Chef.GetAsync($"{u}/{c.Sequence.Id}/export?format=Svg"), HttpStatusCode.UnprocessableEntity);
        await Attendre(c.Chef.GetAsync($"{u}/{c.Mcd.Id}/export?format=Png"), HttpStatusCode.BadRequest);
        await Attendre(c.Chef.GetAsync($"{u}/{Guid.NewGuid()}/export?format=Pdf"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Exports_avec_des_noms_hostiles_restent_du_xml_bien_forme_sans_balise_injectee()
    {
        await using var f = Fabrique();
        var c = await ContexteAsync(f);
        // Les noms libres (entité, association, diagramme) ne sont pas filtrés par un CHECK : on y injecte du balisage.
        const string Hostile = "<script>alert(1)</script> & \"q\" 'a'";
        await Executer($"UPDATE modelisation.entite SET nom = $h${Hostile}$h$ WHERE id = '{c.Client.Id}';"
                       + $"UPDATE modelisation.association SET nom = $h${Hostile}$h$ WHERE id = '{c.Lien.Association.Id}';"
                       + $"UPDATE modelisation.diagramme SET nom = $h${Hostile}$h$ WHERE id = '{c.Mcd.Id}'");
        var u = $"{c.Url()}/diagrammes/{c.Mcd.Id}/export";

        var texte = await c.Chef.GetStringAsync($"{u}?format=Svg");
        var doc = System.Xml.Linq.XDocument.Parse(texte);
        doc.Descendants().Select(e => e.Name.LocalName).Should().NotContain("script");
        doc.Descendants().Where(e => e.Name.LocalName == "text").Select(e => e.Value).Should().Contain(Hostile);
        TextePdf(await c.Chef.GetByteArrayAsync($"{u}?format=Pdf")).Should().Contain("alert(1)");
    }

    private static string TextePdf(byte[] contenu)
    {
        using var document = PdfDocument.Open(contenu);
        return string.Join(' ', document.GetPages().Select(p => p.Text));
    }
}
