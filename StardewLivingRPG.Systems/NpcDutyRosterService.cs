using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewLivingRPG.State;
using StardewValley;
using StardewValley.Pathfinding;

namespace StardewLivingRPG.Systems;

public sealed class NpcDutyRosterService
{
	private sealed record DutyAssignment(string RoleId, string NpcId, string LocationId, int StartTime, int EndTime);

	private static readonly string[] ScheduleLocationMemberCandidates = new string[6] { "locationName", "LocationName", "location", "Location", "locationId", "LocationId" };

	private static readonly string[] ScheduleTileMemberCandidates = new string[8] { "endPoint", "EndPoint", "targetTile", "TargetTile", "tile", "Tile", "point", "Point" };

	private static readonly Dictionary<string, Point> DutyFallbackTiles = new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase)
	{
		["Pierre:SeedShop"] = new Point(4, 15),
		["Morris:JojaMart"] = new Point(11, 17),
		["Gus:Saloon"] = new Point(10, 18),
		["Clint:Blacksmith"] = new Point(3, 14),
		["Harvey:Hospital"] = new Point(12, 13),
		["Robin:ScienceHouse"] = new Point(6, 14)
	};

	private static readonly DutyAssignment[] Assignments = new DutyAssignment[6]
	{
		new DutyAssignment("general_store_keeper", "Pierre", "SeedShop", 900, 1700),
		new DutyAssignment("joja_manager", "Morris", "JojaMart", 900, 1700),
		new DutyAssignment("saloon_keeper", "Gus", "Saloon", 1200, 2400),
		new DutyAssignment("blacksmith", "Clint", "Blacksmith", 900, 1600),
		new DutyAssignment("doctor", "Harvey", "Hospital", 900, 1500),
		new DutyAssignment("carpenter", "Robin", "ScienceHouse", 900, 1700)
	};

	public IReadOnlyList<AutonomyPlanBlock> BuildRequiredDutyBlocks(string npcId, IEnumerable<GameLocation> worldLocations)
	{
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		List<AutonomyPlanBlock> list = new List<AutonomyPlanBlock>();
		DutyAssignment[] assignments = Assignments;
		foreach (DutyAssignment assignment in assignments)
		{
			if (string.Equals(assignment.NpcId, npcId, StringComparison.OrdinalIgnoreCase))
			{
				GameLocation val = worldLocations.FirstOrDefault((GameLocation candidate) => candidate != null && string.Equals(candidate.Name, assignment.LocationId, StringComparison.OrdinalIgnoreCase));
				if (val != null)
				{
					list.Add(new AutonomyPlanBlock
					{
						BlockId = npcId + ":duty:" + assignment.RoleId,
						Type = AutonomyPlanBlockType.RequiredDuty,
						DutyRoleId = assignment.RoleId,
						TargetLocation = assignment.LocationId,
						TargetTile = ResolveDutyTile(assignment, val),
						Reason = "keep " + assignment.RoleId.Replace('_', ' ') + " staffed",
						StartTime = assignment.StartTime,
						EndTime = assignment.EndTime
					});
				}
			}
		}
		return list;
	}

	public bool IsRequiredDutyNpc(string npcId)
	{
		return Assignments.Any((DutyAssignment assignment) => string.Equals(assignment.NpcId, npcId, StringComparison.OrdinalIgnoreCase));
	}

	public bool IsRequiredDutyBlock(AutonomyPlanBlock? block)
	{
		return block != null && block.Type == AutonomyPlanBlockType.RequiredDuty;
	}

	public bool TryResolveDutyRoleForWindow(string npcId, string locationId, int startTime, int endTime, out string dutyRoleId)
	{
		dutyRoleId = string.Empty;
		DutyAssignment[] assignments = Assignments;
		foreach (DutyAssignment dutyAssignment in assignments)
		{
			if (string.Equals(dutyAssignment.NpcId, npcId, StringComparison.OrdinalIgnoreCase) && string.Equals(dutyAssignment.LocationId, locationId, StringComparison.OrdinalIgnoreCase) && endTime > dutyAssignment.StartTime && startTime < dutyAssignment.EndTime)
			{
				dutyRoleId = dutyAssignment.RoleId;
				return true;
			}
		}
		return false;
	}

	private static Point ResolveDutyTile(DutyAssignment assignment, GameLocation location)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		NPC characterFromName = Game1.getCharacterFromName(assignment.NpcId, true, false);
		if (characterFromName != null)
		{
			Point val = TryResolveScheduledDutyTile(characterFromName, assignment.LocationId, assignment.StartTime, assignment.EndTime);
			if (val != Point.Zero)
			{
				return val;
			}
			if (((Character)characterFromName).currentLocation != null && string.Equals(((Character)characterFromName).currentLocation.Name, location.Name, StringComparison.OrdinalIgnoreCase))
			{
				return new Point((int)((Character)characterFromName).Tile.X, (int)((Character)characterFromName).Tile.Y);
			}
		}
		if (DutyFallbackTiles.TryGetValue(assignment.NpcId + ":" + assignment.LocationId, out var value))
		{
			return value;
		}
		return Point.Zero;
	}

	private static Point TryResolveScheduledDutyTile(NPC npc, string locationId, int startTime, int endTime)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		if (npc.Schedule == null || npc.Schedule.Count == 0)
		{
			return Point.Zero;
		}
		foreach (KeyValuePair<int, SchedulePathDescription> item in npc.Schedule.OrderBy((KeyValuePair<int, SchedulePathDescription> candidate) => candidate.Key))
		{
			if (item.Key > endTime)
			{
				break;
			}
			if (item.Key < startTime - 100 || !TryReadScheduleLocation(item.Value, out string locationId2) || !string.Equals(locationId2, locationId, StringComparison.OrdinalIgnoreCase) || !TryReadScheduleTile(item.Value, out var tile))
			{
				continue;
			}
			return tile;
		}
		return Point.Zero;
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
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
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

	static NpcDutyRosterService()
	{
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
	}
}
