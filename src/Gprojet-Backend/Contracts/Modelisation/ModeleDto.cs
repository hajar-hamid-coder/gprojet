namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary><see cref="NumeroVersion"/> = version métier du modèle dans le projet ; <see cref="Version"/> = jeton de concurrence.</summary>
public sealed record ModeleDto(
    Guid Id,
    Guid ProjetId,
    string Nom,
    int NumeroVersion,
    StatutModeleDto Statut,
    string NamespaceRacine,
    string? Description,
    uint Version);
