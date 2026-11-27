using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>
/// Création ou modification d'une règle « Quand <see cref="Declencheur"/> / Si (conditions Si*, combinées par ET, vides = toujours vraies) /
/// Alors <see cref="Actions"/> (dans l'ordre) ». <see cref="SiJoursInactif"/> : obligatoire pour TicketInactif (plus de N jours dans le statut), interdit sinon.
/// </summary>
public sealed record SaisieRegleAutomatisationDto(
    string Nom,
    DeclencheurDeRegle Declencheur,
    IReadOnlyList<ActionAutomatisationDto> Actions,
    bool EstActive = true,
    Guid? SiStatutId = null,
    PrioriteProjet? SiPriorite = null,
    Guid? SiTypeTicketId = null,
    bool? SiBloquant = null,
    int? SiJoursInactif = null);
