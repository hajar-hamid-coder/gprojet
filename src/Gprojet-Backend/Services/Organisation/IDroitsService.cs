using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>
/// Point unique pour « l'agent X peut-il créer / affecter / valider dans l'entité E à la date D ? » (utilisé par P5 et la suite).
/// Complète le périmètre (visibilité) : les droits d'action d'un intérim viennent des drapeaux de la délégation (H-038).
/// </summary>
public interface IDroitsService
{
    /// <summary>
    /// Vrai si l'agent dirige l'entité de chemin <paramref name="cheminEntite"/> ou un de ses ancêtres (chef),
    /// ou s'il a une délégation active portant <paramref name="droit"/> sur l'entité ou un de ses ancêtres.
    /// </summary>
    Task<bool> PeutAsync(Guid agentId, DroitDelegable droit, string cheminEntite, DateOnly jour, CancellationToken ct = default);

    /// <summary>
    /// Entités au nom desquelles l'agent exerce <paramref name="droit"/> : l'entité qu'il dirige, puis celles reçues par une
    /// délégation active portant ce droit (sans doublon). Vide pour un agent sans responsabilité ni délégation.
    /// </summary>
    Task<IReadOnlyList<EntiteOrganisationnelle>> EntitesAutoriseesAsync(Guid agentId, DroitDelegable droit, DateOnly jour, CancellationToken ct = default);
}
