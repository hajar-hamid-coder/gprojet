namespace Gprojet.Backend.Services.Generation;

/// <summary>Plan de régénération avec le diff unifié de chaque fichier qui serait écrit ou supprimé, et son rapport ; rien n'est écrit.</summary>
public sealed record PrevisualisationRegeneration(IReadOnlyList<ElementPlan> Elements, RapportRegeneration Rapport);
