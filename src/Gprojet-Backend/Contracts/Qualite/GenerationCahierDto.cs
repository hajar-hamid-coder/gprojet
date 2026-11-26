namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Résultat de la génération du cahier : cas créés et critères déjà couverts par un cas du plan (ignorés).</summary>
public sealed record GenerationCahierDto(int Crees, int DejaPresents);
