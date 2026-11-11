namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Ligne de l'inventaire des écrans d'un projet.</summary>
public sealed record EcranDto(
    Guid Id,
    Guid ProjetId,
    int Numero,
    string Nom,
    string? ModuleFonctionnel,
    string? Description,
    string? ProfilsAutorises,
    TypeDeEcran TypeEcran,
    StatutDeEcran Statut,
    Guid? EntiteId,
    int NombreChamps,
    int NombreActions)
{
    /// <summary>Numéro lisible par projet : ECR-001.</summary>
    public string Code => $"ECR-{Numero:D3}";
}
