using System.Text.Json.Serialization;

namespace ResourceManager.AgentTools.Employee.Models;

public sealed record EmployeeResume
{
    [JsonPropertyName("fullName")]
    public string FullName { get; init; } = string.Empty;

    [JsonPropertyName("location")]
    public string? Location { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("linkedIn")]
    public string? LinkedIn { get; init; }

    [JsonPropertyName("profile")]
    public string Profile { get; init; } = string.Empty;

    [JsonPropertyName("coreSkills")]
    public List<SkillCategory> CoreSkills { get; init; } = [];

    [JsonPropertyName("certifications")]
    public List<Certification> Certifications { get; init; } = [];

    [JsonPropertyName("professionalExperience")]
    public List<Experience> ProfessionalExperience { get; init; } = [];

    [JsonPropertyName("education")]
    public List<Education> Education { get; init; } = [];
}

public sealed record SkillCategory
{
    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("items")]
    public List<string> Items { get; init; } = [];
}

public sealed record Certification
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("earned")]
    public string? Earned { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }
}

public sealed record Experience
{
    [JsonPropertyName("company")]
    public string Company { get; init; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    [JsonPropertyName("startDate")]
    public string StartDate { get; init; } = string.Empty;

    /// <summary>Null or "Present" when the position is current.</summary>
    [JsonPropertyName("endDate")]
    public string? EndDate { get; init; }

    [JsonPropertyName("highlights")]
    public List<string> Highlights { get; init; } = [];

    [JsonPropertyName("tech")]
    public List<string> Tech { get; init; } = [];
}

public sealed record Education
{
    [JsonPropertyName("institution")]
    public string Institution { get; init; } = string.Empty;

    [JsonPropertyName("degree")]
    public string? Degree { get; init; }

    [JsonPropertyName("field")]
    public string? Field { get; init; }

    [JsonPropertyName("startYear")]
    public int? StartYear { get; init; }

    [JsonPropertyName("endYear")]
    public int? EndYear { get; init; }
}
