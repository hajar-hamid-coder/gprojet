namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Défaut du rapport de cohérence d'un modèle. <see cref="Code"/> est stable (COH_ENTITE_SANS_IDENTIFIANT, COH_ASSOCIATION_INCOMPLETE,
/// COH_CARDINALITE, COH_HERITAGE_CYCLIQUE, COH_CONFLIT_TABLE, COH_CONFLIT_COLONNE, COH_LIBELLE_ABSENT, COH_ENUMERATION_VIDE) ;
/// <see cref="NomTechnique"/> nomme l'élément (une patte : <c>association.rôle</c> ou <c>association.entité</c>).
/// </summary>
public sealed record DefautCoherenceDto(
    string Code,
    GraviteDefautDto Gravite,
    TypeElementModeleDto TypeElement,
    Guid ElementId,
    string NomTechnique,
    string Message);
