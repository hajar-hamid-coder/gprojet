using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Modèle d'exemple du rendu d'essai d'un template (<see cref="ValidateurTemplate"/>) : 2 modules, 2 entités (identifiant et libellé), une énumération
/// et une association 1:N inter-modules, pour que les portées ENTITE, MODULE et MODELE, leurs collisions de chemins et les variables courantes
/// soient exercées. Jamais persisté.
/// </summary>
internal static class ModeleExemple
{
    public static ModeleDomaine Construire()
    {
        var modele = new ModeleDomaine { Id = Guid.CreateVersion7(), ProjetId = Guid.CreateVersion7(), Nom = "Exemple", NamespaceRacine = "Exemple", Version = 1 };
        var referentiel = Module(modele, "REF", "Référentiel", "ref", "Referentiel", 1);
        var ventes = Module(modele, "VENTE", "Ventes", "vente", "Vente", 2);

        var categorie = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = referentiel.Id, Nom = "Catégorie", NomTechnique = "categorie" };
        foreach (var (code, ordre) in new[] { ("PARTICULIER", 1), ("ENTREPRISE", 2) })
        {
            categorie.ValeurEnumerations.Add(new ValeurEnumeration
            {
                Id = Guid.CreateVersion7(), EnumerationId = categorie.Id, Code = code, Libelle = code, Ordre = (short)ordre,
            });
        }

        referentiel.Enumerations.Add(categorie);

        var client = Entite(referentiel, "client", "clients");
        Attribut(client, "code", TypeLogique.Texte, 20, true).EstIdentifiant = true;
        client.AttributLibelleId = Attribut(client, "nom", TypeLogique.Texte, 100, true).Id;
        Attribut(client, "categorie", TypeLogique.Enum, null, true).EnumerationId = categorie.Id;

        var commande = Entite(ventes, "commande", "commandes");
        Attribut(commande, "numero", TypeLogique.Texte, 20, true).EstIdentifiant = true;
        commande.AttributLibelleId = Attribut(commande, "objet", TypeLogique.Texte, 200, true).Id;
        Attribut(commande, "montant", TypeLogique.Decimal, null, false);
        Attribut(commande, "passee_le", TypeLogique.DateHeure, null, true);

        var passe = new Association { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Nom = "passe", NomTechnique = "passe" };
        passe.Pattes.Add(new Patte { Id = Guid.CreateVersion7(), AssociationId = passe.Id, EntiteId = client.Id, CardMin = 0, CardMax = CardinaliteMax.N, Ordre = 1 });
        passe.Pattes.Add(new Patte { Id = Guid.CreateVersion7(), AssociationId = passe.Id, EntiteId = commande.Id, CardMin = 1, CardMax = CardinaliteMax.Un, Ordre = 2 });
        modele.Associations.Add(passe);
        return modele;
    }

    private static Module Module(ModeleDomaine modele, string code, string nom, string schema, string espace, short ordre)
    {
        var m = new Module { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Code = code, Nom = nom, SchemaBd = schema, Namespace = espace, Ordre = ordre };
        modele.Modules.Add(m);
        return m;
    }

    private static Entite Entite(Module m, string nom, string pluriel)
    {
        var e = new Entite { Id = Guid.CreateVersion7(), ModuleId = m.Id, Nom = nom, NomTechnique = nom, NomPluriel = pluriel };
        m.Entites.Add(e);
        return e;
    }

    private static Attribut Attribut(Entite e, string nom, TypeLogique type, int? longueur, bool obligatoire)
    {
        var a = new Attribut
        {
            Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = type, Longueur = longueur, EstObligatoire = obligatoire,
            Ordre = (short)(e.Attributs.Count + 1),
        };
        e.Attributs.Add(a);
        return a;
    }
}
