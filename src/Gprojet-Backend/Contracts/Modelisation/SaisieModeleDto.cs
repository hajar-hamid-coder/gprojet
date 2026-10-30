namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Création (nouvelle version du projet, numérotée par le serveur) ou modification (<see cref="Version"/> exigée) d'un modèle.</summary>
public sealed record SaisieModeleDto(string Nom, string NamespaceRacine, string? Description = null, uint Version = 0);
