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
    IDeploiementRepository deploiements,
    IEnvironnementService service,
    EtatSanteEnvironnements etats,
    ISondeSante sonde,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<SaisieEnvironnementDto> validateur)
{
    private static readonly TimeSpan DelaiMinimalSonde = TimeSpan.FromSeconds(10);

    public async Task<IReadOnlyList<EnvironnementDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        var liste = await environnements.ListerAsync(projetId, ct);
        var resultat = new List<EnvironnementDto>(liste.Count);
        foreach (var e in liste)
        {
            resultat.Add(EnvironnementMapper.VersDto(e) with
            {
                ResponsableLibelle = e.Responsable is { } r ? $"{r.Prenom} {r.Nom}" : null,
                Etat = await EtatDeAsync(e, ct),
            });
        }

        return resultat;
    }

    public async Task<EtatEnvironnementDto> ObtenirEtatAsync(Guid projetId, Guid environnementId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        return await EtatDeAsync(await environnements.ObtenirAsync(projetId, environnementId, ct) ?? throw new IntrouvableException("Environnement introuvable."), ct);
    }

    /// <summary>Sonde immédiate (droit d'écriture). Limitée en fréquence : une sonde de moins de 10 s est renvoyée telle quelle.</summary>
    public async Task<EtatEnvironnementDto> SonderAsync(Guid projetId, Guid environnementId, CancellationToken ct = default)
    {
        var projet = await projets.ObtenirPourSuiviAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw Introuvable();
        var environnement = await environnements.ObtenirAsync(projetId, environnementId, ct) ?? throw new IntrouvableException("Environnement introuvable.");
        await service.ExigerDroitSondeAsync(projet, utilisateur.Id, horloge.Aujourdhui, ct);
        if (environnement.Url is not null && !(etats.Lire(environnement.Id, environnement.Url) is { } recente && horloge.Maintenant - recente.Le < DelaiMinimalSonde))
        {
            etats.Enregistrer(environnement.Id, environnement.Url, await sonde.SonderAsync(environnement.Url, ct));
        }

        return await EtatDeAsync(environnement, ct);
    }

    /// <summary>Sonde périodique (job système, hors périmètre utilisateur) de tous les environnements non supprimés qui ont une URL ; retourne le nombre de sondes.</summary>
    public async Task<int> SonderTousAsync(CancellationToken ct = default)
    {
        var cibles = await environnements.ListerSondablesAsync(ct);
        await Parallel.ForEachAsync(cibles, new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = ct }, async (e, c) =>
            etats.Enregistrer(e.Id, e.Url!, await sonde.SonderAsync(e.Url!, c)));
        return cibles.Count;
    }

    private async Task<EtatEnvironnementDto> EtatDeAsync(Environnement e, CancellationToken ct)
    {
        var deploiement = await deploiements.DerniereReussieAsync(e.Id, ct);
        var s = etats.Lire(e.Id, e.Url);
        return new EtatEnvironnementDto(e.Id, deploiement?.Version, deploiement?.FinLe, deploiement?.PipelineUrl,
            s is null ? EtatDeSante.Inconnu : s.Ok ? EtatDeSante.Ok : EtatDeSante.Ko, s?.CodeHttp, s?.LatenceMs, s?.Le, s?.Motif);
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
