namespace Gprojet.Backend.Services.Temps;

/// <summary>Synthèse de charge d'un projet. <paramref name="FinReprevue"/> : null quand la vélocité réelle ne permet pas de reprévoir (voir <see cref="Reprevision"/>).</summary>
public sealed record SyntheseCalculee(
    LigneSynthese Projet,
    IReadOnlyList<LigneSynthese> Phases,
    IReadOnlyList<LigneSynthese> Taches,
    DateOnly? FinReprevue,
    decimal SeuilPct);
