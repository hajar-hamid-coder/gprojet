namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Fichiers triés par chemin (ordinal) et erreurs. En cas d'erreur, les fichiers rendus sans erreur restent listés (prévisualisation)
/// mais rien ne doit être écrit : seul un résultat <see cref="EstReussi"/> est exploitable.
/// </summary>
public sealed record ResultatGeneration(IReadOnlyList<FichierGenere> Fichiers, IReadOnlyList<ErreurGeneration> Erreurs)
{
    public bool EstReussi => Erreurs.Count == 0;
}
