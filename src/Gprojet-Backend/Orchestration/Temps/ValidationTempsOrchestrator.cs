using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Mapping.Temps;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Temps;
using Gprojet.Backend.Services.Temps;

namespace Gprojet.Backend.Orchestration.Temps;

/// <summary>
/// Côté valideur du circuit des temps (H-118) : file de validation, décision, verrouillage de période et consolidation.
/// Feuille hors des droits de l'acteur = 404 ; décision sous le verrou de la feuille (celui des saisies), donc une seule décision concurrente passe.
/// </summary>
public sealed class ValidationTempsOrchestrator(
    IFeuilleTempsRepository feuilles,
    IValidationTempsService service,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<DeciderFeuilleTempsDto> validateurDecision,
    IValidator<VerrouillerPeriodeDto> validateurPeriode)
{
    public async Task<IReadOnlyList<FeuilleAValiderDto>> ListerAValiderAsync(CancellationToken ct = default)
    {
        var chemins = await service.CheminsDeValidationAsync(utilisateur.Id, horloge.Aujourdhui, ct);
        return chemins.Count == 0 ? [] : [.. (await feuilles.ListerAValiderAsync(chemins, utilisateur.Id, ct)).Select(FeuilleTempsMapper.VersDto)];
    }

    /// <summary>Détail d'une feuille pour son valideur (quel que soit son statut).</summary>
    public async Task<FeuilleTempsDto> ObtenirAsync(Guid id, CancellationToken ct = default)
    {
        var feuille = await feuilles.ObtenirAvecSaisiesAsync(id, ct) ?? throw new IntrouvableException("Feuille de temps introuvable.");
        await service.ExigerValideurAsync(feuille, utilisateur.Id, horloge.Aujourdhui, ct);
        return FeuilleTempsMapper.VersDto(feuille);
    }

    public async Task DeciderAsync(Guid id, DeciderFeuilleTempsDto dto, CancellationToken ct = default)
    {
        await validateurDecision.ValidateAndThrowAsync(dto, ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var feuille = await feuilles.VerrouillerParIdAsync(id, c) ?? throw new IntrouvableException("Feuille de temps introuvable.");
            await service.DeciderAsync(feuille, dto.Valider, dto.Motif, utilisateur.Id, horloge.Maintenant, horloge.Aujourdhui, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    /// <summary>
    /// Verrouille les feuilles VALIDEE des semaines entièrement comprises dans la période, sous les entités pilotées par l'acteur.
    /// Pas de verrou consultatif par feuille (une période peut en compter des milliers) : VALIDEE est déjà en lecture seule pour les
    /// saisies et le chronomètre, et aucune autre transition n'en part ; le jeton xmin suffit (409 si une ligne a changé entre-temps).
    /// </summary>
    public async Task<ResultatVerrouillageDto> VerrouillerAsync(VerrouillerPeriodeDto dto, CancellationToken ct = default)
    {
        await validateurPeriode.ValidateAndThrowAsync(dto, ct);
        var chemins = await service.CheminsDePilotageAsync(utilisateur.Id, horloge.Aujourdhui, ct);
        var premierLundi = SemaineTemps.LundiDe(dto.Debut.AddDays(6));
        var dernierLundi = SemaineTemps.LundiDe(dto.Fin.AddDays(1)).AddDays(-7);
        var nombre = 0;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var validees = await feuilles.ListerValideesAsync(chemins, premierLundi, dernierLundi, c);
            foreach (var feuille in validees)
            {
                service.Verrouiller(feuille);
            }

            await unite.CommitAsync(c);
            nombre = validees.Count;
        }, ct);
        return new ResultatVerrouillageDto(nombre);
    }

    public async Task<IReadOnlyList<LigneConsolidationTempsDto>> ConsoliderAsync(VerrouillerPeriodeDto periode, CancellationToken ct = default)
    {
        await validateurPeriode.ValidateAndThrowAsync(periode, ct);
        var chemins = await service.CheminsDePilotageAsync(utilisateur.Id, horloge.Aujourdhui, ct);
        return [.. (await feuilles.ConsoliderAsync(chemins, periode.Debut, periode.Fin, ct)).Select(FeuilleTempsMapper.VersDto)];
    }
}
