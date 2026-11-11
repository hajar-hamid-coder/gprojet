namespace Gprojet.Backend.Contracts.Conception;

public sealed record ActionEcranDto(
    Guid Id,
    Guid EcranId,
    int Ordre,
    string Libelle,
    TypeDeAction TypeAction,
    string? EndpointApi,
    string? Message,
    Guid? EcranCibleId);
