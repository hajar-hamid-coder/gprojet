using Gprojet.Backend.Contracts.Organisation;
using Gprojet.Backend.Entities.Organisation;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Organisation;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class AbsenceMapper
{
    [MapProperty(nameof(Absence.VersionLigne), nameof(AbsenceDto.Version))]
    public static partial AbsenceDto VersDto(Absence absence);

    public static partial TypeAbsence VersEntite(TypeAbsenceDto type);
}
