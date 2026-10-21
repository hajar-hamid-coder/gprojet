namespace Gprojet.Backend.Contracts.Organisation;

/// <summary>
/// Règle unique niveau ↔ niveau du parent (direction sans parent, division sous une direction, service sous une division),
/// utilisée par l'orchestration du serveur et par les formulaires du front. Le service métier garde sa propre garde sur les entités
/// (les services ne dépendent pas de Contracts) ; un test vérifie que les deux restent alignées.
/// </summary>
public static class RegleOrganigramme
{
    public static NiveauOrganigramme? ParentAttendu(NiveauOrganigramme niveau) => niveau switch
    {
        NiveauOrganigramme.Direction => null,
        NiveauOrganigramme.Division => NiveauOrganigramme.Direction,
        NiveauOrganigramme.Service => NiveauOrganigramme.Division,
        _ => throw new ArgumentOutOfRangeException(nameof(niveau), niveau, null),
    };

    /// <summary>Message de violation, ou null si le couple est cohérent. <paramref name="niveauParent"/> null = pas de parent.</summary>
    public static string? Verifier(NiveauOrganigramme niveau, NiveauOrganigramme? niveauParent)
    {
        var attendu = ParentAttendu(niveau);
        if (attendu is null)
        {
            return niveauParent is null ? null : "Une direction n'a pas de parent.";
        }

        return niveauParent == attendu ? null : $"Une entité de niveau {niveau} doit être rattachée à une entité de niveau {attendu}.";
    }
}
