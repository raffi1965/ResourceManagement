using System.Text.Json.Serialization;

namespace ResourceManager.AgentTools.Employee;

public sealed record EmployeeResume
{
    [JsonPropertyName("profile")]
    public Profile Profile { get; init; } = new();

    [JsonPropertyName("summary")]
    public List<string> Summary { get; init; } = new();

    [JsonPropertyName("coreSkills")]
    public List<SkillCategory> CoreSkills { get; init; } = new();

    [JsonPropertyName("certifications")]
    public List<Certification> Certifications { get; init; } = new();

    [JsonPropertyName("experience")]
    public List<Experience> Experience { get; init; } = new();

    [JsonPropertyName("languages")]
    public List<Language> Languages { get; init; } = new();

    [JsonPropertyName("education")]
    public List<Education> Education { get; init; } = new();
}

public sealed record Profile
{
    [JsonPropertyName("fullName")]
    public string FullName { get; init; } = string.Empty;

    [JsonPropertyName("headline")]
    public string Headline { get; init; } = string.Empty;

    [JsonPropertyName("keywords")]
    public List<string> Keywords { get; init; } = new();

    [JsonPropertyName("location")]
    public string Location { get; init; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("links")]
    public List<Link> Links { get; init; } = new();
}

public sealed record Link
{
    [JsonPropertyName("label")]
    public string Label { get; init; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;
}

public sealed record SkillCategory
{
    [JsonPropertyName("category")]
    public string Category { get; init; } = string.Empty;

    [JsonPropertyName("items")]
    public List<string> Items { get; init; } = new();
}

public sealed record Certification
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("earned")]
    public string Earned { get; init; } = string.Empty;

    /// <summary>"active" or "expired".</summary>
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;
}

public sealed record Experience
{
    [JsonPropertyName("company")]
    public string Company { get; init; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    [JsonPropertyName("location")]
    public string Location { get; init; } = string.Empty;

    [JsonPropertyName("startDate")]
    public string StartDate { get; init; } = string.Empty;

    /// <summary>Null when the position is current.</summary>
    [JsonPropertyName("endDate")]
    public string? EndDate { get; init; }

    [JsonPropertyName("isCurrent")]
    public bool IsCurrent { get; init; }

    [JsonPropertyName("project")]
    public Project? Project { get; init; }

    [JsonPropertyName("highlights")]
    public List<string> Highlights { get; init; } = new();

    [JsonPropertyName("stack")]
    public List<string> Stack { get; init; } = new();

    [JsonPropertyName("integrations")]
    public List<string> Integrations { get; init; } = new();
}

public sealed record Project
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("teamSize")]
    public int? TeamSize { get; init; }

    [JsonPropertyName("teamRole")]
    public string? TeamRole { get; init; }
}

public sealed record Language
{
    [JsonPropertyName("language")]
    public string Name { get; init; } = string.Empty;

    /// <summary>"native", "fluent", "professional", "conversational" or "basic".</summary>
    [JsonPropertyName("level")]
    public string Level { get; init; } = string.Empty;
}

public sealed record Education
{
    [JsonPropertyName("institution")]
    public string Institution { get; init; } = string.Empty;

    [JsonPropertyName("degree")]
    public string Degree { get; init; } = string.Empty;

    [JsonPropertyName("field")]
    public string Field { get; init; } = string.Empty;

    [JsonPropertyName("startYear")]
    public int StartYear { get; init; }

    [JsonPropertyName("endYear")]
    public int EndYear { get; init; }
}
