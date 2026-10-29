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
/// Cas d'usage des tâches (H-095). Projet hors périmètre de lecture, phase ou tâche absente = 404 ; droit d'écriture contrôlé par
/// <see cref="ITacheService"/> (403 / 422), responsable hors équipe : 400, suppression d'une tâche référencée : 409.
/// </summary>
public sealed class TacheOrchestrator(
    ITacheRepository taches,
    IPhaseRepository phases,
    IProjetRepository projets,
    ITacheService service,
    IPlanningService planning,
    IAvancementService avancement,
    IPublicateurEvenements evenements,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieTacheDto> validateur,
    IValidator<DeplacerTacheDto> validateurDeplacement)
{
    public async Task<IReadOnlyList<TacheDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }

        return [.. (await taches.ListerAsync(projetId, ct)).Select(TacheMapper.VersDto)];
    }

    public async Task<TacheDto> CreerAsync(Guid projetId, SaisieTacheDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var phaseId = dto.PhaseId ?? throw new RequeteInvalideException("La phase est obligatoire.");
        var tache = Saisir(dto);
        await EcrireAsync(projetId, async (projet, c) =>
            await service.CreerAsync(projet, await ObtenirPhaseAsync(projetId, phaseId, c), tache, dto.ChargeProbableH, dto.Ordre,
                utilisateur.Id, horloge.Aujourdhui, c), ct);
        return TacheMapper.VersDto(tache);
    }

    public async Task<TacheDto> ModifierAsync(Guid projetId, Guid tacheId, SaisieTacheDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Tache? existante = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existante = await ObtenirAsync(projetId, tacheId, c);
            taches.AppliquerVersionAttendue(existante, dto.Version);
            await service.ModifierAsync(projet, existante, Saisir(dto), dto.ChargeProbableH, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return TacheMapper.VersDto(existante!);
    }

    /// <summary>Déplace la tâche (dans sa phase ou vers une autre) et renvoie toutes les tâches du projet renumérotées.</summary>
    public async Task<IReadOnlyList<TacheDto>> DeplacerAsync(Guid projetId, Guid tacheId, DeplacerTacheDto dto, CancellationToken ct = default)
    {
        await validateurDeplacement.ValidateAndThrowAsync(dto, ct);
        await EcrireAsync(projetId, async (projet, c) =>
        {
            var tache = await ObtenirAsync(projetId, tacheId, c);
            var phase = dto.PhaseId is { } id && id != tache.PhaseId ? await ObtenirPhaseAsync(projetId, id, c) : tache.Phase;
            await service.DeplacerAsync(projet, tache, phase, dto.Ordre, utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return [.. (await taches.ListerAsync(projetId, ct)).Select(TacheMapper.VersDto)];
    }

    public Task SupprimerAsync(Guid projetId, Guid tacheId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerAsync(projet, await ObtenirAsync(projetId, tacheId, c), utilisateur.Id, horloge.Aujourdhui, c), ct);

    private async Task EcrireAsync(Guid projetId, Func<Projet, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        FinProjetGlissee? glissement = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            await operation(projet, c);
            await unite.CommitAsync(c);
            await avancement.RecalculerAsync(projet, c); // la charge saisie sur la tâche (entrée du CPM) n'est pas modifiée
            glissement = await planning.AppliquerAsync(projet, utilisateur.Id, c); // recalcul en cascade, sous le même verrou
            await unite.CommitAsync(c);
        }, ct);
        if (glissement is not null)
        {
            await evenements.PublierAsync(glissement, ct);
        }
    }

    private async Task<Tache> ObtenirAsync(Guid projetId, Guid tacheId, CancellationToken ct) =>
        await taches.ObtenirAsync(projetId, tacheId, ct) ?? throw new IntrouvableException("Tâche introuvable.");

    private async Task<Phase> ObtenirPhaseAsync(Guid projetId, Guid phaseId, CancellationToken ct) =>
        await phases.ObtenirAsync(projetId, phaseId, ct) ?? throw new IntrouvableException("Phase introuvable.");

    private static Tache Saisir(SaisieTacheDto dto) => new()
    {
        Titre = dto.Titre.Trim(),
        Description = dto.Description,
        ModeExecution = Enum.Parse<ModeExecution>(dto.ModeExecution.ToString()),
        Priorite = Enum.Parse<Priorite>(dto.Priorite.ToString()),
        ResponsableId = dto.ResponsableId,
        DateDebutPrevue = dto.DateDebutPrevue,
        DateFinPrevue = dto.DateFinPrevue,
        ChargeOptimisteH = dto.ChargeOptimisteH,
        ChargePessimisteH = dto.ChargePessimisteH,
        ChargeEstimeeH = dto.ChargeEstimeeH,
        EstRecurrente = dto.EstRecurrente,
        RegleRecurrence = dto.RegleRecurrence,
    };
}
