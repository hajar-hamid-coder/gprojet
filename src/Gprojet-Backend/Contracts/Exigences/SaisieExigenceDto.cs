namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Création ou modification (contenu seulement) d'une exigence ; le statut change par <see cref="ChangerStatutExigenceDto"/>.</summary>
public sealed record SaisieExigenceDto(
    TypeDeExigence TypeExigence,
    string Titre,
    string? Description = null,
    PrioriteDeExigence Priorite = PrioriteDeExigence.Should,
    string? Source = null);
