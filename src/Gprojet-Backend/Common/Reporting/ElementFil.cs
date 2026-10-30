namespace Gprojet.Backend.Common.Reporting;

/// <summary>Un niveau du fil d'Ariane du reporting : entité traversée entre la racine du périmètre et l'entité affichée.</summary>
public sealed record ElementFil(Guid EntiteId, string Libelle);
