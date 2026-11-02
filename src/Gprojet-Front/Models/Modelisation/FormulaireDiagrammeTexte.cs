using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>État d'édition d'un diagramme documentaire (texte source, langage, liens vers des tickets).</summary>
public sealed class FormulaireDiagrammeTexte
{
    private static readonly SaisieDiagrammeDtoValidator Validateur = new();

    public TypeDiagrammeDto Type { get; set; }

    public string Nom { get; set; } = "";

    public string SourceTexte { get; set; } = "";

    public LangageDiagrammeDto Langage { get; set; } = LangageDiagrammeDto.Mermaid;

    public uint Version { get; set; }

    public List<CibleLienDiagrammeDto> Liens { get; set; } = [];

    public static FormulaireDiagrammeTexte De(DiagrammeDto d) => new()
    {
        Type = d.Type,
        Nom = d.Nom,
        SourceTexte = d.SourceTexte ?? "",
        Langage = d.Langage ?? LangageDiagrammeDto.Mermaid,
        Version = d.Version,
        Liens = [.. d.Liens ?? []],
    };

    public SaisieDiagrammeDto VersDto() => new(Type, Nom.Trim(), Version, SourceTexte, Langage, [.. Liens]);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
