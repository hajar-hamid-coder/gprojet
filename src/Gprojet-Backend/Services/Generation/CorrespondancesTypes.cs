using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>Types physiques par type logique (<c>modelisation.correspondance_type</c>) : cibles POSTGRESQL et CSHARP.</summary>
public sealed record CorrespondancesTypes(IReadOnlyDictionary<TypeLogique, string> Postgresql, IReadOnlyDictionary<TypeLogique, string> Csharp);
