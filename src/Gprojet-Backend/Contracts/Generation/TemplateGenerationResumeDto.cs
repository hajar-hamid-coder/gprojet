namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Template effectif dans la liste : sans contenu. <see cref="Embarque"/> : un template par défaut de même nom existe (surcharge restaurable).</summary>
public sealed record TemplateGenerationResumeDto(
    string Nom,
    CoucheTemplateDto Couche,
    PorteeTemplateDto Portee,
    string CheminSortie,
    OrigineTemplateDto Origine,
    bool Embarque,
    int NumeroVersion,
    uint Version);
