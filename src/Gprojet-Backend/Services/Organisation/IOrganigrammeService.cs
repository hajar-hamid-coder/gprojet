using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>Règles de l'organigramme : niveaux, chemins ltree, unicité du code et de la responsabilité, désactivation.</summary>
public interface IOrganigrammeService
{
    /// <exception cref="Common.RequeteInvalideException">Niveau incohérent avec le parent, ou parent inactif.</exception>
    /// <exception cref="Common.ConflitException">Code déjà utilisé.</exception>
    Task<EntiteOrganisationnelle> CreerAsync(string code, string libelle, string? sigle, NiveauEntite niveau, EntiteOrganisationnelle? parent, CancellationToken ct = default);

    void Modifier(EntiteOrganisationnelle entite, string libelle, string? sigle);

    /// <summary>Change le parent ; recalcule le chemin de l'entité (suivie par EF) puis, en une requête, celui de son sous-arbre et des projets portés.</summary>
    Task DeplacerAsync(EntiteOrganisationnelle entite, EntiteOrganisationnelle nouveauParent, CancellationToken ct = default);

    /// <summary><paramref name="agentId"/> null retire le responsable.</summary>
    Task NommerResponsableAsync(EntiteOrganisationnelle entite, Guid? agentId, CancellationToken ct = default);

    /// <summary>Refusée (409) s'il reste des sous-entités actives ou des agents actifs rattachés ; libère le responsable.</summary>
    Task DesactiverAsync(EntiteOrganisationnelle entite, CancellationToken ct = default);
}
