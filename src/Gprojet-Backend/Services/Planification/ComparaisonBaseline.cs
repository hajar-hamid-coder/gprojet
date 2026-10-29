namespace Gprojet.Backend.Services.Planification;

public sealed record ComparaisonBaseline(IReadOnlyList<LigneComparaison> Phases, IReadOnlyList<LigneComparaison> Taches);
