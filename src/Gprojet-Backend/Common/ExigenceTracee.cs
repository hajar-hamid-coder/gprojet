using Gprojet.Backend.Entities.Exigences;

namespace Gprojet.Backend.Common;

/// <summary>Exigence courante vue par la matrice de traçabilité (projection).</summary>
public sealed record ExigenceTracee(Guid Id, int Numero, string Titre, TypeExigence Type, StatutExigence Statut)
{
    public string Code => $"EXG-{Numero:D3}";
}
