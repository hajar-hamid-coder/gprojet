using System.Globalization;
using System.Net;
using System.Text;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Repositories.Organisation;
using Gprojet.Backend.Services.Organisation;
using Gprojet.Backend.Services.Reporting;

namespace Gprojet.Backend.Orchestration.Reporting;

/// <summary>
/// Cas d'usage du job de rapports périodiques : pour chaque chef (responsable actif d'une entité), le tableau de bord de son rôle est calculé
/// avec SON périmètre (jamais celui de l'exécutant), joint en Excel et reproduit dans le corps HTML. Un échec pour un chef n'arrête pas les autres.
/// </summary>
public sealed partial class RapportsPlanifiesOrchestrator(
    IEntiteOrganisationnelleRepository entites,
    IPerimetreService perimetres,
    ReportingOrchestrator reporting,
    IExportRapportService export,
    IEnvoiCourriel courriel,
    IHorloge horloge,
    ILogger<RapportsPlanifiesOrchestrator> journal)
{
    /// <summary>Envoie les rapports et renvoie le nombre de courriels partis.</summary>
    /// <param name="periodicite">« hebdomadaire » ou « mensuel » : figure dans le sujet.</param>
    public async Task<int> EnvoyerAsync(string periodicite, CancellationToken ct = default)
    {
        var envoyes = 0;
        foreach (var entite in await entites.ListerAvecResponsableAsync(ct))
        {
            var chef = entite.Responsable!;
            try
            {
                var perimetre = await perimetres.CalculerAsync(chef.Id, horloge.Aujourdhui, ct);
                var rapport = await reporting.RapportPourAsync(perimetre, NomRapport(entite.Niveau), entite.Id, ct);
                await courriel.EnvoyerAsync(
                    new CourrielSortant(chef.Email, $"Rapport {periodicite} - {rapport.Titre} - {entite.Libelle}", Html(rapport), [export.Excel(rapport)]), ct);
                envoyes++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Echec(journal, chef.Id, ex.GetType().Name);
            }
        }

        return envoyes;
    }

    private static string NomRapport(NiveauEntite niveau) => niveau switch
    {
        NiveauEntite.Direction => "directeur",
        NiveauEntite.Division => "division",
        _ => "service",
    };

    private static string Html(RapportExport r)
    {
        var h = new StringBuilder().Append(CultureInfo.InvariantCulture, $"<h1>{WebUtility.HtmlEncode(r.Titre)}</h1><p>Situation au {r.Date:dd/MM/yyyy}.</p>");
        foreach (var s in r.Sections.Where(s => s.Lignes.Count > 0))
        {
            h.Append(CultureInfo.InvariantCulture, $"<h2>{WebUtility.HtmlEncode(s.Titre)}</h2><table border=\"1\" cellpadding=\"4\"><tr>");
            h.AppendJoin("", s.Colonnes.Select(c => $"<th>{WebUtility.HtmlEncode(c)}</th>"));
            h.Append("</tr>");
            foreach (var l in s.Lignes)
            {
                h.Append("<tr>").AppendJoin("", l.Select(v => $"<td>{WebUtility.HtmlEncode(v)}</td>")).Append("</tr>");
            }

            h.Append("</table>");
        }

        return h.ToString();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rapport planifié non envoyé au chef {ChefId} ({TypeErreur}).")]
    private static partial void Echec(ILogger journal, Guid chefId, string typeErreur);
}
