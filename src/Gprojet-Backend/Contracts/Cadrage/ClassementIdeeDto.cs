namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Ligne du classement : rang et score (arrondi à 2 décimales) nuls si les critères de la méthode ne sont pas tous saisis.</summary>
public sealed record ClassementIdeeDto(int? Rang, decimal? Score, IdeeDto Idee);
