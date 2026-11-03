using System.Globalization;
using System.Security;
using System.Text;
using Gprojet.Backend.Common;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Reporting;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Gprojet.Backend.Services.Modelisation;

public sealed class ExportDiagrammeService : IExportDiagrammeService
{
    private const string Police = "Arial";
    private const double MargePage = 30;
    private const int LargeurTexte = 100;
    private const int LignesParPage = 46;

    public string Svg(Diagramme diagramme, ModeleDomaine modele)
    {
        ArgumentNullException.ThrowIfNull(diagramme);
        ArgumentNullException.ThrowIfNull(modele);
        ExigerSemantique(diagramme, "Le SVG d'un diagramme documentaire est produit par le navigateur, à partir du rendu du texte.");
        var s = MiseEnPageDiagramme.Calculer(diagramme, modele);
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{N(s.MinX)} {N(s.MinY)} {N(s.Largeur)} {N(s.Hauteur)}\" width=\"{N(s.Largeur)}\" height=\"{N(s.Hauteur)}\" role=\"img\" aria-label=\"{Echapper(s.Titre)}\" font-family=\"sans-serif\" font-size=\"11\">\n");
        sb.Append(CultureInfo.InvariantCulture, $"<title>{Echapper(s.Titre)}</title>\n");
        sb.Append("<defs><marker id=\"heritage\" viewBox=\"0 0 10 10\" refX=\"10\" refY=\"5\" markerWidth=\"12\" markerHeight=\"12\" orient=\"auto\"><path d=\"M0,0 L10,5 L0,10 z\" fill=\"white\" stroke=\"gray\"/></marker></defs>\n");
        sb.Append(CultureInfo.InvariantCulture, $"<rect x=\"{N(s.MinX)}\" y=\"{N(s.MinY)}\" width=\"{N(s.Largeur)}\" height=\"{N(s.Hauteur)}\" fill=\"white\"/>\n");
        foreach (var l in s.Liens)
        {
            var (a, b) = (s.Noeuds[l.Source], s.Noeuds[l.Cible]);
            sb.Append(CultureInfo.InvariantCulture, $"<line x1=\"{N(a.X)}\" y1=\"{N(a.Y)}\" x2=\"{N(b.X)}\" y2=\"{N(b.Y)}\" stroke=\"gray\" stroke-width=\"1.5\"{(l.Heritage ? " marker-end=\"url(#heritage)\"" : "")}/>\n");
        }

        foreach (var n in s.Noeuds)
        {
            var (x, y) = (n.X - n.Largeur / 2, n.Y - n.Hauteur / 2);
            sb.Append(n.EstAssociation
                ? string.Create(CultureInfo.InvariantCulture, $"<ellipse cx=\"{N(n.X)}\" cy=\"{N(n.Y)}\" rx=\"{N(n.Largeur / 2)}\" ry=\"{N(n.Hauteur / 2)}\" fill=\"white\" stroke=\"black\"/>\n")
                : string.Create(CultureInfo.InvariantCulture, $"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(n.Largeur)}\" height=\"{N(n.Hauteur)}\" rx=\"6\" fill=\"white\" stroke=\"black\" stroke-width=\"1.5\"/>\n"));
            for (var i = 0; i < n.Lignes.Count; i++)
            {
                var texte = n.EstAssociation
                    ? string.Create(CultureInfo.InvariantCulture, $"<text x=\"{N(n.X)}\" y=\"{N(n.Y + 4)}\" text-anchor=\"middle\"")
                    : string.Create(CultureInfo.InvariantCulture, $"<text x=\"{N(x + 10)}\" y=\"{N(y + 20 + i * 15)}\"{(i == 0 ? " font-weight=\"bold\"" : "")}");
                sb.Append(texte).Append('>').Append(Echapper(n.Lignes[i])).Append("</text>\n");
            }
        }

        foreach (var l in s.Liens)
        {
            foreach (var (texte, t) in Etiquettes(s, l))
            {
                var (a, b) = (s.Noeuds[l.Source], s.Noeuds[l.Cible]);
                sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{N(a.X + (b.X - a.X) * t)}\" y=\"{N(a.Y + (b.Y - a.Y) * t - 3)}\" font-size=\"10\" text-anchor=\"middle\">{Echapper(texte)}</text>\n");
            }
        }

        return sb.Append("</svg>\n").ToString();
    }

    public byte[] Pdf(Diagramme diagramme, ModeleDomaine modele)
    {
        ArgumentNullException.ThrowIfNull(diagramme);
        ArgumentNullException.ThrowIfNull(modele);
        PolicesPdf.Initialiser();
        var doc = new PdfDocument { Info = { Title = diagramme.Nom } };
        if (diagramme.Type is TypeDiagramme.Mcd or TypeDiagramme.Classes)
        {
            DessinerSchema(doc, MiseEnPageDiagramme.Calculer(diagramme, modele));
        }
        else
        {
            DessinerTexte(doc, diagramme);
        }

        using var flux = new MemoryStream();
        doc.Save(flux);
        return flux.ToArray();
    }

    private static void DessinerSchema(PdfDocument doc, SchemaDiagramme s)
    {
        var page = Page(doc);
        using var g = XGraphics.FromPdfPage(page);
        g.DrawString(s.Titre, new XFont(Police, 14, XFontStyleEx.Bold), XBrushes.Black, MargePage, MargePage + 6);
        var (zoneX, zoneY) = (MargePage, MargePage + 24);
        var echelle = Math.Min(1, Math.Min((page.Width.Point - 2 * MargePage) / s.Largeur, (page.Height.Point - zoneY - MargePage) / s.Hauteur));
        XPoint P(double x, double y) => new(zoneX + (x - s.MinX) * echelle, zoneY + (y - s.MinY) * echelle);
        var taille = Math.Max(5, 10 * echelle);
        var normale = new XFont(Police, taille, XFontStyleEx.Regular);
        var grasse = new XFont(Police, taille, XFontStyleEx.Bold);
        var pen = new XPen(XColors.Gray, 1);
        foreach (var l in s.Liens)
        {
            var (a, b) = (s.Noeuds[l.Source], s.Noeuds[l.Cible]);
            g.DrawLine(pen, P(a.X, a.Y), P(b.X, b.Y));
        }

        foreach (var n in s.Noeuds)
        {
            var haut = P(n.X - n.Largeur / 2, n.Y - n.Hauteur / 2);
            var rect = new XRect(haut.X, haut.Y, n.Largeur * echelle, n.Hauteur * echelle);
            if (n.EstAssociation)
            {
                g.DrawEllipse(XPens.Black, XBrushes.White, rect);
                g.DrawString(n.Lignes[0], grasse, XBrushes.Black, rect, XStringFormats.Center);
                continue;
            }

            g.DrawRectangle(XPens.Black, XBrushes.White, rect);
            for (var i = 0; i < n.Lignes.Count; i++)
            {
                g.DrawString(n.Lignes[i], i == 0 ? grasse : normale, XBrushes.Black, haut.X + 8 * echelle, haut.Y + (20 + i * 15) * echelle);
            }
        }

        foreach (var l in s.Liens)
        {
            var (a, b) = (s.Noeuds[l.Source], s.Noeuds[l.Cible]);
            foreach (var (texte, t) in Etiquettes(s, l))
            {
                var m = P(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t - 3);
                g.DrawString(texte, normale, XBrushes.Black, m.X, m.Y, XStringFormats.BottomCenter);
            }
        }
    }

    private static void DessinerTexte(PdfDocument doc, Diagramme d)
    {
        var contenu = ContenuDiagramme.Lire(d.Contenu);
        var lignes = new List<string> { $"Type : {d.Type} — langage : {contenu.Langage}" };
        if (contenu.Liens.Count > 0)
        {
            lignes.Add("Liens : " + string.Join(", ", contenu.Liens.Select(l => $"{l.Type} {l.Id}")));
        }

        lignes.Add("");
        foreach (var brute in (d.SourceTexte ?? "").Replace("\r", "", StringComparison.Ordinal).Split('\n'))
        {
            var reste = brute;
            do
            {
                lignes.Add(reste.Length <= LargeurTexte ? reste : reste[..LargeurTexte]);
                reste = reste.Length <= LargeurTexte ? "" : reste[LargeurTexte..];
            }
            while (reste.Length > 0);
        }

        var titre = new XFont(Police, 14, XFontStyleEx.Bold);
        var normale = new XFont(Police, 9, XFontStyleEx.Regular);
        for (var debut = 0; debut < lignes.Count || debut == 0; debut += LignesParPage)
        {
            var page = Page(doc);
            using var g = XGraphics.FromPdfPage(page);
            g.DrawString(d.Nom, titre, XBrushes.Black, MargePage, MargePage + 6);
            var y = MargePage + 30;
            foreach (var ligne in lignes.Skip(debut).Take(LignesParPage))
            {
                g.DrawString(ligne, normale, XBrushes.Black, MargePage, y);
                y += 11.5;
            }
        }
    }

    /// <summary>Libellés d'un trait avec leur position le long du trait (0 = source, 1 = cible).</summary>
    private static IEnumerable<(string Texte, double T)> Etiquettes(SchemaDiagramme s, LienSchema l)
    {
        var (a, b) = (s.Noeuds[l.Source], s.Noeuds[l.Cible]);
        var longueur = Math.Max(1, Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2)));
        var bout = Math.Min(0.5, 60 / longueur);
        if (!string.IsNullOrEmpty(l.Libelle))
        {
            yield return (l.Libelle, 0.5);
        }

        if (!string.IsNullOrEmpty(l.LibelleSource))
        {
            yield return (l.LibelleSource, bout);
        }

        if (!string.IsNullOrEmpty(l.LibelleCible))
        {
            yield return (l.LibelleCible, 1 - bout);
        }
    }

    private static PdfPage Page(PdfDocument doc)
    {
        var page = doc.AddPage();
        page.Size = PdfSharp.PageSize.A4;
        page.Orientation = PdfSharp.PageOrientation.Landscape;
        return page;
    }

    private static void ExigerSemantique(Diagramme d, string message)
    {
        if (d.Type is not (TypeDiagramme.Mcd or TypeDiagramme.Classes))
        {
            throw new RegleMetierException(message);
        }
    }

    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Echapper(string texte) => SecurityElement.Escape(texte) ?? "";
}
