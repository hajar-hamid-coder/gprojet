using Gprojet.Backend.Common.Reporting;

namespace Gprojet.Backend.Common;

/// <summary>Courriel sortant : un destinataire, un corps HTML, des pièces jointes optionnelles.</summary>
public sealed record CourrielSortant(string Destinataire, string Sujet, string CorpsHtml, IReadOnlyList<FichierExport> PiecesJointes);

/// <summary>Envoi de courriel (implémentation dans l'Infrastructure : dépôt .eml en développement, SMTP sinon).</summary>
public interface IEnvoiCourriel
{
    Task EnvoyerAsync(CourrielSortant courriel, CancellationToken ct = default);
}
