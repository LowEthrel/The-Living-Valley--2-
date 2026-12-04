using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class FarmhandService
{
	private readonly IMonitor _monitor;

	private readonly ScheduleOverrideService _scheduleOverrideService;

	private readonly Dictionary<string, FarmhandWorker> _activeWorkers = new Dictionary<string, FarmhandWorker>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _absentToday = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private const int AbsentGuardIntervalTicks = 60;

	private static readonly string[] HouseUpgradeMemberCandidates = new string[2] { "HouseUpgradeLevel", "houseUpgradeLevel" };

	private static readonly Dictionary<string, FarmhandWorkerTemplate> Templates = new Dictionary<string, FarmhandWorkerTemplate>(StringComparer.OrdinalIgnoreCase)
	{
		["Rowan"] = new FarmhandWorkerTemplate("Rowan", "Crop specialist. Shy and methodical. Quiet dialogue.", 7, 0, "fall", 3),
		["Thora"] = new FarmhandWorkerTemplate("Thora", "Animal handler. Gruff but kind. From the mountains.", 0, 7, "spring", 21),
		["Piper"] = new FarmhandWorkerTemplate("Piper", "Generalist. Cheerful and energetic. City-bred, now rooted in town.", 4, 2, "summer", 14)
	};

	public bool AnyAbsentToday => _absentToday.Count > 0;

	public FarmhandService(IMonitor monitor, ScheduleOverrideService scheduleOverrideService)
	{
		_monitor = monitor;
		_scheduleOverrideService = scheduleOverrideService;
	}

	public IReadOnlyDictionary<string, FarmhandWorkerTemplate> GetTemplates()
	{
		return Templates;
	}

	public string GetTemplateDescription(string npcId)
	{
		if (!Templates.TryGetValue(npcId, out FarmhandWorkerTemplate value))
		{
			return npcId;
		}
		return I18n.Get("farmhand.template." + npcId.ToLowerInvariant() + ".description", value.Description);
	}

	public int GetMaxWorkers()
	{
		int num = TryResolveHouseUpgradeLevel();
		return Math.Clamp(num + 1, 1, 3);
	}

	public int CalculateWage(string npcId)
	{
		if (!Templates.TryGetValue(npcId, out FarmhandWorkerTemplate value))
		{
			return 0;
		}
		int num = Math.Max(value.FarmingSkill, value.RanchingSkill);
		return 250 + num * 75;
	}

	public bool TryHire(FarmhandState state, string npcId)
	{
		if (!Context.IsMainPlayer)
		{
			_monitor.Log("Farmhand hiring is only available to the host player.", (LogLevel)3);
			return false;
		}
		if (!Templates.ContainsKey(npcId))
		{
			_monitor.Log(I18n.Get("farmhand.service.error.unknown_template", "Unknown farmhand template: " + npcId, new
			{
				npc = npcId
			}), (LogLevel)3);
			return false;
		}
		int num = Enumerable.Count(state.Workers.Values, (FarmhandWorkerState w) => w.IsHired);
		if (num >= GetMaxWorkers())
		{
			_monitor.Log(I18n.Get("farmhand.service.error.max_workers", $"Cannot hire {npcId}: max workers ({GetMaxWorkers()}) reached.", new
			{
				npc = npcId,
				maxWorkers = GetMaxWorkers()
			}), (LogLevel)3);
			return false;
		}
		if (state.Workers.ContainsKey(npcId) && state.Workers[npcId].IsHired)
		{
			_monitor.Log(I18n.Get("farmhand.service.error.already_hired", npcId + " is already hired.", new
			{
				npc = npcId
			}), (LogLevel)3);
			return false;
		}
		if (ResolveNpc(npcId) == null)
		{
			_monitor.Log(I18n.Get("farmhand.service.error.npc_missing", "Cannot hire " + npcId + ": their NPC data is not currently available.", new
			{
				npc = npcId
			}), (LogLevel)3);
			return false;
		}
		int num2 = CalculateWage(npcId);
		if (Game1.player.Money < num2)
		{
			_monitor.Log(I18n.Get("farmhand.service.error.insufficient_money", $"Cannot hire {npcId}: need {num2}g upfront, have {Game1.player.Money}g.", new
			{
				npc = npcId,
				wage = num2,
				money = Game1.player.Money
			}), (LogLevel)3);
			return false;
		}
		Farmer player = Game1.player;
		player.Money -= num2;
		FarmhandWorkerTemplate farmhandWorkerTemplate = Templates[npcId];
		FarmhandWorkerState farmhandWorkerState = (state.Workers.TryGetValue(npcId, out FarmhandWorkerState value) ? value : null);
		state.Workers[farmhandWorkerTemplate.NpcId] = new FarmhandWorkerState
		{
			NpcId = farmhandWorkerTemplate.NpcId,
			IsHired = true,
			FarmingSkill = farmhandWorkerTemplate.FarmingSkill,
			RanchingSkill = farmhandWorkerTemplate.RanchingSkill,
			DailyWage = num2,
			DaysWorked = (farmhandWorkerState?.DaysWorked ?? 0),
			HireDay = Game1.Date.TotalDays,
			WasUnpaidYesterday = false,
			HasPrepaidNextWorkday = true,
			IsPrepayLocked = false,
			WasOnDutyToday = false,
			CompletedWorkToday = false
		};
		_monitor.Log(I18n.Get("farmhand.service.info.hired", $"Hired {npcId} for {num2}g/day.", new
		{
			npc = npcId,
			wage = num2
		}), (LogLevel)2);
		return true;
	}

	public bool TryFire(FarmhandState state, string npcId)
	{
		if (!Context.IsMainPlayer)
		{
			return false;
		}
		if (!state.Workers.TryGetValue(npcId, out FarmhandWorkerState value) || !value.IsHired)
		{
			return false;
		}
		bool flag = value.HasPrepaidNextWorkday && !value.IsPrepayLocked && !value.WasOnDutyToday && !value.CompletedWorkToday;
		bool flag2 = value.HasPrepaidNextWorkday && value.IsPrepayLocked && !value.CompletedWorkToday;
		if (flag)
		{
			Farmer player = Game1.player;
			player.Money += value.DailyWage;
			value.HasPrepaidNextWorkday = false;
			value.IsPrepayLocked = false;
		}
		else if (flag2)
		{
			value.HasPrepaidNextWorkday = false;
			value.IsPrepayLocked = false;
		}
		value.IsHired = false;
		if (_activeWorkers.TryGetValue(npcId, out FarmhandWorker value2))
		{
			value2.DismissNow();
			if (!value2.IsActive)
			{
				_activeWorkers.Remove(npcId);
			}
		}
		string text;
		if (flag)
		{
			text = I18n.Get("farmhand.service.info.fired_refund", "Fired " + npcId + ". Refunded unused prepaid shift.", new
			{
				npc = npcId
			});
		}
		else
		{
			text = (flag2 ? I18n.Get("farmhand.service.info.fired_forfeit", "Fired " + npcId + ". Locked prepaid shift was forfeited.", new
			{
				npc = npcId
			}) : I18n.Get("farmhand.service.info.fired", "Fired " + npcId + ".", new
			{
				npc = npcId
			}));
		}
		_monitor.Log(text, (LogLevel)2);
		return true;
	}

	public void OnDayStarted(FarmhandState state)
	{
		if (!Context.IsMainPlayer)
		{
			return;
		}
		_activeWorkers.Clear();
		Farm farm = Game1.getFarm();
		if (farm == null)
		{
			return;
		}
		foreach (KeyValuePair<string, FarmhandWorkerState> worker in state.Workers)
		{
			worker.Value.WasOnDutyToday = false;
			worker.Value.CompletedWorkToday = false;
			if (!worker.Value.IsHired)
			{
				continue;
			}
			if (worker.Value.WagePendingMorning)
			{
				worker.Value.WagePendingMorning = false;
				int dailyWage = worker.Value.DailyWage;
				if (Game1.player.Money >= dailyWage)
				{
					Farmer player = Game1.player;
					player.Money -= dailyWage;
					worker.Value.DaysWorked++;
					state.TotalWagesPaid += dailyWage;
					_monitor.Log(I18n.Get("farmhand.service.info.wage_paid", $"Paid {worker.Key} {dailyWage}g for yesterday's work.", new
					{
						npc = worker.Key,
						wage = dailyWage
					}), (LogLevel)2);
				}
				else
				{
					worker.Value.WasUnpaidYesterday = true;
					_monitor.Log(I18n.Get("farmhand.service.error.could_not_pay", $"Could not pay {worker.Key} ({dailyWage}g). They may quit tomorrow.", new
					{
						npc = worker.Key,
						wage = dailyWage
					}), (LogLevel)3);
				}
			}
			if (worker.Value.WasUnpaidYesterday)
			{
				worker.Value.IsHired = false;
				worker.Value.WasUnpaidYesterday = false;
				_monitor.Log(I18n.Get("farmhand.service.info.quit_unpaid", worker.Key + " quit because they weren't paid yesterday.", new
				{
					npc = worker.Key
				}), (LogLevel)2);
				continue;
			}
			string workBlockedReason = FarmhandWorker.GetWorkBlockedReason();
			if (workBlockedReason != null)
			{
				_monitor.Log(I18n.Get("farmhand.service.info.day_off", worker.Key + " can't work today (" + workBlockedReason + "); their prepaid shift carries over.", new
				{
					npc = worker.Key,
					reason = workBlockedReason
				}), (LogLevel)2);
				continue;
			}
			FarmhandWorker farmhandWorker = new FarmhandWorker(worker.Value, _monitor, _scheduleOverrideService);
			bool flag = farmhandWorker.OnDayStart((GameLocation?)(object)farm);
			_monitor.Log($"[farmhand] OnDayStarted: {worker.Key} hired={worker.Value.IsHired} workerStarted={flag}", (LogLevel)1);
			if (flag)
			{
				_activeWorkers[worker.Key] = farmhandWorker;
			}
		}
	}

	public void RefreshPresenceForDay(FarmhandState state, bool showUnhiredAroundTown, bool farmhandsEnabled = true)
	{
		_absentToday.Clear();
		if (!Context.IsMainPlayer || (farmhandsEnabled & showUnhiredAroundTown))
		{
			return;
		}
		foreach (string key in Templates.Keys)
		{
			if (!farmhandsEnabled || !state.Workers.TryGetValue(key, out FarmhandWorkerState value) || !value.IsHired)
			{
				_absentToday.Add(key);
				NPC val = ResolveNpc(key);
				if (val != null)
				{
					KeepInWarpRoom(val);
				}
			}
		}
		if (_absentToday.Count > 0)
		{
			_monitor.Log("[farmhand] Away from the valley today: " + string.Join(", ", _absentToday) + ".", (LogLevel)1);
		}
	}

	public bool IsAbsentToday(string npcId)
	{
		return _absentToday.Contains(npcId);
	}

	private void KeepInWarpRoom(NPC npc)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		npc.ClearSchedule();
		((Character)npc).controller = null;
		((Character)npc).Halt();
		string warpRoomName = GetWarpRoomName(((Character)npc).Name);
		GameLocation currentLocation = ((Character)npc).currentLocation;
		if (!string.Equals((currentLocation != null) ? currentLocation.Name : null, warpRoomName, StringComparison.OrdinalIgnoreCase))
		{
			Game1.warpCharacter(npc, warpRoomName, new Vector2(3f, 3f));
		}
	}

	private static string GetWarpRoomName(string npcId)
	{
		return "Custom_" + npcId + "_WarpRoom";
	}

	public void OnUpdateTicked()
	{
		if (!Context.IsMainPlayer || Game1.eventUp)
		{
			return;
		}
		if (_absentToday.Count > 0 && Game1.ticks % 60 == 0)
		{
			foreach (string item in _absentToday)
			{
				NPC val = ResolveNpc(item);
				if (val != null)
				{
					GameLocation currentLocation = ((Character)val).currentLocation;
					if (!string.Equals((currentLocation != null) ? currentLocation.Name : null, GetWarpRoomName(item), StringComparison.OrdinalIgnoreCase))
					{
						IMonitor monitor = _monitor;
						DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(66, 2);
						defaultInterpolatedStringHandler.AppendLiteral("[farmhand] ");
						defaultInterpolatedStringHandler.AppendFormatted(item);
						defaultInterpolatedStringHandler.AppendLiteral(" left their warp room while away (");
						GameLocation currentLocation2 = ((Character)val).currentLocation;
						defaultInterpolatedStringHandler.AppendFormatted(((currentLocation2 != null) ? currentLocation2.Name : null) ?? "(none)");
						defaultInterpolatedStringHandler.AppendLiteral("); sending them back.");
						monitor.Log(defaultInterpolatedStringHandler.ToStringAndClear(), (LogLevel)1);
						KeepInWarpRoom(val);
					}
				}
			}
		}
		Farm farm = Game1.getFarm();
		if (farm == null)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (FarmhandWorker value in _activeWorkers.Values)
		{
			value.Tick((GameLocation)(object)farm);
			if (!value.IsActive)
			{
				list.Add(value.NpcId);
			}
		}
		foreach (string item2 in list)
		{
			_activeWorkers.Remove(item2);
		}
	}

	public void OnDayEnding(FarmhandState state)
	{
		if (!Context.IsMainPlayer)
		{
			return;
		}
		foreach (FarmhandWorker item in _activeWorkers.Values.ToList())
		{
			item.ShutdownForDayEnd();
		}
		bool flag = false;
		foreach (KeyValuePair<string, FarmhandWorkerState> worker in state.Workers)
		{
			bool flag2 = worker.Value.WasOnDutyToday || worker.Value.CompletedWorkToday;
			if (!worker.Value.IsHired && !flag2)
			{
				continue;
			}
			if (!worker.Value.WasOnDutyToday)
			{
				worker.Value.WasUnpaidYesterday = false;
				worker.Value.CompletedWorkToday = false;
				continue;
			}
			if (!worker.Value.CompletedWorkToday)
			{
				worker.Value.WasUnpaidYesterday = false;
				worker.Value.WasOnDutyToday = false;
				continue;
			}
			flag = true;
			int dailyWage = worker.Value.DailyWage;
			if (worker.Value.HasPrepaidNextWorkday)
			{
				worker.Value.HasPrepaidNextWorkday = false;
				worker.Value.IsPrepayLocked = false;
				worker.Value.DaysWorked++;
				worker.Value.WasUnpaidYesterday = false;
				worker.Value.WasOnDutyToday = false;
				worker.Value.CompletedWorkToday = false;
				state.TotalWagesPaid += dailyWage;
			}
			else
			{
				worker.Value.WagePendingMorning = true;
				worker.Value.WasOnDutyToday = false;
				worker.Value.CompletedWorkToday = false;
			}
		}
		if (flag)
		{
			state.DaysWorked++;
		}
		_activeWorkers.Clear();
	}

	private static int TryResolveHouseUpgradeLevel()
	{
		Farmer player = Game1.player;
		if (player == null)
		{
			return 0;
		}
		string[] houseUpgradeMemberCandidates = HouseUpgradeMemberCandidates;
		foreach (string name in houseUpgradeMemberCandidates)
		{
			PropertyInfo property = ((object)player).GetType().GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if ((object)property != null && TryReadIntLikeValue(property.GetValue(player), out var value))
			{
				return value;
			}
			FieldInfo field = ((object)player).GetType().GetField(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if ((object)field != null && TryReadIntLikeValue(field.GetValue(player), out var value2))
			{
				return value2;
			}
		}
		return 0;
	}

	private static NPC? ResolveNpc(string npcId)
	{
		return Game1.getCharacterFromName(npcId, true, false) ?? Utility.getAllCharacters().FirstOrDefault((NPC candidate) => candidate != null && string.Equals(((Character)candidate).Name, npcId, StringComparison.OrdinalIgnoreCase));
	}

	private static bool TryReadIntLikeValue(object? raw, out int value)
	{
		value = 0;
		if (raw == null)
		{
			return false;
		}
		if (raw is int num)
		{
			value = num;
			return true;
		}
		if (raw.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(raw) is int num2)
		{
			value = num2;
			return true;
		}
		return false;
	}
}
