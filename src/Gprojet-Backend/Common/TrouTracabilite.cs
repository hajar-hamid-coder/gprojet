namespace Gprojet.Backend.Common;

/// <summary>Trou de traçabilité : type, objet concerné (exigence, écran ou entité), code et libellé de l'objet.</summary>
public sealed record TrouTracabilite(TypeTrouTracabilite Type, Guid ObjetId, string Code, string Libelle);
