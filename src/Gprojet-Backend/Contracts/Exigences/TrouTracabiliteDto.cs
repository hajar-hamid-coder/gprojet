namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Trou de traçabilité : type, objet concerné (exigence, écran ou entité du modèle), son code et son libellé.</summary>
public sealed record TrouTracabiliteDto(TypeDeTrouTracabilite Type, Guid ObjetId, string Code, string Libelle);
