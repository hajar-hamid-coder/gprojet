namespace Gprojet.Backend.Common;

/// <summary>Ligne de résultat d'une vue (projection de lecture) : <paramref name="Statut"/> et <paramref name="Priorite"/> sont les codes stockés.</summary>
public sealed record LigneVue(Guid Id, Guid? ProjetId, string Reference, string Titre, string Statut, string? Priorite, DateOnly? Echeance);
