namespace Gprojet.Backend.Common.Gitlab;

/// <summary>Entrée de l'arbre d'un dépôt GitLab : <see cref="Type"/> vaut <c>blob</c> (fichier) ou <c>tree</c> (dossier).</summary>
public sealed record GitlabEntreeArbre(string Path, string Type);
