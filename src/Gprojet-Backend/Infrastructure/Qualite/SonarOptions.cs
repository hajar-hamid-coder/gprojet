namespace Gprojet.Backend.Infrastructure.Qualite;

/// <summary>Section « Sonar » (H-012) : URL vide = intégration désactivée ; le jeton vient de la configuration sécurisée, jamais du dépôt.</summary>
public sealed class SonarOptions
{
    public string Url { get; set; } = "";

    public string Jeton { get; set; } = "";
}
