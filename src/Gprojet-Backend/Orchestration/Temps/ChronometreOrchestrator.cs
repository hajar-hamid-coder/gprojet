using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Mapping.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>Chronomètre de l'agent courant (H-116) : démarrer et arrêter sont atomiques, sous les verrous de l'agent puis de la feuille.</summary>
public sealed class ChronometreOrchestrator(
    IChronometreService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IUnitOfWork unite,
    IValidator<DemarrerChronometreDto> validateur)
{
    public async Task<ChronometreDto?> ObtenirActifAsync(CancellationToken ct = default)
    {
        var actif = await service.ObtenirActifAsync(utilisateur.Id, ct);
        return actif is null ? null : ChronometreMapper.VersDto(actif);
    }

    public async Task<ChronometreDto> DemarrerAsync(DemarrerChronometreDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        Chronometre? demarre = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            demarre = await service.DemarrerAsync(utilisateur.Id, dto.TicketId, dto.CategorieId, visibles, c);
            await unite.CommitAsync(c);
        }, ct);
        return ChronometreMapper.VersDto(demarre!);
    }

    public async Task<SaisieTempsDto> ArreterAsync(CancellationToken ct = default)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        SaisieTemps? saisie = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            saisie = await service.ArreterAsync(utilisateur.Id, visibles, c);
            await unite.CommitAsync(c);
        }, ct);
        return FeuilleTempsMapper.VersDto(saisie!);
    }
}
