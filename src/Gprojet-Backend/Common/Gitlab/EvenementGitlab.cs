namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Webhook GitLab lu : adresses courriel candidates de l'auteur, effet sur les statuts et éléments à rattacher.</summary>
public sealed record EvenementGitlab(ActionGitlab Action, IReadOnlyList<string> Emails, IReadOnlyList<ElementGitlab> Elements, PipelineTermine? Pipeline = null);

/// <summary>Pipeline GitLab arrivé à un état final (<c>success</c>, <c>failed</c>, <c>canceled</c>).</summary>
public sealed record PipelineTermine(string Id, string Statut);
