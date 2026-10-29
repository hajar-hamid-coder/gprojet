using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Repositories.Planification;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Services.Planification;

public sealed class WorkflowService(IWorkflowRepository workflows, IProjetRepository projets, IHorloge horloge) : IWorkflowService
{
    public IReadOnlyList<string> Anomalies(Workflow workflow) => Anomalies(workflow.StatutWorkflows);

    private static List<string> Anomalies(IEnumerable<StatutWorkflow> statuts)
    {
        var liste = statuts.ToList();
        var anomalies = new List<string>();
        if (liste.Count(s => s.EstInitial) != 1)
        {
            anomalies.Add("Le workflow doit avoir exactement un statut initial.");
        }

        if (!liste.Any(s => s.Categorie == CategorieStatut.Termine))
        {
            anomalies.Add("Le workflow doit avoir au moins un statut de catégorie TERMINE.");
        }

        return anomalies;
    }

    public async Task<Workflow> CreerAsync(string code, string libelle, TypeElementWorkflow type, CancellationToken ct = default)
    {
        if (await workflows.CodeExisteAsync(code, ct))
        {
            throw new ConflitException("Ce code de workflow est déjà utilisé.");
        }

        var workflow = new Workflow { Code = code, Libelle = libelle, TypeElement = type };
        workflows.Ajouter(workflow);
        return workflow;
    }

    public async Task ModifierAsync(Workflow workflow, string libelle, bool estDefaut, CancellationToken ct = default)
    {
        if (estDefaut && !workflow.EstDefaut)
        {
            ExigerValide(workflow.StatutWorkflows, "Un workflow invalide ne peut pas être le workflow par défaut");
            var actuel = await workflows.GetDefautAsync(workflow.TypeElement, ct);
            if (actuel is not null && actuel.Id != workflow.Id)
            {
                throw new ConflitException("Un autre workflow est déjà le workflow par défaut de ce type d'élément.");
            }
        }

        workflow.Libelle = libelle;
        workflow.EstDefaut = estDefaut;
    }

    public async Task SupprimerAsync(Workflow workflow, CancellationToken ct = default)
    {
        if (workflow.EstDefaut)
        {
            throw new ConflitException("Le workflow par défaut ne peut pas être supprimé.");
        }

        if (await workflows.EstUtiliseAsync(workflow.Id, ct))
        {
            throw new ConflitException("Ce workflow est utilisé par des types de ticket, des tâches ou des tickets.");
        }

        foreach (var t in workflow.Transitions.ToList())
        {
            workflows.SupprimerTransition(t);
        }

        foreach (var s in workflow.StatutWorkflows.ToList())
        {
            workflows.SupprimerStatut(s);
        }

        workflows.Supprimer(workflow);
    }

    public StatutWorkflow AjouterStatut(Workflow workflow, StatutWorkflow statut)
    {
        if (workflow.StatutWorkflows.Any(s => s.Code == statut.Code))
        {
            throw new ConflitException("Ce code de statut est déjà utilisé dans le workflow.");
        }

        ExigerInitialUnique(workflow, statut, statut.EstInitial);
        statut.WorkflowId = workflow.Id;
        workflows.AjouterStatut(statut);
        return statut;
    }

    public void ModifierStatut(Workflow workflow, StatutWorkflow statut, string libelle, CategorieStatut categorie, string? couleur, short ordre, bool estInitial)
    {
        ExigerInitialUnique(workflow, statut, estInitial);
        if (Anomalies(workflow).Count == 0)
        {
            var apres = workflow.StatutWorkflows.Select(s => s.Id == statut.Id ? new StatutWorkflow { Id = s.Id, Categorie = categorie, EstInitial = estInitial } : s);
            ExigerValide(apres, "Cette modification rendrait le workflow invalide");
        }

        statut.Libelle = libelle;
        statut.Categorie = categorie;
        statut.Couleur = couleur;
        statut.Ordre = ordre;
        statut.EstInitial = estInitial;
    }

    public async Task SupprimerStatutAsync(Workflow workflow, StatutWorkflow statut, CancellationToken ct = default)
    {
        if (await workflows.StatutEstUtiliseAsync(statut.Id, ct))
        {
            throw new ConflitException("Ce statut est porté par des tâches ou des tickets.");
        }

        if (Anomalies(workflow).Count == 0)
        {
            ExigerValide(workflow.StatutWorkflows.Where(s => s.Id != statut.Id), "Cette suppression rendrait le workflow invalide");
        }

        foreach (var t in workflow.Transitions.Where(t => t.StatutDepuisId == statut.Id || t.StatutVersId == statut.Id).ToList())
        {
            workflows.SupprimerTransition(t);
        }

        workflows.SupprimerStatut(statut);
    }

    public Transition AjouterTransition(Workflow workflow, Guid depuisId, Guid versId, string? libelle, IReadOnlyList<string> roles)
    {
        if (depuisId == versId)
        {
            throw new RequeteInvalideException("Une transition relie deux statuts différents.");
        }

        if (!workflow.StatutWorkflows.Any(s => s.Id == depuisId) || !workflow.StatutWorkflows.Any(s => s.Id == versId))
        {
            throw new RequeteInvalideException("Les deux statuts doivent appartenir au workflow.");
        }

        if (workflow.Transitions.Any(t => t.StatutDepuisId == depuisId && t.StatutVersId == versId))
        {
            throw new ConflitException("Cette transition existe déjà.");
        }

        var transition = new Transition { WorkflowId = workflow.Id, StatutDepuisId = depuisId, StatutVersId = versId, Libelle = libelle, RolesAutorises = [.. roles.Distinct()] };
        workflows.AjouterTransition(transition);
        return transition;
    }

    public void SupprimerTransition(Transition transition) => workflows.SupprimerTransition(transition);

    public async Task<DecisionTransition> PeutTransiterAsync(Guid projetId, Guid statutActuelId, Guid statutVersId, Guid agentId, CancellationToken ct = default)
    {
        var actuel = await workflows.GetStatutAsync(statutActuelId, ct);
        var workflow = actuel is null ? null : await workflows.GetDetailAsync(actuel.WorkflowId, ct);
        if (workflow is null)
        {
            return DecisionTransition.Non("Statut actuel inconnu.");
        }

        if (Anomalies(workflow).Count > 0)
        {
            return DecisionTransition.Non("Le workflow est invalide.");
        }

        var transition = workflow.Transitions.FirstOrDefault(t => t.StatutDepuisId == statutActuelId && t.StatutVersId == statutVersId);
        if (transition is null)
        {
            return DecisionTransition.Non("Transition non déclarée dans le workflow.");
        }

        if (transition.RolesAutorises.Count == 0)
        {
            return DecisionTransition.Oui;
        }

        var jour = horloge.Aujourdhui;
        var membre = (await projets.ListerMembresAsync(projetId, ct)).FirstOrDefault(m => m.AgentId == agentId && m.EstActifLe(jour));
        return membre is not null && transition.RolesAutorises.Contains(ValeurEnumSql.VersSql(membre.RoleProjet))
            ? DecisionTransition.Oui
            : DecisionTransition.Non("Transition réservée à d'autres rôles du projet.");
    }

    public async Task<IReadOnlyList<Transition>> ListerTransitionsAutoriseesAsync(Guid projetId, Guid agentId, TypeElementWorkflow type, CancellationToken ct = default)
    {
        var jour = horloge.Aujourdhui;
        var role = (await projets.ListerMembresAsync(projetId, ct)).FirstOrDefault(m => m.AgentId == agentId && m.EstActifLe(jour)) is { } m
            ? ValeurEnumSql.VersSql(m.RoleProjet)
            : null;
        return [.. (await workflows.ListerAsync(ct)).Where(w => w.TypeElement == type && Anomalies(w).Count == 0)
            .SelectMany(w => w.Transitions).Where(t => t.RolesAutorises.Count == 0 || (role is not null && t.RolesAutorises.Contains(role)))
            .OrderBy(t => t.Id)];
    }

    private static void ExigerValide(IEnumerable<StatutWorkflow> statuts, string debut)
    {
        var anomalies = Anomalies(statuts);
        if (anomalies.Count > 0)
        {
            throw new RegleMetierException($"{debut} : {string.Join(' ', anomalies)}");
        }
    }

    private static void ExigerInitialUnique(Workflow workflow, StatutWorkflow statut, bool estInitial)
    {
        if (estInitial && workflow.StatutWorkflows.Any(s => s.EstInitial && s.Id != statut.Id))
        {
            throw new ConflitException("Le workflow a déjà un statut initial : retirez-lui d'abord ce rôle.");
        }
    }
}
