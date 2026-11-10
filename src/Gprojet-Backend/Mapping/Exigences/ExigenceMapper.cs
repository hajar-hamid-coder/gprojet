using Gprojet.Backend.Contracts.Exigences;
using Gprojet.Backend.Entities.Exigences;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Exigences;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class ExigenceMapper
{
    public static partial ExigenceDto VersDto(Exigence exigence);

    public static partial CritereAcceptationDto VersDto(CritereAcceptation critere);

    public static partial RegleGestionDto VersDto(RegleGestion regle);

    public static partial TermeGlossaireDto VersDto(TermeGlossaire terme);

    public static partial DemandeChangementDto VersDto(DemandeChangement demande);

    public static partial PrioriteDeExigence VersDto(PrioriteExigence priorite);

    public static partial StatutDeUserStory VersDto(StatutUserStory statut);

    public static partial TypeExigence VersEntite(TypeDeExigence type);

    public static partial PrioriteExigence VersEntite(PrioriteDeExigence priorite);

    public static partial StatutExigence VersEntite(StatutDeExigence statut);

    public static partial StatutUserStory VersEntite(StatutDeUserStory statut);

    public static partial StatutDemandeChangement VersEntite(StatutDeDemandeChangement statut);
}
