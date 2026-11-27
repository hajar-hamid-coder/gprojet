namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Création d'un jeton d'accès personnel : nom libre, portée, durée de validité en jours (1 à 365 : un jeton expire toujours).</summary>
public sealed record SaisieJetonDto(string Nom, PorteeJeton Portee, int JoursValidite);
