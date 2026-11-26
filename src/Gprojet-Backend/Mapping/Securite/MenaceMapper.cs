using Gprojet.Backend.Contracts.Securite;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Services.Securite;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Securite;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class MenaceMapper
{
    public static MenaceDto VersDto(Menace menace) => Brut(menace) with
    {
        Score = AnalyseRisque.Score(menace.Probabilite, menace.Impact),
        Niveau = VersContrat(AnalyseRisque.Niveau(menace.Probabilite, menace.Impact)),
    };

    /// <summary>Entité porteuse de la saisie (ni identifiant ni numéro) ; <see cref="IMenaceService"/> y applique les règles.</summary>
    public static partial Menace VersEntite(SaisieMenaceDto dto);

    [MapperIgnoreTarget(nameof(MenaceDto.Score))]
    [MapperIgnoreTarget(nameof(MenaceDto.Niveau))]
    private static partial MenaceDto Brut(Menace menace);

    private static partial NiveauDeRisque? VersContrat(NiveauRisque? niveau);
}
