using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Infrastructure.Authentification;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Gprojet.Backend.Tests.Integration;

/// <summary>
/// Interface de génération (P11-T06) sur pg-test : sortie ZIP (arborescence exacte, entrées sûres, déterministe, 422 si modèle incohérent, 404 hors
/// périmètre, 403 observateur), historique (version du modèle, fichiers, statut), configuration (CRUD, listes blanches, jeton 409) et personnalisation
/// des templates (rendu d'essai avec position, prise en compte à la génération suivante, retour à l'embarqué).
/// D1 (dir) → V1 (chefV) → S1 (chefS ; a2 observateur) ; D2 (dir2) est un autre périmètre.
/// </summary>
[Collection(PgTestGroupe.Nom)]
[Trait("Category", "Integration")]
public sealed class GenerationZipApiTests(PgTestFixture pg) : IAsyncLifetime
{
    private static readonly DateOnly Aujourdhui = DateOnly.FromDateTime(DateTime.UtcNow);
    private readonly string _sfx = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<string, Guid> _ids = [];
    private readonly string _espace = Directory.CreateTempSubdirectory("gp-espace-").FullName;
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

    public Task DisposeAsync()
    {
        GenerationBackendCompileTests.Supprimer(_espace);
        return Task.CompletedTask;
    }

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
        b.UseSetting("Generation:EspaceTravail", _espace);
    });

    private HttpClient Client(WebApplicationFactory<Program> f, string agent)
    {
        var c = f.CreateClient();
        c.DefaultRequestHeaders.Add(DevAuthHandler.EnTete, Mat(agent));
        return c;
    }

    private static async Task<T> Ok<T>(Task<HttpResponseMessage> appel, HttpStatusCode attendu = HttpStatusCode.OK)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task Attendre(Task<HttpResponseMessage> appel, HttpStatusCode attendu)
    {
        var r = await appel;
        r.StatusCode.Should().Be(attendu, await r.Content.ReadAsStringAsync());
    }

    private async Task Affecter(WebApplicationFactory<Program> f, string acteur, Guid p, string cible, string accepteur)
    {
        var aff = await Ok<AffectationDto>(Client(f, acteur).PostAsJsonAsync($"/api/projets/{p}/affectations", new AffecterProjetDto(Id(cible))), HttpStatusCode.Created);
        (await Client(f, accepteur).PostAsync($"/api/projets/{p}/affectations/{aff.Id}/acceptation", null)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>Projet affecté jusqu'à S1 (a2 observateur) et modèle cohérent à une entité (identifiant et libellé).</summary>
    private async Task<(Guid Projet, Guid Modele, HttpClient Chef)> ModeleAsync(WebApplicationFactory<Program> f)
    {
        var p = (await Ok<ProjetDto>(Client(f, "dir").PostAsJsonAsync("/api/projets", new CreerProjetDto("Projet généré", _dev)), HttpStatusCode.Created)).Id;
        await Affecter(f, "dir", p, "V1", "chefV");
        await Affecter(f, "chefV", p, "S1", "chefS");
        var chef = Client(f, "chefS");
        (await chef.PostAsJsonAsync($"/api/projets/{p}/membres", new AjouterMembreDto(Id("a2"), RoleDeProjet.Observateur))).StatusCode.Should().Be(HttpStatusCode.Created);
        return (p, await AjouterModeleAsync(chef, p), chef);
    }

    /// <summary>Nouvelle version de modèle du projet : un module REF et une entité « client » (identifiant et libellé), plus, si demandé, une entité sans identifiant.</summary>
    private static async Task<Guid> AjouterModeleAsync(HttpClient chef, Guid p, bool incoherent = false)
    {
        var racine = $"/api/projets/{p}/modeles";
        var m = await Ok<ModeleDto>(chef.PostAsJsonAsync(racine, new SaisieModeleDto("Gestion", "Acme")), HttpStatusCode.Created);
        var mod = await Ok<ModuleDto>(chef.PostAsJsonAsync($"{racine}/{m.Id}/modules", new SaisieModuleDto("REF", "Référentiel", "ref", "Ref")), HttpStatusCode.Created);
        var url = $"{racine}/{m.Id}/entites";
        var e = await Ok<EntiteDto>(chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "client", "client", "clients")), HttpStatusCode.Created);
        await Ok<AttributDto>(chef.PostAsJsonAsync($"{url}/{e.Id}/attributs", new SaisieAttributDto("code", "code", TypeLogiqueDto.Texte, EstIdentifiant: true)),
            HttpStatusCode.Created);
        var lib = await Ok<AttributDto>(chef.PostAsJsonAsync($"{url}/{e.Id}/attributs", new SaisieAttributDto("libelle", "libelle", TypeLogiqueDto.Texte)),
            HttpStatusCode.Created);
        var courante = (await chef.GetFromJsonAsync<EntiteDto>($"{url}/{e.Id}"))!;
        await Ok<EntiteDto>(chef.PutAsJsonAsync($"{url}/{e.Id}",
            new SaisieEntiteDto(mod.Id, "client", "client", "clients", AttributLibelleId: lib.Id, Version: courante.Version)));
        if (incoherent)
        {
            await Ok<EntiteDto>(chef.PostAsJsonAsync(url, new SaisieEntiteDto(mod.Id, "orpheline", "orpheline", "orphelines")), HttpStatusCode.Created);
        }

        return m.Id;
    }

    private static List<string> Noms(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return [.. archive.Entries.Select(e => e.FullName)];
    }

    private static string Texte(byte[] zip, string nom)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return new StreamReader(archive.GetEntry(nom)!.Open()).ReadToEnd();
    }

    private static async Task<byte[]> TelechargerAsync(HttpClient c, string url)
    {
        var r = await c.PostAsync(url, null);
        r.StatusCode.Should().Be(HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        r.Content.Headers.ContentType!.MediaType.Should().Be("application/zip");
        r.Content.Headers.ContentDisposition!.FileName.Should().Be("Acme-v1.zip");
        return await r.Content.ReadAsByteArrayAsync();
    }

    /// <summary>Arborescence complète du modèle d'exemple (une entité « client » du module REF, racine « Acme »), première génération comprise.</summary>
    private static readonly string[] CheminsAttendus =
    [
        ".dockerignore",
        ".gitignore",
        ".gitlab-ci.yml",
        "Acme.slnx",
        "Directory.Build.props",
        "Directory.Packages.props",
        "README.md",
        "database/01-schema.sql",
        "deploy/.env.example",
        "deploy/docker-compose.yml",
        "deploy/docker/Dockerfile",
        "global.json",
        "src/Acme-Backend/Acme-Backend.csproj",
        "src/Acme-Backend/Common/ConflitException.g.cs",
        "src/Acme-Backend/Common/IUtilisateurCourant.g.cs",
        "src/Acme-Backend/Common/IntrouvableException.g.cs",
        "src/Acme-Backend/Common/RequeteInvalideException.g.cs",
        "src/Acme-Backend/Contracts/Ref/ClientDto.g.cs",
        "src/Acme-Backend/Contracts/Ref/ClientListeDto.g.cs",
        "src/Acme-Backend/Contracts/Ref/CreerClientDto.g.cs",
        "src/Acme-Backend/Contracts/Ref/CreerClientDtoValidator.g.cs",
        "src/Acme-Backend/Contracts/Ref/ModifierClientDto.g.cs",
        "src/Acme-Backend/Contracts/Ref/ModifierClientDtoValidator.g.cs",
        "src/Acme-Backend/Entities/IEntiteAuditee.g.cs",
        "src/Acme-Backend/Entities/IEntiteSupprimable.g.cs",
        "src/Acme-Backend/Entities/Ref/Client.g.cs",
        "src/Acme-Backend/Infrastructure/DependancesInfrastructure.g.cs",
        "src/Acme-Backend/Infrastructure/UtilisateurCourantHttp.g.cs",
        "src/Acme-Backend/Mapping/Ref/ClientMapper.g.cs",
        "src/Acme-Backend/Orchestration/DependancesOrchestration.g.cs",
        "src/Acme-Backend/Orchestration/Ref/ClientOrchestrator.g.cs",
        "src/Acme-Backend/Program.cs",
        "src/Acme-Backend/Repositories/AcmeDbContext.g.cs",
        "src/Acme-Backend/Repositories/Configurations/Ref/ClientConfiguration.g.cs",
        "src/Acme-Backend/Repositories/DependancesRepositories.g.cs",
        "src/Acme-Backend/Repositories/IUnitOfWork.g.cs",
        "src/Acme-Backend/Repositories/Ref/ClientRepository.g.cs",
        "src/Acme-Backend/Repositories/Ref/IClientRepository.g.cs",
        "src/Acme-Backend/Repositories/UnitOfWork.g.cs",
        "src/Acme-Backend/Services/DependancesServices.g.cs",
        "src/Acme-Backend/Services/Ref/ClientService.g.cs",
        "src/Acme-Backend/Services/Ref/IClientService.g.cs",
        "src/Acme-Backend/Web/Auth/AuthentificationDeveloppement.g.cs",
        "src/Acme-Backend/Web/Controllers/Ref/ClientsController.g.cs",
        "src/Acme-Backend/Web/DependancesWeb.g.cs",
        "src/Acme-Backend/Web/Erreurs/GestionnaireExceptions.g.cs",
        "src/Acme-Backend/appsettings.json",
        "src/Acme-Front/Acme-Front.csproj",
        "src/Acme-Front/Api/ApiClientBase.g.cs",
        "src/Acme-Front/Api/ApiException.g.cs",
        "src/Acme-Front/Api/Ref/ClientsApiClient.g.cs",
        "src/Acme-Front/App.razor",
        "src/Acme-Front/Components/AlerteErreur.razor",
        "src/Acme-Front/Components/Pagination.razor",
        "src/Acme-Front/DependancesFront.g.cs",
        "src/Acme-Front/Layouts/MainLayout.razor",
        "src/Acme-Front/Layouts/MenuNavigation.razor",
        "src/Acme-Front/Models/OptionListe.g.cs",
        "src/Acme-Front/Models/Ref/ClientFormulaire.g.cs",
        "src/Acme-Front/Pages/Ref/ClientDetail.razor",
        "src/Acme-Front/Pages/Ref/ClientEdition.razor",
        "src/Acme-Front/Pages/Ref/ClientsListe.razor",
        "src/Acme-Front/Program.cs",
        "src/Acme-Front/Resources/Textes.g.cs",
        "src/Acme-Front/Resources/Textes.resx",
        "src/Acme-Front/Resources/TextesExtensions.g.cs",
        "src/Acme-Front/Services/Ref/ClientService.g.cs",
        "src/Acme-Front/_Imports.razor",
        "src/Acme-Front/wwwroot/css/app.css",
        "src/Acme-Front/wwwroot/css/app.front.css",
        "src/Acme-Front/wwwroot/index.html",
        "tests/Acme-Backend.Tests/Acme-Backend.Tests.csproj",
        "tests/Acme-Backend.Tests/Architecture/ReglesDeCouchesTests.g.cs",
        "tests/Acme-Front.Tests/Acme-Front.Tests.csproj",
        "tests/Acme-Front.Tests/Pages/Ref/ClientsListeTests.g.cs",
        "tests/Acme-Front.Tests/ReponsesSimulees.g.cs",
    ];

    [Fact]
    public async Task Zip_contient_l_arborescence_attendue_de_facon_deterministe_avec_perimetre_droits_et_422()
    {
        await using var f = Fabrique();
        var (p, m, chef) = await ModeleAsync(f);
        var url = $"/api/projets/{p}/modeles/{m}/generation/zip";

        // Hors périmètre : 404 ; observateur : 403 ; modèle inconnu : 404 (aucune exécution enregistrée).
        await Attendre(Client(f, "dir2").PostAsync(url, null), HttpStatusCode.NotFound);
        await Attendre(Client(f, "a2").PostAsync(url, null), HttpStatusCode.Forbidden);
        await Attendre(chef.PostAsync($"/api/projets/{p}/modeles/{Guid.CreateVersion7()}/generation/zip", null), HttpStatusCode.NotFound);
        (await ScalarAsync($"SELECT count(*) FROM modelisation.execution_generation WHERE modele_id = '{m}'")).Should().Be("0");

        // Chef : archive exacte, ouvrable, entrées sûres, déterministe octet par octet.
        var premier = await TelechargerAsync(chef, url);
        var second = await TelechargerAsync(chef, url);
        second.Should().Equal(premier);
        var noms = Noms(premier);
        noms.Should().OnlyContain(n => !n.Contains("..") && !n.StartsWith('/') && !n.Contains('\\') && !n.Contains(':'));
        noms.Order(StringComparer.Ordinal).Should().Equal(CheminsAttendus.Order(StringComparer.Ordinal), string.Join('\n', noms.Order(StringComparer.Ordinal)));
        Texte(premier, "README.md").Should().Contain("Acme"); // fichier « une seule fois » inclus

        // Historique : version du modèle, nombre de fichiers, statut, durée, déclencheur ; sans chemin absolu.
        var historique = await Ok<PageDto<ExecutionGenerationDto>>(chef.GetAsync($"/api/projets/{p}/generation/executions"));
        historique.Total.Should().Be(2);
        historique.Elements.Should().OnlyContain(e => e.VersionModele == 1 && e.NbFichiers == CheminsAttendus.Length && e.Statut == StatutExecutionDto.Succes
            && e.ModeleId == m && e.LanceurId == Id("chefS") && e.DureeMs >= 0 && e.LanceurNom.Contains("Nomchef"));
        (await ScalarAsync($"SELECT rapport::text FROM modelisation.execution_generation WHERE modele_id = '{m}' LIMIT 1")).Should().NotContain(_espace);
        (await Ok<PageDto<ExecutionGenerationDto>>(chef.GetAsync($"/api/projets/{p}/generation/executions?taille=1&page=2"))).Elements.Should().HaveCount(1);
        (await Ok<PageDto<ExecutionGenerationDto>>(chef.GetAsync($"/api/projets/{p}/generation/executions?modeleId={Guid.CreateVersion7()}"))).Total.Should().Be(0);
        (await Ok<PageDto<ExecutionGenerationDto>>(Client(f, "a2").GetAsync($"/api/projets/{p}/generation/executions"))).Total.Should().Be(2); // lecture permise
        await Attendre(Client(f, "dir2").GetAsync($"/api/projets/{p}/generation/executions"), HttpStatusCode.NotFound);

        // Seconde version du modèle, incohérente : 422 avec le rapport, exécution ECHEC de la version 2.
        var m2 = await AjouterModeleAsync(chef, p, incoherent: true);
        var refus = await chef.PostAsync($"/api/projets/{p}/modeles/{m2}/generation/zip", null);
        refus.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var erreurs = (await refus.Content.ReadFromJsonAsync<ErreursGenerationDto>())!.Erreurs;
        erreurs.Should().NotBeEmpty().And.OnlyContain(e => e.Template == "coherence");
        var derniere = (await Ok<PageDto<ExecutionGenerationDto>>(chef.GetAsync($"/api/projets/{p}/generation/executions"))).Elements[0];
        (derniere.ModeleId, derniere.VersionModele, derniere.Statut, derniere.NbFichiers).Should().Be((m2, 2, StatutExecutionDto.Echec, 0));
    }

    [Fact]
    public async Task Configuration_crud_listes_blanches_depot_sans_secret_et_jeton_de_version()
    {
        await using var f = Fabrique();
        var (p, _, chef) = await ModeleAsync(f);
        var url = $"/api/projets/{p}/generation/configuration";
        var saisie = new SaisieConfigGenerationDto(StackBackDto.Dotnet10, StackFrontDto.BlazorWasm, ArchitectureGenerationDto.CouchesGp, "etat/projet-x", "generation/v1");

        var defaut = await Ok<ConfigGenerationDto>(chef.GetAsync(url));
        (defaut.Id, defaut.Version, defaut.BrancheCible, defaut.DepotGitlabId).Should().Be((null, 0u, "generation/socle", null));
        await Attendre(Client(f, "dir2").GetAsync(url), HttpStatusCode.NotFound);
        await Attendre(Client(f, "dir2").PutAsJsonAsync(url, saisie), HttpStatusCode.NotFound);
        await Attendre(Client(f, "a2").PutAsJsonAsync(url, saisie), HttpStatusCode.Forbidden);
        (await Ok<ConfigGenerationDto>(Client(f, "a2").GetAsync(url))).Id.Should().BeNull(); // lecture permise

        // Validation : jeton, URL, espace, branche invalide, valeur d'énumération hors liste blanche.
        foreach (var depot in new[] { "glpat-abcdefghij0123456789", "https://u:p@gitlab.exemple/g/p.git", "a b", "ghp_abcdef" })
        {
            await Attendre(chef.PutAsJsonAsync(url, saisie with { DepotGitlabId = depot }), HttpStatusCode.BadRequest);
        }

        await Attendre(chef.PutAsJsonAsync(url, saisie with { BrancheCible = "a..b" }), HttpStatusCode.BadRequest);
        await Attendre(chef.PutAsJsonAsync(url, saisie with { BrancheCible = "" }), HttpStatusCode.BadRequest);
        var horsListe = new StringContent("""{"stackBack":"JAVA","stackFront":"BlazorWasm","architecture":"CouchesGp","brancheCible":"x"}""", System.Text.Encoding.UTF8, "application/json");
        (await chef.PutAsync(url, horsListe)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var creee = await Ok<ConfigGenerationDto>(chef.PutAsJsonAsync(url, saisie));
        creee.Id.Should().NotBeNull();
        (creee.DepotGitlabId, creee.BrancheCible).Should().Be(("etat/projet-x", "generation/v1"));
        (await ScalarAsync($"SELECT count(*) FROM modelisation.config_generation WHERE projet_id = '{p}'")).Should().Be("1");

        // Jeton périmé : 409 ; jeton courant : modification.
        await Attendre(chef.PutAsJsonAsync(url, saisie with { BrancheCible = "autre", Version = creee.Version + 1 }), HttpStatusCode.Conflict);
        var modifiee = await Ok<ConfigGenerationDto>(chef.PutAsJsonAsync(url, saisie with { BrancheCible = "autre", Version = creee.Version }));
        modifiee.BrancheCible.Should().Be("autre");
        (await Ok<ConfigGenerationDto>(chef.GetAsync(url))).Should().Be(modifiee);
        await Attendre(chef.PutAsJsonAsync(url, saisie with { Version = creee.Version }), HttpStatusCode.Conflict); // ancien jeton

        // Réinitialisation : valeurs par défaut conservant la ligne ; observateur refusé.
        await Attendre(Client(f, "a2").DeleteAsync(url), HttpStatusCode.Forbidden);
        var remise = await Ok<ConfigGenerationDto>(chef.DeleteAsync(url));
        (remise.DepotGitlabId, remise.BrancheCible, remise.Id).Should().Be((null, "generation/socle", modifiee.Id));
    }

    [Fact]
    public async Task Template_invalide_refuse_avec_position_valide_pris_en_compte_a_la_generation_suivante_puis_retour_a_l_embarque()
    {
        await using var f = Fabrique();
        var (p, m, chef) = await ModeleAsync(f);
        var zip = $"/api/projets/{p}/modeles/{m}/generation/zip";
        var racine = $"/api/projets/{p}/generation/templates";
        const string nom = "backend-entite";

        // Liste : origine EMBARQUE, sans contenu ; détail avec contenu ; inconnu : 404 ; hors périmètre : 404.
        var liste = await Ok<List<TemplateGenerationResumeDto>>(chef.GetAsync(racine));
        liste.Should().Contain(t => t.Nom == nom && t.Origine == OrigineTemplateDto.Embarque && t.Embarque && t.NumeroVersion == 0);
        liste.Select(t => t.Nom).Should().BeInAscendingOrder(StringComparer.Ordinal);
        var embarque = await Ok<TemplateGenerationDto>(chef.GetAsync($"{racine}/{nom}"));
        embarque.Contenu.Should().NotBeNullOrWhiteSpace();
        await Attendre(chef.GetAsync($"{racine}/inconnu"), HttpStatusCode.NotFound);
        await Attendre(chef.PutAsJsonAsync($"{racine}/inconnu", new SaisieTemplateGenerationDto("x.txt", "x")), HttpStatusCode.NotFound);
        await Attendre(Client(f, "dir2").GetAsync($"{racine}/{nom}"), HttpStatusCode.NotFound);
        await Attendre(Client(f, "dir2").PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "x")), HttpStatusCode.NotFound);
        await Attendre(Client(f, "a2").PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "x")), HttpStatusCode.Forbidden);
        await Attendre(Client(f, "a2").DeleteAsync($"{racine}/{nom}"), HttpStatusCode.Forbidden);
        await Attendre(chef.PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "")), HttpStatusCode.BadRequest);
        await Attendre(chef.DeleteAsync($"{racine}/{nom}"), HttpStatusCode.NotFound); // aucune surcharge

        var avant = await TelechargerAsync(chef, zip);
        var chemin = Noms(avant).Single(n => n.EndsWith("Entities/Ref/Client.g.cs", StringComparison.Ordinal));

        // Invalide : 422 avec ligne et colonne, rien d'enregistré, sortie inchangée.
        var refus = await chef.PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "// ok\n{{ if }}\n"));
        refus.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var erreurs = (await refus.Content.ReadFromJsonAsync<ErreursGenerationDto>())!.Erreurs;
        erreurs.Should().NotBeEmpty().And.OnlyContain(e => e.Ligne == 2 && e.Colonne > 0 && e.Template == nom);
        var sandbox = await chef.PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "{{ inconnue }}"));
        sandbox.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ScalarAsync("SELECT count(*) FROM modelisation.template_generation WHERE nom = 'backend-entite' AND config_id IS NOT NULL")).Should().Be("0");
        (await TelechargerAsync(chef, zip)).Should().Equal(avant);

        // Valide : enregistré (configuration par défaut créée), pris en compte à la génération suivante.
        var v1 = await Ok<TemplateGenerationDto>(chef.PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "// surcharge {{ entite.classe }}\n")));
        v1.Origine.Should().Be(OrigineTemplateDto.Projet);
        v1.Contenu.Should().Be("// surcharge {{ entite.classe }}\n");
        var apres = await TelechargerAsync(chef, zip);
        apres.Should().NotEqual(avant);
        Texte(apres, chemin).Should().Be("// surcharge Client\n");
        Noms(apres).Order(StringComparer.Ordinal).Should().Equal(Noms(avant).Order(StringComparer.Ordinal));
        (await Ok<List<TemplateGenerationResumeDto>>(chef.GetAsync(racine))).Single(t => t.Nom == nom).Origine.Should().Be(OrigineTemplateDto.Projet);

        // Concurrence : sans jeton 409 ; avec le jeton, version métier incrémentée.
        await Attendre(chef.PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "// v2\n")), HttpStatusCode.Conflict);
        var detail = await Ok<TemplateGenerationDto>(chef.GetAsync($"{racine}/{nom}"));
        (detail.Origine, detail.NumeroVersion).Should().Be((OrigineTemplateDto.Projet, 1));
        var v2 = await Ok<TemplateGenerationDto>(chef.PutAsJsonAsync($"{racine}/{nom}", new SaisieTemplateGenerationDto(embarque.CheminSortie, "// v2\n", detail.Version)));
        v2.NumeroVersion.Should().Be(2);
        Texte(await TelechargerAsync(chef, zip), chemin).Should().Be("// v2\n");

        // Retour à l'embarqué : sortie identique à l'origine, puis plus de surcharge à restaurer.
        (await chef.DeleteAsync($"{racine}/{nom}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await TelechargerAsync(chef, zip)).Should().Equal(avant);
        (await Ok<TemplateGenerationDto>(chef.GetAsync($"{racine}/{nom}"))).Origine.Should().Be(OrigineTemplateDto.Embarque);
        await Attendre(chef.DeleteAsync($"{racine}/{nom}"), HttpStatusCode.NotFound);
    }
}
