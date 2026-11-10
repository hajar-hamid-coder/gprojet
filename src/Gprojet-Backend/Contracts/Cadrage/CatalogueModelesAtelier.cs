namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>
/// Catalogue immuable des modèles d'ateliers (définitions statiques, partagées avec le front). Une session « libre » (ou carte d'empathie) n'a pas de modèle :
/// ses groupes restent libres. Pour un modèle, le groupe d'un post-it est l'un des codes de ses colonnes (ou aucun).
/// </summary>
public static class CatalogueModelesAtelier
{
    private static ColonneModeleAtelier C(string code, string libelle) => new(code, libelle);

    public static IReadOnlyList<ModeleAtelier> Modeles { get; } =
    [
        new(TypeDAtelier.Swot, [C("FORCES", "Forces"), C("FAIBLESSES", "Faiblesses"), C("OPPORTUNITES", "Opportunités"), C("MENACES", "Menaces")]),
        new(TypeDAtelier.CinqPourquoi, [C("POURQUOI_1", "Pourquoi 1"), C("POURQUOI_2", "Pourquoi 2"), C("POURQUOI_3", "Pourquoi 3"), C("POURQUOI_4", "Pourquoi 4"), C("POURQUOI_5", "Pourquoi 5"), C("CAUSE_RACINE", "Cause racine")]),
        new(TypeDAtelier.Persona, [C("PROFIL", "Profil"), C("OBJECTIFS", "Objectifs"), C("FRUSTRATIONS", "Frustrations"), C("BESOINS", "Besoins"), C("SCENARIO", "Scénario")]),
        new(TypeDAtelier.LeanCanvas, [C("PROBLEME", "Problème"), C("SEGMENTS_CLIENTS", "Segments de clientèle"), C("PROPOSITION_VALEUR", "Proposition de valeur unique"), C("SOLUTION", "Solution"), C("CANAUX", "Canaux"), C("FLUX_REVENUS", "Sources de revenus"), C("STRUCTURE_COUTS", "Structure de coûts"), C("INDICATEURS_CLES", "Indicateurs clés"), C("AVANTAGE_CONCURRENTIEL", "Avantage concurrentiel")]),
        new(TypeDAtelier.Moscow, [C("MUST", "Must"), C("SHOULD", "Should"), C("COULD", "Could"), C("WONT", "Won't")]),
        new(TypeDAtelier.PartiesPrenantes, [C("GERER_DE_PRES", "Pouvoir fort, intérêt fort : gérer de près"), C("SATISFAIRE", "Pouvoir fort, intérêt faible : satisfaire"), C("INFORMER", "Pouvoir faible, intérêt fort : informer"), C("SURVEILLER", "Pouvoir faible, intérêt faible : surveiller")]),
    ];

    /// <summary>Modèle du type, ou nul pour une session libre (aucune contrainte de groupe).</summary>
    public static ModeleAtelier? Pour(TypeDAtelier type) => Modeles.FirstOrDefault(m => m.Type == type);
}
