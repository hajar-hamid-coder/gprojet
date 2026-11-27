namespace Gprojet.Backend.Services.Commun;

/// <summary>Codes stables des types de notification (colonne <c>commun.notification.type</c>) ; liste exhaustive des préférences.</summary>
public static class TypesNotification
{
    public const string AffectationRecue = "AFFECTATION_RECUE";
    public const string AffectationReponse = "AFFECTATION_REPONSE";
    public const string Mention = "MENTION";
    public const string ValidationDemandee = "VALIDATION_DEMANDEE";
    public const string ValidationResultat = "VALIDATION_RESULTAT";
    public const string AlerteNonAffectation = "ALERTE_NON_AFFECTATION";
    public const string AlerteCharge = "ALERTE_CHARGE";
    public const string FinProjetGlissee = "FIN_PROJET_GLISSEE";
    public const string StatutSuivi = "STATUT_ELEMENT_SUIVI";
    public const string Automatisation = "AUTOMATISATION";

    public static readonly IReadOnlyList<string> Tous =
    [
        AffectationRecue, AffectationReponse, Mention, ValidationDemandee, ValidationResultat, AlerteNonAffectation, AlerteCharge, FinProjetGlissee, StatutSuivi, Automatisation,
    ];
}
