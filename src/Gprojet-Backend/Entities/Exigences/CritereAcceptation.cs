namespace Gprojet.Backend.Entities.Exigences;

/// <summary>Table exigences.critere_acceptation : critère d'acceptation Gherkin d'une user story (Étant donné / Quand / Alors).</summary>
public class CritereAcceptation : EntiteAuditable
{
    public Guid UserStoryId { get; set; }

    public short Ordre { get; set; }

    public string EtantDonne { get; set; } = null!;

    public string Quand { get; set; } = null!;

    public string Alors { get; set; } = null!;

    public UserStory UserStory { get; set; } = null!;
}
