using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Saisie d'une délégation (le délégant est l'utilisateur courant, côté serveur).</summary>
public sealed class FormulaireDelegation
{
    public Guid EntiteId { get; set; }

    public Guid DelegataireId { get; set; }

    public DateOnly DateDebut { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public DateOnly DateFin { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string? Motif { get; set; }

    public bool PeutCreerProjet { get; set; }

    public bool PeutAffecter { get; set; }

    public bool PeutValider { get; set; }

    public CreerDelegationDto VersDto() =>
        new(DelegataireId, EntiteId, DateDebut, DateFin, string.IsNullOrWhiteSpace(Motif) ? null : Motif.Trim(), PeutCreerProjet, PeutAffecter, PeutValider);

    // L'erreur « au moins un droit » porte sur le modèle entier (nom de propriété vide ou "Droits") : on l'affiche sous le premier droit.
    public ValidationResult Valider() => new(new CreerDelegationDtoValidator().Validate(VersDto()).Errors
        .Select(e => e.PropertyName is null or "" or "Droits" ? new ValidationFailure(nameof(PeutCreerProjet), e.ErrorMessage) : e).ToList());
}
