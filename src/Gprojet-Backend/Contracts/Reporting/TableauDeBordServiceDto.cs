namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Tableau de bord du chef de service : projets actifs du service, charge par agent (jours-homme) et listes d'action.</summary>
public sealed record TableauDeBordServiceDto(
    DateOnly Date,
    IReadOnlyList<ProjetEnRetardDto> Projets,
    IReadOnlyList<EquipeAConstituerDto> Equipes,
    IReadOnlyList<ChargeAgentDto> Charges,
    IReadOnlyList<FeuilleAValiderDto> Feuilles,
    IReadOnlyList<TacheASurveillerDto> Taches,
    IReadOnlyList<TicketEnRetardDto> Tickets);
