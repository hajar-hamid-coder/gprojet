namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Clôture d'une tâche (passage à un statut de catégorie TERMINE) ; <see cref="Version"/> = version lue de la tâche.</summary>
public sealed record CloreTacheDto(uint Version);
