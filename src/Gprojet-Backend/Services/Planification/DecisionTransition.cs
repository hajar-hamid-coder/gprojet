namespace Gprojet.Backend.Services.Planification;

/// <summary>Verdict de <see cref="IWorkflowService.PeutTransiterAsync"/> ; <paramref name="Motif"/> explique un refus.</summary>
public sealed record DecisionTransition(bool Autorise, string? Motif)
{
    public static DecisionTransition Oui { get; } = new(true, null);

    public static DecisionTransition Non(string motif) => new(false, motif);
}
