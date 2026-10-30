using PdfSharp.Fonts;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>
/// Polices du PDF. Windows : polices système. Ailleurs (Docker) : police libre installée dans l'image (Liberation Sans ou DejaVu Sans, paquet
/// <c>fonts-liberation</c> / <c>fonts-dejavu-core</c>) ; sans elle l'export PDF échoue avec une erreur explicite.
/// </summary>
internal sealed class PolicesPdf : IFontResolver
{
    private static readonly string[] Dossiers = ["/usr/share/fonts", "/usr/local/share/fonts"];
    private static readonly string[] Noms = ["LiberationSans", "DejaVuSans"];

    private static readonly object Verrou = new();
    private static bool _initialise;

    public static void Initialiser()
    {
        lock (Verrou)
        {
            if (_initialise)
            {
                return;
            }

            _initialise = true;
        }

        if (OperatingSystem.IsWindows())
        {
            GlobalFontSettings.UseWindowsFontsUnderWindows = true;
        }
        else
        {
            GlobalFontSettings.FontResolver = new PolicesPdf();
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) =>
        new(bold ? "gras" : "normal");

    public byte[]? GetFont(string faceName)
    {
        var suffixe = faceName == "gras" ? "Bold" : "Regular";
        foreach (var nom in Noms)
        {
            foreach (var dossier in Dossiers.Where(Directory.Exists))
            {
                var fichier = Directory.EnumerateFiles(dossier, $"{nom}{(nom == "DejaVuSans" && suffixe == "Bold" ? "-Bold" : "-" + suffixe)}.ttf", SearchOption.AllDirectories).FirstOrDefault();
                if (fichier is not null)
                {
                    return File.ReadAllBytes(fichier);
                }
            }
        }

        throw new InvalidOperationException("Aucune police libre (Liberation Sans / DejaVu Sans) trouvée pour l'export PDF.");
    }
}
