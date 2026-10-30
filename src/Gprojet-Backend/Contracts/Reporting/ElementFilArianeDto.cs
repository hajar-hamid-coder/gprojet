namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Niveau du fil d'Ariane (Direction, division, service) : l'entité et son libellé.</summary>
public sealed record ElementFilArianeDto(Guid EntiteId, string Libelle);
