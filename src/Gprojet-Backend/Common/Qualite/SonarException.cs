namespace Gprojet.Backend.Common.Qualite;

/// <summary>Échec d'un appel SonarQube. Le message ne contient jamais le jeton.</summary>
public sealed class SonarException(string message) : Exception(message);
