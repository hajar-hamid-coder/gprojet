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

    /// <summary>Politique : chef hiérarchique (directeur, chef de division ou chef de service).</summary>
    public const string PolitiqueEstChef = "EstChef";

    /// <summary>Politique : directeur ou chef de division.</summary>
    public const string PolitiqueEstChefDivision = "EstChefDivision";

    /// <summary>Politique : directeur.</summary>
    public const string PolitiqueEstDirecteur = "EstDirecteur";

    /// <summary>Politique : vue consolidée de la direction.</summary>
    public const string PolitiquePortefeuilleDirection = "PortefeuilleDirection";

    /// <summary>Politique : administration de l'organisation (les chefs).</summary>
    public const string PolitiqueAdministration = "Administration";
}
