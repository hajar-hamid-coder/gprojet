namespace Gprojet.Backend.Common.Reporting;

/// <summary>
/// Indicateurs de l'agent sur ses seules tâches, tickets et saisies à <paramref name="Date"/>. Tâches et tickets sont déjà classés
/// (priorité décroissante) : la première tâche est sa prochaine tâche.
/// </summary>
public sealed record TableauDeBordAgent(
    DateOnly Date,
    decimal HeuresParJour,
    TempsSemaine Temps,
    IReadOnlyList<MaTache> Taches,
    IReadOnlyList<MonTicket> Tickets)
{
    /// <summary>Horizon des échéances à venir (les retards sont toujours listés).</summary>
    public const int HorizonEcheancesJours = 14;

    /// <summary>Échéances dépassées ou dans les <see cref="HorizonEcheancesJours"/> jours, de la plus proche à la plus lointaine.</summary>
    public IReadOnlyList<EcheanceAgent> Echeances =>
    [
        .. Taches.Where(t => t.DateFinPrevue is not null)
            .Select(t => new EcheanceAgent(false, t.TacheId, t.ProjetId, t.ProjetCode, t.CodeWbs, t.Titre, t.DateFinPrevue!.Value, t.DateFinPrevue.Value.DayNumber - Date.DayNumber))
            .Concat(Tickets.Where(t => t.DateEcheance is not null)
                .Select(t => new EcheanceAgent(true, t.TicketId, t.ProjetId, t.ProjetCode, t.Numero, t.Titre, t.DateEcheance!.Value, t.DateEcheance.Value.DayNumber - Date.DayNumber)))
            .Where(e => e.JoursRestants <= HorizonEcheancesJours)
            .OrderBy(e => e.Date).ThenBy(e => e.Reference, StringComparer.Ordinal),
    ];
}
