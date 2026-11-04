namespace Gprojet.Backend.Common;

/// <summary>
/// Section de configuration « Generation » (variables d'environnement Generation__*) : espace de travail où le générateur écrit le code de chaque
/// modèle, un sous-dossier par projet et par modèle (identifiants, jamais un nom saisi). Aucun chemin n'est fourni par un client HTTP.
/// </summary>
public sealed class GenerationOptions
{
    /// <summary>Racine de l'espace de travail ; défaut : dossier de données de l'utilisateur du processus.</summary>
    public string? EspaceTravail { get; set; }

    public string EspaceTravailEffectif => string.IsNullOrWhiteSpace(EspaceTravail)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Gprojet", "generation")
        : EspaceTravail;
}
