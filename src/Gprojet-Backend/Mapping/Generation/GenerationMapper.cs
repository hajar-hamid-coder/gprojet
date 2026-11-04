using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Services.Generation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Generation;

/// <summary>Plan et rapport de régénération vers leurs DTO (les empreintes et le contenu généré ne sortent pas).</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class GenerationMapper
{
    public static partial PrevisualisationRegenerationDto VersDto(PrevisualisationRegeneration previsualisation);

    public static partial RapportRegenerationDto VersDto(RapportRegeneration rapport);

    private static partial ElementRegenerationDto VersDto(ElementPlan element);

    private static partial ErreurGenerationDto VersDto(ErreurGeneration erreur);

    private static partial StatutRegenerationDto VersDto(StatutRegeneration statut);
}
