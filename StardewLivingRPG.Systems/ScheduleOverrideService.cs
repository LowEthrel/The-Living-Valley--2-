using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewLivingRPG.State;
using StardewValley;
using StardewValley.Pathfinding;

namespace StardewLivingRPG.Systems;

public sealed class ScheduleOverrideService
{
	private readonly NpcWalkabilityService _walkabilityService;

	private readonly Dictionary<string, Dictionary<int, SchedulePathDescription>> _vanillaBackups = new Dictionary<string, Dictionary<int, SchedulePathDescription>>(StringComparer.OrdinalIgnoreCase);

	public ScheduleOverrideService(NpcWalkabilityService walkabilityService)
	{
		_walkabilityService = walkabilityService;
	}

	public void ApplyDailyOverride(NPC npc, NpcDailyPlan plan)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Expected Obj, but got Unknown
		if (npc == null || plan == null || plan.Blocks.Count == 0 || npc.Schedule == null)
		{
			return;
		}
		if (!_vanillaBackups.ContainsKey(((Character)npc).Name))
		{
			_vanillaBackups[((Character)npc).Name] = new Dictionary<int, SchedulePathDescription>(npc.Schedule);
		}
		foreach (AutonomyPlanBlock block in plan.Blocks)
		{
			if (IsDetourBlock(block) && !string.IsNullOrWhiteSpace(block.TargetLocation) && !(block.TargetTile == Point.Zero) && TryResolveSafeScheduleTile(npc, block.TargetLocation, block.TargetTile, out var safeTile))
			{
				block.TargetTile = safeTile;
				npc.Schedule.Remove(block.StartTime);
				npc.Schedule[block.StartTime] = new SchedulePathDescription(new Stack<Point>(), 2, block.TargetLocation, string.Empty, string.Empty, safeTile);
			}
		}
	}

	public void RestoreAllSchedules()
	{
		string[] array = _vanillaBackups.Keys.ToArray();
		foreach (string text in array)
		{
			NPC characterFromName = Game1.getCharacterFromName(text, true, false);
			if (characterFromName == null || characterFromName.Schedule == null)
			{
				continue;
			}
			characterFromName.Schedule.Clear();
			foreach (KeyValuePair<int, SchedulePathDescription> item in _vanillaBackups[text])
			{
				characterFromName.Schedule[item.Key] = item.Value;
			}
		}
	}

	public void RestoreVanillaSchedule(NPC npc)
	{
		RestoreVanillaSchedule(npc, releaseBackup: true);
	}

	public void RestoreVanillaSchedule(NPC npc, bool releaseBackup)
	{
		if (npc == null || npc.Schedule == null || !_vanillaBackups.TryGetValue(((Character)npc).Name, out Dictionary<int, SchedulePathDescription> value))
		{
			return;
		}
		npc.Schedule.Clear();
		foreach (KeyValuePair<int, SchedulePathDescription> item in value)
		{
			npc.Schedule[item.Key] = item.Value;
		}
		if (releaseBackup)
		{
			_vanillaBackups.Remove(((Character)npc).Name);
		}
	}

	public void CommitVanillaRestore(string npcName)
	{
		if (!string.IsNullOrWhiteSpace(npcName))
		{
			_vanillaBackups.Remove(npcName);
		}
	}

	public void PatchSingleEntry(NPC npc, int gameTime, string locationId, Point tile, int facing = 2)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Expected Obj, but got Unknown
		if (npc != null && !string.IsNullOrWhiteSpace(locationId) && npc.Schedule != null && !(tile == Point.Zero))
		{
			EnsureBackup(npc);
			if (TryResolveSafeScheduleTile(npc, locationId, tile, out var safeTile))
			{
				npc.Schedule[gameTime] = new SchedulePathDescription(new Stack<Point>(), facing, locationId, string.Empty, string.Empty, safeTile);
			}
		}
	}

	public bool TryPatchSingleEntry(NPC npc, int gameTime, string locationId, Point tile, int facing = 2)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected Obj, but got Unknown
		if (npc == null || string.IsNullOrWhiteSpace(locationId) || npc.Schedule == null || tile == Point.Zero)
		{
			return false;
		}
		EnsureBackup(npc);
		if (!TryResolveSafeScheduleTile(npc, locationId, tile, out var safeTile))
		{
			return false;
		}
		npc.Schedule[gameTime] = new SchedulePathDescription(new Stack<Point>(), facing, locationId, string.Empty, string.Empty, safeTile);
		return true;
	}

	public bool TryPatchSingleEntry(NPC npc, int gameTime, GameLocation location, Point tile, int facing = 2)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected Obj, but got Unknown
		if (npc == null || location == null || npc.Schedule == null || tile == Point.Zero)
		{
			return false;
		}
		EnsureBackup(npc);
		string text = location.NameOrUniqueName ?? location.Name;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (!TryResolveSafeScheduleTile(npc, location, tile, out var safeTile))
		{
			return false;
		}
		npc.Schedule[gameTime] = new SchedulePathDescription(new Stack<Point>(), facing, text, string.Empty, string.Empty, safeTile);
		return true;
	}

	public void ClearAllBackups()
	{
		_vanillaBackups.Clear();
	}

	public bool HasOverride(string npcName)
	{
		return _vanillaBackups.ContainsKey(npcName);
	}

	private void EnsureBackup(NPC npc)
	{
		if (npc.Schedule != null && !_vanillaBackups.ContainsKey(((Character)npc).Name))
		{
			_vanillaBackups[((Character)npc).Name] = new Dictionary<int, SchedulePathDescription>(npc.Schedule);
		}
	}

	private bool TryResolveSafeScheduleTile(NPC npc, string locationId, Point tile, out Point safeTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		safeTile = tile;
		GameLocation locationFromName = Game1.getLocationFromName(locationId);
		if (locationFromName == null)
		{
			return false;
		}
		return TryResolveSafeScheduleTile(npc, locationFromName, tile, out safeTile);
	}

	private bool TryResolveSafeScheduleTile(NPC npc, GameLocation location, Point tile, out Point safeTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		safeTile = tile;
		if (_walkabilityService.IsTileWalkable(location, tile, (Character?)(object)npc))
		{
			return true;
		}
		if (_walkabilityService.TryFindNearestWalkableTile(location, tile, 16, (Character?)(object)npc, out safeTile))
		{
			return true;
		}
		return false;
	}

	private static bool IsDetourBlock(AutonomyPlanBlock block)
	{
		AutonomyPlanBlockType type = block.Type;
		if ((uint)(type - 4) <= 5u)
		{
			return true;
		}
		return false;
	}
}
