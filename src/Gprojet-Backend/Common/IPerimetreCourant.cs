namespace Gprojet.Backend.Common;

/// <summary>Périmètre de l'utilisateur de la requête, calculé une fois par requête à la date du jour (fuseau métier).</summary>
public interface IPerimetreCourant
{
    Task<Perimetre> ObtenirAsync(CancellationToken ct = default);
}
