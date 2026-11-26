using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Services.Qualite;

/// <summary>Lecture d'un rapport JUnit XML (testsuites / testsuite / testcase) : failure ou error = échec, skipped = non applicable, sinon passé.</summary>
public static class RapportJunit
{
    public static IReadOnlyList<ResultatJunit> Lire(string xml)
    {
        XDocument doc;
        try
        {
            // DTD interdite : pas d'entités externes (XXE) ni d'expansion d'entités.
            using var lecteur = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            doc = XDocument.Load(lecteur);
        }
        catch (XmlException)
        {
            throw new RequeteInvalideException("Le rapport n'est pas un XML valide.");
        }

        return [.. doc.Descendants("testcase").Select(Convertir)];
    }

    private static ResultatJunit Convertir(XElement t)
    {
        var classe = (string?)t.Attribute("classname");
        var nom = (string?)t.Attribute("name") ?? string.Empty;
        var complet = string.IsNullOrWhiteSpace(classe) ? nom : $"{classe}.{nom}";
        var echec = t.Element("failure") ?? t.Element("error");
        var statut = echec is not null ? StatutExecutionTest.Echec : t.Element("skipped") is not null ? StatutExecutionTest.NonApplicable : StatutExecutionTest.Passe;
        var duree = double.TryParse((string?)t.Attribute("time"), NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s >= 0 && s < int.MaxValue / 1000.0
            ? (int?)(int)Math.Round(s * 1000)
            : null;
        var message = echec is null ? null : (string?)echec.Attribute("message") ?? echec.Value;
        return new ResultatJunit(complet, statut, duree, string.IsNullOrWhiteSpace(message) ? null : message.Trim());
    }
}
