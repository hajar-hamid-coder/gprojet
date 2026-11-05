namespace Gprojet.Backend.Contracts.Gitlab;

public sealed record ReleaseGitlabDto(string Tag, string? Milestone, string Url, NotesVersionDto Notes);
