using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using StardewLivingRPG.Config;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcFaceToFaceService
{
	private enum SceneState
	{
		Active,
		Released
	}

	private sealed class StagingState
	{
		public string EncounterId { get; init; } = string.Empty;

		public string NpcAId { get; init; } = string.Empty;

		public string NpcBId { get; init; } = string.Empty;

		public string LocationName { get; init; } = string.Empty;

		public PinnedNpcState NpcAState { get; init; } = new PinnedNpcState();

		public PinnedNpcState NpcBState { get; init; } = new PinnedNpcState();

		public SceneState Scene { get; set; } = SceneState.Active;

		public StagingPhase Phase { get; set; } = StagingPhase.Talking;
	}

	private sealed class PinnedNpcState
	{
		public string NpcId { get; init; } = string.Empty;

		public NPC? LiveNpc { get; set; }

		public Point AnchorTile
		{
			[CompilerGenerated]
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return field;
			}
			[CompilerGenerated]
			init
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				field = value;
			}
		}

		public Vector2 AnchorPosition
		{
			[CompilerGenerated]
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return field;
			}
			[CompilerGenerated]
			init
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				field = value;
			}
		}

		public bool FollowSchedule { get; init; } = true;

		public int FacingDirection { get; init; } = 2;
	}

	private readonly ModConfig _config;

	private readonly NpcWalkabilityService _walkabilityService;

	private readonly Action<NPC>? _onNpcReleased;

	private readonly Dictionary<string, StagingState> _statesByEncounterId = new Dictionary<string, StagingState>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _npcToEncounter = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly ConcurrentDictionary<string, MemberInfo?> MemberCache = new ConcurrentDictionary<string, MemberInfo>(StringComparer.Ordinal);

	public NpcFaceToFaceService(NpcWalkabilityService walkabilityService, ModConfig config, Action<NPC>? onNpcReleased = null)
	{
		_walkabilityService = walkabilityService;
		_config = config;
		_onNpcReleased = onNpcReleased;
	}

	public bool TryStage(NPC npcA, NPC npcB, GameLocation location, string encounterId)
	{
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		if (((Character)npcA).currentLocation == null || ((Character)npcB).currentLocation == null)
		{
			return false;
		}
		if (!string.Equals(((Character)npcA).currentLocation.Name, location.Name, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!string.Equals(((Character)npcB).currentLocation.Name, location.Name, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (IsInStaging(((Character)npcA).Name) || IsInStaging(((Character)npcB).Name))
		{
			return false;
		}
		if (TileDistance(((Character)npcA).Tile, new Point((int)((Character)npcB).Tile.X, (int)((Character)npcB).Tile.Y)) > Math.Max(1, _config.AutonomyFaceToFaceDistanceTiles))
		{
			return false;
		}
		if (!_walkabilityService.IsNpcStageableWhereStanding(location, npcA) || !_walkabilityService.IsNpcStageableWhereStanding(location, npcB))
		{
			return false;
		}
		if (_walkabilityService.IsNearEntranceTile(location, ((Character)npcA).TilePoint, 1) || _walkabilityService.IsNearEntranceTile(location, ((Character)npcB).TilePoint, 1))
		{
			return false;
		}
		if (_walkabilityService.IsNpcOverlappingAnyNpc(npcA, location) || _walkabilityService.IsNpcOverlappingAnyNpc(npcB, location))
		{
			return false;
		}
		if (!_walkabilityService.HasLineOfSight(location, new Point((int)((Character)npcA).Tile.X, (int)((Character)npcA).Tile.Y), new Point((int)((Character)npcB).Tile.X, (int)((Character)npcB).Tile.Y)))
		{
			return false;
		}
		StagingState stagingState = new StagingState
		{
			EncounterId = encounterId,
			NpcAId = ((Character)npcA).Name,
			NpcBId = ((Character)npcB).Name,
			LocationName = location.Name,
			NpcAState = CapturePinnedNpcState(npcA),
			NpcBState = CapturePinnedNpcState(npcB),
			Scene = SceneState.Active,
			Phase = StagingPhase.Talking
		};
		_statesByEncounterId[encounterId] = stagingState;
		_npcToEncounter[((Character)npcA).Name] = encounterId;
		_npcToEncounter[((Character)npcB).Name] = encounterId;
		ApplyEncounterPin(npcA, stagingState.NpcAState);
		ApplyEncounterPin(npcB, stagingState.NpcBState);
		FaceEachOther(npcA, npcB);
		return true;
	}

	public void Tick(Func<string, NPC?> resolveNpc)
	{
		string[] array = _statesByEncounterId.Keys.ToArray();
		foreach (string key in array)
		{
			StagingState stagingState = _statesByEncounterId[key];
			if (stagingState.Scene != SceneState.Active)
			{
				continue;
			}
			NPC val = ResolveLiveNpc(stagingState.NpcAState, resolveNpc);
			NPC val2 = ResolveLiveNpc(stagingState.NpcBState, resolveNpc);
			if (val == null || val2 == null)
			{
				ReleaseScene(stagingState);
				continue;
			}
			GameLocation currentLocation = ((Character)val).currentLocation;
			if (string.Equals((currentLocation != null) ? currentLocation.Name : null, stagingState.LocationName, StringComparison.OrdinalIgnoreCase))
			{
				GameLocation currentLocation2 = ((Character)val2).currentLocation;
				if (string.Equals((currentLocation2 != null) ? currentLocation2.Name : null, stagingState.LocationName, StringComparison.OrdinalIgnoreCase))
				{
					if (stagingState.Phase == StagingPhase.Talking)
					{
						MaintainEncounterPin(val, stagingState.NpcAState);
						MaintainEncounterPin(val2, stagingState.NpcBState);
						FaceEachOther(val, val2);
					}
					else if (stagingState.Phase == StagingPhase.Releasing)
					{
						ReleaseScene(stagingState);
					}
					continue;
				}
			}
			ReleaseScene(stagingState);
		}
	}

	public void FinishTalking(string encounterId)
	{
		if (_statesByEncounterId.TryGetValue(encounterId, out StagingState value))
		{
			ReleaseScene(value);
		}
	}

	public void CancelEncounter(string encounterId)
	{
		if (_statesByEncounterId.TryGetValue(encounterId, out StagingState value))
		{
			ReleaseScene(value);
		}
	}

	public bool ReleaseEncounter(string encounterId)
	{
		if (!_statesByEncounterId.TryGetValue(encounterId, out StagingState value))
		{
			return false;
		}
		RestorePinnedNpcState(value.NpcAState);
		RestorePinnedNpcState(value.NpcBState);
		ReleaseScene(value);
		DiscardState(value);
		return true;
	}

	public void CancelAll(string reason)
	{
		StagingState[] array = _statesByEncounterId.Values.ToArray();
		foreach (StagingState stagingState in array)
		{
			RestorePinnedNpcState(stagingState.NpcAState);
			RestorePinnedNpcState(stagingState.NpcBState);
			ReleaseScene(stagingState);
			DiscardState(stagingState);
		}
	}

	public bool IsInStaging(string npcId)
	{
		return _npcToEncounter.ContainsKey(npcId);
	}

	public string? GetActiveEncounterId(string npcId)
	{
		string value;
		return _npcToEncounter.TryGetValue(npcId, out value) ? value : null;
	}

	public StagingPhase GetPhase(string encounterId)
	{
		StagingState value;
		return (_statesByEncounterId.TryGetValue(encounterId, out value) && value.Scene == SceneState.Active) ? value.Phase : StagingPhase.Idle;
	}

	public bool IsReadyToTalk(string encounterId)
	{
		StagingState value;
		return _statesByEncounterId.TryGetValue(encounterId, out value) && value.Scene == SceneState.Active && value.Phase == StagingPhase.Talking;
	}

	public bool TryValidateTalkingScene(string encounterId, out NPC? npcA, out NPC? npcB, out string reason)
	{
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		npcA = null;
		npcB = null;
		reason = string.Empty;
		if (!_statesByEncounterId.TryGetValue(encounterId, out StagingState value) || value.Scene != SceneState.Active)
		{
			reason = "scene_released";
			return false;
		}
		npcA = ResolveLiveNpc(value.NpcAState, null);
		npcB = ResolveLiveNpc(value.NpcBState, null);
		if (npcA == null || npcB == null)
		{
			reason = "participant_missing";
			return false;
		}
		GameLocation currentLocation = ((Character)npcA).currentLocation;
		if (string.Equals((currentLocation != null) ? currentLocation.Name : null, value.LocationName, StringComparison.OrdinalIgnoreCase))
		{
			GameLocation currentLocation2 = ((Character)npcB).currentLocation;
			if (string.Equals((currentLocation2 != null) ? currentLocation2.Name : null, value.LocationName, StringComparison.OrdinalIgnoreCase))
			{
				if (TileDistance(((Character)npcA).Tile, new Point((int)((Character)npcB).Tile.X, (int)((Character)npcB).Tile.Y)) > Math.Max(1, _config.AutonomyFaceToFaceDistanceTiles))
				{
					reason = "partner_left_scene";
					return false;
				}
				return true;
			}
		}
		reason = "location_mismatch";
		return false;
	}

	private void ReleaseScene(StagingState state)
	{
		if (state.Scene != SceneState.Released)
		{
			state.Scene = SceneState.Released;
			state.Phase = StagingPhase.Releasing;
			_npcToEncounter.Remove(state.NpcAId);
			_npcToEncounter.Remove(state.NpcBId);
		}
	}

	private void DiscardState(StagingState state)
	{
		_npcToEncounter.Remove(state.NpcAId);
		_npcToEncounter.Remove(state.NpcBId);
		_statesByEncounterId.Remove(state.EncounterId);
	}

	private static void FaceEachOther(NPC a, NPC b)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		float num = ((Character)b).Tile.X - ((Character)a).Tile.X;
		float num2 = ((Character)b).Tile.Y - ((Character)a).Tile.Y;
		int num3;
		int num4;
		if (Math.Abs(num) >= Math.Abs(num2))
		{
			num3 = ((num > 0f) ? 1 : 3);
			num4 = ((!(num > 0f)) ? 1 : 3);
		}
		else
		{
			num3 = ((num2 > 0f) ? 2 : 0);
			num4 = ((!(num2 > 0f)) ? 2 : 0);
		}
		((Character)a).faceDirection(num3);
		((Character)b).faceDirection(num4);
	}

	private static int TileDistance(Vector2 tileA, Point tileB)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Abs((int)tileA.X - tileB.X);
		int num2 = Math.Abs((int)tileA.Y - tileB.Y);
		return num + num2;
	}

	private static PinnedNpcState CapturePinnedNpcState(NPC npc)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		bool followSchedule = true;
		if (TryGetMemberValue(npc, "followSchedule", out object value) && value is bool flag)
		{
			followSchedule = flag;
		}
		return new PinnedNpcState
		{
			NpcId = ((Character)npc).Name,
			LiveNpc = npc,
			AnchorTile = ((Character)npc).TilePoint,
			AnchorPosition = ((Character)npc).Position,
			FollowSchedule = followSchedule,
			FacingDirection = ((Character)npc).FacingDirection
		};
	}

	private static void ApplyEncounterPin(NPC npc, PinnedNpcState state)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		TrySetMemberValue(npc, "followSchedule", false);
		((Character)npc).controller = null;
		TrySetTemporaryController(npc, null);
		ClearEncounterMotion(npc);
		SnapNpcToAnchor(npc, state.AnchorTile, state.AnchorPosition);
	}

	private static void MaintainEncounterPin(NPC npc, PinnedNpcState state)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		if (((Character)npc).controller != null || HasTemporaryController(npc) || !(((Character)npc).TilePoint == state.AnchorTile) || !(Vector2.DistanceSquared(((Character)npc).Position, state.AnchorPosition) <= 0.01f) || !IsFollowScheduleDisabled(npc))
		{
			TrySetMemberValue(npc, "followSchedule", false);
			if (((Character)npc).controller != null)
			{
				((Character)npc).controller = null;
			}
			if (HasTemporaryController(npc))
			{
				TrySetTemporaryController(npc, null);
			}
			ClearEncounterMotion(npc);
			SnapNpcToAnchor(npc, state.AnchorTile, state.AnchorPosition);
		}
	}

	private static bool IsFollowScheduleDisabled(NPC npc)
	{
		object value;
		return TryGetMemberValue(npc, "followSchedule", out value) && value is bool flag && !flag;
	}

	private void RestorePinnedNpcState(PinnedNpcState state)
	{
		if (!string.IsNullOrWhiteSpace(state.NpcId))
		{
			NPC val = ResolveLiveNpc(state, null);
			if (val != null)
			{
				TrySetMemberValue(val, "followSchedule", state.FollowSchedule);
				((Character)val).faceDirection(state.FacingDirection);
				_onNpcReleased?.Invoke(val);
			}
		}
	}

	private static NPC? ResolveLiveNpc(PinnedNpcState state, Func<string, NPC?>? resolveNpc)
	{
		if (state.LiveNpc != null && IsNpcInCurrentLocation(state.LiveNpc))
		{
			return state.LiveNpc;
		}
		NPC val = resolveNpc?.Invoke(state.NpcId) ?? Game1.getCharacterFromName(state.NpcId, true, false);
		if (val != null && IsNpcInCurrentLocation(val))
		{
			state.LiveNpc = val;
			return val;
		}
		state.LiveNpc = null;
		return state.LiveNpc;
	}

	private static void SnapNpcToAnchor(NPC npc, Point anchorTile, Vector2 anchorPosition)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		if (!(((Character)npc).TilePoint == anchorTile) || !(Vector2.DistanceSquared(((Character)npc).Position, anchorPosition) <= 0.01f))
		{
			((Character)npc).Position = anchorPosition;
		}
	}

	private static void ClearEncounterMotion(NPC npc)
	{
		((Character)npc).Halt();
		TrySetMemberValue(npc, "moveUp", false);
		TrySetMemberValue(npc, "moveDown", false);
		TrySetMemberValue(npc, "moveLeft", false);
		TrySetMemberValue(npc, "moveRight", false);
		TrySetMemberValue(npc, "xVelocity", 0f);
		TrySetMemberValue(npc, "yVelocity", 0f);
	}

	private static bool IsNpcInCurrentLocation(NPC npc)
	{
		GameLocation currentLocation = ((Character)npc).currentLocation;
		return currentLocation != null && ((IEnumerable<NPC>)currentLocation.characters).Any((NPC candidate) => candidate == npc);
	}

	private static bool HasTemporaryController(NPC npc)
	{
		object value;
		return TryGetMemberValue(npc, "temporaryController", out value) && value != null;
	}

	private static void TrySetTemporaryController(NPC npc, object? value)
	{
		TrySetMemberValue(npc, "temporaryController", value);
	}

	private static MemberInfo? FindCachedMember(Type type, string memberName)
	{
		string key = type.FullName + "|" + memberName;
		return MemberCache.GetOrAdd(key, (string _, (Type type, string memberName) state) =>
		{
			var (type2, name) = state;
			return (MemberInfo?)(((object)type2.GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) ?? ((object)type2.GetField(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)));
		}, (type, memberName));
	}

	private static bool TryGetMemberValue(object source, string memberName, out object? value)
	{
		value = null;
		if (source == null || string.IsNullOrWhiteSpace(memberName))
		{
			return false;
		}
		MemberInfo memberInfo = FindCachedMember(source.GetType(), memberName);
		if (memberInfo is PropertyInfo propertyInfo)
		{
			value = propertyInfo.GetValue(source);
			return true;
		}
		if (memberInfo is FieldInfo fieldInfo)
		{
			value = fieldInfo.GetValue(source);
			return true;
		}
		return false;
	}

	private static bool TrySetMemberValue(object source, string memberName, object? value)
	{
		if (source == null || string.IsNullOrWhiteSpace(memberName))
		{
			return false;
		}
		try
		{
			MemberInfo memberInfo = FindCachedMember(source.GetType(), memberName);
			if (memberInfo is PropertyInfo { CanWrite: not false } propertyInfo)
			{
				propertyInfo.SetValue(source, value);
				return true;
			}
			if (memberInfo is FieldInfo fieldInfo)
			{
				fieldInfo.SetValue(source, value);
				return true;
			}
		}
		catch
		{
		}
		return false;
	}
}
