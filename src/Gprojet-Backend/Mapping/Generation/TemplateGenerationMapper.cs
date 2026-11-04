using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Generation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Generation;

/// <summary>Templates effectifs et surcharges de projet vers DTO.</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class TemplateGenerationMapper
{
    public static TemplateGenerationResumeDto VersResume(TemplateEffectif t) =>
        new(t.Definition.Nom, VersDto(t.Definition.Couche), VersDto(t.Definition.Portee), t.Definition.CheminSortie, VersDto(t.Definition.Origine),
            t.Embarque, t.Version, t.Jeton);

    public static TemplateGenerationDto VersDto(TemplateEffectif t) =>
        new(t.Definition.Nom, VersDto(t.Definition.Couche), VersDto(t.Definition.Portee), t.Definition.CheminSortie, t.Definition.Contenu,
            VersDto(t.Definition.Origine), t.Embarque, t.Version, t.Jeton);

    /// <summary>Surcharge qui vient d'être enregistrée : toujours d'origine PROJET.</summary>
    public static TemplateGenerationDto VersDto(TemplateGeneration t, bool embarque) =>
        new(t.Nom, VersDto(t.Couche), VersDto(t.Portee), t.CheminSortie, t.Contenu, OrigineTemplateDto.Projet, embarque, t.Version, t.VersionLigne);

    public static partial CoucheTemplateDto VersDto(CoucheTemplate couche);

    public static partial PorteeTemplateDto VersDto(PorteeTemplate portee);

    public static partial OrigineTemplateDto VersDto(OrigineTemplate origine);
}
