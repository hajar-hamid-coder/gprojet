using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;

namespace Gprojet.Backend.Services.Organisation;

/// <summary>
/// Rôle = niveau de l'entité dirigée (Direction → Directeur, Division → Chef de division, Service → Chef de service, aucune → Agent).
/// Périmètre = sous-arbre de l'entité dirigée + sous-arbres des entités reçues par délégation active à la date.
/// Une délégation élargit la visibilité mais ne change pas le rôle (choix restrictif : les droits d'action
/// de l'intérim sont portés par les drapeaux de la délégation, vérifiés par chaque cas d'usage).
/// </summary>
public sealed class PerimetreService(IEntiteOrganisationnelleRepository entites, ICurrentUser utilisateur, IHorloge horloge)
    : IPerimetreService, IPerimetreCourant
{
    private Perimetre? _courant;

    public async Task<Perimetre> ObtenirAsync(CancellationToken ct = default) =>
        _courant ??= await CalculerAsync(utilisateur.Id, horloge.Aujourdhui, ct);

    public async Task<Perimetre> CalculerAsync(Guid agentId, DateOnly jour, CancellationToken ct = default)
    {
        var dirigee = await entites.ObtenirDirigeeAsync(agentId, ct);
        var deleguees = await entites.ListerDelegueesAsync(agentId, jour, ct);
        var chemins = deleguees.Select(e => e.Chemin).Prepend(dirigee?.Chemin).OfType<string>().Distinct().ToArray();
        return new Perimetre(agentId, dirigee is null ? RoleHierarchique.Agent : Role(dirigee.Niveau), chemins, jour);
    }

    public static RoleHierarchique Role(NiveauEntite niveau) => niveau switch
    {
        NiveauEntite.Direction => RoleHierarchique.Directeur,
        NiveauEntite.Division => RoleHierarchique.ChefDivision,
        NiveauEntite.Service => RoleHierarchique.ChefService,
        _ => throw new ArgumentOutOfRangeException(nameof(niveau), niveau, null),
    };
}
