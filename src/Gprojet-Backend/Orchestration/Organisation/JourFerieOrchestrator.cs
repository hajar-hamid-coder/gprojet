using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Mapping.Organisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;

namespace Gprojet.Backend.Orchestration.Organisation;

/// <summary>Jours fériés : lecture pour tout authentifié (le contrôleur impose la politique Administration à l'écriture).</summary>
public sealed class JourFerieOrchestrator(
    ICalendrierRepository calendrier,
    ICalendrierService service,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<DefinirJourFerieDto> validateur)
{
    public async Task<IReadOnlyList<JourFerieDto>> ListerAsync(int? annee, CancellationToken ct = default)
    {
        var an = annee ?? horloge.Aujourdhui.Year;
        if (an is < 2000 or > 2100)
        {
            throw new RequeteInvalideException("Année hors limites.");
        }

        return [.. (await calendrier.ListerAsync(new DateOnly(an, 1, 1), new DateOnly(an, 12, 31), ct)).Select(JourFerieMapper.VersDto)];
    }

    public async Task<JourFerieDto> DefinirAsync(DefinirJourFerieDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        JourFerie? cree = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            cree = await service.DefinirJourFerieAsync(dto.DateFerie, dto.Libelle, c);
            await unite.CommitAsync(c);
        }, ct);
        return JourFerieMapper.VersDto(cree!);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        var jour = await calendrier.GetByIdAsync(id, ct) ?? throw new IntrouvableException("Jour férié introuvable.");
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            calendrier.Supprimer(jour);
            await unite.CommitAsync(c);
        }, ct);
    }
}
