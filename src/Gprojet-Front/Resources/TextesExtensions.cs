using Gprojet.Backend.Contracts.Organisation;
using Microsoft.Extensions.Localization;

namespace Gprojet.Front.Resources;

public static class TextesExtensions
{
    /// <summary>Libellé traduit d'un niveau d'organigramme (clés <c>OrgNiveauDirection</c>, <c>OrgNiveauDivision</c>, <c>OrgNiveauService</c>).</summary>
    public static string Niveau(this IStringLocalizer<Textes> t, NiveauOrganigramme niveau) => t["OrgNiveau" + niveau];
}
