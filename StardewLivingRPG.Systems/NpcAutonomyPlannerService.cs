using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewValley;
using StardewValley.Pathfinding;

namespace StardewLivingRPG.Systems;

public sealed class NpcAutonomyPlannerService
{
	private readonly DestinationRegistryService _destinationRegistryService;

	private readonly NpcDutyRosterService _dutyRosterService;

	private static readonly string[] ScheduleLocationMemberCandidates = new string[8] { "targetLocationName", "TargetLocationName", "locationName", "LocationName", "location", "Location", "locationId", "LocationId" };

	private static readonly string[] ScheduleTileMemberCandidates = new string[10] { "route", "Route", "endPoint", "EndPoint", "targetTile", "TargetTile", "tile", "Tile", "point", "Point" };

	public NpcAutonomyPlannerService(DestinationRegistryService destinationRegistryService, NpcDutyRosterService dutyRosterService)
	{
		_destinationRegistryService = destinationRegistryService;
		_dutyRosterService = dutyRosterService;
	}

	public NpcDailyPlan? SynthesizeDailyPlan(SaveState state, string npcId, NpcContextSnapshot snapshot, IReadOnlyList<ScoredAutonomyGoal> goals, ModConfig config)
	{
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		if (snapshot.IsFestivalDay || string.IsNullOrWhiteSpace(npcId))
		{
			return null;
		}
		NPC characterFromName = Game1.getCharacterFromName(npcId, true, false);
		List<AutonomyPlanBlock> list = BuildVanillaAnchorBlocks(npcId, characterFromName, snapshot);
		if (list.Count == 0)
		{
			list = (from block in _dutyRosterService.BuildRequiredDutyBlocks(npcId, Game1.locations)
				orderby block.StartTime
				select block).ToList();
		}
		List<AutonomyPlanBlock> list2 = new List<AutonomyPlanBlock>();
		List<ScoredAutonomyGoal> remainingGoals = goals.ToList();
		int blockCount = 0;
		int num = Math.Max(900, snapshot.TimeOfDay);
		foreach (AutonomyPlanBlock item in list.OrderBy((AutonomyPlanBlock block) => block.StartTime))
		{
			FillDetourWindow(npcId, snapshot, remainingGoals, config, list2, ref blockCount, num, item.StartTime);
			list2.Add(item);
			num = Math.Max(num, item.EndTime);
		}
		FillDetourWindow(npcId, snapshot, remainingGoals, config, list2, ref blockCount, num, 2100);
		if (ShouldAddReturnHome(snapshot, list))
		{
			list2.Add(new AutonomyPlanBlock
			{
				BlockId = npcId + ":return_home",
				Type = AutonomyPlanBlockType.ReturnHome,
				TargetLocation = (string.IsNullOrWhiteSpace(snapshot.HomeLocation) ? snapshot.CurrentLocation : snapshot.HomeLocation),
				TargetTile = Point.Zero,
				Reason = "head home before the day fully winds down",
				StartTime = Math.Max(num, 2100),
				EndTime = 2400
			});
		}
		if (list2.Count == 0)
		{
			return null;
		}
		return new NpcDailyPlan
		{
			NpcId = npcId,
			Day = state.Calendar.Day,
			Blocks = list2.OrderBy((AutonomyPlanBlock block) => block.StartTime).ToList()
		};
	}

	public AutonomyPlanBlock? AdvancePlan(AutonomyRuntimeState runtime, int timeOfDay, NPC? npc = null)
	{
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		if (runtime.ActivePlan == null || runtime.ActivePlan.Blocks.Count == 0)
		{
			runtime.OverrideStatus = AutonomyOverrideStatus.Idle;
			return null;
		}
		if (runtime.ActiveBlockIndex < 0)
		{
			runtime.ActiveBlockIndex = 0;
		}
		while (runtime.ActiveBlockIndex < runtime.ActivePlan.Blocks.Count)
		{
			AutonomyPlanBlock autonomyPlanBlock = runtime.ActivePlan.Blocks[runtime.ActiveBlockIndex];
			if (autonomyPlanBlock.Status == AutonomyPlanBlockStatus.Active)
			{
				bool flag = npc != null && ((Character)npc).currentLocation != null && string.Equals(((Character)npc).currentLocation.Name, autonomyPlanBlock.TargetLocation, StringComparison.OrdinalIgnoreCase) && (!autonomyPlanBlock.RequiresExactTile || (autonomyPlanBlock.TargetTile != Point.Zero && Vector2.Distance(((Character)npc).Tile, new Vector2((float)autonomyPlanBlock.TargetTile.X, (float)autonomyPlanBlock.TargetTile.Y)) <= 1.25f));
				int num = AddMinutes(autonomyPlanBlock.EndTime, 30);
				if ((flag && timeOfDay >= autonomyPlanBlock.EndTime) || timeOfDay > num)
				{
					autonomyPlanBlock.Status = AutonomyPlanBlockStatus.Completed;
					runtime.CompletedBlocksToday++;
					runtime.ActiveBlockIndex++;
					continue;
				}
			}
			else
			{
				bool flag2 = timeOfDay > autonomyPlanBlock.EndTime;
				bool flag3 = flag2;
				if (flag3)
				{
					AutonomyPlanBlockStatus status = autonomyPlanBlock.Status;
					bool flag4 = ((status == AutonomyPlanBlockStatus.Completed || status == AutonomyPlanBlockStatus.Cancelled) ? true : false);
					flag3 = !flag4;
				}
				if (flag3)
				{
					autonomyPlanBlock.Status = AutonomyPlanBlockStatus.Completed;
					runtime.CompletedBlocksToday++;
					runtime.ActiveBlockIndex++;
					continue;
				}
			}
			if (timeOfDay < autonomyPlanBlock.StartTime)
			{
				runtime.OverrideStatus = AutonomyOverrideStatus.Planned;
				return autonomyPlanBlock;
			}
			if (autonomyPlanBlock.Status == AutonomyPlanBlockStatus.Pending)
			{
				autonomyPlanBlock.Status = AutonomyPlanBlockStatus.Active;
			}
			runtime.OverrideStatus = AutonomyOverrideStatus.Active;
			runtime.CurrentTargetNpcId = autonomyPlanBlock.TargetNpcId;
			runtime.CurrentTargetLocation = autonomyPlanBlock.TargetLocation;
			runtime.LastProgressUtc = DateTime.UtcNow;
			return autonomyPlanBlock;
		}
		runtime.OverrideStatus = AutonomyOverrideStatus.CoolingDown;
		return null;
	}

	public void ReplanWithFallback(SaveState state, AutonomyRuntimeState runtime, string currentLocation, string reason)
	{
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		if (runtime.ActivePlan != null)
		{
			runtime.ReplanCount++;
			runtime.FailedBlocksToday++;
			if (runtime.ActiveBlockIndex >= 0 && runtime.ActiveBlockIndex < runtime.ActivePlan.Blocks.Count)
			{
				runtime.ActivePlan.Blocks[runtime.ActiveBlockIndex].Status = AutonomyPlanBlockStatus.Failed;
			}
			AutonomyPlanBlock autonomyPlanBlock = FindNextAnchor(runtime.ActivePlan, runtime.ActiveBlockIndex + 1);
			if (autonomyPlanBlock != null)
			{
				runtime.ActivePlan.Blocks.Insert(runtime.ActiveBlockIndex + 1, new AutonomyPlanBlock
				{
					BlockId = $"{runtime.NpcId}:return_to_anchor:{runtime.ReplanCount}",
					Type = ((autonomyPlanBlock.Type == AutonomyPlanBlockType.RequiredDuty) ? AutonomyPlanBlockType.RequiredDuty : AutonomyPlanBlockType.BaseAnchor),
					DutyRoleId = autonomyPlanBlock.DutyRoleId,
					TargetLocation = autonomyPlanBlock.TargetLocation,
					TargetTile = autonomyPlanBlock.TargetTile,
					Reason = (string.IsNullOrWhiteSpace(reason) ? "return to the scripted route" : ("return to scripted route after " + reason)),
					StartTime = Game1.timeOfDay,
					EndTime = ((autonomyPlanBlock.StartTime > Game1.timeOfDay) ? autonomyPlanBlock.StartTime : autonomyPlanBlock.EndTime),
					RequiresExactTile = autonomyPlanBlock.RequiresExactTile,
					TargetZoneId = autonomyPlanBlock.TargetZoneId,
					TargetSpotRole = autonomyPlanBlock.TargetSpotRole,
					TargetSpotId = autonomyPlanBlock.TargetSpotId
				});
			}
			else
			{
				DestinationRegistryService.AutonomyLocation autonomyLocation = _destinationRegistryService.ResolveFallbackLocation(currentLocation, Game1.locations);
				runtime.ActivePlan.Blocks.Add(new AutonomyPlanBlock
				{
					BlockId = $"{runtime.NpcId}:fallback:{runtime.ReplanCount}",
					Type = AutonomyPlanBlockType.Wander,
					TargetLocation = autonomyLocation.LocationId,
					TargetTile = Point.Zero,
					Reason = (string.IsNullOrWhiteSpace(reason) ? "recover after a failed detour" : reason),
					StartTime = Game1.timeOfDay,
					EndTime = AddMinutes(Game1.timeOfDay, 20)
				});
			}
		}
	}

	private List<AutonomyPlanBlock> BuildVanillaAnchorBlocks(string npcId, NPC? npc, NpcContextSnapshot snapshot)
	{
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		List<AutonomyPlanBlock> list = new List<AutonomyPlanBlock>();
		if (((npc != null) ? npc.Schedule : null) == null || npc.Schedule.Count == 0)
		{
			return list;
		}
		List<KeyValuePair<int, SchedulePathDescription>> list2 = (from entry in npc.Schedule
			orderby entry.Key
			where entry.Key >= Math.Max(600, snapshot.TimeOfDay - 100)
			select entry).ToList();
		for (int num = 0; num < list2.Count; num++)
		{
			KeyValuePair<int, SchedulePathDescription> keyValuePair = list2[num];
			if (TryReadScheduleLocation(keyValuePair.Value, out string locationId))
			{
				int num2 = Math.Max(keyValuePair.Key, snapshot.TimeOfDay);
				int num3 = ((num + 1 < list2.Count) ? list2[num + 1].Key : 2400);
				if (num3 > num2)
				{
					Point targetTile = (TryReadScheduleTile(keyValuePair.Value, out var tile) ? tile : Point.Zero);
					AutonomyPlanBlockType autonomyPlanBlockType = (_dutyRosterService.TryResolveDutyRoleForWindow(npcId, locationId, num2, num3, out string dutyRoleId) ? AutonomyPlanBlockType.RequiredDuty : AutonomyPlanBlockType.BaseAnchor);
					list.Add(new AutonomyPlanBlock
					{
						BlockId = $"{npcId}:anchor:{num2}",
						Type = autonomyPlanBlockType,
						DutyRoleId = ((autonomyPlanBlockType == AutonomyPlanBlockType.RequiredDuty) ? dutyRoleId : string.Empty),
						TargetLocation = locationId,
						TargetTile = targetTile,
						Reason = ((autonomyPlanBlockType == AutonomyPlanBlockType.RequiredDuty) ? "keep the scripted duty window staffed" : "follow the scripted schedule"),
						StartTime = num2,
						EndTime = num3
					});
				}
			}
		}
		return list;
	}

	private void FillDetourWindow(string npcId, NpcContextSnapshot snapshot, List<ScoredAutonomyGoal> remainingGoals, ModConfig config, List<AutonomyPlanBlock> blocks, ref int blockCount, int windowStart, int windowEnd)
	{
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		int availableMinutes = DiffMinutes(windowStart, windowEnd);
		if (availableMinutes < 90 || remainingGoals.Count == 0 || blockCount >= config.AutonomyMaxBlocksPerDay)
		{
			return;
		}
		var source = (from scoredAutonomyGoal in remainingGoals
			select new
			{
				Goal = scoredAutonomyGoal,
				Score = scoredAutonomyGoal.Score + ResolveWindowFitBonus(scoredAutonomyGoal, snapshot, windowStart, availableMinutes)
			} into entry
			orderby entry.Score descending
			select entry).ThenBy(entry => entry.Goal.GoalType, StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.Goal.TargetNpcId, StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.Goal.TargetLocation, StringComparer.OrdinalIgnoreCase)
			.ToList();
		var anon = source.FirstOrDefault(entry => entry.Score >= config.AutonomyEncounterScoreThreshold);
		if (anon != null)
		{
			ScoredAutonomyGoal goal = anon.Goal;
			int num = ResolveDetourDuration(goal, availableMinutes);
			if (num > 0)
			{
				remainingGoals.Remove(goal);
				int num2 = windowStart;
				int endTime = AddMinutes(num2, num);
				string targetLocation = ResolveTargetLocation(goal, snapshot);
				blocks.Add(new AutonomyPlanBlock
				{
					BlockId = $"{npcId}:{goal.GoalType}:detour:{blockCount + 1}",
					Type = ResolveBlockType(goal.GoalType),
					TargetNpcId = goal.TargetNpcId,
					TargetLocation = targetLocation,
					TargetTile = Point.Zero,
					Reason = goal.Reason,
					StartTime = num2,
					EndTime = endTime
				});
				blockCount++;
			}
		}
	}

	private static bool ShouldAddReturnHome(NpcContextSnapshot snapshot, List<AutonomyPlanBlock> anchors)
	{
		if (string.IsNullOrWhiteSpace(snapshot.HomeLocation))
		{
			return false;
		}
		if (anchors.Count == 0)
		{
			return true;
		}
		AutonomyPlanBlock autonomyPlanBlock = anchors.OrderByDescending((AutonomyPlanBlock block) => block.StartTime).First();
		return autonomyPlanBlock.StartTime < 2000 && !string.Equals(autonomyPlanBlock.TargetLocation, snapshot.HomeLocation, StringComparison.OrdinalIgnoreCase);
	}

	private static AutonomyPlanBlock? FindNextAnchor(NpcDailyPlan plan, int startIndex)
	{
		for (int i = Math.Max(0, startIndex); i < plan.Blocks.Count; i++)
		{
			AutonomyPlanBlock autonomyPlanBlock = plan.Blocks[i];
			AutonomyPlanBlockType type = autonomyPlanBlock.Type;
			if ((type == AutonomyPlanBlockType.BaseAnchor || type == AutonomyPlanBlockType.RequiredDuty || type == AutonomyPlanBlockType.ReturnHome) ? true : false)
			{
				return autonomyPlanBlock;
			}
		}
		return null;
	}

	private static int ResolveDetourDuration(ScoredAutonomyGoal goal, int availableMinutes)
	{
		int val = (goal.GoalType.Equals("visit_npc", StringComparison.OrdinalIgnoreCase) ? 30 : 20);
		int val2 = Math.Max(0, availableMinutes - 20);
		return Math.Min(val, val2);
	}

	private static float ResolveWindowFitBonus(ScoredAutonomyGoal goal, NpcContextSnapshot snapshot, int windowStart, int availableMinutes)
	{
		int num = windowStart / 100;
		float num2 = 0f;
		if (goal.GoalType.Equals("rest", StringComparison.OrdinalIgnoreCase) && (num < 10 || num >= 19))
		{
			num2 += 0.05f;
		}
		if (goal.GoalType.Equals("socialize", StringComparison.OrdinalIgnoreCase) && num >= 12 && num <= 18)
		{
			num2 += 0.04f;
		}
		if (goal.GoalType.Equals("visit_npc", StringComparison.OrdinalIgnoreCase) && availableMinutes >= 120)
		{
			num2 += 0.03f;
		}
		if (goal.RequiresPublicFallback && snapshot.IsRaining)
		{
			num2 -= 0.04f;
		}
		return num2;
	}

	private static AutonomyPlanBlockType ResolveBlockType(string goalType)
	{
		if (1 == 0)
		{
		}
		AutonomyPlanBlockType result = goalType switch
		{
			"visit_npc" => AutonomyPlanBlockType.VisitNpc, 
			"socialize" => AutonomyPlanBlockType.Socialize, 
			"wander" => AutonomyPlanBlockType.Wander, 
			"errand" => AutonomyPlanBlockType.Errand, 
			"observe_event" => AutonomyPlanBlockType.ObserveEvent, 
			_ => AutonomyPlanBlockType.Rest, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private string ResolveTargetLocation(ScoredAutonomyGoal goal, NpcContextSnapshot snapshot)
	{
		if (!string.IsNullOrWhiteSpace(goal.TargetLocation))
		{
			return goal.TargetLocation;
		}
		if (goal.GoalType.Equals("rest", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(snapshot.HomeLocation))
		{
			return snapshot.HomeLocation;
		}
		return _destinationRegistryService.ResolveFallbackLocation(snapshot.CurrentLocation, Game1.locations).LocationId;
	}

	private static bool TryReadScheduleLocation(object scheduleEntry, out string locationId)
	{
		locationId = string.Empty;
		string[] scheduleLocationMemberCandidates = ScheduleLocationMemberCandidates;
		foreach (string memberName in scheduleLocationMemberCandidates)
		{
			if (TryReadMember(scheduleEntry, memberName, out object value) && value is string text && !string.IsNullOrWhiteSpace(text))
			{
				locationId = text;
				return true;
			}
		}
		return false;
	}

	private static bool TryReadScheduleTile(object scheduleEntry, out Point tile)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		tile = Point.Zero;
		string[] scheduleTileMemberCandidates = ScheduleTileMemberCandidates;
		foreach (string memberName in scheduleTileMemberCandidates)
		{
			if (TryReadMember(scheduleEntry, memberName, out object value) && value != null)
			{
				if (value is Point val)
				{
					tile = val;
					return true;
				}
				if (value is Vector2 val2)
				{
					tile = new Point((int)val2.X, (int)val2.Y);
					return true;
				}
				if (value is IList<Point> { Count: >0 } list)
				{
					tile = list[list.Count - 1];
					return true;
				}
			}
		}
		return false;
	}

	private static bool TryReadMember(object instance, string memberName, out object? value)
	{
		value = null;
		Type type = instance.GetType();
		PropertyInfo property = type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			value = property.GetValue(instance);
			return true;
		}
		FieldInfo field = type.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			value = field.GetValue(instance);
			return true;
		}
		return false;
	}

	private static int DiffMinutes(int startTime, int endTime)
	{
		int num = startTime / 100 * 60 + startTime % 100;
		int num2 = endTime / 100 * 60 + endTime % 100;
		return Math.Max(0, num2 - num);
	}

	private static int AddMinutes(int timeOfDay, int minutes)
	{
		int num = timeOfDay / 100;
		int num2 = timeOfDay % 100;
		num2 += minutes;
		num += num2 / 60;
		num2 %= 60;
		return num * 100 + num2;
	}
}
