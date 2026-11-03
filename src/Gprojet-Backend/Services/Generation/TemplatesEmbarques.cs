using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Templates par défaut embarqués dans l'assembly (<c>Services/Generation/Templates/*.scriban</c>, ressources <c>Generation.Templates.{nom}.scriban</c>) :
/// le catalogue fixe la couche, la portée et le chemin de sortie de chacun. Surchargeables en base par leur nom (<see cref="ResolutionTemplates"/>).
/// <para>Backend (P11-T02), couches GP sous <c>src/{namespace_racine}-Backend/</c> (espace de noms <c>{namespace_racine}.Backend</c>) : un type par
/// fichier <c>*.g.cs</c>, classe / record / interface <c>partial</c> (le code manuel vit dans un fichier séparé de la même classe), en-tête
/// <c>&lt;auto-generated&gt;</c> stable. Les entités sans table (VALEUR, INTERFACE) ne produisent rien ; repository, service, orchestrateur
/// (et contrôleur si <c>generer_api</c>) seulement pour une racine d'agrégat concrète. Les types communs référencés par les couches (exceptions,
/// unité de travail, DbContext, gestion des erreurs) sont générés ici ; projet, hébergement et enregistrement des services : P11-T03.</para>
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

    public static IReadOnlyList<DefinitionTemplate> Tous { get; } = [.. Catalogue.Select(Charger)];

    private static DefinitionTemplate Charger((string Nom, CoucheTemplate Couche, PorteeTemplate Portee, string CheminSortie, bool ParEnumeration) t)
    {
        var ressource = $"Generation.Templates.{t.Nom}.scriban";
        using var flux = typeof(TemplatesEmbarques).Assembly.GetManifestResourceStream(ressource)
                         ?? throw new InvalidOperationException($"Template embarqué introuvable : {ressource}.");
        using var lecteur = new StreamReader(flux);
        return new DefinitionTemplate(t.Nom, t.Couche, t.Portee, t.CheminSortie, lecteur.ReadToEnd(), OrigineTemplate.Embarque, t.ParEnumeration);
    }
}
