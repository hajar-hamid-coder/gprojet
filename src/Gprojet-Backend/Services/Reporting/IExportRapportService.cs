using Gprojet.Backend.Common.Reporting;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>Produit les fichiers Excel et PDF d'un rapport standard (H-006 : ClosedXML, PDFsharp/MigraDoc).</summary>
public interface IExportRapportService
{
    FichierExport Excel(RapportExport rapport);

    FichierExport Pdf(RapportExport rapport);
}
