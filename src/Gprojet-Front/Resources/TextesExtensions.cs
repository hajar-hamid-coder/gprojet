using Gprojet.Backend.Contracts.Organisation;
using Microsoft.Extensions.Localization;

namespace Gprojet.Front.Resources;

public static class TextesExtensions
{
    /// <summary>Libellé traduit d'un niveau d'organigramme (clés <c>OrgNiveauDirection</c>, <c>OrgNiveauDivision</c>, <c>OrgNiveauService</c>).</summary>
    public static string Niveau(this IStringLocalizer<Textes> t, NiveauOrganigramme niveau) => t["OrgNiveau" + niveau];

    /// <summary>Libellé traduit d'un type d'absence (clés <c>AgAbsence</c> + nom du type).</summary>
    public static string TypeAbsence(this IStringLocalizer<Textes> t, TypeAbsenceDto type) => t["AgAbsence" + type];
}
