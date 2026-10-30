namespace Gprojet.Backend.Common;

/// <summary>Section de configuration « PiecesJointes » (variables d'environnement PiecesJointes__*).</summary>
public sealed class PiecesJointesOptions
{
    private static readonly string[] ExtensionsParDefaut =
        [".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".odt", ".ods", ".txt", ".csv", ".png", ".jpg", ".jpeg", ".gif", ".zip", ".md"];

    /// <summary>Dossier de stockage, hors racine web ; défaut : dossier de données de l'utilisateur du processus.</summary>
    public string? Dossier { get; set; }

    /// <summary>Taille maximale d'un fichier en octets (défaut 25 Mo).</summary>
    public long TailleMaxOctets { get; set; } = 25L * 1024 * 1024;

    /// <summary>Liste blanche d'extensions (avec le point) ; null = liste par défaut. Évite la fusion avec un tableau par défaut lors du binding.</summary>
    public string[]? ExtensionsAutorisees { get; set; }

    public IReadOnlySet<string> Extensions =>
        (ExtensionsAutorisees ?? ExtensionsParDefaut).Select(e => e.Trim().ToLowerInvariant()).ToHashSet();

    public string DossierEffectif => string.IsNullOrWhiteSpace(Dossier)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gprojet", "pieces-jointes")
        : Dossier;
}
