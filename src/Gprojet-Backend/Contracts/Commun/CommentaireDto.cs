namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Commentaire d'un fil ; Profondeur : 0 = racine, 1 = réponse, etc. (liste restituée dans l'ordre de lecture du fil).</summary>
public sealed record CommentaireDto(
    Guid Id,
    TypeDeCibleCommentaire TypeCible,
    Guid CibleId,
    Guid? ParentId,
    Guid AuteurId,
    string AuteurLibelle,
    string Contenu,
    bool EstModifie,
    int Profondeur,
    DateTimeOffset CreeLe,
    DateTimeOffset? ModifieLe);
