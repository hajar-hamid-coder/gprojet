namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Template effectif avec son contenu Scriban ; <see cref="Version"/> = jeton de concurrence de la surcharge du projet (0 tant qu'il n'y en a pas).</summary>
public sealed record TemplateGenerationDto(
    string Nom,
    CoucheTemplateDto Couche,
    PorteeTemplateDto Portee,
    string CheminSortie,
    string Contenu,
    OrigineTemplateDto Origine,
    bool Embarque,
    int NumeroVersion,
    uint Version);
