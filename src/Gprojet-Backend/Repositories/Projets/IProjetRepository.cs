using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Projets;

/// <summary>Repository de l'agrégat Projet (le projet, ses phases et sa chaîne d'affectation). Toute lecture passe par le périmètre.</summary>
public interface IProjetRepository
{
    /// <summary>Projet visible dans <paramref name="perimetre"/>, avec ses phases par ordre croissant (lecture seule), sinon null.</summary>
    Task<Projet?> ObtenirAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Paramètre <c>projet.prefixe_code</c> ; « PRJ » s'il est absent ou vide.</summary>
    Task<string> ObtenirPrefixeCodeAsync(CancellationToken ct = default);

    void Ajouter(Projet projet);

    /// <summary>
    /// Verrouille la ligne du projet (<c>FOR UPDATE</c>, jusqu'à la fin de la transaction : deux transitions d'affectation
    /// sur le même projet sont sérialisées), puis le renvoie suivi, avec toutes ses affectations, s'il est visible dans
    /// <paramref name="perimetre"/> ; sinon null. Doit être appelée dans la transaction du cas d'usage.
    /// </summary>
    Task<Projet?> VerrouillerPourAffectationAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    Task<bool> EstVisibleAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Chaîne d'affectation du projet, de la plus ancienne à la plus récente, avec les entités source et cible (lecture seule).</summary>
    Task<IReadOnlyList<AffectationProjet>> ListerAffectationsAsync(Guid projetId, CancellationToken ct = default);

    void AjouterAffectation(AffectationProjet affectation);

    /// <summary>Comme <see cref="VerrouillerPourAffectationAsync"/>, avec l'équipe du projet (membres non supprimés) au lieu des affectations.</summary>
    Task<Projet?> VerrouillerPourEquipeAsync(Guid id, Perimetre perimetre, CancellationToken ct = default);

    /// <summary>Équipe du projet (lecture seule), par rôle puis par date d'ajout.</summary>
    Task<IReadOnlyList<MembreProjet>> ListerMembresAsync(Guid projetId, CancellationToken ct = default);

    void AjouterMembre(MembreProjet membre);

    void SupprimerMembre(MembreProjet membre);

    /// <summary>
    /// Somme des quotas de l'agent (rôles membre et chef de projet) sur ses autres appartenances dont le projet n'est ni
    /// clos ni archivé et dont la période chevauche [<paramref name="debut"/>, <paramref name="fin"/>] (dates vides = ouvert).
    /// </summary>
    Task<decimal> SommeQuotasAutresMembresAsync(Guid agentId, Guid sauf, DateOnly? debut, DateOnly? fin, CancellationToken ct = default);
}
