using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Repositories.Audit;
using Gprojet.Backend.Repositories.Commun;

namespace Gprojet.Backend.Services.Commun;

public sealed class HistoriqueService(IHistoriqueRepository historique, ICommentaireRepository cibles) : IHistoriqueService
{
    // Champs jamais exposés dans la frise (défense en profondeur : aucune colonne actuelle de ces tables n'en porte).
    private static readonly string[] ChampsSensibles = ["mot_de_passe", "password", "jeton", "token", "secret", "cle_"];

    public async Task<IReadOnlyList<IHistoriqueRepository.Lu>> FriseAsync(TypeCibleCommentaire type, Guid cibleId, Perimetre perimetre, CancellationToken ct = default)
    {
        _ = await cibles.ProjetIdDeLaCibleAsync(type, cibleId, perimetre, ct) ?? throw new IntrouvableException("Élément introuvable.");
        var lignes = await historique.ListerCibleAsync(Table(type), cibleId, ct);
        return [.. lignes.Select(Masquer)];
    }

    public Task<ResultatVerificationChaine> VerifierChaineAsync(CancellationToken ct = default) => historique.VerifierChaineAsync(ct);

    private static string Table(TypeCibleCommentaire type) => type switch
    {
        TypeCibleCommentaire.Projet => "projet",
        TypeCibleCommentaire.Phase => "phase",
        TypeCibleCommentaire.Tache => "tache",
        _ => "ticket",
    };

    private static IHistoriqueRepository.Lu Masquer(IHistoriqueRepository.Lu l)
    {
        if (l.Ligne.Champ is not { } c || !ChampsSensibles.Any(s => c.Contains(s, StringComparison.OrdinalIgnoreCase)))
        {
            return l;
        }

        var h = l.Ligne;
        return l with
        {
            Ligne = new Historique
            {
                Id = h.Id, TypeCible = h.TypeCible, CibleId = h.CibleId, Action = h.Action, Champ = c,
                AncienneValeur = "***", NouvelleValeur = "***", AgentId = h.AgentId, DateAction = h.DateAction,
            },
        };
    }
}
