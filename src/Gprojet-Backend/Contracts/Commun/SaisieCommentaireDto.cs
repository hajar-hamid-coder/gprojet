namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Nouveau commentaire (réponse si ParentId est fourni) ; "@matricule" mentionne un membre du projet.</summary>
public sealed record SaisieCommentaireDto(TypeDeCibleCommentaire TypeCible, Guid CibleId, Guid? ParentId, string Contenu);
