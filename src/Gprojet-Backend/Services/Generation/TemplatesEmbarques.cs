using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Templates par défaut embarqués dans l'assembly (<c>Services/Generation/Templates/*.scriban</c>, ressources <c>Generation.Templates.{nom}.scriban</c>) :
/// le catalogue fixe la couche, la portée et le chemin de sortie de chacun. Surchargeables en base par leur nom (<see cref="ResolutionTemplates"/>).
/// <para>Backend (P11-T02), couches GP sous <c>src/{namespace_racine}-Backend/</c> (espace de noms <c>{namespace_racine}.Backend</c>) : un type par
/// fichier <c>*.g.cs</c>, classe / record / interface <c>partial</c> (le code manuel vit dans un fichier séparé de la même classe), en-tête
/// <c>&lt;auto-generated&gt;</c> stable. Les entités sans table (VALEUR, INTERFACE) ne produisent rien ; repository, service, orchestrateur
/// (et contrôleur si <c>generer_api</c>) seulement pour une racine d'agrégat concrète. Les types communs référencés par les couches (exceptions,
/// unité de travail, DbContext, gestion des erreurs) sont générés ici.</para>
/// <para>Socle (P11-T03, portée MODELE, préfixe <c>socle-</c>) : solution, Directory.*.props, global.json, .csproj, Program.cs, appsettings,
/// enregistrement des services par couche et authentification (<c>*.g.cs</c>), script SQL du MLD, Dockerfile, docker-compose, .gitlab-ci.yml,
/// README, projet de tests d'architecture. Convention de régénération (<see cref="DefinitionTemplate.GenereUneSeuleFois"/>) : <c>*.g.cs</c> et
/// <c>database/01-schema.sql</c> sont régénérés à chaque fois et ne se modifient jamais à la main ; tous les autres fichiers du socle sont
/// générés une seule fois puis appartiennent à l'équipe (jamais écrasés).</para>
/// <para>Front (P11-T04, préfixe <c>front-</c>) : projet Blazor WebAssembly <c>src/{namespace_racine}-Front</c> (servi par le backend généré, DTO et validateurs
/// partagés par fichiers liés) et ses tests bUnit. Par racine d'agrégat concrète avec <c>generer_api</c> et <c>generer_pages</c> : client Api typé,
/// service, modèle de formulaire, pages Liste / Détail / Édition et test de la page Liste. Convention de régénération : sont régénérés les <c>*.g.cs</c>,
/// les composants et pages <c>*.razor</c> (en-tête <c>@* auto-generated *@</c>, code manuel dans un <c>*.razor.cs</c> partial voisin : un fichier
/// <c>*.g.razor</c> donnerait au composant le nom <c>X_g</c>), <c>Textes.resx</c> (clés issues des libellés du modèle) et la feuille de la charte HCP ;
/// sont générés une seule fois le <c>.csproj</c>, <c>Program.cs</c>, <c>App.razor</c>, <c>_Imports.razor</c>, <c>index.html</c>, la mise en page et la
/// feuille complémentaire.</para>
/// </summary>
internal static class TemplatesEmbarques
{
    private const string Back = "{{ modele.dossier_backend }}/";
    private const string ParEntite = "/{{ module.namespace }}/{{ entite.classe }}";
    private const string ParEnumeration = "/{{ module.namespace }}/{{ enumeration.classe }}";

    private static readonly (string Nom, CoucheTemplate Couche, PorteeTemplate Portee, string CheminSortie, bool ParEnumeration)[] Catalogue =
    [
        ("backend-commun-conflit", CoucheTemplate.Service, PorteeTemplate.Modele, Back + "Common/ConflitException.g.cs", false),
        ("backend-commun-contexte", CoucheTemplate.Repository, PorteeTemplate.Modele, Back + "Repositories/{{ modele.contexte }}.g.cs", false),
        ("backend-commun-entite-auditee", CoucheTemplate.Entite, PorteeTemplate.Modele, Back + "Entities/IEntiteAuditee.g.cs", false),
        ("backend-commun-entite-supprimable", CoucheTemplate.Entite, PorteeTemplate.Modele, Back + "Entities/IEntiteSupprimable.g.cs", false),
        ("backend-commun-gestionnaire-exceptions", CoucheTemplate.Controller, PorteeTemplate.Modele, Back + "Web/Erreurs/GestionnaireExceptions.g.cs", false),
        ("backend-commun-introuvable", CoucheTemplate.Service, PorteeTemplate.Modele, Back + "Common/IntrouvableException.g.cs", false),
        ("backend-commun-requete-invalide", CoucheTemplate.Service, PorteeTemplate.Modele, Back + "Common/RequeteInvalideException.g.cs", false),
        ("backend-commun-unite-travail", CoucheTemplate.Repository, PorteeTemplate.Modele, Back + "Repositories/UnitOfWork.g.cs", false),
        ("backend-commun-unite-travail-interface", CoucheTemplate.Repository, PorteeTemplate.Modele, Back + "Repositories/IUnitOfWork.g.cs", false),
        ("backend-commun-utilisateur-courant", CoucheTemplate.Service, PorteeTemplate.Modele, Back + "Common/IUtilisateurCourant.g.cs", false),
        ("backend-commun-utilisateur-courant-http", CoucheTemplate.Controller, PorteeTemplate.Modele, Back + "Infrastructure/UtilisateurCourantHttp.g.cs", false),
        ("backend-configuration-ef", CoucheTemplate.Repository, PorteeTemplate.Entite, Back + "Repositories/Configurations" + ParEntite + "Configuration.g.cs", false),
        ("backend-controleur", CoucheTemplate.Controller, PorteeTemplate.Entite,
            Back + "Web/Controllers/{{ module.namespace }}/{{ entite.classe | pluriel }}Controller.g.cs", false),
        ("backend-conversion-enumeration", CoucheTemplate.Repository, PorteeTemplate.Module, Back + "Repositories/Configurations" + ParEnumeration + "Conversion.g.cs", true),
        ("backend-dto-creation", CoucheTemplate.Dto, PorteeTemplate.Entite, Back + "Contracts/{{ module.namespace }}/{{ entite.dto.creation }}.g.cs", false),
        ("backend-dto-enumeration", CoucheTemplate.Dto, PorteeTemplate.Module, Back + "Contracts" + ParEnumeration + ".g.cs", true),
        ("backend-dto-lecture", CoucheTemplate.Dto, PorteeTemplate.Entite, Back + "Contracts/{{ module.namespace }}/{{ entite.dto.lecture }}.g.cs", false),
        ("backend-dto-liste", CoucheTemplate.Dto, PorteeTemplate.Entite, Back + "Contracts/{{ module.namespace }}/{{ entite.dto.liste }}.g.cs", false),
        ("backend-dto-modification", CoucheTemplate.Dto, PorteeTemplate.Entite, Back + "Contracts/{{ module.namespace }}/{{ entite.dto.modification }}.g.cs", false),
        ("backend-entite", CoucheTemplate.Entite, PorteeTemplate.Entite, Back + "Entities" + ParEntite + ".g.cs", false),
        ("backend-entite-enumeration", CoucheTemplate.Entite, PorteeTemplate.Module, Back + "Entities" + ParEnumeration + ".g.cs", true),
        ("backend-mapper", CoucheTemplate.Mapping, PorteeTemplate.Entite, Back + "Mapping" + ParEntite + "Mapper.g.cs", false),
        ("backend-orchestrateur", CoucheTemplate.Orchestration, PorteeTemplate.Entite, Back + "Orchestration" + ParEntite + "Orchestrator.g.cs", false),
        ("backend-repository", CoucheTemplate.Repository, PorteeTemplate.Entite, Back + "Repositories" + ParEntite + "Repository.g.cs", false),
        ("backend-repository-interface", CoucheTemplate.Repository, PorteeTemplate.Entite,
            Back + "Repositories/{{ module.namespace }}/I{{ entite.classe }}Repository.g.cs", false),
        ("backend-service", CoucheTemplate.Service, PorteeTemplate.Entite, Back + "Services" + ParEntite + "Service.g.cs", false),
        ("backend-service-interface", CoucheTemplate.Service, PorteeTemplate.Entite, Back + "Services/{{ module.namespace }}/I{{ entite.classe }}Service.g.cs", false),
        ("backend-validateur-creation", CoucheTemplate.Dto, PorteeTemplate.Entite, Back + "Contracts/{{ module.namespace }}/{{ entite.dto.creation }}Validator.g.cs", false),
        ("backend-validateur-modification", CoucheTemplate.Dto, PorteeTemplate.Entite,
            Back + "Contracts/{{ module.namespace }}/{{ entite.dto.modification }}Validator.g.cs", false),
    ];

    private const string Tests = "tests/{{ modele.projet_backend }}.Tests/";

    /// <summary>Socle : (nom, couche, chemin de sortie, généré une seule fois).</summary>
    private static readonly (string Nom, CoucheTemplate Couche, string CheminSortie, bool UneFois)[] CatalogueSocle =
    [
        ("socle-appsettings", CoucheTemplate.Controller, Back + "appsettings.json", true),
        ("socle-authentification-developpement", CoucheTemplate.Controller, Back + "Web/Auth/AuthentificationDeveloppement.g.cs", false),
        ("socle-csproj-backend", CoucheTemplate.Ci, Back + "{{ modele.projet_backend }}.csproj", true),
        ("socle-csproj-tests", CoucheTemplate.Ci, Tests + "{{ modele.projet_backend }}.Tests.csproj", true),
        ("socle-dependances-infrastructure", CoucheTemplate.Controller, Back + "Infrastructure/DependancesInfrastructure.g.cs", false),
        ("socle-dependances-orchestration", CoucheTemplate.Orchestration, Back + "Orchestration/DependancesOrchestration.g.cs", false),
        ("socle-dependances-repositories", CoucheTemplate.Repository, Back + "Repositories/DependancesRepositories.g.cs", false),
        ("socle-dependances-services", CoucheTemplate.Service, Back + "Services/DependancesServices.g.cs", false),
        ("socle-dependances-web", CoucheTemplate.Controller, Back + "Web/DependancesWeb.g.cs", false),
        ("socle-directory-build-props", CoucheTemplate.Ci, "Directory.Build.props", true),
        ("socle-directory-packages-props", CoucheTemplate.Ci, "Directory.Packages.props", true),
        ("socle-docker-compose", CoucheTemplate.Docker, "deploy/docker-compose.yml", true),
        ("socle-dockerfile", CoucheTemplate.Docker, "deploy/docker/Dockerfile", true),
        ("socle-dockerignore", CoucheTemplate.Docker, ".dockerignore", true),
        ("socle-env-exemple", CoucheTemplate.Docker, "deploy/.env.example", true),
        ("socle-gitignore", CoucheTemplate.Ci, ".gitignore", true),
        ("socle-gitlab-ci", CoucheTemplate.Ci, ".gitlab-ci.yml", true),
        ("socle-global-json", CoucheTemplate.Ci, "global.json", true),
        ("socle-program", CoucheTemplate.Controller, Back + "Program.cs", true),
        ("socle-readme", CoucheTemplate.Ci, "README.md", true),
        ("socle-schema-sql", CoucheTemplate.Sql, "database/01-schema.sql", false),
        ("socle-solution", CoucheTemplate.Ci, "{{ modele.namespace_racine }}.slnx", true),
        ("socle-tests-architecture", CoucheTemplate.Ci, Tests + "Architecture/ReglesDeCouchesTests.g.cs", false),
    ];

    private const string Front = "{{ modele.dossier_front }}/";
    private const string TestsFront = "tests/{{ modele.projet_front }}.Tests/";
    private const string FrontModule = "/{{ module.namespace }}/";

    /// <summary>Front : (nom, couche, portée, chemin de sortie, généré une seule fois).</summary>
    private static readonly (string Nom, CoucheTemplate Couche, PorteeTemplate Portee, string CheminSortie, bool UneFois)[] CatalogueFront =
    [
        ("front-api-base", CoucheTemplate.ApiClient, PorteeTemplate.Modele, Front + "Api/ApiClientBase.g.cs", false),
        ("front-api-client", CoucheTemplate.ApiClient, PorteeTemplate.Entite, Front + "Api" + FrontModule + "{{ entite.classe | pluriel }}ApiClient.g.cs", false),
        ("front-api-exception", CoucheTemplate.ApiClient, PorteeTemplate.Modele, Front + "Api/ApiException.g.cs", false),
        ("front-app", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "App.razor", true),
        ("front-charte-css", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "wwwroot/css/app.css", false),
        ("front-composant-alerte", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Components/AlerteErreur.razor", false),
        ("front-composant-pagination", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Components/Pagination.razor", false),
        ("front-css-complement", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "wwwroot/css/app.front.css", true),
        ("front-csproj", CoucheTemplate.Ci, PorteeTemplate.Modele, Front + "{{ modele.projet_front }}.csproj", true),
        ("front-dependances", CoucheTemplate.FrontService, PorteeTemplate.Modele, Front + "DependancesFront.g.cs", false),
        ("front-formulaire-modele", CoucheTemplate.FrontModel, PorteeTemplate.Entite, Front + "Models" + FrontModule + "{{ entite.classe }}Formulaire.g.cs", false),
        ("front-imports", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "_Imports.razor", true),
        ("front-index", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "wwwroot/index.html", true),
        ("front-layout", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Layouts/MainLayout.razor", true),
        ("front-menu", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Layouts/MenuNavigation.razor", false),
        ("front-option-liste", CoucheTemplate.FrontModel, PorteeTemplate.Modele, Front + "Models/OptionListe.g.cs", false),
        ("front-page-detail", CoucheTemplate.Page, PorteeTemplate.Entite, Front + "Pages" + FrontModule + "{{ entite.classe }}Detail.razor", false),
        ("front-page-edition", CoucheTemplate.Page, PorteeTemplate.Entite, Front + "Pages" + FrontModule + "{{ entite.classe }}Edition.razor", false),
        ("front-page-liste", CoucheTemplate.Page, PorteeTemplate.Entite, Front + "Pages" + FrontModule + "{{ entite.classe | pluriel }}Liste.razor", false),
        ("front-program", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Program.cs", true),
        ("front-service", CoucheTemplate.FrontService, PorteeTemplate.Entite, Front + "Services" + FrontModule + "{{ entite.classe }}Service.g.cs", false),
        ("front-test-liste", CoucheTemplate.Page, PorteeTemplate.Entite, TestsFront + "Pages" + FrontModule + "{{ entite.classe | pluriel }}ListeTests.g.cs", false),
        ("front-tests-csproj", CoucheTemplate.Ci, PorteeTemplate.Modele, TestsFront + "{{ modele.projet_front }}.Tests.csproj", true),
        ("front-tests-support", CoucheTemplate.Page, PorteeTemplate.Modele, TestsFront + "ReponsesSimulees.g.cs", false),
        ("front-textes-classe", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Resources/Textes.g.cs", false),
        ("front-textes-extensions", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Resources/TextesExtensions.g.cs", false),
        ("front-textes-resx", CoucheTemplate.Page, PorteeTemplate.Modele, Front + "Resources/Textes.resx", false),
    ];

    public static IReadOnlyList<DefinitionTemplate> Tous { get; } =
    [
        .. Catalogue.Select(t => Charger(t.Nom, t.Couche, t.Portee, t.CheminSortie, t.ParEnumeration, uneFois: false)),
        .. CatalogueSocle.Select(t => Charger(t.Nom, t.Couche, PorteeTemplate.Modele, t.CheminSortie, parEnumeration: false, t.UneFois)),
        .. CatalogueFront.Select(t => Charger(t.Nom, t.Couche, t.Portee, t.CheminSortie, parEnumeration: false, t.UneFois)),
    ];

    private static DefinitionTemplate Charger(string nom, CoucheTemplate couche, PorteeTemplate portee, string cheminSortie, bool parEnumeration, bool uneFois)
    {
        var ressource = $"Generation.Templates.{nom}.scriban";
        using var flux = typeof(TemplatesEmbarques).Assembly.GetManifestResourceStream(ressource)
                         ?? throw new InvalidOperationException($"Template embarqué introuvable : {ressource}.");
        using var lecteur = new StreamReader(flux);
        return new DefinitionTemplate(nom, couche, portee, cheminSortie, lecteur.ReadToEnd(), OrigineTemplate.Embarque, parEnumeration, uneFois);
    }
}
