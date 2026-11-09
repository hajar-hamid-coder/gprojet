namespace Gprojet.Backend.Common;

/// <summary>Résultat d'une sonde : seulement OK/KO, code HTTP, latence et motif générique (jamais le contenu de la réponse).</summary>
public sealed record ResultatSonde(bool Ok, int? CodeHttp, int LatenceMs, DateTimeOffset Le, string? Motif = null);

/// <summary>Sonde de santé : GET <c>&lt;url&gt;/health</c>. Ne lève pas d'exception : toute erreur (cible refusée, délai, réseau) donne KO.</summary>
public interface ISondeSante
{
    Task<ResultatSonde> SonderAsync(string urlEnvironnement, CancellationToken ct = default);
}
