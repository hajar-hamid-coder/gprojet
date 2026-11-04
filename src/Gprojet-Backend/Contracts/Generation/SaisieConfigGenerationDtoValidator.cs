using System.Text.RegularExpressions;
using FluentValidation;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>
/// Listes blanches des référentiels (valeurs d'énumération) ; dépôt : chemin ou identifiant seulement, sans espace, URL ni identifiants,
/// et jamais un jeton d'accès (préfixes connus refusés) ; branche : nom de référence Git simple.
/// </summary>
public sealed partial class SaisieConfigGenerationDtoValidator : AbstractValidator<SaisieConfigGenerationDto>
{
    private static readonly string[] PrefixesJeton = ["glpat-", "ghp_", "gho_", "github_pat_", "xoxb-", "eyj"];

    public SaisieConfigGenerationDtoValidator()
    {
        RuleFor(x => x.StackBack).IsInEnum();
        RuleFor(x => x.StackFront).IsInEnum();
        RuleFor(x => x.Architecture).IsInEnum();
        RuleFor(x => x.DepotGitlabId).MaximumLength(100)
            .Matches(NomRefRegex()).WithMessage("Dépôt : chemin (groupe/projet) ou identifiant, sans espace ni URL.")
            .Must(d => d is null || !PrefixesJeton.Any(p => d.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .WithMessage("Dépôt : un jeton d'accès n'a rien à faire ici.")
            .When(x => !string.IsNullOrEmpty(x.DepotGitlabId));
        RuleFor(x => x.BrancheCible).NotEmpty().MaximumLength(100)
            .Matches(NomRefRegex()).WithMessage("Branche : lettres, chiffres, « _ », « . », « - » et « / » (sans « .. » ni « / » final).")
            .Must(b => !b.Contains("..", StringComparison.Ordinal) && !b.EndsWith('/') && !b.EndsWith(".lock", StringComparison.Ordinal))
            .WithMessage("Branche : nom de référence Git invalide.");
    }

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_.\-/]*$")]
    private static partial Regex NomRefRegex();
}
