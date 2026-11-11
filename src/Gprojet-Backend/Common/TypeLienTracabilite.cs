namespace Gprojet.Backend.Common;

/// <summary>Nature d'un maillon de la matrice de traçabilité. <see cref="MergeRequest"/> se déduit des tickets liés (commentaires <c>[gitlab:…]</c>), sans table.</summary>
public enum TypeLienTracabilite
{
    Ecran,
    Entite,
    Ticket,
    RegleGestion,
    MergeRequest,
}
