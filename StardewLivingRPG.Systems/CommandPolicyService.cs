using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewLivingRPG.Systems;

public sealed class CommandPolicyService
{
	private sealed class CommandPolicyRule
	{
		public bool DefaultAllow { get; }

		public HashSet<string> KnownCommands { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		public HashSet<string> ExplicitlyAllowed { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		public HashSet<string> ExplicitlyDenied { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		public CommandPolicyRule(bool defaultAllow)
		{
			DefaultAllow = defaultAllow;
		}
	}

	private static readonly string[] KnownCommands = new string[17]
	{
		"propose_quest", "adjust_reputation", "shift_interest_influence", "apply_market_modifier", "spread_rumor", "publish_rumor", "publish_article", "record_memory_fact", "record_town_event", "adjust_town_sentiment",
		"update_romance_profile", "propose_micro_date", "agree_meetup", "cancel_meetup", "adjust_npc_pair_emotion", "record_social_incident", "set_npc_pair_flag"
	};

	private static readonly string[] AmbientPrimaryAllowedCommands = new string[4] { "record_town_event", "record_memory_fact", "spread_rumor", "publish_rumor" };

	private static readonly string[] AmbientConditionalCommands = new string[6] { "adjust_reputation", "shift_interest_influence", "apply_market_modifier", "adjust_town_sentiment", "update_romance_profile", "propose_micro_date" };

	private readonly Dictionary<string, CommandPolicyRule> _rules = new Dictionary<string, CommandPolicyRule>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _ambientConditionalEnabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public CommandPolicyService()
	{
		ConfigureRule("default", KnownCommands);
		ConfigureRule("player_chat", KnownCommands);
		ConfigureRule("player_request_board", KnownCommands);
		ConfigureRule("manual_default", KnownCommands);
		ConfigureRule("auto_default", KnownCommands);
		ConfigureRule("npc_autonomy", KnownCommands, new string[5] { "record_memory_fact", "record_town_event", "adjust_npc_pair_emotion", "record_social_incident", "set_npc_pair_flag" }, null, defaultAllow: false);
		ConfigureRule("npc_to_npc_ambient_dialogue", KnownCommands, Array.Empty<string>(), null, defaultAllow: false);
		SetAmbientConditionalCommandsEnabled(Array.Empty<string>());
	}

	public void ConfigureRule(string contextTag, IEnumerable<string>? knownCommands = null, IEnumerable<string>? explicitlyAllowed = null, IEnumerable<string>? explicitlyDenied = null, bool defaultAllow = true)
	{
		string key = NormalizeContextTag(contextTag);
		CommandPolicyRule commandPolicyRule = new CommandPolicyRule(defaultAllow);
		if (knownCommands != null)
		{
			foreach (string knownCommand in knownCommands)
			{
				commandPolicyRule.KnownCommands.Add(NormalizeCommand(knownCommand));
			}
		}
		if (explicitlyAllowed != null)
		{
			foreach (string item in explicitlyAllowed)
			{
				commandPolicyRule.ExplicitlyAllowed.Add(NormalizeCommand(item));
			}
		}
		if (explicitlyDenied != null)
		{
			foreach (string item2 in explicitlyDenied)
			{
				commandPolicyRule.ExplicitlyDenied.Add(NormalizeCommand(item2));
			}
		}
		_rules[key] = commandPolicyRule;
	}

	public CommandPolicyDecision Evaluate(string? contextTag, string? command)
	{
		string text = NormalizeCommand(command);
		if (string.IsNullOrWhiteSpace(text))
		{
			return new CommandPolicyDecision(Allowed: false, NormalizeContextTag(contextTag), string.Empty, "E_POLICY_COMMAND_MISSING");
		}
		string text2 = ResolveContextTag(contextTag);
		CommandPolicyRule commandPolicyRule = (_rules.TryGetValue(text2, out CommandPolicyRule value) ? value : _rules["default"]);
		if (commandPolicyRule.KnownCommands.Count > 0 && !commandPolicyRule.KnownCommands.Contains(text))
		{
			return new CommandPolicyDecision(Allowed: false, text2, text, "E_POLICY_COMMAND_UNKNOWN");
		}
		if (commandPolicyRule.ExplicitlyDenied.Contains(text))
		{
			return new CommandPolicyDecision(Allowed: false, text2, text, "E_POLICY_DENY_RULE");
		}
		if (commandPolicyRule.ExplicitlyAllowed.Count > 0)
		{
			bool flag = commandPolicyRule.ExplicitlyAllowed.Contains(text);
			return new CommandPolicyDecision(flag, text2, text, flag ? "OK" : "E_POLICY_NOT_ALLOWED");
		}
		return new CommandPolicyDecision(commandPolicyRule.DefaultAllow, text2, text, commandPolicyRule.DefaultAllow ? "OK" : "E_POLICY_NOT_ALLOWED");
	}

	public string BuildPromptRule(string? contextTag)
	{
		string text = ResolveContextTag(contextTag);
		CommandPolicyRule commandPolicyRule = (_rules.TryGetValue(text, out CommandPolicyRule value) ? value : _rules["default"]);
		string[] allowed = ResolveAllowedCommands(commandPolicyRule).ToArray();
		string[] array = commandPolicyRule.KnownCommands.Where((string command) => !allowed.Contains(command, StringComparer.OrdinalIgnoreCase)).OrderBy((string command) => command, StringComparer.OrdinalIgnoreCase).ToArray();
		return string.Join(" ", "COMMAND_POLICY_RULE: Context '" + text + "'.", (allowed.Length == 0) ? "AllowedCommands=[none]." : ("AllowedCommands=[" + string.Join(", ", allowed) + "]."), (array.Length == 0) ? "BlockedCommands=[none]." : ("BlockedCommands=[" + string.Join(", ", array) + "]."), "If a command is blocked, do not emit it; reply in-character without that command.");
	}

	public void SetAmbientConditionalCommandsEnabled(IEnumerable<string>? commandsToEnable)
	{
		_ambientConditionalEnabled.Clear();
		if (commandsToEnable != null)
		{
			foreach (string item in commandsToEnable)
			{
				string text = NormalizeCommand(item);
				if (AmbientConditionalCommands.Contains(text, StringComparer.OrdinalIgnoreCase))
				{
					_ambientConditionalEnabled.Add(text);
				}
			}
		}
		string[] explicitlyAllowed = AmbientPrimaryAllowedCommands.Concat(_ambientConditionalEnabled).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		string[] explicitlyDenied = AmbientConditionalCommands.Where((string command) => !_ambientConditionalEnabled.Contains(command)).ToArray();
		ConfigureRule("npc_to_npc_ambient", KnownCommands, explicitlyAllowed, explicitlyDenied, defaultAllow: false);
	}

	public IReadOnlyList<string> GetAmbientConditionalCommandsEnabled()
	{
		return _ambientConditionalEnabled.OrderBy((string command) => command, StringComparer.OrdinalIgnoreCase).ToArray();
	}

	private static IEnumerable<string> ResolveAllowedCommands(CommandPolicyRule rule)
	{
		if (rule.ExplicitlyAllowed.Count > 0)
		{
			foreach (string item in rule.ExplicitlyAllowed.Where((string command) => !rule.ExplicitlyDenied.Contains(command)).OrderBy((string command) => command, StringComparer.OrdinalIgnoreCase))
			{
				yield return item;
			}
		}
		else
		{
			if (!rule.DefaultAllow)
			{
				yield break;
			}
			foreach (string item2 in rule.KnownCommands.Where((string command) => !rule.ExplicitlyDenied.Contains(command)).OrderBy((string command) => command, StringComparer.OrdinalIgnoreCase))
			{
				yield return item2;
			}
		}
	}

	private string ResolveContextTag(string? contextTag)
	{
		string text = NormalizeContextTag(contextTag);
		if (_rules.ContainsKey(text))
		{
			return text;
		}
		if (text.StartsWith("manual_", StringComparison.OrdinalIgnoreCase) && _rules.ContainsKey("manual_default"))
		{
			return "manual_default";
		}
		if (text.StartsWith("auto_", StringComparison.OrdinalIgnoreCase) && _rules.ContainsKey("auto_default"))
		{
			return "auto_default";
		}
		return "default";
	}

	private static string NormalizeContextTag(string? contextTag)
	{
		string text = (contextTag ?? string.Empty).Trim();
		return string.IsNullOrWhiteSpace(text) ? "player_chat" : text.ToLowerInvariant();
	}

	private static string NormalizeCommand(string? command)
	{
		return (command ?? string.Empty).Trim().ToLowerInvariant();
	}
}
