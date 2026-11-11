using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Front.Api;
using Gprojet.Front.Models.Exigences;

namespace Gprojet.Front.Services;

/// <summary>
/// Écrans exigences, user stories, règles de gestion, glossaire et demandes de changement : droits, périmètre, transitions de statut, séparation des tâches
/// et versionnage sont ceux du serveur ; les erreurs d'API remontent à l'appelant.
/// </summary>
public sealed class ExigencesService(ExigencesApiClient api, ChargementService chargement)
{
    public async Task<PageDto<ExigenceDto>> ListerExigencesAsync(Guid projetId, TypeDeExigence? type, StatutDeExigence? statut, PrioriteDeExigence? priorite, string? recherche, int page, int taille, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerExigencesAsync(projetId, type, statut, priorite, recherche, page, taille, ct);
    }

    public async Task<ExigenceDto> ObtenirExigenceAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ObtenirExigenceAsync(projetId, id, ct) ?? throw new ApiException(404);
    }

    public async Task<IReadOnlyList<ExigenceDto>> ListerVersionsAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerVersionsAsync(projetId, id, ct);
    }

    public async Task<ExigenceDto> EnregistrerExigenceAsync(Guid projetId, Guid? id, FormulaireExigence f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (id is { } i ? api.ModifierExigenceAsync(projetId, i, f.VersDto(), ct) : api.CreerExigenceAsync(projetId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task<ExigenceDto> ChangerStatutAsync(Guid projetId, Guid id, StatutDeExigence statut, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ChangerStatutAsync(projetId, id, new ChangerStatutExigenceDto(statut), ct) ?? throw new ApiException(404);
    }

    public async Task SupprimerExigenceAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerExigenceAsync(projetId, id, ct);
    }

    public async Task<IReadOnlyList<UserStoryDto>> ListerUserStoriesAsync(Guid projetId, Guid? exigenceId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerUserStoriesAsync(projetId, exigenceId, ct);
    }

    public async Task<UserStoryDto> EnregistrerUserStoryAsync(Guid projetId, Guid? id, FormulaireUserStory f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (id is { } i ? api.ModifierUserStoryAsync(projetId, i, f.VersDto(), ct) : api.CreerUserStoryAsync(projetId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task SupprimerUserStoryAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerUserStoryAsync(projetId, id, ct);
    }

    public async Task<UserStoryDto> EnregistrerCritereAsync(Guid projetId, Guid storyId, Guid? critereId, FormulaireCritere f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (critereId is { } c ? api.ModifierCritereAsync(projetId, storyId, c, f.VersDto(), ct) : api.AjouterCritereAsync(projetId, storyId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task SupprimerCritereAsync(Guid projetId, Guid storyId, Guid critereId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerCritereAsync(projetId, storyId, critereId, ct);
    }

    public async Task<IReadOnlyList<RegleGestionDto>> ListerReglesAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerReglesAsync(projetId, ct);
    }

    public async Task<RegleGestionDto> EnregistrerRegleAsync(Guid projetId, Guid? id, FormulaireRegleGestion f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (id is { } i ? api.ModifierRegleAsync(projetId, i, f.VersDto(), ct) : api.CreerRegleAsync(projetId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task SupprimerRegleAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerRegleAsync(projetId, id, ct);
    }

    public async Task<IReadOnlyList<TermeGlossaireDto>> ListerTermesAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerTermesAsync(projetId, ct);
    }

    public async Task<TermeGlossaireDto> EnregistrerTermeAsync(Guid projetId, Guid? id, FormulaireTermeGlossaire f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await (id is { } i ? api.ModifierTermeAsync(projetId, i, f.VersDto(), ct) : api.CreerTermeAsync(projetId, f.VersDto(), ct)) ?? throw new ApiException(404);
    }

    public async Task SupprimerTermeAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        await api.SupprimerTermeAsync(projetId, id, ct);
    }

    public async Task<PageDto<DemandeChangementDto>> ListerDemandesAsync(Guid projetId, StatutDeDemandeChangement? statut, int page, int taille, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ListerDemandesAsync(projetId, statut, page, taille, ct);
    }

    public async Task<DemandeChangementDto> CreerDemandeAsync(Guid projetId, FormulaireDemandeChangement f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.CreerDemandeAsync(projetId, f.VersDto(), ct) ?? throw new ApiException(404);
    }

    public async Task<DemandeChangementDto> AnalyserDemandeAsync(Guid projetId, Guid id, FormulaireAnalyseDemande f, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.AnalyserDemandeAsync(projetId, id, f.VersDto(), ct) ?? throw new ApiException(404);
    }

    public async Task<DemandeChangementDto> AccepterDemandeAsync(Guid projetId, Guid id, string? motif, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.AccepterDemandeAsync(projetId, id, new DecisionDemandeChangementDto(SaisieTexte.Vide(motif)), ct) ?? throw new ApiException(404);
    }

    public async Task<DemandeChangementDto> RejeterDemandeAsync(Guid projetId, Guid id, string motif, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.RejeterDemandeAsync(projetId, id, new DecisionDemandeChangementDto(motif.Trim()), ct) ?? throw new ApiException(404);
    }

    /// <summary>Matrice de traçabilité et trous, chargés ensemble (deux appels en parallèle).</summary>
    public async Task<(MatriceTracabiliteDto Matrice, TrousTracabiliteDto Trous)> TracabiliteAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        var matrice = api.MatriceTracabiliteAsync(projetId, ct);
        var trous = api.TrousTracabiliteAsync(projetId, ct);
        await Task.WhenAll(matrice, trous);
        return (await matrice ?? throw new ApiException(404), await trous ?? throw new ApiException(404));
    }

    public async Task<byte[]> ExporterTracabiliteAsync(Guid projetId, CancellationToken ct = default)
    {
        using var _ = chargement.Demarrer();
        return await api.ExporterTracabiliteAsync(projetId, ct);
    }
}
