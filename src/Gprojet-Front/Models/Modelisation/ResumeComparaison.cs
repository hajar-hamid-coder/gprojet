using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Décompte des différences d'une comparaison, par nature.</summary>
public sealed record ResumeComparaison(int Ajouts, int Suppressions, int Modifications)
{
    public int Total => Ajouts + Suppressions + Modifications;

    public static ResumeComparaison De(IReadOnlyList<ChangementModeleDto> changements) => new(
        changements.Count(c => c.Nature == NatureChangementDto.Ajout),
        changements.Count(c => c.Nature == NatureChangementDto.Suppression),
        changements.Count(c => c.Nature == NatureChangementDto.Modification));
}
