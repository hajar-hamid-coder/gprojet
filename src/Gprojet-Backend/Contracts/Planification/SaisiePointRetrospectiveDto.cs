namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Point de rétrospective ; une <see cref="TypeDePointRetrospective.Action"/> peut ensuite devenir un ticket.</summary>
public sealed record SaisiePointRetrospectiveDto(TypeDePointRetrospective TypePoint, string Texte);
