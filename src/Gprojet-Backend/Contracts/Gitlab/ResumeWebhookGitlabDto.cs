namespace Gprojet.Backend.Contracts.Gitlab;

/// <summary>Effets d'un webhook GitLab : commentaires de lien créés, transitions appliquées, saisies de temps imputées.</summary>
public sealed record ResumeWebhookGitlabDto(int LiensCrees, int Transitions, int TempsImputes);
