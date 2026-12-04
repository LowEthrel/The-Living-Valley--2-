using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;

namespace StardewLivingRPG.Api;

public interface IStardewLivingRpgApi
{
	bool IsAiReady { get; }

	string ActiveProvider { get; }

	Task<string?> GenerateTextAsync(string purpose, string systemPrompt, string userPrompt, Func<string, bool>? isAcceptable, CancellationToken ct);

	IReadOnlyList<string> GetVillagerRoster();

	string GetVillagerContext(string npcName);

	string GetVillagerProfile(string npcName);

	IReadOnlyList<string> GetRecentTownEvents(int days);

	string? GetTodaysHeadline();

	IReadOnlyList<string> GetMarketMovers(int count);

	void GetVillagerPair(string npcA, string npcB, out int affinity, out int familiarity, out int tension);

	bool SendVillagerMessage(string npcName, string text, string contextTag, string extraContext);

	bool TryDequeueVillagerReply(string npcName, out string reply);

	bool IsVillagerThinking(string npcName);

	bool TryDequeueMeetupOutcome(out string npcName, out string place, out int time, out bool kept);

	bool TryGetPlannedMeetup(string npcName, out string place, out int daysAhead, out int time);

	void RecordTownEvent(string kind, string summary, string location, int severity, string sourceNpc, string[] tags);

	void RecordVillagerMemory(string npcName, string text, string category);

	bool TryAdjustReputation(string npcName, int delta, string reason);

	void RegisterHudButton(string id, Func<string> tooltip, Texture2D icon, Rectangle iconSource, Action onClick, Func<int>? badgeCount);

	void AddSettingsSection(string sectionId, Func<string> name, Action onSaved);

	void AddToggleSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<bool> get, Action<bool> set);

	void AddNumberSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<float> get, Action<float> set, float min, float max, float step, Func<float, string>? format);

	void AddChoiceSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<string> get, Action<string> set, string[] choices, Func<string, string>? format);

	void AddKeybindSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<SButton> get, Action<SButton> set);
}
