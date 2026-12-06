using System.Text.Json.Serialization;

namespace ResourceManager.AgentTools.Employee;

public sealed class EmployeeResume
{
    [JsonPropertyName("profile")]
    public Profile Profile { get; set; } = new();

    [JsonPropertyName("summary")]
    public List<string> Summary { get; set; } = new();

    [JsonPropertyName("coreSkills")]
    public List<SkillCategory> CoreSkills { get; set; } = new();

    [JsonPropertyName("certifications")]
    public List<Certification> Certifications { get; set; } = new();

    [JsonPropertyName("experience")]
    public List<Experience> Experience { get; set; } = new();

    [JsonPropertyName("languages")]
    public List<Language> Languages { get; set; } = new();

    [JsonPropertyName("education")]
    public List<Education> Education { get; set; } = new();
}

public sealed class Profile
{
    [JsonPropertyName("fullName")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("headline")]
    public string Headline { get; set; } = string.Empty;

    [JsonPropertyName("keywords")]
    public List<string> Keywords { get; set; } = new();

    [JsonPropertyName("location")]
    public string Location { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("links")]
    public List<Link> Links { get; set; } = new();
}

public sealed class Link
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}

public sealed class SkillCategory
{
    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("items")]
    public List<string> Items { get; set; } = new();
}

public sealed class Certification
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("earned")]
    public string Earned { get; set; } = string.Empty;

    /// <summary>"active" or "expired".</summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

public sealed class Experience
{
    [JsonPropertyName("company")]
    public string Company { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("location")]
    public string Location { get; set; } = string.Empty;

    [JsonPropertyName("startDate")]
    public string StartDate { get; set; } = string.Empty;

    /// <summary>Null when the position is current.</summary>
    [JsonPropertyName("endDate")]
    public string? EndDate { get; set; }

    [JsonPropertyName("isCurrent")]
    public bool IsCurrent { get; set; }

    [JsonPropertyName("project")]
    public Project? Project { get; set; }

    [JsonPropertyName("highlights")]
    public List<string> Highlights { get; set; } = new();

    [JsonPropertyName("stack")]
    public List<string> Stack { get; set; } = new();

    [JsonPropertyName("integrations")]
    public List<string> Integrations { get; set; } = new();
}

public sealed class Project
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("teamSize")]
    public int? TeamSize { get; set; }

    [JsonPropertyName("teamRole")]
    public string? TeamRole { get; set; }
}

public sealed class Language
{
    [JsonPropertyName("language")]
    public string Name { get; set; } = string.Empty;

    /// <summary>"native", "fluent", "professional", "conversational" or "basic".</summary>
    [JsonPropertyName("level")]
    public string Level { get; set; } = string.Empty;
}

public sealed class Education
{
    [JsonPropertyName("institution")]
    public string Institution { get; set; } = string.Empty;

    [JsonPropertyName("degree")]
    public string Degree { get; set; } = string.Empty;

    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    [JsonPropertyName("startYear")]
    public int StartYear { get; set; }

    [JsonPropertyName("endYear")]
    public int EndYear { get; set; }
}

