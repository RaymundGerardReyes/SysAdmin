namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

public sealed class CrmIntelligenceOptions
{
    public const string SectionName = "Reporting:CrmIntelligence";

    /// <summary>
    /// Centralized full-name exclusions applied uniformly to Task Owner (Upcoming Itineraries)
    /// and Done By / Schedule Owner (Activity Intelligence) before any metrics or rendering.
    /// </summary>
    public string[] ExcludedActors { get; set; } = [];

    public int MaxRows { get; set; } = 200_000;
}
