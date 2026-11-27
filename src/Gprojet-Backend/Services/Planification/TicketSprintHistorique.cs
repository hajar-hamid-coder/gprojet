using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>
/// Vie d'un ticket dans un sprint, ce qu'il faut au suivi : ses points, le jour où il y est entré, sa catégorie de statut avant tout changement
/// et ses changements de catégorie datés (ordre chronologique).
/// </summary>
public sealed record TicketSprintHistorique(decimal Points, DateOnly AjouteLe, CategorieStatut CategorieInitiale, IReadOnlyList<ChangementCategorie> Changements);

/// <summary>Le ticket est passé à <see cref="Categorie"/> le <see cref="Jour"/> (jour civil du métier).</summary>
public sealed record ChangementCategorie(DateOnly Jour, CategorieStatut Categorie);
