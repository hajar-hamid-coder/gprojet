using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Planification;
using Gprojet.Backend.Services.Planification.Evenements;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Démarrage et validation de fin de phase (H-093). Projet hors périmètre de lecture ou phase absente = 404 ; droits contrôlés par
/// <see cref="IValidationPhaseService"/> (403 / 422). Une transaction par action sous verrou du projet ; l'événement de domaine
/// est publié après la validation de la transaction, jamais si elle échoue.
/// </summary>
public sealed class ValidationPhaseOrchestrator(
    IPhaseRepository phases,
    IProjetRepository projets,
    IValidationPhaseService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IPublicateurEvenements evenements,
    IValidator<DeciderValidationPhaseDto> validateurDecision)
{
    /// <summary>Tous les tours de validation de la phase, par tour puis niveau.</summary>
    public async Task<IReadOnlyList<ValidationPhaseDto>> ListerAsync(Guid projetId, Guid phaseId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        var phase = await ObtenirAsync(projetId, phaseId, ct);
        return [.. (await phases.ListerValidationsAsync(phase.Id, ct)).Select(PhaseMapper.VersDto)];
    }

    public async Task<PhaseDto> DemarrerAsync(Guid projetId, Guid phaseId, CancellationToken ct = default)
    {
        Phase? phase = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            phase = await ObtenirAsync(projetId, phaseId, c);
            await service.DemarrerAsync(projet, phase, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return PhaseMapper.VersDto(phase!);
    }

    public async Task<ValidationPhaseDto> SoumettreAsync(Guid projetId, Guid phaseId, CancellationToken ct = default)
    {
        ValidationPhase? niveau = null;
        await EcrireAsync(projetId, async (projet, c) =>
            niveau = await service.SoumettreAsync(projet, await ObtenirAsync(projetId, phaseId, c), utilisateur.Id, horloge.Aujourdhui, c), ct);
        await evenements.PublierAsync(new ValidationPhaseDemandee(projetId, phaseId, niveau!.Tour, niveau.OrdreNiveau, niveau.ValideurId, utilisateur.Id), ct);
        return PhaseMapper.VersDto(niveau);
    }

    public async Task<ValidationPhaseDto> DeciderAsync(Guid projetId, Guid phaseId, DeciderValidationPhaseDto dto, CancellationToken ct = default)
    {
        await validateurDecision.ValidateAndThrowAsync(dto, ct);
        ResultatDecisionPhase? resultat = null;
        await EcrireAsync(projetId, async (projet, c) =>
            resultat = await service.DeciderAsync(projet, await ObtenirAsync(projetId, phaseId, c), dto.Approuver, dto.Commentaire,
                utilisateur.Id, horloge.Maintenant, horloge.Aujourdhui, c), ct);

        var (decidee, suivante) = resultat!;
        IEvenementDomaine evenement = (decidee.Decision, suivante) switch
        {
            (DecisionValidation.Rejetee, _) => new PhaseRejetee(projetId, phaseId, decidee.Tour, decidee.OrdreNiveau, utilisateur.Id, decidee.Commentaire!),
            (_, { } s) => new ValidationPhaseDemandee(projetId, phaseId, s.Tour, s.OrdreNiveau, s.ValideurId, utilisateur.Id),
            _ => new PhaseValidee(projetId, phaseId, decidee.Tour, utilisateur.Id),
        };
        await evenements.PublierAsync(evenement, ct);
        return PhaseMapper.VersDto(decidee);
    }

    private async Task EcrireAsync(Guid projetId, Func<Projet, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            await operation(projet, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    private async Task<Phase> ObtenirAsync(Guid projetId, Guid phaseId, CancellationToken ct) =>
        await phases.ObtenirAsync(projetId, phaseId, ct) ?? throw new IntrouvableException("Phase introuvable.");
}
