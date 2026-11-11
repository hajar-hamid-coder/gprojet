namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Action d'un écran ; <c>EcranCibleId</c> (écran du même projet) porte le parcours de navigation.</summary>
public sealed record SaisieActionEcranDto(
    string Libelle,
    TypeDeAction TypeAction,
    string? EndpointApi = null,
    string? Message = null,
    Guid? EcranCibleId = null);
