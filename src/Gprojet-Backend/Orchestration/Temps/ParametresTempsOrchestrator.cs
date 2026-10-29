using FluentValidation;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>
/// Paramètres du temps. La lecture passe par le même accès que le calendrier et le planning (valeur par défaut 8 h incluse),
/// pour que la saisie et le calcul des charges voient toujours la même valeur.
/// </summary>
public sealed class ParametresTempsOrchestrator(
    ICalendrierRepository calendrier,
    IParametresTempsService service,
    IUnitOfWork unite,
    IValidator<ParametresTempsDto> validateur)
{
    public async Task<ParametresTempsDto> LireAsync(CancellationToken ct = default) =>
        new(await calendrier.ObtenirHeuresParJourAsync(ct));

    public async Task<ParametresTempsDto> ModifierAsync(ParametresTempsDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        await service.DefinirHeuresParJourAsync(dto.HeuresParJour, ct);
        await unite.CommitAsync(ct);
        return dto;
    }
}
