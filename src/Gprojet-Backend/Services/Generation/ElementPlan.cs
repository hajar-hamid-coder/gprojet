namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Un fichier du plan de régénération : statut, fichier généré (null pour <see cref="StatutRegeneration.SupprimeDuModele"/> et
/// <see cref="StatutRegeneration.Manuel"/>), empreintes vues sur le disque et dans le manifeste, et diff unifié une fois prévisualisé.
/// </summary>
public sealed record ElementPlan(string Chemin, StatutRegeneration Statut, FichierGenere? Fichier, string? EmpreinteDisque, string? EmpreinteManifeste)
{
    public string? Diff { get; init; }
}
