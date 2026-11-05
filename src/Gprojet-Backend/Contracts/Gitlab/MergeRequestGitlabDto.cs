namespace Gprojet.Backend.Contracts.Gitlab;

/// <summary>Merge request d'un ticket ; <paramref name="Etat"/> : opened, merged, closed…</summary>
public sealed record MergeRequestGitlabDto(long Iid, string Titre, string Etat, string Url);
