using System;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ResourceManager.Models;

public class RootDispatcherDecision
{
    [property: Description("The target agent to route to: 'salary' or 'department'")]
    [property: JsonPropertyName("targetAgent")]
    public required string TargetAgent { get; set; }

    [property: Description("A brief one-sentence summary of the customer's issue")]
    [property: JsonPropertyName("summary")]
    public required string Summary { get; set; }

    [property: Description("Confidence score from 0.0 to 1.0 indicating how certain the routing is")]
    [property: JsonPropertyName("confidence")]
    public required double Confidence { get; set; }

    [property: Description("The disclaimer for the response")]
    [property: JsonPropertyName("disclaimer")]
    public string? Disclaimer { get; set; }

    /// <summary>The original conversation, carried along so the routed agent sees the user's request. Not part of the model's JSON.</summary>
    [JsonIgnore]
    public List<Microsoft.Extensions.AI.ChatMessage> Messages { get; set; } = [];
}
