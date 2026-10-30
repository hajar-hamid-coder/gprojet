namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Codes stables des défauts de cohérence d'un modèle (contrat avec le front et le générateur : ne jamais renommer).</summary>
public static class CodesDefautCoherence
{
    public const string EntiteSansIdentifiant = "COH_ENTITE_SANS_IDENTIFIANT";
    public const string AssociationIncomplete = "COH_ASSOCIATION_INCOMPLETE";
    public const string Cardinalite = "COH_CARDINALITE";
    public const string HeritageCyclique = "COH_HERITAGE_CYCLIQUE";
    public const string ConflitTable = "COH_CONFLIT_TABLE";
    public const string ConflitColonne = "COH_CONFLIT_COLONNE";
    public const string LibelleAbsent = "COH_LIBELLE_ABSENT";
    public const string EnumerationVide = "COH_ENUMERATION_VIDE";
}
