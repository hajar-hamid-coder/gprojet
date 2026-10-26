using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Repositories.Projets;

/// <summary>Repository de l'agrégat Type de projet (le type et ses modèles de phases).</summary>
public interface ITypeProjetRepository
{
    Task<TypeProjet?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<TypeProjet>> ListerAsync(CancellationToken ct = default);

    Task<bool> CodeExisteAsync(string code, CancellationToken ct = default);

    /// <summary>Vrai si au moins un projet non supprimé référence le type.</summary>
    Task<bool> EstUtiliseAsync(Guid id, CancellationToken ct = default);

    /// <summary>Modèles du type par ordre croissant (suivis par le contexte : ils servent aussi aux écritures).</summary>
    Task<IReadOnlyList<ModelePhase>> ListerModelesAsync(Guid typeId, CancellationToken ct = default);

    Task<ModelePhase?> GetModeleAsync(Guid typeId, Guid modeleId, CancellationToken ct = default);

    void Ajouter(TypeProjet type);

    void Supprimer(TypeProjet type);

    void AjouterModele(ModelePhase modele);

    void SupprimerModele(ModelePhase modele);

    void AppliquerVersionAttendue(TypeProjet type, uint version);

    void AppliquerVersionAttendue(ModelePhase modele, uint version);
}
