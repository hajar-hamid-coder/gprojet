using System.Text;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Export d'un diagramme en SVG ou PDF (lecture seule ; projet, modèle ou diagramme hors périmètre : 404).</summary>
public sealed class ExportDiagrammeOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IDiagrammeRepository diagrammes,
    IExportDiagrammeService export)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<(byte[] Contenu, string TypeContenu, string NomFichier)> ExporterAsync(
        Guid projetId, Guid modeleId, Guid diagrammeId, FormatExportDiagrammeDto format, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        var diagramme = Trouve(await diagrammes.ObtenirAsync(modeleId, diagrammeId, ct), "Diagramme");
        var nom = new string([.. diagramme.Nom.Select(c => char.IsLetterOrDigit(c) ? c : '-')]).Trim('-');
        return format == FormatExportDiagrammeDto.Svg
            ? (Encoding.UTF8.GetBytes(export.Svg(diagramme, complet)), "image/svg+xml", $"{nom}.svg")
            : (export.Pdf(diagramme, complet), "application/pdf", $"{nom}.pdf");
    }
}
