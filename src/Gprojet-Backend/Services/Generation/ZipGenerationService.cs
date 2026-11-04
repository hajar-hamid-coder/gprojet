using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Generation;

public sealed class ZipGenerationService(IGenerationService generation, IGenerationRepository depot, ISuiviProjetService suivi) : IZipGenerationService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<ResultatZip> ProduireAsync(ContexteEcriture c, ModeleDomaine complet, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        ArgumentNullException.ThrowIfNull(complet);
        await suivi.ExigerGenerationAsync(c, ct);
        var chrono = Stopwatch.StartNew();
        var resultat = await generation.GenererAsync(complet, ct);
        var octets = resultat.EstReussi ? ArchiveZip.Construire(resultat.Fichiers) : null;
        depot.AjouterExecution(new ExecutionGeneration
        {
            ModeleId = complet.Id,
            VersionModele = complet.Version,
            LanceurId = c.ActeurId,
            Statut = octets is null ? StatutExecution.Echec : StatutExecution.Succes,
            NbFichiers = octets is null ? 0 : resultat.Fichiers.Count,
            Rapport = JsonSerializer.Serialize(octets is null
                ? RapportRegeneration.Echec(resultat.Erreurs, chrono.ElapsedMilliseconds)
                : (object)new RapportZip("ZIP", resultat.Fichiers.Count, octets.Length, chrono.ElapsedMilliseconds), Json),
        });
        return new ResultatZip(octets, resultat.Fichiers.Count, resultat.Erreurs);
    }
}
