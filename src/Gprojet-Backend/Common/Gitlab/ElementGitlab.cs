namespace Gprojet.Backend.Common.Gitlab;

/// <summary>
/// Commit, merge request ou pipeline reçu par webhook. <paramref name="Reference"/> identifie l'élément de façon stable (SHA, <c>chemin!iid</c>, <c>pipeline:…</c>) :
/// elle sert d'idempotence. <paramref name="Texte"/> est l'ensemble où l'on cherche les numéros de ticket ; <paramref name="TexteTemps"/> celui où l'on cherche « Time 2h ».
/// </summary>
public sealed record ElementGitlab(string Reference, string Libelle, string Url, string Texte, string? TexteTemps);
