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
    IValidator<DeclencherDeploiementDto> validateur)
{
    public async Task<DeploiementDto> DeclencherAsync(Guid projetId, DeclencherDeploiementDto dto, CancellationToken ct = default)
    {
        await validateur.ValidateAndThrowAsync(dto, ct);
        var visibles = await perimetre.ObtenirAsync(ct);
        ExecutionDeploiement? execution = null;
        Projet? projet = null;
        Environnement? environnement = null;
        await unite.ExecuterDansTransactionAsync(async c =>
        {
            // Verrou du projet : un seul déploiement en cours par environnement, même sous concurrence.
            projet = await projets.VerrouillerPourSuiviAsync(projetId, visibles, c) ?? throw new IntrouvableException("Projet introuvable.");
            environnement = await environnements.ObtenirAsync(projetId, dto.EnvironnementId, c) ?? throw new IntrouvableException("Environnement introuvable.");
            execution = await service.PreparerAsync(projet, environnement, dto.Version, visibles, horloge.Maintenant, c);
            await unite.CommitAsync(c);
        }, ct);

        try
        {
            await service.DeclencherAsync(projet!, execution!, environnement!, visibles, horloge.Maintenant, ct);
        }
        catch (GitlabException)
        {
            await unite.CommitAsync(ct);
            throw;
        }

        await unite.CommitAsync(ct);
        return Vers(execution!, environnement!, null);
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
