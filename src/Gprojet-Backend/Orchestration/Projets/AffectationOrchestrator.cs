using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Contracts.Projets;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Projets;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Orchestration.Projets;

/// <summary>
/// Cas d'usage de l'affectation en cascade (H-073, H-074). Projet hors périmètre de lecture = 404 ; droit d'agir contrôlé
/// par <see cref="IAffectationService"/> (403). Une transaction par transition, sous verrou de la ligne du projet ;
/// l'événement de domaine est publié après la validation de la transaction, jamais si elle échoue.
/// </summary>
public sealed class AffectationOrchestrator(
    IProjetRepository projets,
    IAffectationService service,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IPublicateurEvenements evenements,
    IValidator<AffecterProjetDto> validateurAffecter,
    IValidator<RenvoyerAffectationDto> validateurRenvoyer,
    IValidator<ReaffecterProjetDto> validateurReaffecter)
{
    public async Task<IReadOnlyList<AffectationDto>> ListerAsync(Guid projetId, CancellationToken ct = default)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw Introuvable();
        }

        return [.. (await projets.ListerAffectationsAsync(projetId, ct)).Select(AvecAuteurs)];
    }

    public async Task<AffectationDto> AffecterAsync(Guid projetId, AffecterProjetDto dto, CancellationToken ct = default)
    {
        await validateurAffecter.ValidateAndThrowAsync(dto, ct);
        var saisie = Saisie(dto.EntiteCibleId, dto.Instructions, dto.EcheanceSouhaitee, dto.ChargePrevueJh);
        return await TransiterAsync(projetId, (projet, c) =>
            service.AffecterAsync(projet, saisie, utilisateur.Id, horloge.Maintenant, horloge.Aujourdhui, c), ct);
    }

    public Task<AffectationDto> AccepterAsync(Guid projetId, Guid affectationId, CancellationToken ct = default) =>
        TransiterAsync(projetId, (projet, c) => service.AccepterAsync(projet, affectationId, utilisateur.Id, horloge.Maintenant, horloge.Aujourdhui, c), ct);

    public async Task<AffectationDto> RenvoyerAsync(Guid projetId, Guid affectationId, RenvoyerAffectationDto dto, CancellationToken ct = default)
    {
        await validateurRenvoyer.ValidateAndThrowAsync(dto, ct);
        return await TransiterAsync(projetId, (projet, c) =>
            service.RenvoyerAsync(projet, affectationId, dto.Motif, utilisateur.Id, horloge.Maintenant, horloge.Aujourdhui, c), ct);
    }

    public Task<AffectationDto> AnnulerAsync(Guid projetId, Guid affectationId, CancellationToken ct = default) =>
        TransiterAsync(projetId, (projet, c) => service.AnnulerAsync(projet, affectationId, utilisateur.Id, horloge.Aujourdhui, c), ct);

    public async Task<AffectationDto> ReaffecterAsync(Guid projetId, Guid affectationId, ReaffecterProjetDto dto, CancellationToken ct = default)
    {
        await validateurReaffecter.ValidateAndThrowAsync(dto, ct);
        var saisie = Saisie(dto.EntiteCibleId, dto.Instructions, dto.EcheanceSouhaitee, dto.ChargePrevueJh);
        return await TransiterAsync(projetId, (projet, c) =>
            service.ReaffecterAsync(projet, affectationId, saisie, dto.Motif, utilisateur.Id, horloge.Maintenant, horloge.Aujourdhui, c), ct);
    }

    private async Task<AffectationDto> TransiterAsync(Guid projetId, Func<Projet, CancellationToken, Task<TransitionAffectation>> transition, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        TransitionAffectation? resultat = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            var projet = await projets.VerrouillerPourAffectationAsync(projetId, visibles, c) ?? throw Introuvable();
            resultat = await transition(projet, c);
            await unite.CommitAsync(c); // libère ux_affectation_active avant qu'une autre affectation ne la prenne
            if (resultat.Activation is { } activer)
            {
                activer();
                await unite.CommitAsync(c);
            }
        }, ct);

        await evenements.PublierAsync(resultat!.Evenement, ct);
        var chaine = await projets.ListerAffectationsAsync(projetId, ct);
        return AvecAuteurs(chaine.Single(a => a.Id == resultat.Affectation.Id));
    }

    private static AffectationDto AvecAuteurs(AffectationProjet a) => ProjetMapper.VersDto(a) with
    {
        AffecteParLibelle = $"{a.AffectePar.Prenom} {a.AffectePar.Nom}",
        ReponduParLibelle = a.ReponduPar is { } r ? $"{r.Prenom} {r.Nom}" : null,
    };

    private static AffectationProjet Saisie(Guid cibleId, string? instructions, DateOnly? echeance, decimal? charge) => new()
    {
        EntiteCibleId = cibleId,
        Instructions = instructions,
        EcheanceSouhaitee = echeance,
        ChargePrevueJh = charge,
    };

    private static IntrouvableException Introuvable() => new("Projet introuvable.");
}
