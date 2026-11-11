namespace Gprojet.Backend.Common;

/// <summary>Trous détectés dans la matrice de traçabilité (ordre = ordre d'affichage).</summary>
public enum TypeTrouTracabilite
{
    ExigenceSansEcran,
    ExigenceSansEntite,
    ExigenceSansTicket,
    /// <summary>Jamais émis tant que les cas de test ne sont pas modélisés (recette, P15).</summary>
    ExigenceSansTest,
    EcranSansExigence,
    EntiteSansExigence,
}
