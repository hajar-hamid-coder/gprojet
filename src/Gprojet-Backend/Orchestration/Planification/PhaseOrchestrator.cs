using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Planification;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Orchestration.Planification;

/// <summary>
/// Cas d'usage des phases et livrables (H-091). Projet hors périmètre de lecture ou phase absente = 404 ;
/// droit d'écriture contrôlé par <see cref="IPhaseService"/> (403 / 422), suppression d'une phase à tâches : 409.
/// </summary>
public sealed class PhaseOrchestrator(
    IPhaseRepository phases,
    IProjetRepository projets,
    IPhaseService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisiePhaseDto> validateurPhase,
    IValidator<DeplacerPhaseDto> validateurDeplacement,
    IValidator<SaisieLivrableDto> validateurLivrable)
{
    public async Task<IReadOnlyList<PhaseDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        return [.. (await phases.ListerAsync(projetId, ct)).Select(PhaseMapper.VersDto)];
    }

    public async Task<PhaseDto> CreerAsync(Guid projetId, SaisiePhaseDto dto, CancellationToken ct = default)
    {
        await validateurPhase.ValidateAndThrowAsync(dto, ct);
        var phase = Saisir(dto);
        await EcrireAsync(projetId, (projet, c) => service.CreerAsync(projet, phase, dto.Ordre, utilisateur.Id, horloge.Aujourdhui, c), ct);
        return PhaseMapper.VersDto(phase);
    }

    public async Task<PhaseDto> ModifierAsync(Guid projetId, Guid phaseId, SaisiePhaseDto dto, CancellationToken ct = default)
    {
        await validateurPhase.ValidateAndThrowAsync(dto, ct);
        Phase? existante = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existante = await ObtenirAsync(projetId, phaseId, c);
            phases.AppliquerVersionAttendue(existante, dto.Version);
            await service.ModifierAsync(projet, existante, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return PhaseMapper.VersDto(existante!);
    }

    /// <summary>Déplace la phase et renvoie toutes les phases du projet renumérotées.</summary>
    public async Task<IReadOnlyList<PhaseDto>> DeplacerAsync(Guid projetId, Guid phaseId, DeplacerPhaseDto dto, CancellationToken ct = default)
    {
        await validateurDeplacement.ValidateAndThrowAsync(dto, ct);
        await EcrireAsync(projetId, async (projet, c) =>
            await service.DeplacerAsync(projet, await ObtenirAsync(projetId, phaseId, c), dto.Ordre, utilisateur.Id, horloge.Aujourdhui, c), ct);
        return [.. (await phases.ListerAsync(projetId, ct)).Select(PhaseMapper.VersDto)];
    }

    public Task SupprimerAsync(Guid projetId, Guid phaseId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerAsync(projet, await ObtenirAsync(projetId, phaseId, c), utilisateur.Id, horloge.Aujourdhui, c), ct);

    public async Task<LivrableDto> AjouterLivrableAsync(Guid projetId, Guid phaseId, SaisieLivrableDto dto, CancellationToken ct = default)
    {
        await validateurLivrable.ValidateAndThrowAsync(dto, ct);
        var livrable = Saisir(dto);
        await EcrireAsync(projetId, async (projet, c) =>
            await service.AjouterLivrableAsync(projet, await ObtenirAsync(projetId, phaseId, c), livrable, utilisateur.Id, horloge.Aujourdhui, c), ct);
        return PhaseMapper.VersDto(livrable);
    }

    public async Task<LivrableDto> ModifierLivrableAsync(Guid projetId, Guid phaseId, Guid livrableId, SaisieLivrableDto dto, CancellationToken ct = default)
    {
        await validateurLivrable.ValidateAndThrowAsync(dto, ct);
        Livrable? existant = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existant = ObtenirLivrable(await ObtenirAsync(projetId, phaseId, c), livrableId);
            phases.AppliquerVersionAttendue(existant, dto.Version);
            await service.ModifierLivrableAsync(projet, existant, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return PhaseMapper.VersDto(existant!);
    }

    public Task SupprimerLivrableAsync(Guid projetId, Guid phaseId, Guid livrableId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerLivrableAsync(projet, ObtenirLivrable(await ObtenirAsync(projetId, phaseId, c), livrableId),
                utilisateur.Id, horloge.Aujourdhui, c), ct);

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

    private async Task ExigerVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    private async Task<Phase> ObtenirAsync(Guid projetId, Guid phaseId, CancellationToken ct) =>
        await phases.ObtenirAsync(projetId, phaseId, ct) ?? throw new IntrouvableException("Phase introuvable.");

    private static Livrable ObtenirLivrable(Phase phase, Guid livrableId) =>
        phase.Livrables.FirstOrDefault(l => l.Id == livrableId) ?? throw new IntrouvableException("Livrable introuvable.");

    private static Phase Saisir(SaisiePhaseDto dto) => new()
    {
        Code = dto.Code?.Trim(),
        Nom = dto.Nom.Trim(),
        Objectif = dto.Objectif,
        ModeEnchainement = Enum.Parse<ModeEnchainement>(dto.ModeEnchainement.ToString()),
        PctMinChevauchement = dto.PctMinChevauchement,
        CriteresEntree = dto.CriteresEntree,
        CriteresSortie = dto.CriteresSortie,
        DateDebutPrevue = dto.DateDebutPrevue,
        DateFinPrevue = dto.DateFinPrevue,
    };

    private static Livrable Saisir(SaisieLivrableDto dto) => new()
    {
        Libelle = dto.Libelle.Trim(),
        Description = dto.Description,
        Statut = Enum.Parse<StatutLivrable>(dto.Statut.ToString()),
        DatePrevue = dto.DatePrevue,
        DateLivraison = dto.DateLivraison,
    };
}
