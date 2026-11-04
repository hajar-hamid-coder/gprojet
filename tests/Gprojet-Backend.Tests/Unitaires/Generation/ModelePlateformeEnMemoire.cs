using System.Text.Json;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Tests.Integration;

namespace Gprojet.Backend.Tests.Unitaires.Generation;

/// <summary>
/// Modèle de la plateforme (database/modele-plateforme.json, P10-T06) chargé en mémoire, sans base : inverse de l'export
/// (<c>EchangeModeleMapper.VersEchange</c>), les clés logiques (code de module, noms techniques) redevenant des identifiants. Sert le dogfooding du
/// générateur (P11-T07) ; l'import par l'API (mêmes règles que la saisie) est couvert par ModelisationApiTests.
/// </summary>
internal static class ModelePlateformeEnMemoire
{
    public static string Chemin() => Path.Combine(GenerationBackendCompileTests.RacineDepot(), "database", "modele-plateforme.json");

    public static ModeleDomaine Charger()
    {
        var echange = JsonSerializer.Deserialize<ModeleEchangeDto>(File.ReadAllBytes(Chemin()), FormatEchangeModele.Options)!;
        var modele = new ModeleDomaine { Nom = echange.Nom, NamespaceRacine = echange.NamespaceRacine, Description = echange.Description, Version = 1, ProjetId = Guid.CreateVersion7() };
        var entites = new Dictionary<(string, string), Entite>();
        var enumerations = new Dictionary<(string, string), Enumeration>();
        foreach (var m in echange.Modules)
        {
            var module = new Module { ModeleId = modele.Id, Code = m.Code, Nom = m.Nom, SchemaBd = m.SchemaBd, Namespace = m.Namespace, Ordre = m.Ordre };
            modele.Modules.Add(module);
            foreach (var e in m.Enumerations)
            {
                var enumeration = new Enumeration { ModuleId = module.Id, Nom = e.Nom, NomTechnique = e.NomTechnique, Stockage = Vers<StockageEnumeration>(e.Stockage), Description = e.Description };
                foreach (var v in e.Valeurs)
                {
                    enumeration.ValeurEnumerations.Add(new ValeurEnumeration { EnumerationId = enumeration.Id, Code = v.Code, Libelle = v.Libelle, Ordre = v.Ordre, Valeur = v.Valeur });
                }

                module.Enumerations.Add(enumeration);
                enumerations[(m.Code, e.NomTechnique)] = enumeration;
            }

            foreach (var e in m.Entites)
            {
                var entite = new Entite
                {
                    ModuleId = module.Id, Nom = e.Nom, NomTechnique = e.NomTechnique, NomPluriel = e.NomPluriel, Stereotype = Vers<Stereotype>(e.Stereotype),
                    EstAbstraite = e.EstAbstraite, EstRacineAgregat = e.EstRacineAgregat, AvecAudit = e.AvecAudit, AvecSuppressionLogique = e.AvecSuppressionLogique,
                    AvecConcurrence = e.AvecConcurrence, GenererApi = e.GenererApi, GenererPages = e.GenererPages, LibelleUi = e.LibelleUi, Description = e.Description,
                    StrategieHeritage = e.StrategieHeritage is { } s ? Vers<StrategieHeritage>(s) : null,
                };
                module.Entites.Add(entite);
                entites[(m.Code, e.NomTechnique)] = entite;
            }
        }

        Attribut Attribut(AttributEchangeDto a) => new()
        {
            Nom = a.Nom, NomTechnique = a.NomTechnique, TypeLogique = Vers<TypeLogique>(a.TypeLogique), EstIdentifiant = a.EstIdentifiant, EstObligatoire = a.EstObligatoire,
            EstUnique = a.EstUnique, EstCalcule = a.EstCalcule, Visibilite = Vers<Visibilite>(a.Visibilite), AfficherDansListe = a.AfficherDansListe,
            EstFiltrable = a.EstFiltrable, EstTriable = a.EstTriable, Ordre = a.Ordre, LibelleUi = a.LibelleUi, Longueur = a.Longueur, PrecisionNum = a.PrecisionNum,
            Echelle = a.Echelle, EnumerationId = a.Enumeration is { } r ? enumerations[(r.Module, r.NomTechnique)].Id : null, ValeurDefaut = a.ValeurDefaut,
            RegexValidation = a.RegexValidation, ValeurMin = a.ValeurMin, ValeurMax = a.ValeurMax, ControleUi = a.ControleUi is { } c ? Vers<ControleUi>(c) : null,
        };

        foreach (var m in echange.Modules)
        {
            foreach (var e in m.Entites)
            {
                var entite = entites[(m.Code, e.NomTechnique)];
                entite.EntiteParentId = e.Parent is { } p ? entites[(p.Module, p.NomTechnique)].Id : null;
                foreach (var a in e.Attributs)
                {
                    var attribut = Attribut(a);
                    attribut.EntiteId = entite.Id;
                    entite.Attributs.Add(attribut);
                }

                var parNom = entite.Attributs.ToDictionary(a => a.NomTechnique, StringComparer.Ordinal);
                entite.AttributLibelleId = e.AttributLibelle is { } l ? parNom[l].Id : null;
                foreach (var i in e.Index)
                {
                    var index = new IndexEntite { EntiteId = entite.Id, Nom = i.Nom, EstUnique = i.EstUnique };
                    foreach (var x in i.Attributs)
                    {
                        index.IndexAttributs.Add(new IndexAttribut { IndexId = index.Id, AttributId = parNom[x.Attribut].Id, Ordre = x.Ordre });
                    }

                    entite.IndexEntites.Add(index);
                }

                foreach (var me in e.Methodes)
                {
                    var methode = new Methode
                    {
                        EntiteId = entite.Id, Nom = me.Nom, TypeRetour = me.TypeRetour, Visibilite = Vers<Visibilite>(me.Visibilite), CoucheCible = Vers<CoucheCible>(me.CoucheCible),
                        EstAsync = me.EstAsync, EstStatique = me.EstStatique, Ordre = me.Ordre, Description = me.Description,
                    };
                    foreach (var pm in me.Parametres)
                    {
                        methode.ParametreMethodes.Add(new ParametreMethode { MethodeId = methode.Id, Nom = pm.Nom, Type = pm.Type, Ordre = pm.Ordre, EstOptionnel = pm.EstOptionnel, ValeurDefaut = pm.ValeurDefaut });
                    }

                    entite.Methodes.Add(methode);
                }
            }
        }

        foreach (var a in echange.Associations)
        {
            var association = new Association
            {
                ModeleId = modele.Id, Nom = a.Nom, NomTechnique = a.NomTechnique, Nature = Vers<NatureAssociation>(a.Nature), RegleSuppression = Vers<RegleSuppression>(a.RegleSuppression),
                Description = a.Description,
            };
            foreach (var p in a.Pattes)
            {
                association.Pattes.Add(new Patte
                {
                    AssociationId = association.Id, EntiteId = entites[(p.Entite.Module, p.Entite.NomTechnique)].Id, CardMin = p.CardMin, CardMax = Vers<CardinaliteMax>(p.CardMax),
                    EstNavigable = p.EstNavigable, Ordre = p.Ordre, Role = p.Role, NomNavigation = p.NomNavigation,
                });
            }

            foreach (var at in a.Attributs)
            {
                var attribut = Attribut(at);
                attribut.AssociationId = association.Id;
                association.Attributs.Add(attribut);
            }

            modele.Associations.Add(association);
        }

        return modele;
    }

    private static T Vers<T>(Enum valeur) where T : struct, Enum => Enum.Parse<T>(valeur.ToString());
}
