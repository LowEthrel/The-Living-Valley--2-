using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class SpawnNpcCommand
{
	[JsonPropertyName("name")]
	public string Name { get; set; } = "propose_quest";

	[JsonPropertyName("description")]
	public string Description { get; set; } = "Propose a town rumor quest from safe templates.";

	[JsonPropertyName("parameters")]
	public object Parameters { get; set; } = new
	{
		type = "object",
		properties = new
		{
			template_id = new
			{
				type = "string"
			},
			target = new
			{
				type = "string"
			},
			urgency = new
			{
				type = "string"
			}
		},
		required = new string[3] { "template_id", "target", "urgency" }
	};

	[JsonPropertyName("never_respond_with_message")]
	public bool NeverRespondWithMessage { get; set; } = false;
}
