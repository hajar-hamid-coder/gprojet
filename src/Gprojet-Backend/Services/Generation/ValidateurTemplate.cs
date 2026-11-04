namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Rendu d'essai d'un template candidat sur le modèle d'exemple, dans le bac à sable du moteur (mêmes limites que la génération) : les erreurs de
/// syntaxe ou d'exécution (avec ligne et colonne), de chemin de sortie, de taille et de collision sont celles d'une vraie génération. Les templates
/// restent une frontière de confiance : aucun autre chemin que le moteur ne les exécute.
/// </summary>
internal static class ValidateurTemplate
{
    public static IReadOnlyList<ErreurGeneration> Valider(DefinitionTemplate candidat, CorrespondancesTypes types) =>
        MoteurGeneration.Generer(ModeleExemple.Construire(), types, null, [candidat]).Erreurs;
}
