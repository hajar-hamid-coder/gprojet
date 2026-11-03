using System.Text.Json.Nodes;
using FluentAssertions;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Orchestration.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires.Modelisation;

/// <summary>Comparaison pure de deux versions d'un modèle (P10-T09) : chaque type d'élément, aucune différence, déterminisme, clés logiques.</summary>
[Trait("Category", "Unit")]
public sealed class ComparateurModelesTests
{
    private const string Base = """
        {
          "formatVersion": 1, "nom": "M", "namespaceRacine": "A.B",
          "modules": [{
            "code": "VEN", "nom": "Ventes", "schemaBd": "ventes", "namespace": "A.B.V", "ordre": 1,
            "enumerations": [{ "nom": "Statut", "nomTechnique": "statut", "stockage": "STRING",
              "valeurs": [{ "code": "A", "libelle": "Actif", "ordre": 1 }] }],
            "entites": [{ "nom": "Client", "nomTechnique": "client", "nomPluriel": "clients", "estAbstraite": false,
              "attributs": [{ "nom": "Nom", "nomTechnique": "nom", "typeLogique": "STRING", "estObligatoire": true, "ordre": 1 }],
              "index": [{ "nom": "ix_nom", "estUnique": false, "attributs": [{ "attribut": "nom", "ordre": 1 }] }],
              "methodes": [{ "nom": "Calculer", "typeRetour": "int",
                "parametres": [{ "nom": "a", "type": "int", "ordre": 1, "estOptionnel": false }] }] }]
          }],
          "associations": [{ "nom": "Passe", "nomTechnique": "passe", "nature": "ASSOCIATION",
            "pattes": [{ "entite": { "module": "VEN", "nomTechnique": "client" }, "cardMin": 0, "cardMax": "N", "ordre": 1, "role": "acheteur" }],
            "attributs": [] }],
          "diagrammes": [{ "type": "Mcd", "nom": "Principal",
            "elements": [{ "typeElement": "Entite", "ref": "VEN.client", "x": "10", "y": "20" }] }]
        }
        """;

    private static JsonObject Document(Action<JsonObject>? modifier = null)
    {
        var doc = JsonNode.Parse(Base)!.AsObject();
        modifier?.Invoke(doc);
        return doc;
    }

    private static JsonObject Module(JsonObject d) => d["modules"]![0]!.AsObject();

    private static JsonObject Entite(JsonObject d) => Module(d)["entites"]![0]!.AsObject();

    private static JsonObject Diagramme(JsonObject d) => d["diagrammes"]![0]!.AsObject();

    private static ChangementModeleDto Mod(TypeElementComparaisonDto type, string chemin, string champ, string? avant, string? apres) =>
        new(NatureChangementDto.Modification, type, chemin, champ, avant, apres);

    public static TheoryData<string, Action<JsonObject>, ChangementModeleDto[]> Cas => new()
    {
        { "modèle renommé", d => d["nom"] = "M2", [Mod(TypeElementComparaisonDto.Modele, "", "nom", "M", "M2")] },
        { "module ajouté", d => d["modules"]!.AsArray().Add(JsonNode.Parse("""{"code":"RH","nom":"RH"}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Module, "RH")] },
        { "module supprimé", d => d["modules"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.Module, "VEN")] },
        { "module modifié", d => Module(d)["nom"] = "Vente", [Mod(TypeElementComparaisonDto.Module, "VEN", "nom", "Ventes", "Vente")] },
        { "énumération ajoutée", d => Module(d)["enumerations"]!.AsArray().Add(JsonNode.Parse("""{"nom":"T","nomTechnique":"type"}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Enumeration, "VEN/type")] },
        { "énumération modifiée", d => Module(d)["enumerations"]![0]!["stockage"] = "INT", [Mod(TypeElementComparaisonDto.Enumeration, "VEN/statut", "stockage", "STRING", "INT")] },
        { "valeur ajoutée", d => Module(d)["enumerations"]![0]!["valeurs"]!.AsArray().Add(JsonNode.Parse("""{"code":"B","libelle":"Bloqué","ordre":2}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.ValeurEnumeration, "VEN/statut/B")] },
        { "valeur supprimée", d => Module(d)["enumerations"]![0]!["valeurs"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.ValeurEnumeration, "VEN/statut/A")] },
        { "valeur modifiée", d => Module(d)["enumerations"]![0]!["valeurs"]![0]!["libelle"] = "Actif !", [Mod(TypeElementComparaisonDto.ValeurEnumeration, "VEN/statut/A", "libelle", "Actif", "Actif !")] },
        { "entité ajoutée", d => Module(d)["entites"]!.AsArray().Add(JsonNode.Parse("""{"nom":"F","nomTechnique":"facture"}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Entite, "VEN/facture")] },
        { "entité supprimée", d => Module(d)["entites"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.Entite, "VEN/client")] },
        { "entité modifiée (champ ajouté)", d => Entite(d)["libelleUi"] = "Le client", [Mod(TypeElementComparaisonDto.Entite, "VEN/client", "libelleUi", null, "Le client")] },
        { "attribut ajouté", d => Entite(d)["attributs"]!.AsArray().Add(JsonNode.Parse("""{"nom":"Age","nomTechnique":"age"}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Attribut, "VEN/client/age")] },
        { "attribut supprimé", d => Entite(d)["attributs"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.Attribut, "VEN/client/nom")] },
        { "attribut modifié", d => Entite(d)["attributs"]![0]!["estObligatoire"] = false, [Mod(TypeElementComparaisonDto.Attribut, "VEN/client/nom", "estObligatoire", "true", "false")] },
        { "index ajouté", d => Entite(d)["index"]!.AsArray().Add(JsonNode.Parse("""{"nom":"ix2","estUnique":true}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Index, "VEN/client/ix2")] },
        { "index modifié", d => Entite(d)["index"]![0]!["estUnique"] = true, [Mod(TypeElementComparaisonDto.Index, "VEN/client/ix_nom", "estUnique", "false", "true")] },
        { "attribut d'index ajouté", d => Entite(d)["index"]![0]!["attributs"]!.AsArray().Add(JsonNode.Parse("""{"attribut":"age","ordre":2}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.AttributIndex, "VEN/client/ix_nom/age")] },
        { "méthode modifiée", d => Entite(d)["methodes"]![0]!["typeRetour"] = "long", [Mod(TypeElementComparaisonDto.Methode, "VEN/client/Calculer", "typeRetour", "int", "long")] },
        { "paramètre supprimé", d => Entite(d)["methodes"]![0]!["parametres"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.ParametreMethode, "VEN/client/Calculer/a")] },
        { "association modifiée", d => d["associations"]![0]!["nature"] = "COMPOSITION", [Mod(TypeElementComparaisonDto.Association, "passe", "nature", "ASSOCIATION", "COMPOSITION")] },
        { "patte modifiée (nombre)", d => d["associations"]![0]!["pattes"]![0]!["cardMin"] = 1, [Mod(TypeElementComparaisonDto.Patte, "passe/VEN.client#acheteur", "cardMin", "0", "1")] },
        { "patte ajoutée", d => d["associations"]![0]!["pattes"]!.AsArray().Add(JsonNode.Parse("""{"entite":{"module":"VEN","nomTechnique":"facture"},"cardMin":1,"cardMax":"UN","ordre":2}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Patte, "passe/VEN.facture#")] },
        { "association supprimée", d => d["associations"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.Association, "passe")] },
        { "diagramme ajouté", d => d["diagrammes"]!.AsArray().Add(JsonNode.Parse("""{"type":"Sequence","nom":"Flux"}""")), [new(NatureChangementDto.Ajout, TypeElementComparaisonDto.Diagramme, "Sequence:Flux")] },
        { "diagramme supprimé", d => d["diagrammes"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.Diagramme, "Mcd:Principal")] },
        { "texte de diagramme modifié", d => Diagramme(d)["sourceTexte"] = "A->B", [Mod(TypeElementComparaisonDto.Diagramme, "Mcd:Principal", "sourceTexte", null, "A->B")] },
        { "élément déplacé", d => Diagramme(d)["elements"]![0]!["x"] = "50", [Mod(TypeElementComparaisonDto.ElementDiagramme, "Mcd:Principal/Entite:VEN.client", "x", "10", "50")] },
        { "élément retiré du diagramme", d => Diagramme(d)["elements"]!.AsArray().Clear(), [new(NatureChangementDto.Suppression, TypeElementComparaisonDto.ElementDiagramme, "Mcd:Principal/Entite:VEN.client")] },
    };

    [Theory]
    [MemberData(nameof(Cas))]
    public void Chaque_changement_est_liste_exactement(string _, Action<JsonObject> modifier, ChangementModeleDto[] attendu)
    {
        ComparateurModeles.Comparer(Document(), Document(modifier)).Should().Equal(attendu);
        // Sens inverse : l'ajout devient suppression et l'ancienne valeur devient la nouvelle.
        ComparateurModeles.Comparer(Document(modifier), Document()).Should().HaveCount(attendu.Length);
    }

    [Fact]
    public void Aucune_difference_donne_une_liste_vide_meme_si_l_ordre_des_collections_change()
    {
        ComparateurModeles.Comparer(Document(), Document()).Should().BeEmpty();
        var inverse = Document(d =>
        {
            var entites = Module(d)["entites"]!.AsArray();
            entites.Add(JsonNode.Parse("""{"nom":"F","nomTechnique":"facture"}"""));
            entites.Add(JsonNode.Parse("""{"nom":"A","nomTechnique":"avoir"}"""));
        });
        var autre = Document(d =>
        {
            var entites = Module(d)["entites"]!.AsArray();
            entites.Insert(0, JsonNode.Parse("""{"nom":"A","nomTechnique":"avoir"}"""));
            entites.Add(JsonNode.Parse("""{"nom":"F","nomTechnique":"facture"}"""));
        });
        ComparateurModeles.Comparer(inverse, autre).Should().BeEmpty();
    }

    [Fact]
    public void Plusieurs_changements_sont_tries_par_chemin_et_deterministes()
    {
        void Modifier(JsonObject d)
        {
            d["nom"] = "M2";
            Entite(d)["attributs"]![0]!["ordre"] = 3;
            Entite(d)["attributs"]![0]!["estObligatoire"] = false;
            Module(d)["entites"]!.AsArray().Add(JsonNode.Parse("""{"nom":"F","nomTechnique":"facture"}"""));
            d["associations"]!.AsArray().Clear();
        }

        var premier = ComparateurModeles.Comparer(Document(), Document(Modifier));
        premier.Should().Equal(
            Mod(TypeElementComparaisonDto.Modele, "", "nom", "M", "M2"),
            Mod(TypeElementComparaisonDto.Attribut, "VEN/client/nom", "estObligatoire", "true", "false"),
            Mod(TypeElementComparaisonDto.Attribut, "VEN/client/nom", "ordre", "1", "3"),
            new ChangementModeleDto(NatureChangementDto.Ajout, TypeElementComparaisonDto.Entite, "VEN/facture"),
            new ChangementModeleDto(NatureChangementDto.Suppression, TypeElementComparaisonDto.Association, "passe"));
        ComparateurModeles.Comparer(Document(), Document(Modifier)).Should().Equal(premier);
    }

    [Fact]
    public void Deux_methodes_de_meme_nom_se_distinguent_dans_l_ordre_du_document()
    {
        var double2 = Document(d => Entite(d)["methodes"]!.AsArray().Add(JsonNode.Parse("""{"nom":"Calculer","typeRetour":"long"}""")));
        ComparateurModeles.Comparer(Document(), double2).Should().Equal(new ChangementModeleDto(NatureChangementDto.Ajout, TypeElementComparaisonDto.Methode, "VEN/client/Calculer~2"));
    }
}
