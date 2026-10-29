using Gprojet.Backend.Contracts.Planification;

namespace Gprojet.Front.Models.Planification;

/// <summary>
/// Plan d'un projet vu par l'utilisateur : phases, tâches, tickets, statuts de workflow et transitions de ticket qui lui sont permises.
/// La règle d'un déplacement (<see cref="PeutTransiter"/>) vient des transitions autorisées par le serveur, qui reste l'autorité.
/// </summary>
public sealed class PlanProjet
{
    private readonly Dictionary<Guid, StatutWorkflowDto> _statuts;
    private readonly HashSet<(Guid, Guid)> _transitions;
    private readonly IReadOnlyList<WorkflowDto> _workflows;

    public PlanProjet(
        IReadOnlyList<PhaseDto> phases,
        IReadOnlyList<TacheDto> taches,
        IReadOnlyList<TicketDto> tickets,
        IReadOnlyList<WorkflowDto> workflows,
        IReadOnlyList<TransitionAutoriseeDto> transitions)
    {
        Phases = [.. phases.OrderBy(p => p.Ordre)];
        Taches = taches;
        Tickets = tickets;
        _workflows = workflows;
        Transitions = transitions;
        _statuts = workflows.SelectMany(w => w.Statuts).ToDictionary(s => s.Id);
        _transitions = [.. transitions.Select(t => (t.StatutDepuisId, t.StatutVersId))];
    }

    public IReadOnlyList<PhaseDto> Phases { get; }

    public IReadOnlyList<TacheDto> Taches { get; }

    public IReadOnlyList<TicketDto> Tickets { get; }

    public IReadOnlyList<TransitionAutoriseeDto> Transitions { get; }

    public StatutWorkflowDto? Statut(Guid id) => _statuts.GetValueOrDefault(id);

    public TacheDto? Tache(Guid id) => Taches.FirstOrDefault(t => t.Id == id);

    public IReadOnlyList<TacheDto> TachesDe(Guid phaseId) => [.. Taches.Where(t => t.PhaseId == phaseId).OrderBy(t => t.Ordre)];

    public IReadOnlyList<TicketDto> TicketsDe(Guid tacheId) => [.. Tickets.Where(t => t.TacheId == tacheId).OrderBy(t => t.Rang)];

    public bool PeutTransiter(Guid depuisId, Guid versId) => _transitions.Contains((depuisId, versId));

    /// <summary>Statuts vers lesquels un ticket au statut donné peut passer (alternative clavier au glisser-déposer).</summary>
    public IReadOnlyList<StatutWorkflowDto> VersPermis(Guid depuisId) =>
        [.. Transitions.Where(t => t.StatutDepuisId == depuisId).Select(t => Statut(t.StatutVersId)).OfType<StatutWorkflowDto>().DistinctBy(s => s.Id).OrderBy(s => s.Ordre)];

    /// <summary>Colonnes du Kanban : statuts des workflows portés par les tickets (à défaut, le workflow de ticket par défaut), dans l'ordre du workflow.</summary>
    public IReadOnlyList<StatutWorkflowDto> Colonnes()
    {
        var utilises = Tickets.Select(t => t.StatutId).ToHashSet();
        var workflows = _workflows.Where(w => w.Statuts.Any(s => utilises.Contains(s.Id))).ToList();
        if (workflows.Count == 0 && _workflows.FirstOrDefault(w => w.TypeElement == TypeDElement.Ticket && w.EstDefaut) is { } defaut)
        {
            workflows.Add(defaut);
        }

        return [.. workflows.OrderBy(w => w.Code, StringComparer.Ordinal).SelectMany(w => w.Statuts.OrderBy(s => s.Ordre))];
    }

    /// <summary>Nouveau plan où le ticket est remplacé par sa version à jour.</summary>
    public PlanProjet AvecTicket(TicketDto ticket) =>
        new(Phases, Taches, [.. Tickets.Select(t => t.Id == ticket.Id ? ticket : t)], _workflows, Transitions);

    /// <summary>Classe de badge de la charte pour la catégorie d'un statut ; le libellé reste porté par le texte.</summary>
    public static string ClasseBadge(CategorieDeStatut c) => c switch
    {
        CategorieDeStatut.EnCours => "en-cours",
        CategorieDeStatut.Termine => "termine",
        _ => "a-faire",
    };
}
