using Gprojet.Backend.Entities.Commun;

namespace Gprojet.Backend.Services.Commun;

/// <summary>
/// Jetons d'accès personnels (P16-T05). La valeur (<c>gpt_</c> + 256 bits aléatoires) n'existe qu'au moment de la création ;
/// seule son empreinte SHA-256 est conservée. Aucun enregistrement ici.
/// </summary>
public interface IJetonService
{
    /// <summary>
    /// Renseigne empreinte, préfixe et expiration de <paramref name="jeton"/> (agent, nom, portée déjà posés), l'ajoute et renvoie la valeur en clair.
    /// Plus de <c>LimitesApiPublique.JetonsActifsMax</c> jetons actifs pour l'agent : 422.
    /// </summary>
    Task<string> CreerAsync(JetonAcces jeton, int joursValidite, DateTimeOffset maintenant, CancellationToken ct = default);

    /// <summary>Révoque (idempotent : la date de la première révocation est conservée).</summary>
    void Revoquer(JetonAcces jeton, DateTimeOffset maintenant);

    /// <summary>Jeton correspondant à la valeur présentée, avec son agent, s'il est ni révoqué ni expiré ; null sinon (sans dire pourquoi).</summary>
    Task<JetonAcces?> VerifierAsync(string valeur, DateTimeOffset maintenant, CancellationToken ct = default);
}
