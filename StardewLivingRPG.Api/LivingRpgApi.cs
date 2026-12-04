using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;

namespace StardewLivingRPG.Api;

public sealed class LivingRpgApi : IStardewLivingRpgApi
{
	private readonly IStardewLivingRpgApi _inner;

	public bool IsAiReady => _inner.IsAiReady;

	public string ActiveProvider => _inner.ActiveProvider;

	internal LivingRpgApi(IStardewLivingRpgApi inner)
	{
		_inner = inner;
	}

	public Task<string?> GenerateTextAsync(string purpose, string systemPrompt, string userPrompt, Func<string, bool>? isAcceptable, CancellationToken ct)
	{
		return _inner.GenerateTextAsync(purpose, systemPrompt, userPrompt, isAcceptable, ct);
	}

	public IReadOnlyList<string> GetVillagerRoster()
	{
		return _inner.GetVillagerRoster();
	}

	public string GetVillagerContext(string npcName)
	{
		return _inner.GetVillagerContext(npcName);
	}

	public string GetVillagerProfile(string npcName)
	{
		return _inner.GetVillagerProfile(npcName);
	}

	public IReadOnlyList<string> GetRecentTownEvents(int days)
	{
		return _inner.GetRecentTownEvents(days);
	}

	public string? GetTodaysHeadline()
	{
		return _inner.GetTodaysHeadline();
	}

	public IReadOnlyList<string> GetMarketMovers(int count)
	{
		return _inner.GetMarketMovers(count);
	}

	public void GetVillagerPair(string npcA, string npcB, out int affinity, out int familiarity, out int tension)
	{
		_inner.GetVillagerPair(npcA, npcB, out affinity, out familiarity, out tension);
	}

	public bool SendVillagerMessage(string npcName, string text, string contextTag, string extraContext)
	{
		return _inner.SendVillagerMessage(npcName, text, contextTag, extraContext);
	}

	public bool TryDequeueVillagerReply(string npcName, out string reply)
	{
		return _inner.TryDequeueVillagerReply(npcName, out reply);
	}

	public bool IsVillagerThinking(string npcName)
	{
		return _inner.IsVillagerThinking(npcName);
	}

	public bool TryDequeueMeetupOutcome(out string npcName, out string place, out int time, out bool kept)
	{
		return _inner.TryDequeueMeetupOutcome(out npcName, out place, out time, out kept);
	}

	public bool TryGetPlannedMeetup(string npcName, out string place, out int daysAhead, out int time)
	{
		return _inner.TryGetPlannedMeetup(npcName, out place, out daysAhead, out time);
	}

	public void RecordTownEvent(string kind, string summary, string location, int severity, string sourceNpc, string[] tags)
	{
		_inner.RecordTownEvent(kind, summary, location, severity, sourceNpc, tags);
	}

	public void RecordVillagerMemory(string npcName, string text, string category)
	{
		_inner.RecordVillagerMemory(npcName, text, category);
	}

	public bool TryAdjustReputation(string npcName, int delta, string reason)
	{
		return _inner.TryAdjustReputation(npcName, delta, reason);
	}

	public void RegisterHudButton(string id, Func<string> tooltip, Texture2D icon, Rectangle iconSource, Action onClick, Func<int>? badgeCount)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		_inner.RegisterHudButton(id, tooltip, icon, iconSource, onClick, badgeCount);
	}

	public void AddSettingsSection(string sectionId, Func<string> name, Action onSaved)
	{
		_inner.AddSettingsSection(sectionId, name, onSaved);
	}

	public void AddToggleSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<bool> get, Action<bool> set)
	{
		_inner.AddToggleSetting(sectionId, id, name, tooltip, get, set);
	}

	public void AddNumberSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<float> get, Action<float> set, float min, float max, float step, Func<float, string>? format)
	{
		_inner.AddNumberSetting(sectionId, id, name, tooltip, get, set, min, max, step, format);
	}

	public void AddChoiceSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<string> get, Action<string> set, string[] choices, Func<string, string>? format)
	{
		_inner.AddChoiceSetting(sectionId, id, name, tooltip, get, set, choices, format);
	}

	public void AddKeybindSetting(string sectionId, string id, Func<string> name, Func<string> tooltip, Func<SButton> get, Action<SButton> set)
	{
		_inner.AddKeybindSetting(sectionId, id, name, tooltip, get, set);
	}
}
