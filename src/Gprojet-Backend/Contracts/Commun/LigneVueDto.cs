namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Ligne de résultat d'une vue ; <paramref name="Statut"/> et <paramref name="Priorite"/> sont les codes stockés (localisés par le front).</summary>
public sealed record LigneVueDto(Guid Id, Guid? ProjetId, string Reference, string Titre, string Statut, string? Priorite, DateOnly? Echeance);
