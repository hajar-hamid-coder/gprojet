namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Baseline : photo immuable du planning d'un projet (auteur = <see cref="CreePar"/>).</summary>
public sealed record BaselineDto(Guid Id, Guid ProjetId, string Libelle, DateTimeOffset DateCreation, Guid? CreePar);
