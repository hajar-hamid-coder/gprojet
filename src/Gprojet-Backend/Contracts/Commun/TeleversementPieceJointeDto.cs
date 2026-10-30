namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Métadonnées d'un téléversement (le contenu voyage dans le flux multipart).</summary>
public sealed record TeleversementPieceJointeDto(TypeDeCibleCommentaire TypeCible, Guid CibleId, string NomFichier);
