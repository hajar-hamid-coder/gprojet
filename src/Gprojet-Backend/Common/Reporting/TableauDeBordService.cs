namespace Gprojet.Backend.Common.Reporting;

/// <summary>Indicateurs du chef de service sur son périmètre à <paramref name="Date"/> (charges en heures, converties par <paramref name="HeuresParJour"/>).</summary>
public sealed record TableauDeBordService(
    DateOnly Date,
    decimal HeuresParJour,
    IReadOnlyList<ProjetReporting> Projets,
    IReadOnlyList<EquipeAConstituer> Equipes,
    IReadOnlyList<ChargeAgent> Charges,
    IReadOnlyList<FeuilleEnAttente> Feuilles,
    IReadOnlyList<TacheASurveiller> Taches,
    IReadOnlyList<TicketEnRetard> Tickets);
