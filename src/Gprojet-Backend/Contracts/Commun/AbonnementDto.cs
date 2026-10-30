namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Un élément suivi par l'agent courant.</summary>
public sealed record AbonnementDto(TypeDeCibleCommentaire TypeCible, Guid CibleId, DateTimeOffset CreeLe);
