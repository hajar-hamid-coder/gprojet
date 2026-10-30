namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>MLD d'un modèle : tables persistées, contraintes recalculées et, après une génération, conflits de surcharge.</summary>
public sealed record MldDto(IReadOnlyList<TableBdDto> Tables, IReadOnlyList<ContrainteDto> Contraintes, IReadOnlyList<ConflitMldDto> Conflits);
