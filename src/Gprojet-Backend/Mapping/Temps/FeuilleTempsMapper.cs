using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Temps;
using Gprojet.Backend.Entities.Temps;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Temps;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class FeuilleTempsMapper
{
    [MapProperty(nameof(SaisieTemps.VersionLigne), nameof(SaisieTempsDto.Version))]
    public static partial SaisieTempsDto VersDto(SaisieTemps saisie);

    [MapProperty(nameof(FeuilleTemps.SaisieTemps), nameof(FeuilleTempsDto.Saisies))]
    public static partial FeuilleTempsDto VersDto(FeuilleTemps feuille);

    public static partial FeuilleAValiderDto VersDto(FeuilleAValider feuille);

    public static partial LigneConsolidationTempsDto VersDto(LigneConsolidationTemps ligne);

    /// <summary>Feuille de la semaine pas encore créée : brouillon vide.</summary>
    public static FeuilleTempsDto Vide(DateOnly semaine) => new(null, semaine, StatutDeFeuilleTemps.Brouillon, null, []);
}
