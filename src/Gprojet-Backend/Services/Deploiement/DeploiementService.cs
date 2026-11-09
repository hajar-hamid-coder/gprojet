using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Deploiement;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Gitlab;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Deploiement;

public sealed class DeploiementService(
    IDeploiementRepository deploiements,
    IDepotGitlabRepository depots,
    IClientGitlab gitlab,
    IReleaseGitlabService releases,
    ISuiviProjetService suivi) : IDeploiementService
{
    public async Task<ExecutionDeploiement> PreparerAsync(Projet projet, Environnement environnement, string version, Perimetre perimetre, DateTimeOffset maintenant, bool estRollback = false, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, perimetre.AgentId, perimetre.Date, ct);
        if (!NomTag.EstValide(version))
        {
            throw new RequeteInvalideException("Nom de version invalide.");
        }

        if (environnement.TypeEnvironnement == TypeEnvironnement.Prod && perimetre.Role == RoleHierarchique.Agent)
        {
            throw new AccesRefuseException("Le déploiement en production est réservé aux chefs (service, division, direction).");
        }

        if (!gitlab.EstConfigure)
        {
            throw new RegleMetierException("GitLab n'est pas configuré.");
        }

        if ((await depots.ListerAsync(projet.Id, ct)).Count == 0)
        {
            throw new RegleMetierException("Aucun dépôt GitLab n'est lié à ce projet.");
        }

        // Le cas d'usage tient le verrou du projet : deux demandes simultanées ne passent pas ce contrôle ensemble.
        var prod = environnement.TypeEnvironnement == TypeEnvironnement.Prod;
        if (await deploiements.ExisteEnCoursAsync(environnement.Id, ct) || (prod && await deploiements.ExisteEnAttenteAsync(environnement.Id, ct)))
        {
            throw new ConflitException("Un déploiement est déjà en cours ou en attente d'approbation sur cet environnement.");
        }

        var execution = new ExecutionDeploiement
        {
            EnvironnementId = environnement.Id,
            Version = version,
            // PROD : PLANIFIE tant qu'un tiers hiérarchique n'a pas approuvé ; aucun appel GitLab avant.
            Statut = prod ? StatutDeploiement.Planifie : StatutDeploiement.EnCours,
            EstRollback = estRollback,
            DebutLe = maintenant,
            DeployeParId = perimetre.AgentId,
        };
        deploiements.Ajouter(execution);
        return execution;
    }

    public async Task<ExecutionDeploiement> ResoudreRollbackAsync(Environnement environnement, CancellationToken ct = default)
    {
        var actuelle = await deploiements.DerniereReussieAsync(environnement.Id, ct);
        var cible = actuelle is null ? null : await deploiements.PrecedenteReussieAsync(environnement.Id, actuelle.Version, ct);
        return cible ?? throw new RegleMetierException("Aucune version précédente réussie sur cet environnement : rollback impossible.");
    }

    public async Task ApprouverAsync(ExecutionDeploiement execution, Perimetre perimetre, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        ExigerApprobateur(execution, perimetre);
        if (!gitlab.EstConfigure)
        {
            throw new RegleMetierException("GitLab n'est pas configuré.");
        }

        if (await deploiements.ExisteEnCoursAsync(execution.EnvironnementId, ct))
        {
            throw new ConflitException("Un déploiement est déjà en cours sur cet environnement.");
        }

        execution.Statut = StatutDeploiement.EnCours;
        execution.ApprouveParId = perimetre.AgentId;
        execution.ApprouveLe = maintenant;
    }

    public void Refuser(ExecutionDeploiement execution, string? motif, Perimetre perimetre, DateTimeOffset maintenant)
    {
        ExigerApprobateur(execution, perimetre);
        execution.Statut = StatutDeploiement.Annule;
        execution.ApprouveParId = perimetre.AgentId;
        execution.ApprouveLe = maintenant;
        execution.FinLe = maintenant < execution.DebutLe ? execution.DebutLe : maintenant;
        execution.Commentaire = string.IsNullOrWhiteSpace(motif) ? "Déploiement refusé." : $"Déploiement refusé : {motif.Trim()}";
    }

    // Séparation des tâches : chef (service, division, direction) dont le périmètre contient le projet (déjà garanti par le verrou), jamais le demandeur.
    private static void ExigerApprobateur(ExecutionDeploiement execution, Perimetre perimetre)
    {
        if (perimetre.Role == RoleHierarchique.Agent)
        {
            throw new AccesRefuseException("L'approbation d'un déploiement est réservée aux chefs (service, division, direction).");
        }

        if (execution.DeployeParId == perimetre.AgentId)
        {
            throw new AccesRefuseException("Vous ne pouvez pas approuver ou refuser votre propre demande de déploiement.");
        }

        if (execution.Statut != StatutDeploiement.Planifie)
        {
            throw new ConflitException("Ce déploiement n'est pas en attente d'approbation.");
        }
    }

    public async Task DeclencherAsync(Projet projet, ExecutionDeploiement execution, Environnement environnement, Perimetre perimetre, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        try
        {
            var depot = (await depots.ListerAsync(projet.Id, ct)).OrderBy(d => d.TypeDepot).First();
            var precedente = await deploiements.DerniereReussieAsync(environnement.Id, ct);
            if (!execution.EstRollback && precedente is not null && precedente.Version != execution.Version)
            {
                var notes = await releases.NotesAsync(projet, execution.Version, precedente.Version, perimetre, ct);
                execution.TicketsInclus = notes.Tickets.Count == 0 ? null : string.Join(',', notes.Tickets);
            }

            var pipeline = await gitlab.CreerPipelineAsync(depot.DepotGitlabId, execution.Version, new Dictionary<string, string>
            {
                ["DEPLOY_ENV"] = environnement.TypeEnvironnement.ToString().ToLowerInvariant(),
                ["DEPLOY_VERSION"] = execution.Version,
            }, ct);
            execution.PipelineId = pipeline.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            execution.PipelineUrl = pipeline.WebUrl.Length > 500 ? pipeline.WebUrl[..500] : pipeline.WebUrl;
        }
        catch (GitlabException e)
        {
            execution.Statut = StatutDeploiement.Echec;
            execution.FinLe = maintenant;
            execution.Commentaire = e.Message;
            throw;
        }
    }

    public async Task<bool> AppliquerPipelineAsync(string pipelineId, string statutGitlab, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        var execution = await deploiements.ObtenirParPipelineAsync(pipelineId, ct);
        if (execution is not { Statut: StatutDeploiement.EnCours })
        {
            return false;
        }

        (execution.Statut, execution.Commentaire) = statutGitlab switch
        {
            "success" => (StatutDeploiement.Reussi, execution.Commentaire),
            "failed" => (StatutDeploiement.Echec, "Le pipeline GitLab a échoué."),
            "canceled" => (StatutDeploiement.Annule, "Le pipeline GitLab a été annulé."),
            _ => (execution.Statut, execution.Commentaire),
        };
        if (execution.Statut == StatutDeploiement.EnCours)
        {
            return false;
        }

        execution.FinLe = maintenant < execution.DebutLe ? execution.DebutLe : maintenant;
        return true;
    }
}
