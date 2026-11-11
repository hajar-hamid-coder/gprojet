using Gprojet.Backend.Contracts.Conception;
using Gprojet.Backend.Entities.Conception;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Conception;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class EcranMapper
{
    [MapProperty("Champs.Count", nameof(EcranDto.NombreChamps))]
    [MapProperty("Actions.Count", nameof(EcranDto.NombreActions))]
    public static partial EcranDto VersDto(Ecran ecran);

    public static partial ActionEcranDto VersDto(ActionEcran action);

    /// <summary>Le champ et ses contraintes effectives (calculées par l'orchestrateur : l'attribut lié n'est pas exposé).</summary>
    public static partial ChampEcranDto VersDto(ChampEcran champ, ContraintesChampDto contraintes);

    public static partial TypeEcran VersEntite(TypeDeEcran type);

    public static partial StatutEcran VersEntite(StatutDeEcran statut);

    public static partial TypeChamp VersEntite(TypeDeChamp type);

    public static partial TypeAction VersEntite(TypeDeAction type);

    public static partial TypeDeChamp VersDto(TypeChamp type);

    public static partial TypeDeEcran VersDto(TypeEcran type);

    public static partial StatutDeEcran VersDto(StatutEcran statut);
}
