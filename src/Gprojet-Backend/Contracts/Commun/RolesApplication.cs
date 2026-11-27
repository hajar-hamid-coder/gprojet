namespace Gprojet.Backend.Contracts.Commun;

/// <summary>
/// Rôles et noms de politiques : source unique partagée par le serveur (claims) et le front (menu, AuthorizeView).
/// Rôles déduits de l'organigramme (pas de table de rôles) ; les rôles fins viendront avec les modules concernés.
/// </summary>
public static class RolesApplication
{
    /// <summary>Agent désigné responsable (<c>responsable_id</c>) d'au moins une entité organisationnelle active.</summary>
    public const string ResponsableEntite = "RESPONSABLE_ENTITE";

    /// <summary>Agent bénéficiaire d'une délégation dont la période couvre aujourd'hui.</summary>
    public const string Delegataire = "DELEGATAIRE";

    /// <summary>Responsable d'une entité active de niveau DIRECTION.</summary>
    public const string Directeur = "DIRECTEUR";

    /// <summary>Responsable d'une entité active de niveau DIVISION.</summary>
    public const string ChefDivision = "CHEF_DIVISION";

    /// <summary>Responsable d'une entité active de niveau SERVICE.</summary>
    public const string ChefService = "CHEF_SERVICE";

    /// <summary>Agent sans entité dirigée (simple agent, délégataire ou non).</summary>
    public const string Agent = "AGENT";

    /// <summary>Droit de créer un projet : chef d'une entité, ou délégation active portant <c>peut_creer_projet</c>.</summary>
    public const string DroitCreerProjet = "DROIT_CREER_PROJET";

    /// <summary>Droit d'affecter au nom d'une direction (vers ses divisions) : directeur, ou délégation active portant <c>peut_affecter</c> sur une direction.</summary>
    public const string DroitAffecterDivision = "DROIT_AFFECTER_DIVISION";

    /// <summary>Droit d'affecter au nom d'une division (vers ses services) : chef de division, ou délégataire au droit d'affecter d'une division.</summary>
    public const string DroitAffecterService = "DROIT_AFFECTER_SERVICE";

    /// <summary>Droit de gérer l'équipe d'un projet porté par un service : chef de service, ou délégataire au droit d'affecter d'un service.</summary>
    public const string DroitGererEquipe = "DROIT_GERER_EQUIPE";

    /// <summary>Politique : visibilité du projet de la route (périmètre) ; un projet invisible ou inexistant répond 404, avant toute autre politique.</summary>
    public const string PolitiquePeutVoirProjet = "PeutVoirProjet";

    /// <summary>Politique (garde grossière) : créer un projet.</summary>
    public const string PolitiquePeutCreerProjet = "PeutCreerProjet";

    /// <summary>Politique (garde grossière) : affecter vers une division.</summary>
    public const string PolitiquePeutAffecterDivision = "PeutAffecterDivision";

    /// <summary>Politique (garde grossière) : affecter vers un service.</summary>
    public const string PolitiquePeutAffecterService = "PeutAffecterService";

    /// <summary>Politique (garde grossière) : gérer l'équipe d'un projet.</summary>
    public const string PolitiquePeutGererEquipe = "PeutGererEquipe";

    /// <summary>Politique : émettre une affectation (affecter, annuler, réaffecter) = PeutAffecterDivision OU PeutAffecterService (la source est une direction ou une division).</summary>
    public const string PolitiquePeutAffecter = "PeutAffecter";

    /// <summary>Politique : répondre à une affectation (accepter, renvoyer) = PeutAffecterService OU PeutGererEquipe (la cible est une division ou un service).</summary>
    public const string PolitiquePeutRepondreAffectation = "PeutRepondreAffectation";

    /// <summary>Politique : chef hiérarchique (directeur, chef de division ou chef de service).</summary>
    public const string PolitiqueEstChef = "EstChef";

    /// <summary>Politique : directeur ou chef de division.</summary>
    public const string PolitiqueEstChefDivision = "EstChefDivision";

    /// <summary>Politique : directeur.</summary>
    public const string PolitiqueEstDirecteur = "EstDirecteur";

    /// <summary>Politique : vue consolidée de la direction.</summary>
    public const string PolitiquePortefeuilleDirection = "PortefeuilleDirection";

    /// <summary>Politique : tableau de bord du chef de division.</summary>
    public const string PolitiqueTableauDivision = "TableauDivision";

    /// <summary>Politique : tableau de bord du chef de service.</summary>
    public const string PolitiqueTableauService = "TableauService";

    /// <summary>Politique : tableau de bord de l'agent.</summary>
    public const string PolitiqueTableauAgent = "TableauAgent";

    /// <summary>Politique : administration de l'organisation (les chefs).</summary>
    public const string PolitiqueAdministration = "Administration";

    /// <summary>Politique : requête faite avec la session de l'agent, pas avec un jeton d'accès (un jeton ne crée ni ne révoque de jeton).</summary>
    public const string PolitiqueSansJeton = "SansJeton";
}
