namespace Gprojet.Backend.Repositories.Planification;

/// <summary>Projection d'un ticket non supprimé pour la remontée d'avancement ; <paramref name="EstTermine"/> = statut de catégorie TERMINE.</summary>
public sealed record TicketAvancement(Guid TacheId, decimal? EstimationH, decimal? ResteAFaireH, bool EstTermine);
