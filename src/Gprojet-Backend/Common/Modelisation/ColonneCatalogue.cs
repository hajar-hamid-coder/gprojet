namespace Gprojet.Backend.Common.Modelisation;

/// <summary>Colonne lue dans le catalogue : type de <c>format_type</c> (<c>character varying(30)</c>, <c>numeric(5,2)</c>…), défaut (<c>pg_get_expr</c>, null pour une identité) ; <see cref="EstGeneree"/> : colonne GENERATED ALWAYS AS (expression).</summary>
public sealed record ColonneCatalogue(string Nom, string Type, bool EstNullable, string? Defaut, bool EstGeneree);
