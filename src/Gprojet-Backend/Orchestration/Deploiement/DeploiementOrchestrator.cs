using FluentValidation;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Contracts.Deploiement;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Mapping.Deploiement;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Deploiement;

namespace Gprojet.Backend.Orchestration.Deploiement;

/// <summary>
/// Déclenchement et historique des déploiements d'un projet. Projet, environnement ou déploiement hors périmètre (ou d'un autre projet) : 404.
/// L'exécution <c>EN_COURS</c> est enregistrée avant l'appel à GitLab : un échec GitLab la laisse en <c>ECHEC</c> (502) et non disparue.
/// </summary>
public sealed class DeploiementOrchestrator(
    IProjetRepository projets,
    IEnvironnementRepository environnements,
    IDeploiementRepository deploiements,
    IDeploiementService service,
    IPerimetreCourant perimetre,
    IHorloge horloge,
    IUnitOfWork unite,
    IValidator<DeclencherDeploiementDto> validateur,
    IValidator<RefuserDeploiementDto> refusValidateur)
{
    public async Task<DeploiementDto> DeclencherAsync(Guid projetId, DeclencherDeploiementDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        return await LancerAsync(projetId, dto.EnvironnementId, dto.Version, ct);
    }

    /// <summary>Redéploie la version précédente réussie de l'environnement (même règle d'approbation que le déploiement : PROD attend un tiers).</summary>
    public Task<DeploiementDto> RollbackAsync(Guid projetId, Guid environnementId, CancellationToken ct = default) =>
        LancerAsync(projetId, environnementId, null, ct);

    public async Task<DeploiementDto> ApprouverAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        ExecutionDeploiement? execution = null;
        Projet? projet = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            // Même verrou que le déclenchement : deux approbations simultanées sont sérialisées, la seconde voit EN_COURS (409).
            projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            execution = await deploiements.ObtenirAsync(projetId, id, c) ?? throw new IntrouvableException("Déploiement introuvable.");
            await service.ApprouverAsync(execution, visibles, horloge.Maintenant, c);
            await unite.CommitAsync(c);
        }, ct);

        return await DeclencherEnregistrerAsync(projet!, execution!, execution!.Environnement, visibles, ct);
    }

    public async Task<DeploiementDto> RefuserAsync(Guid projetId, Guid id, RefuserDeploiementDto? dto, CancellationToken ct = default)
    {
        dto ??= new RefuserDeploiementDto(null);
        await refusValidateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        ExecutionDeploiement? execution = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            _ = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            execution = await deploiements.ObtenirAsync(projetId, id, c) ?? throw new IntrouvableException("Déploiement introuvable.");
            service.Refuser(execution, dto.Motif, visibles, horloge.Maintenant);
            await unite.CommitAsync(c);
        }, ct);

        return Vers(execution!, execution!.Environnement, execution.DeployePar);
    }

    private async Task<DeploiementDto> LancerAsync(Guid projetId, Guid environnementId, string? version, CancellationToken ct)
    {
        var visibles = await perimetre.ObtenirAsync(ct);
        ExecutionDeploiement? execution = null;
        Projet? projet = null;
        Environnement? environnement = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            // Verrou du projet : un seul déploiement en cours par environnement, même sous concurrence.
            projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            environnement = await environnements.ObtenirAsync(projetId, environnementId, c) ?? throw new IntrouvableException("Environnement introuvable.");
            var cible = version ?? (await service.ResoudreRollbackAsync(environnement, c)).Version;
            execution = await service.PreparerAsync(projet, environnement, cible, visibles, horloge.Maintenant, version is null, c);
            await unite.CommitAsync(c);
        }, ct);

        // PROD : en attente d'approbation, GitLab n'est appelé qu'à l'approbation.
        return execution!.Statut == StatutDeploiement.EnCours
            ? await DeclencherEnregistrerAsync(projet!, execution, environnement!, visibles, ct)
            : Vers(execution, environnement!, null);
    }

    private async Task<DeploiementDto> DeclencherEnregistrerAsync(Projet projet, ExecutionDeploiement execution, Environnement environnement, Perimetre visibles, CancellationToken ct)
    {
        try
        {
            await service.DeclencherAsync(projet, execution, environnement, visibles, horloge.Maintenant, ct);
        }
        catch (GitlabException)
        {
            await unite.CommitAsync(ct);
            throw;
        }

        await unite.CommitAsync(ct);
        return Vers(execution, environnement, execution.DeployePar);
    }

    public async Task<PageDto<DeploiementDto>> ListerAsync(Guid projetId, Guid? environnementId, PageRequete page, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        var resultat = await deploiements.ListerAsync(projetId, environnementId, page, ct);
        return new PageDto<DeploiementDto>([.. resultat.Elements.Select(e => Vers(e, e.Environnement, e.DeployePar))], resultat.Total, resultat.Page, resultat.Taille);
    }

    public async Task<DeploiementDto> ObtenirAsync(Guid projetId, Guid id, CancellationToken ct = default)
    {
        await ExigerVisibleAsync(projetId, ct);
        var e = await deploiements.ObtenirAsync(projetId, id, ct) ?? throw new IntrouvableException("Déploiement introuvable.");
        return Vers(e, e.Environnement, e.DeployePar);
    }

    private async Task ExigerVisibleAsync(Guid projetId, CancellationToken ct)
    {
        if (!await projets.EstVisibleAsync(projetId, await perimetre.ObtenirAsync(ct), ct))
        {
            throw new IntrouvableException("Projet introuvable.");
        }
    }

    private static DeploiementDto Vers(ExecutionDeploiement execution, Environnement environnement, Agent? agent)
    {
        execution.Environnement ??= environnement;
        return DeploiementMapper.VersDto(execution) with { DeployeParLibelle = agent is null ? null : $"{agent.Prenom} {agent.Nom}" };
    }
}
