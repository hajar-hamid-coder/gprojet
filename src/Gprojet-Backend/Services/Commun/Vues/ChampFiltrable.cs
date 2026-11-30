namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>
/// Champ de la liste blanche. <paramref name="Propriete"/> est un chemin de propriétés de l'entité (<c>Statut.Code</c>), écrit en dur dans le catalogue :
/// jamais déduit de la saisie. <paramref name="TypeEnum"/> : énumération C# d'un champ <see cref="TypeChamp.Enum"/>.
/// </summary>
public sealed record ChampFiltrable(string Nom, string Propriete, TypeChamp Type, Type? TypeEnum = null);
