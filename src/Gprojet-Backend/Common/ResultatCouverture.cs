namespace Gprojet.Backend.Common;

public sealed record ResultatCouverture(int Total, int Couvertes, int Passees, int EnEchec, decimal Pourcentage, IReadOnlyList<LigneCouvertureTest> Lignes);
