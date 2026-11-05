namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Action d'un commit GitLab : <see cref="Action"/> vaut <c>create</c> ou <c>update</c>.</summary>
public sealed record GitlabActionFichier(string Action, string Chemin, string Contenu);
