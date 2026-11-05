namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Issue GitLab (sous-ensemble de l'API v4) ; Iid = numéro dans le projet.</summary>
public sealed record GitlabIssue(long Iid, string Title, string State);
