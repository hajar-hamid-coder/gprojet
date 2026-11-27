using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Qualite;

namespace Gprojet.Backend.Services.Reporting;

/// <summary>
/// Livrables documentaires (P16-T02) : assemble chaque livrable depuis les données saisies (déjà bornées au projet visible par l'orchestration),
/// puis le rend en Word (OpenXML, validable) ou en PDF (MigraDoc), au format officiel générique (H-007).
/// </summary>
public interface ILivrableService
{
    LivrableDocumentaire Sfg(EnTeteLivrable entete, Projet projet, IReadOnlyList<Exigence> exigences, IReadOnlyList<TermeGlossaire> glossaire);

    LivrableDocumentaire Sfd(EnTeteLivrable entete, IReadOnlyList<UserStory> stories, IReadOnlyList<CritereAcceptation> criteres, IReadOnlyList<RegleGestion> regles, IReadOnlyList<Ecran> ecrans);

    /// <param name="modele">Modèle complet (modules, entités, attributs, associations) ; null si aucun modèle n'est saisi.</param>
    LivrableDocumentaire DossierConception(EnTeteLivrable entete, ModeleDomaine? modele, IReadOnlyList<Diagramme> diagrammes);

    LivrableDocumentaire Dat(EnTeteLivrable entete, ConfigGeneration? config, ModeleDomaine? modele, IReadOnlyList<Environnement> environnements, IReadOnlyList<DepotGitlab> depots);

    LivrableDocumentaire DictionnaireDonnees(EnTeteLivrable entete, ModeleDomaine? modele);

    LivrableDocumentaire CahierRecette(EnTeteLivrable entete, IReadOnlyList<PlanTest> plans, IReadOnlyList<CasTest> cas, IReadOnlyList<CampagneTest> campagnes);

    FichierExport Word(LivrableDocumentaire livrable);

    FichierExport Pdf(LivrableDocumentaire livrable);
}
