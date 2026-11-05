namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Effet d'un événement GitLab sur le statut des tickets rattachés.</summary>
public enum ActionGitlab
{
    Aucune,
    MergeRequestOuverte,
    MergeRequestFusionnee,
}
