using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

public sealed class FormulaireModelePhase
{
    public string Nom { get; set; } = "";

    public string? Objectif { get; set; }

    public string? CriteresEntree { get; set; }

    public string? CriteresSortie { get; set; }

    public ModeEnchainementPhase Mode { get; set; } = ModeEnchainementPhase.Sequentiel;

    public decimal? PctMinChevauchement { get; set; }

    public static FormulaireModelePhase Depuis(ModelePhaseDto m) => new()
    {
        Nom = m.Nom,
        Objectif = m.Objectif,
        CriteresEntree = m.CriteresEntree,
        CriteresSortie = m.CriteresSortie,
        Mode = m.ModeEnchainement,
        PctMinChevauchement = m.PctMinChevauchement,
    };

    /// <summary>Le pourcentage n'est transmis qu'en mode chevauchement (règle du serveur).</summary>
    public DefinirModelePhaseDto VersDto(uint version) => new(Nom.Trim(), Vide(Objectif), Vide(CriteresEntree), Vide(CriteresSortie), Mode,
        Mode == ModeEnchainementPhase.Chevauchement ? PctMinChevauchement : null, version);

    public ValidationResult Valider() => new DefinirModelePhaseDtoValidator().Validate(VersDto(0));

    private static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
