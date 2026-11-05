using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Contracts.Gitlab;
using Gprojet.Backend.Services.Gitlab;
using Riok.Mapperly.Abstractions;

namespace Gprojet.Backend.Mapping.Gitlab;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, EnumMappingStrategy = EnumMappingStrategy.ByName)]
public static partial class CodeTicketMapper
{
    public static partial CodeTicketDto VersDto(CodeTicket code);

    public static partial BrancheGitlabDto VersDto(BrancheTicket branche);

    [MapProperty(nameof(GitlabCommit.Title), nameof(CommitGitlabDto.Titre))]
    [MapProperty(nameof(GitlabCommit.AuthorName), nameof(CommitGitlabDto.Auteur))]
    [MapProperty(nameof(GitlabCommit.WebUrl), nameof(CommitGitlabDto.Url))]
    private static partial CommitGitlabDto VersDto(GitlabCommit commit);

    [MapProperty(nameof(GitlabMergeRequestResume.Title), nameof(MergeRequestGitlabDto.Titre))]
    [MapProperty(nameof(GitlabMergeRequestResume.State), nameof(MergeRequestGitlabDto.Etat))]
    [MapProperty(nameof(GitlabMergeRequestResume.WebUrl), nameof(MergeRequestGitlabDto.Url))]
    private static partial MergeRequestGitlabDto VersDto(GitlabMergeRequestResume mr);
}
