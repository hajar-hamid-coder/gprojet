namespace Gprojet.Backend.Services.Wiki;

/// <summary>Modèles de pages fournis avec la plateforme (en code : pas de table, aucun modèle propre à un projet).</summary>
public static class CatalogueModelesWiki
{
    public static readonly IReadOnlyList<ModeleWiki> Tous =
    [
        new("COMPTE_RENDU", "Compte rendu de réunion", "Compte rendu du ...",
            "## Participants\n\n- \n\n## Ordre du jour\n\n1. \n\n## Décisions\n\n- \n\n## Actions\n\n| Action | Responsable | Échéance |\n|---|---|---|\n|  |  |  |\n"),
        new("DECISION", "Décision d'architecture", "Décision : ...",
            "## Contexte\n\n## Décision\n\n## Alternatives écartées\n\n## Conséquences\n"),
        new("PROCEDURE", "Procédure d'exploitation", "Procédure : ...",
            "## Objet\n\n## Prérequis\n\n## Étapes\n\n1. \n\n## Retour arrière\n"),
        new("SPECIFICATION", "Spécification fonctionnelle", "Spécification : ...",
            "## Besoin\n\n## Règles de gestion\n\n## Cas d'usage\n\n## Critères d'acceptation\n"),
    ];

    public static ModeleWiki? Trouver(string code) => Tous.FirstOrDefault(m => m.Code == code);
}
