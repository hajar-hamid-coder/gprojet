using FluentValidation;
using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie de l'assistant de création ; chaque étape est validée par les règles partagées de <see cref="CreerProjetDtoValidator"/>.</summary>
public sealed class FormulaireProjet
{
    public const int EtapeIdentification = 0;
    public const int EtapeCadrage = 1;
    public const int EtapeEntite = 2;
    public const int EtapeRecapitulatif = 3;

    private static readonly CreerProjetDtoValidator Validateur = new();

    private static readonly string[][] ProprietesParEtape =
    [
        [nameof(CreerProjetDto.Intitule), nameof(CreerProjetDto.TypeProjetId), nameof(CreerProjetDto.Priorite), nameof(CreerProjetDto.Classification)],
        [nameof(CreerProjetDto.DateDebutPrevue), nameof(CreerProjetDto.DateFinPrevue)],
        [nameof(CreerProjetDto.EntiteId)],
        [],
    ];

    public string Intitule { get; set; } = "";

    public Guid? TypeProjetId { get; set; }

    public PrioriteProjet Priorite { get; set; } = PrioriteProjet.Normale;

    public ClassificationProjet Classification { get; set; } = ClassificationProjet.Interne;

    public string? Description { get; set; }

    public string? Objectifs { get; set; }

    public string? Perimetre { get; set; }

    public DateOnly? DateDebutPrevue { get; set; }

    public DateOnly? DateFinPrevue { get; set; }

    public Guid? EntiteId { get; set; }

    public CreerProjetDto VersDto() => new(
        Intitule.Trim(), TypeProjetId ?? Guid.Empty, Vide(Description), Vide(Objectifs), Vide(Perimetre),
        Priorite, Classification, DateDebutPrevue, DateFinPrevue, EntiteId);

    /// <summary>Règles de l'étape seule ; le récapitulatif revalide tout.</summary>
    public ValidationResult ValiderEtape(int etape) => etape == EtapeRecapitulatif
        ? Validateur.Validate(VersDto())
        : Validateur.Validate(VersDto(), o => o.IncludeProperties(ProprietesParEtape[etape]));

    private static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
