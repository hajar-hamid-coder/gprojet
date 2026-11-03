using FluentAssertions;
using Gprojet.Backend.Services.Generation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>Fonctions de casse et pluriel français exposés aux templates (P11-T01).</summary>
public sealed class FonctionsNommageTests
{
    [Theory]
    [InlineData("type_projet", "TypeProjet", "typeProjet", "type_projet", "type-projet")]
    [InlineData("TypeProjet", "TypeProjet", "typeProjet", "type_projet", "type-projet")]
    [InlineData("typeProjet", "TypeProjet", "typeProjet", "type_projet", "type-projet")]
    [InlineData("XMLParser", "XmlParser", "xmlParser", "xml_parser", "xml-parser")]
    [InlineData("projetID", "ProjetId", "projetId", "projet_id", "projet-id")]
    [InlineData("API", "Api", "api", "api", "api")]
    [InlineData("Http2Client", "Http2Client", "http2Client", "http2_client", "http2-client")]
    [InlineData("niveau2_valeur", "Niveau2Valeur", "niveau2Valeur", "niveau2_valeur", "niveau2-valeur")]
    [InlineData("Tâche planifiée", "TachePlanifiee", "tachePlanifiee", "tache_planifiee", "tache-planifiee")]
    [InlineData("  été--Œuvre..x ", "EteOeuvreX", "eteOeuvreX", "ete_oeuvre_x", "ete-oeuvre-x")]
    [InlineData("date de début", "DateDeDebut", "dateDeDebut", "date_de_debut", "date-de-debut")]
    [InlineData("", "", "", "", "")]
    [InlineData("__", "", "", "", "")]
    public void Casse(string entree, string pascal, string camel, string snake, string kebab)
    {
        FonctionsNommage.Pascal(entree).Should().Be(pascal);
        FonctionsNommage.Camel(entree).Should().Be(camel);
        FonctionsNommage.Snake(entree).Should().Be(snake);
        FonctionsNommage.Kebab(entree).Should().Be(kebab);
    }

    [Fact]
    public void Casse_de_null_est_vide() => FonctionsNommage.Pascal(null).Should().BeEmpty();

    [Theory]
    [InlineData("projet", "projets")]
    [InlineData("travail", "travaux")]
    [InlineData("cheval", "chevaux")]
    [InlineData("journal", "journaux")]
    [InlineData("bateau", "bateaux")]
    [InlineData("tuyau", "tuyaux")]
    [InlineData("jeu", "jeux")]
    [InlineData("bijou", "bijoux")]
    [InlineData("genou", "genoux")]
    [InlineData("trou", "trous")]
    [InlineData("détail", "détails")]
    [InlineData("vitrail", "vitraux")]
    [InlineData("festival", "festivals")]
    [InlineData("bal", "bals")]
    [InlineData("pneu", "pneus")]
    [InlineData("landau", "landaus")]
    [InlineData("œil", "yeux")]
    [InlineData("ciel", "cieux")]
    [InlineData("statut", "statuts")]
    [InlineData("index", "index")]
    [InlineData("prix", "prix")]
    [InlineData("nez", "nez")]
    [InlineData("processus", "processus")]
    [InlineData("tâche", "tâches")]
    [InlineData("Travail", "Travaux")]
    [InlineData("TRAVAIL", "TRAVAUX")]
    [InlineData("type_projet", "type_projets")]
    [InlineData("TypeProjet", "TypeProjets")]
    [InlineData("ligneJournal", "ligneJournaux")]
    [InlineData("niveau2", "niveaux2")]
    [InlineData("", "")]
    public void Pluriel_francais(string singulier, string pluriel) => PlurielFrancais.Pluriel(singulier).Should().Be(pluriel);

    [Fact]
    public void Table_des_exceptions_couvre_les_irreguliers_en_ail_et_ou()
    {
        foreach (var mot in new[] { "bail", "corail", "émail", "soupirail", "travail", "vantail", "vitrail" })
        {
            PlurielFrancais.Pluriel(mot).Should().EndWith("aux", mot);
        }

        foreach (var mot in new[] { "bijou", "caillou", "chou", "genou", "hibou", "joujou", "pou" })
        {
            PlurielFrancais.Pluriel(mot).Should().Be(mot + "x");
        }

        PlurielFrancais.Exceptions.Should().AllSatisfy(e => PlurielFrancais.Pluriel(e.Key).Should().Be(e.Value));
    }
}
