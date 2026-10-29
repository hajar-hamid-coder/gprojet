using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class OrdonnancementService(
    IDependanceTacheRepository dependances,
    ITacheRepository taches,
    ITicketRepository tickets,
    IWorkflowRepository workflows,
    IWorkflowService workflowService,
    ISuiviProjetService suivi,
    IHorloge horloge) : IOrdonnancementService
{
    public async Task AjouterDependanceAsync(Projet projet, DependanceTache saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        await ControlerAsync(projet, saisie, null, ct);
        dependances.Ajouter(saisie);
    }

    public async Task ModifierDependanceAsync(Projet projet, DependanceTache existante, DependanceTache saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        await ControlerAsync(projet, saisie, existante.Id, ct);
        existante.PredecesseurId = saisie.PredecesseurId;
        existante.SuccesseurId = saisie.SuccesseurId;
        existante.TypeLien = saisie.TypeLien;
        existante.DelaiJ = saisie.DelaiJ;
    }

    public async Task SupprimerDependanceAsync(Projet projet, DependanceTache dependance, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        dependances.Supprimer(dependance);
    }

    public async Task DemarrerAsync(Projet projet, Tache tache, string? justification, Guid acteurId, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        var jour = horloge.DateDe(maintenant);
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var actuel = await workflows.GetStatutAsync(tache.StatutId, ct)
            ?? throw new RegleMetierException("Statut de la tâche inconnu.");
        if (actuel.Categorie != CategorieStatut.AFaire)
        {
            throw new RegleMetierException("La tâche est déjà démarrée.");
        }

        var workflow = (await workflows.GetDetailAsync(actuel.WorkflowId, ct))!;
        var cible = workflow.Transitions.Where(t => t.StatutDepuisId == actuel.Id)
            .Join(workflow.StatutWorkflows.Where(s => s.Categorie == CategorieStatut.EnCours), t => t.StatutVersId, s => s.Id, (_, s) => s)
            .OrderBy(s => s.Ordre).FirstOrDefault()
            ?? throw new RegleMetierException("Le workflow de la tâche ne prévoit aucune transition de démarrage.");
        var decision = await workflowService.PeutTransiterAsync(projet.Id, actuel.Id, cible.Id, acteurId, ct);
        if (!decision.Autorise)
        {
            throw new RegleMetierException(decision.Motif!);
        }

        var nonPrets = (await dependances.ListerPredecesseursAsync(tache.Id, ct)).Where(d => !EstSatisfaiteAuDemarrage(d)).ToList();
        if (nonPrets.Count > 0)
        {
            var liste = string.Join(", ", nonPrets.Select(d => $"{d.Predecesseur.CodeWbs} « {d.Predecesseur.Titre} »"));
            if (projet.ModeOrdonnancement == ModeOrdonnancement.Bloquant)
            {
                throw new RegleMetierException($"Démarrage refusé (mode bloquant) : prédécesseur(s) non prêt(s) : {liste}.");
            }

            if (string.IsNullOrWhiteSpace(justification))
            {
                throw new RequeteInvalideException($"Mode souple : une justification est obligatoire pour démarrer avant {liste}.");
            }

            foreach (var d in nonPrets)
            {
                dependances.AjouterDerogation(new DerogationOrdre
                {
                    TacheId = tache.Id,
                    PredecesseurId = d.PredecesseurId,
                    AgentId = acteurId,
                    Justification = justification.Trim(),
                    DateDerogation = maintenant,
                });
            }
        }

        tache.StatutId = cible.Id;
        tache.DateDebutReelle ??= jour;
    }

    public async Task TerminerAsync(Projet projet, Tache tache, Guid acteurId, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        var jour = horloge.DateDe(maintenant);
        await suivi.ExigerEcritureTachesAsync(projet, acteurId, jour, ct);
        var actuel = await workflows.GetStatutAsync(tache.StatutId, ct)
            ?? throw new RegleMetierException("Statut de la tâche inconnu.");
        if (actuel.Categorie == CategorieStatut.Termine)
        {
            throw new RegleMetierException("La tâche est déjà terminée.");
        }

        var bloquants = await tickets.ListerBloquantsOuvertsAsync(tache.Id, ct);
        if (bloquants.Count > 0)
        {
            throw new ConflitException($"Clôture refusée : ticket(s) bloquant(s) encore ouvert(s) : {string.Join(", ", bloquants.Select(t => $"{t.Numero} « {t.Titre} »"))}.");
        }

        var workflow = (await workflows.GetDetailAsync(actuel.WorkflowId, ct))!;
        var cible = workflow.Transitions.Where(t => t.StatutDepuisId == actuel.Id)
            .Join(workflow.StatutWorkflows.Where(s => s.Categorie == CategorieStatut.Termine), t => t.StatutVersId, s => s.Id, (_, s) => s)
            .OrderBy(s => s.Ordre).FirstOrDefault()
            ?? throw new RegleMetierException($"Le workflow de la tâche ne permet pas de la terminer depuis le statut « {actuel.Libelle} ».");
        var decision = await workflowService.PeutTransiterAsync(projet.Id, actuel.Id, cible.Id, acteurId, ct);
        if (!decision.Autorise)
        {
            throw new RegleMetierException(decision.Motif!);
        }

        tache.StatutId = cible.Id;
        tache.DateFinReelle = jour;
    }

    /// <summary>FD : prédécesseur terminé ; DD : prédécesseur démarré ; FF / DF portent sur la fin du successeur (contrôle à la clôture).</summary>
    internal static bool EstSatisfaiteAuDemarrage(DependanceTache d) => d.TypeLien switch
    {
        TypeLienDependance.FinDebut => d.Predecesseur.Statut.Categorie == CategorieStatut.Termine,
        TypeLienDependance.DebutDebut => d.Predecesseur.Statut.Categorie != CategorieStatut.AFaire,
        _ => true,
    };

    private async Task ControlerAsync(Projet projet, DependanceTache saisie, Guid? sauf, CancellationToken ct)
    {
        if (saisie.PredecesseurId == saisie.SuccesseurId)
        {
            throw new RequeteInvalideException("Une tâche ne peut pas dépendre d'elle-même.");
        }

        if (await dependances.ExisteAsync(saisie.PredecesseurId, saisie.SuccesseurId, sauf, ct))
        {
            throw new ConflitException("Ces deux tâches sont déjà liées dans ce sens.");
        }

        var arcs = (await dependances.ListerAsync(projet.Id, ct)).Where(d => d.Id != sauf).Select(d => (d.PredecesseurId, d.SuccesseurId));
        if (GrapheDependances.CycleCree(arcs, saisie.PredecesseurId, saisie.SuccesseurId) is { } cycle)
        {
            var codes = (await taches.ListerAsync(projet.Id, ct)).ToDictionary(t => t.Id, t => t.CodeWbs);
            throw new RegleMetierException($"Cette dépendance crée un cycle : {string.Join(" → ", cycle.Select(id => codes.GetValueOrDefault(id, "?")))}.");
        }
    }
}
