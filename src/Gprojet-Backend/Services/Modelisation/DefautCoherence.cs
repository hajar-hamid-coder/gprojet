namespace Gprojet.Backend.Services.Modelisation;

/// <summary>Défaut relevé par <see cref="ControleCoherence"/> : code stable (<see cref="CodesDefautCoherence"/>), élément visé et message.</summary>
public sealed record DefautCoherence(
    string Code,
    GraviteDefaut Gravite,
    TypeElementModele TypeElement,
    Guid ElementId,
    string NomTechnique,
    string Message);
