namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Contrainte UNIQUE ou CHECK recalculée depuis le MCD courant (non persistée), sur la table <c>Schema.Table</c>.</summary>
public sealed record ContrainteDto(string Schema, string Table, string Nom, TypeContrainteDto Type, IReadOnlyList<string> Colonnes, string? Expression);
