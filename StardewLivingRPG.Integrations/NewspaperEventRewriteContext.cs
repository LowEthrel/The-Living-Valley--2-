using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class NewspaperEventRewriteContext
{
	[JsonPropertyName("season")]
	public string Season { get; set; } = "spring";

	[JsonPropertyName("day")]
	public int Day { get; set; }

	[JsonPropertyName("year")]
	public int Year { get; set; } = 1;

	[JsonPropertyName("event_day")]
	public int EventDay { get; set; }

	[JsonPropertyName("event_kind")]
	public string EventKind { get; set; } = "incident";

	[JsonPropertyName("event_location")]
	public string EventLocation { get; set; } = string.Empty;

	[JsonPropertyName("event_visibility")]
	public string EventVisibility { get; set; } = "local";

	[JsonPropertyName("event_severity")]
	public int EventSeverity { get; set; } = 1;

	[JsonPropertyName("source_summary")]
	public string SourceSummary { get; set; } = string.Empty;

	[JsonPropertyName("required_day_label")]
	public string RequiredDayLabel { get; set; } = string.Empty;

	[JsonPropertyName("original_title")]
	public string OriginalTitle { get; set; } = string.Empty;

	[JsonPropertyName("original_content")]
	public string OriginalContent { get; set; } = string.Empty;
}
