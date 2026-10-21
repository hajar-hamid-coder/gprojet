namespace Gprojet.Backend.Contracts.Organisation;

/// <param name="ResponsableId">Agent nommé ; null pour retirer le responsable.</param>
public sealed record NommerResponsableDto(Guid? ResponsableId, uint Version);
