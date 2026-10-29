namespace Gprojet.Front.Models.Temps;

/// <summary>Carte de chaleur agents x semaines ; <paramref name="SemainesEnEchec"/> = semaines dont l'appel a échoué (cellules vides).</summary>
public sealed record CarteCharge(IReadOnlyList<DateOnly> Semaines, IReadOnlyList<LigneCarteCharge> Agents, IReadOnlyList<DateOnly> SemainesEnEchec);
