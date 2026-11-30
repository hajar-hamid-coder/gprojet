using Gprojet.Backend.Contracts.Commun;
using Gprojet.Front.Api;

namespace Gprojet.Front.Services;

/// <summary>Recherche globale de la palette de commandes : le serveur borne tout par le périmètre ; ici, seulement le seuil de saisie et le lien de chaque résultat.</summary>
public sealed class RechercheService(RechercheApiClient api)
{
    public const int LongueurMin = 2;

    public async Task<IReadOnlyList<ResultatRechercheDto>> RechercherAsync(string requete, CancellationToken ct = default)
    {
        var texte = requete.Trim();
        return texte.Length < LongueurMin ? [] : await api.RechercherAsync(texte, ct);
    }

    /// <summary>Lien relatif de la page qui présente le résultat (tâches et tickets : planification de leur projet).</summary>
    public static string Lien(ResultatRechercheDto r) => r.Type switch
    {
        "PROJET" => $"projets/{r.Id}",
        "AGENT" => $"organisation/agents/{r.Id}",
        _ => $"projets/{r.ProjetId}/planification",
    };
}
