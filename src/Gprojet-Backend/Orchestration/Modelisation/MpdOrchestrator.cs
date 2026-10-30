using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Cas d'usage du MPD d'un modèle : script DDL PostgreSQL de son MLD (lecture seule).</summary>
public sealed class MpdOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IMpdService service)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    /// <summary>Script SQL et nom de fichier proposé, ou (null, défauts) si le contrôle de cohérence relève une ERREUR.</summary>
    public async Task<(string? Sql, string NomFichier, IReadOnlyList<DefautCoherenceDto> Defauts)> GenererSqlAsync(Guid projetId, Guid modeleId,
        CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        var resultat = await service.GenererSqlAsync(complet, ct);
        return (resultat.Sql, $"mpd-v{complet.Version}.sql", [.. resultat.DefautsBloquants.Select(ModelisationMapper.VersDto)]);
    }
}
