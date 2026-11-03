using Gprojet.Backend.Entities;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Repositories.Modelisation;

/// <summary>
/// Repository de l'agrégat « modèle de domaine » (modèle, modules, énumérations, entités, attributs, associations, index, méthodes).
/// Chaque lecture est bornée par son parent (modèle du projet, puis entité / association / énumération du modèle) : une ressource d'un
/// autre modèle ou projet est introuvable (null). Le périmètre du projet est contrôlé en amont. Les entités lues sont suivies.
/// </summary>
public interface IModeleRepository
{
    void Ajouter(EntiteAuditable entite);

    /// <summary>Suppression logique (convertie par l'intercepteur d'audit) ; les descendants sont à supprimer explicitement.</summary>
    void Supprimer(EntiteAuditable entite);

    /// <summary>Jeton de concurrence attendu (xmin lu par le client).</summary>
    void AppliquerVersionAttendue(EntiteAuditable entite, uint version);

    Task<IReadOnlyList<ModeleDomaine>> ListerModelesAsync(Guid projetId, CancellationToken ct = default);

    Task<ModeleDomaine?> ObtenirModeleAsync(Guid projetId, Guid modeleId, CancellationToken ct = default);

    /// <summary>
    /// Modèle du projet en entier, non suivi : modules → entités → attributs, index (et leurs attributs), méthodes (et leurs paramètres) ;
    /// modules → énumérations → valeurs ; associations → pattes et attributs (contrôle de cohérence, MLD, MPD, export).
    /// </summary>
    Task<ModeleDomaine?> ChargerModeleCompletAsync(Guid projetId, Guid modeleId, CancellationToken ct = default);

    /// <summary>Plus grand numéro de version des modèles non supprimés du projet (0 si aucun).</summary>
    Task<int> DerniereVersionAsync(Guid projetId, CancellationToken ct = default);

    /// <summary>Agents actifs membres du projet à la date <paramref name="jour"/> dont la fonction est ARCHITECTE (valideurs des modèles avec le chef de projet).</summary>
    Task<IReadOnlyList<Guid>> ArchitectesActifsAsync(Guid projetId, DateOnly jour, CancellationToken ct = default);

    Task<bool> ModeleAContenuAsync(Guid modeleId, CancellationToken ct = default);

    Task<IReadOnlyList<Module>> ListerModulesAsync(Guid modeleId, CancellationToken ct = default);

    Task<Module?> ObtenirModuleAsync(Guid modeleId, Guid moduleId, CancellationToken ct = default);

    Task<bool> ModuleCodeExisteAsync(Guid modeleId, string code, Guid? exclureId, CancellationToken ct = default);

    Task<bool> ModuleAContenuAsync(Guid moduleId, CancellationToken ct = default);

    /// <summary>Énumérations du modèle (ou d'un module) avec leurs valeurs triées.</summary>
    Task<IReadOnlyList<Enumeration>> ListerEnumerationsAsync(Guid modeleId, Guid? moduleId, CancellationToken ct = default);

    /// <summary>Énumération du modèle avec ses valeurs (suivies).</summary>
    Task<Enumeration?> ObtenirEnumerationAsync(Guid modeleId, Guid enumerationId, CancellationToken ct = default);

    Task<bool> EnumerationNomExisteAsync(Guid moduleId, string nomTechnique, Guid? exclureId, CancellationToken ct = default);

    Task<bool> EnumerationUtiliseeAsync(Guid enumerationId, CancellationToken ct = default);

    Task<IReadOnlyList<Entite>> ListerEntitesAsync(Guid modeleId, Guid? moduleId, CancellationToken ct = default);

    Task<Entite?> ObtenirEntiteAsync(Guid modeleId, Guid entiteId, CancellationToken ct = default);

    /// <summary>Entité avec attributs, pattes, index (et leurs attributs), méthodes (et leurs paramètres) : sert à la suppression en cascade.</summary>
    Task<Entite?> ObtenirEntiteCompleteAsync(Guid modeleId, Guid entiteId, CancellationToken ct = default);

    Task<bool> EntiteNomExisteAsync(Guid moduleId, string nomTechnique, Guid? exclureId, CancellationToken ct = default);

    Task<bool> EntiteADesEnfantsAsync(Guid entiteId, CancellationToken ct = default);

    /// <summary>Parent d'héritage de l'entité (null si racine ou inconnue) : sert à détecter les cycles.</summary>
    Task<Guid?> ParentDeAsync(Guid entiteId, CancellationToken ct = default);

    Task<IReadOnlyList<Attribut>> ListerAttributsEntiteAsync(Guid entiteId, CancellationToken ct = default);

    Task<IReadOnlyList<Attribut>> ListerAttributsAssociationAsync(Guid associationId, CancellationToken ct = default);

    /// <summary>Attribut de l'entité avec ses lignes d'index (suivi).</summary>
    Task<Attribut?> ObtenirAttributEntiteAsync(Guid entiteId, Guid attributId, CancellationToken ct = default);

    Task<Attribut?> ObtenirAttributAssociationAsync(Guid associationId, Guid attributId, CancellationToken ct = default);

    Task<bool> AttributNomExisteAsync(Guid? entiteId, Guid? associationId, string nomTechnique, Guid? exclureId, CancellationToken ct = default);

    Task<IReadOnlyList<Association>> ListerAssociationsAsync(Guid modeleId, CancellationToken ct = default);

    /// <summary>Association du modèle avec ses pattes et ses attributs (suivie).</summary>
    Task<Association?> ObtenirAssociationAsync(Guid modeleId, Guid associationId, CancellationToken ct = default);

    Task<bool> AssociationNomExisteAsync(Guid modeleId, string nomTechnique, Guid? exclureId, CancellationToken ct = default);

    Task<IReadOnlyList<IndexEntite>> ListerIndexAsync(Guid entiteId, CancellationToken ct = default);

    /// <summary>Index de l'entité avec ses attributs (suivi).</summary>
    Task<IndexEntite?> ObtenirIndexAsync(Guid entiteId, Guid indexId, CancellationToken ct = default);

    Task<bool> IndexNomExisteAsync(Guid entiteId, string nom, Guid? exclureId, CancellationToken ct = default);

    Task<IReadOnlyList<Methode>> ListerMethodesAsync(Guid entiteId, CancellationToken ct = default);

    /// <summary>Méthode de l'entité avec ses paramètres (suivie).</summary>
    Task<Methode?> ObtenirMethodeAsync(Guid entiteId, Guid methodeId, CancellationToken ct = default);

    /// <summary>Types physiques PostgreSQL par type logique (<c>modelisation.correspondance_type</c>, cible POSTGRESQL).</summary>
    Task<IReadOnlyDictionary<TypeLogique, string>> TypesPhysiquesAsync(CancellationToken ct = default);

    /// <summary>MLD persisté du modèle : tables avec leurs colonnes (suivies si <paramref name="suivi"/>, pour la régénération).</summary>
    Task<IReadOnlyList<TableBd>> ChargerMldAsync(Guid modeleId, bool suivi, CancellationToken ct = default);

    /// <summary>Clés étrangères du MLD persisté, avec colonne, table et colonne référencées (suivies si <paramref name="suivi"/>).</summary>
    Task<IReadOnlyList<CleEtrangere>> ChargerClesEtrangeresAsync(Guid modeleId, bool suivi, CancellationToken ct = default);
}
