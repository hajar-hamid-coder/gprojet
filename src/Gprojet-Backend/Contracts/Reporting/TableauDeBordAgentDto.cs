namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Tableau de bord de l'agent : ses tâches (la première est la prochaine), ses tickets, son temps de la semaine et ses échéances.</summary>
public sealed record TableauDeBordAgentDto(
    DateOnly Date,
    TempsSemaineDto Temps,
    IReadOnlyList<MaTacheDto> Taches,
    IReadOnlyList<MonTicketDto> Tickets,
    IReadOnlyList<EcheanceAgentDto> Echeances);
