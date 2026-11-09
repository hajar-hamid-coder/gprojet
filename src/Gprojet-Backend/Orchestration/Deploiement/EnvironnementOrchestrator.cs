using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Deploiement;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Deploiement;

namespace Gprojet.Backend.Orchestration.Deploiement;

/// <summary>
/// Cas d'usage des environnements d'un projet. Projet hors périmètre de lecture ou environnement absent = 404 ;
/// droit d'écriture et règles métier contrôlés par <see cref="IEnvironnementService"/> (403 / 409 / 422).
/// </summary>
public sealed class EnvironnementOrchestrator(
    IProjetRepository projets,
    IEnvironnementRepository environnements,
    IEnvironnementService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieEnvironnementDto> validateur)
{
    public async Task<IReadOnlyList<EnvironnementDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        return [.. (await environnements.ListerAsync(projetId, ct)).Select(e =>
            EnvironnementMapper.VersDto(e) with { ResponsableLibelle = e.Responsable is { } r ? $"{r.Prenom} {r.Nom}" : null })];
    }

    public async Task<EnvironnementDto> CreerAsync(Guid projetId, SaisieEnvironnementDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var environnement = Saisir(dto);
        await EcrireAsync(projetId, (projet, c) => service.CreerAsync(projet, environnement, utilisateur.Id, horloge.Aujourdhui, c), ct);
        return EnvironnementMapper.VersDto(environnement);
    }

    public async Task<EnvironnementDto> ModifierAsync(Guid projetId, Guid environnementId, SaisieEnvironnementDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        Environnement? existant = null;
        await EcrireAsync(projetId, async (projet, c) =>
        {
            existant = await environnements.ObtenirAsync(projetId, environnementId, c) ?? throw new IntrouvableException("Environnement introuvable.");
            await service.ModifierAsync(projet, existant, Saisir(dto), utilisateur.Id, horloge.Aujourdhui, c);
        }, ct);
        return EnvironnementMapper.VersDto(existant!);
    }

    public Task SupprimerAsync(Guid projetId, Guid environnementId, CancellationToken ct = default) =>
        EcrireAsync(projetId, async (projet, c) =>
            await service.SupprimerAsync(projet,
                await environnements.ObtenirAsync(projetId, environnementId, c) ?? throw new IntrouvableException("Environnement introuvable."),
                utilisateur.Id, horloge.Aujourdhui, c), ct);

    private async Task EcrireAsync(Guid projetId, Func<Projet, CancellationToken, Task> operation, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.ObtenirPourSuiviAsync(projetId, visibles, c) ?? throw Introuvable();
            await operation(projet, c);
            await unite.CommitAsync(c);
        }, ct);
    }

    private static Environnement Saisir(SaisieEnvironnementDto dto) => new()
    {
        TypeEnvironnement = EnvironnementMapper.VersEntite(dto.TypeEnvironnement),
        Nom = dto.Nom.Trim(),
        Url = string.IsNullOrWhiteSpace(dto.Url) ? null : dto.Url.Trim(),
        Serveurs = string.IsNullOrWhiteSpace(dto.Serveurs) ? null : dto.Serveurs.Trim(),
        ResponsableId = dto.ResponsableId,
    };

    private static IntrouvableException Introuvable() => new("Projet introuvable.");
}
