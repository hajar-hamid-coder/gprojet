using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Repositories.Generation;
using Gprojet.Backend.Services.Modelisation;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Generation;

public sealed class RegenerationService(IGenerationService generation, IGenerationRepository depot, ISuiviProjetService suivi) : IRegenerationService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<PrevisualisationRegeneration> PrevisualiserAsync(ModeleDomaine complet, IDossierCible dossier, CancellationToken ct = default)
    {
        var chrono = Stopwatch.StartNew();
        var resultat = await generation.GenererAsync(complet, ct);
        return resultat.EstReussi
            ? Regenerateur.Previsualiser(resultat.Fichiers, dossier)
            : new PrevisualisationRegeneration([], RapportRegeneration.Echec(resultat.Erreurs, chrono.ElapsedMilliseconds));
    }

    public async Task<RapportRegeneration> AppliquerAsync(
        ContexteEcriture c, ModeleDomaine complet, IDossierCible dossier, IReadOnlySet<string> confirmes, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(c);
        ArgumentNullException.ThrowIfNull(complet);
        await suivi.ExigerGenerationAsync(c, ct);
        var chrono = Stopwatch.StartNew();
        var resultat = await generation.GenererAsync(complet, ct);
        var rapport = resultat.EstReussi
            ? Regenerateur.Appliquer(resultat.Fichiers, dossier, confirmes)
            : RapportRegeneration.Echec(resultat.Erreurs, chrono.ElapsedMilliseconds);
        depot.AjouterExecution(new ExecutionGeneration
        {
            ModeleId = complet.Id,
            VersionModele = complet.Version,
            LanceurId = c.ActeurId,
            Statut = rapport.EstReussi ? StatutExecution.Succes : StatutExecution.Echec, // erreur de génération ou écriture refusée
            NbFichiers = rapport.Ecrits.Count + rapport.Supprimes.Count,
            Rapport = JsonSerializer.Serialize(rapport, Json),
        });
        return rapport;
    }
}
