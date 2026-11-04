using System.Text.Json;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Generation;
using Gprojet.Backend.Entities.Modelisation;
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

    public static partial ErreurGenerationDto VersDto(ErreurGeneration erreur);

    private static partial StatutRegenerationDto VersDto(StatutRegeneration statut);

    public static ErreursGenerationDto VersDto(IEnumerable<ErreurGeneration> erreurs) => new([.. erreurs.Select(VersDto)]);

    /// <summary>La durée vient du rapport JSON enregistré (propriété <c>dureeMs</c>) ; un rapport absent ou illisible n'en donne pas.</summary>
    public static ExecutionGenerationDto VersDto(ExecutionGenerationResume e) =>
        new(e.Id, e.ModeleId, e.VersionModele, e.LanceurId, e.LanceurNom, e.DateExecution, VersDto(e.Statut), e.NbFichiers, Duree(e.Rapport));

    private static partial StatutExecutionDto VersDto(StatutExecution statut);

    private static long? Duree(string? rapport)
    {
        try
        {
            using var doc = JsonDocument.Parse(rapport ?? "null");
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("dureeMs", out var d) && d.TryGetInt64(out var ms) ? ms : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
