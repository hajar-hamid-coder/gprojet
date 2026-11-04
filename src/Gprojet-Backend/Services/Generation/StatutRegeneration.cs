namespace Gprojet.Backend.Services.Generation;

/// <summary>Sort d'un fichier lors d'une régénération (<see cref="PlanRegeneration"/>).</summary>
public enum StatutRegeneration
{
    /// <summary>Absent du disque : écrit.</summary>
    Nouveau,

    /// <summary>Le disque contient déjà le contenu généré : rien à écrire.</summary>
    Inchange,

    /// <summary>Non retouché à la main depuis la dernière génération, contenu généré différent : réécrit (diff).</summary>
    ModifieParGenerateur,

    /// <summary>Retouché à la main depuis la dernière génération (ou présent sans y avoir été écrit) : jamais écrasé sans confirmation.</summary>
    Conflit,

    /// <summary>Écrit par une génération précédente, plus produit par le modèle : proposé à la suppression, jamais supprimé sans confirmation.</summary>
    SupprimeDuModele,

    /// <summary>Fichier généré une seule fois (<see cref="FichierGenere.GenereUneSeuleFois"/>) déjà présent : jamais touché.</summary>
    IgnoreUneSeuleFois,

    /// <summary>Fichier du dossier que le générateur ne produit pas et n'a jamais écrit : jamais touché.</summary>
    Manuel,
}
