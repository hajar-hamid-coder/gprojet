namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Échec d'un appel GitLab. Le message ne contient jamais le jeton.</summary>
public sealed class GitlabException(string message, int? codeHttp = null) : Exception(message)
{
    public int? CodeHttp { get; } = codeHttp;
}
