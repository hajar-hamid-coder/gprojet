namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Webhook GitLab lu : adresses courriel candidates de l'auteur, effet sur les statuts et éléments à rattacher.</summary>
public sealed record EvenementGitlab(ActionGitlab Action, IReadOnlyList<string> Emails, IReadOnlyList<ElementGitlab> Elements);
