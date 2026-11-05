using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Services.Gitlab;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Gitlab;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class ReleaseMapper
{
    public static partial NotesVersionDto VersDto(NotesVersion notes);

    public static partial ReleaseGitlabDto VersDto(ReleasePubliee release);

    public static partial MilestonePhaseDto VersDto(MilestonePhase milestone);
}
