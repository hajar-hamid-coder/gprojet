using System.Text;
using Gprojet.Backend.Common.Gitlab;

namespace Gprojet.Backend.Services.Gitlab;

/// <summary>Fonctions pures des notes de version : numéros cités par les commits et les merge requests fusionnées, puis texte Markdown.</summary>
public static class GenerateurNotesVersion
{
    /// <summary>Numéros cités par les commits et par les seules merge requests fusionnées (état <c>merged</c>), sans doublon, triés.</summary>
    public static IReadOnlyList<string> NumerosFusionnes(IEnumerable<GitlabCommit> commits, IEnumerable<GitlabMergeRequestResume> mergeRequests) =>
    [
        .. commits.Select(c => c.Title)
            .Concat(mergeRequests.Where(m => m.State == "merged").Select(m => m.Title))
            .SelectMany(NumerosTicket.Extraire)
            .Distinct()
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>Un ticket par ligne (numéro puis titre), dans l'ordre donné par l'appelant.</summary>
    public static string Composer(string tag, string precedent, IEnumerable<(string Numero, string Titre)> tickets)
    {
        var sb = new StringBuilder().Append("## ").AppendLine(tag).AppendLine().Append("Tickets fusionnés depuis ").Append(precedent).AppendLine(" :").AppendLine();
        var vide = true;
        foreach (var (numero, titre) in tickets)
        {
            sb.Append("- **").Append(numero).Append("** : ").AppendLine(titre.ReplaceLineEndings(" ").Trim());
            vide = false;
        }

        return (vide ? sb.AppendLine("Aucun ticket.") : sb).ToString();
    }
}
