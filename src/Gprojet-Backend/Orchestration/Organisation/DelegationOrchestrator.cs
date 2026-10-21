using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>
/// Cas d'usage des délégations. Le délégant est l'utilisateur courant (403 s'il ne dirige pas l'entité) ;
/// lecture limitée aux délégations données ou reçues ; la révocation est une suppression logique réservée au délégant.
/// </summary>
public sealed class DelegationOrchestrator(
    IDelegationRepository delegations,
    IEntiteOrganisationnelleRepository entites,
    IDelegationService service,
    ICurrentUser utilisateur,
    IUnitOfWork unite,
    IValidator<CreerDelegationDto> validateurCreer)
{
    public async Task<IReadOnlyList<DelegationDto>> ListerAsync(CancellationToken ct = default) =>
        [.. (await delegations.ListerAsync(utilisateur.Id, ct)).Select(DelegationMapper.VersDto)];

    public async Task<DelegationDto> CreerAsync(CreerDelegationDto dto, CancellationToken ct = default)
    {
        await validateurCreer.ValidateAndThrowAsync(dto, ct);
        var entite = await entites.GetByIdAsync(dto.EntiteId, ct) ?? throw new RequeteInvalideException("Entité inconnue.");
        var delegataire = await entites.ObtenirAgentActifAsync(dto.DelegataireId, ct) ?? throw new RequeteInvalideException("Délégataire inconnu ou inactif.");

        Entities.Organisation.Delegation? creee = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            creee = service.Creer(utilisateur.Id, entite, delegataire, dto.DateDebut, dto.DateFin, dto.Motif, dto.PeutCreerProjet, dto.PeutAffecter, dto.PeutValider);
            await unite.CommitAsync(c);
        }, ct);
        return DelegationMapper.VersDto((await delegations.ObtenirAvecLibellesAsync(creee!.Id, ct))!);
    }

    public async Task RevoquerAsync(Guid id, CancellationToken ct = default)
    {
        var delegation = await delegations.GetByIdAsync(id, ct);
        if (delegation is null || (delegation.DelegantId != utilisateur.Id && delegation.DelegataireId != utilisateur.Id))
        {
            throw new IntrouvableException("Délégation introuvable.");
        }

        await unite.ExecuterDansTransactionAsync(async c =>
        {
            service.Revoquer(delegation, utilisateur.Id);
            await unite.CommitAsync(c);
        }, ct);
    }
}
