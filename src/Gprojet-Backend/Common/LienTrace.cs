namespace Gprojet.Backend.Common;

/// <summary>Maillon lié à une exigence. <paramref name="CibleId"/> est nul pour une merge request (pas de table : la référence GitLab sert de code).</summary>
public sealed record LienTrace(Guid ExigenceId, TypeLienTracabilite Type, Guid? CibleId, string Code, string Libelle);
