using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Modèle d'exemple du test de validation P11-T02 : 3 entités sur 2 modules, une association N:N, une 1:N inter-modules, une énumération.
/// <list type="bullet">
/// <item>SCOLARITE : etudiant (niveau : énumération TEXTE, tous les types logiques courants, regex, bornes, unique, index) et cours ;</item>
/// <item>PERSONNEL : enseignant (référentiel, libellé) ;</item>
/// <item>suit : etudiant (0,N) — cours (0,N), table d'association ; enseigne : enseignant (0,N) — cours (1,1), FK cours.enseignant_id.</item>
/// </list>
/// </summary>
internal static class ModeleExempleBackend
{
    public static ModeleDomaine Construire(string namespaceRacine = "Ecole")
    {
        var modele = new ModeleDomaine { Id = Guid.CreateVersion7(), ProjetId = Guid.CreateVersion7(), Nom = "École", NamespaceRacine = namespaceRacine, Version = 1 };
        var scolarite = Module(modele, "SCOLARITE", "Scolarité", "scolarite", "Scolarite", 1);
        var personnel = Module(modele, "PERSONNEL", "Personnel", "personnel", "Personnel", 2);

        var niveau = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = scolarite.Id, Nom = "Niveau d'études", NomTechnique = "niveau" };
        foreach (var (code, libelle, ordre) in new[] { ("LICENCE", "Licence", 1), ("MASTER", "Master", 2), ("DOCTORAT_EN_COURS", "Doctorat \"en cours\"", 3) })
        {
            niveau.ValeurEnumerations.Add(new ValeurEnumeration { Id = Guid.CreateVersion7(), EnumerationId = niveau.Id, Code = code, Libelle = libelle, Ordre = (short)ordre });
        }

        scolarite.Enumerations.Add(niveau);

        var etudiant = Entite(scolarite, "etudiant", "Étudiants");
        var matricule = Attribut(etudiant, "matricule", TypeLogique.Texte, longueur: 20, obligatoire: true);
        matricule.EstIdentifiant = true;
        matricule.RegexValidation = "^[A-Z]{2}\\d+$";
        var nom = Attribut(etudiant, "nom", TypeLogique.Texte, longueur: 100, obligatoire: true);
        etudiant.AttributLibelleId = nom.Id;
        Attribut(etudiant, "biographie", TypeLogique.TexteLong);
        var age = Attribut(etudiant, "age", TypeLogique.Entier);
        (age.ValeurMin, age.ValeurMax) = ("16", "99");
        var moyenne = Attribut(etudiant, "moyenne", TypeLogique.Decimal);
        (moyenne.PrecisionNum, moyenne.Echelle, moyenne.ValeurMin, moyenne.ValeurMax) = (4, 2, "0", "20.00");
        Attribut(etudiant, "boursier", TypeLogique.Booleen, obligatoire: true).ValeurDefaut = "false";
        Attribut(etudiant, "date_naissance", TypeLogique.Date);
        Attribut(etudiant, "inscrit_le", TypeLogique.DateHeure, obligatoire: true);
        Attribut(etudiant, "reference_externe", TypeLogique.Uuid).EstUnique = true;
        Attribut(etudiant, "preferences", TypeLogique.Json);
        Attribut(etudiant, "niveau", TypeLogique.Enum, obligatoire: true).EnumerationId = niveau.Id;
        var index = new IndexEntite { Id = Guid.CreateVersion7(), EntiteId = etudiant.Id, Nom = "ix_etudiant_nom_age" };
        index.IndexAttributs.Add(new IndexAttribut { Id = Guid.CreateVersion7(), IndexId = index.Id, AttributId = nom.Id, Ordre = 1 });
        index.IndexAttributs.Add(new IndexAttribut { Id = Guid.CreateVersion7(), IndexId = index.Id, AttributId = age.Id, Ordre = 2 });
        etudiant.IndexEntites.Add(index);

        var cours = Entite(scolarite, "cours", "Cours");
        Attribut(cours, "code", TypeLogique.Texte, longueur: 10, obligatoire: true).EstIdentifiant = true;
        var intitule = Attribut(cours, "intitule", TypeLogique.Texte, longueur: 200, obligatoire: true);
        cours.AttributLibelleId = intitule.Id;
        Attribut(cours, "credits", TypeLogique.Entier, obligatoire: true);
        cours.AvecConcurrence = false;

        var enseignant = Entite(personnel, "enseignant", "Enseignants");
        enseignant.Stereotype = Stereotype.Referentiel;
        Attribut(enseignant, "id", TypeLogique.Uuid, obligatoire: true).EstIdentifiant = true;
        var nomEnseignant = Attribut(enseignant, "nom_complet", TypeLogique.Texte, longueur: 150, obligatoire: true);
        enseignant.AttributLibelleId = nomEnseignant.Id;
        enseignant.AvecSuppressionLogique = false;

        Association(modele, "suit", (etudiant, 0, CardinaliteMax.N), (cours, 0, CardinaliteMax.N));
        Association(modele, "enseigne", (enseignant, 0, CardinaliteMax.N), (cours, 1, CardinaliteMax.Un));
        return modele;
    }

    private static Module Module(ModeleDomaine modele, string code, string nom, string schema, string ns, short ordre)
    {
        var m = new Module { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Code = code, Nom = nom, SchemaBd = schema, Namespace = ns, Ordre = ordre };
        modele.Modules.Add(m);
        return m;
    }

    private static Entite Entite(Module m, string nom, string pluriel)
    {
        var e = new Entite { Id = Guid.CreateVersion7(), ModuleId = m.Id, Nom = nom, NomTechnique = nom, NomPluriel = pluriel };
        m.Entites.Add(e);
        return e;
    }

    private static Attribut Attribut(Entite e, string nom, TypeLogique type, int? longueur = null, bool obligatoire = false)
    {
        var a = new Attribut
        {
            Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = type, Longueur = longueur, EstObligatoire = obligatoire,
            Ordre = (short)(e.Attributs.Count + 1),
        };
        e.Attributs.Add(a);
        return a;
    }

    private static void Association(ModeleDomaine modele, string nom, params (Entite Entite, short Min, CardinaliteMax Max)[] pattes)
    {
        var a = new Association { Id = Guid.CreateVersion7(), ModeleId = modele.Id, Nom = nom, NomTechnique = nom };
        foreach (var (p, i) in pattes.Select((p, i) => (p, i)))
        {
            a.Pattes.Add(new Patte { Id = Guid.CreateVersion7(), AssociationId = a.Id, EntiteId = p.Entite.Id, CardMin = p.Min, CardMax = p.Max, Ordre = (short)(i + 1) });
        }

        modele.Associations.Add(a);
    }
}
