using FluentValidation.Results;
using Gprojet.Backend.Contracts.Conception;

namespace Gprojet.Front.Models.Conception;

/// <summary>Saisie du dialogue d'action ; propriétés de <see cref="SaisieActionEcranDto"/> (validateur partagé).</summary>
public sealed class FormulaireAction
{
    private static readonly SaisieActionEcranDtoValidator Validateur = new();

    public string Libelle { get; set; } = "";

    public TypeDeAction TypeAction { get; set; } = TypeDeAction.Naviguer;

    public string? EndpointApi { get; set; }

    public string? Message { get; set; }

    public Guid? EcranCibleId { get; set; }

    public static FormulaireAction De(ActionEcranDto a) => new()
    {
        Libelle = a.Libelle,
        TypeAction = a.TypeAction,
        EndpointApi = a.EndpointApi,
        Message = a.Message,
        EcranCibleId = a.EcranCibleId,
    };

    public SaisieActionEcranDto VersDto() =>
        new(Libelle.Trim(), TypeAction, FormulaireEcran.Vide(EndpointApi), FormulaireEcran.Vide(Message), EcranCibleId);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
