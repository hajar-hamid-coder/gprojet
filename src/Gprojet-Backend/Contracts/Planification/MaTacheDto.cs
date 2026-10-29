namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Tâche de l'utilisateur courant, avec le code du projet pour l'afficher et y naviguer.</summary>
public sealed record MaTacheDto(TacheDto Tache, string ProjetCode);
