using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Netcode;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData.Crops;
using StardewValley.Inventories;
using StardewValley.Network;
using StardewValley.Objects;
using StardewValley.Pathfinding;
using StardewValley.TerrainFeatures;

namespace StardewLivingRPG.Systems;

public sealed class FarmhandWorker
{
	private enum TransitionCompletionAction
	{
		ResumeCurrentTask,
		ResumeQueue,
		BeginDeparture,
		ReleaseToSchedule
	}

	private sealed class PlayerBagSnapshot
	{
		public int NonNullItemCount { get; init; }

		public Dictionary<(string ItemId, int Quality), int> StackTotals { get; init; } = new Dictionary<(string, int), int>();
	}

	private readonly FarmhandWorkerState _state;

	private readonly FarmhandTaskAI _taskAI;

	private readonly FarmhandPathfinding _pathfinding;

	private readonly IMonitor _monitor;

	private readonly ScheduleOverrideService _scheduleOverrideService;

	private FarmhandWorkerPhase _phase = FarmhandWorkerPhase.OffDuty;

	private NPC? _npc;

	private Queue<FarmhandTask> _taskQueue = new Queue<FarmhandTask>();

	private FarmhandTask? _currentTask;

	private int _taskAnimationTicks;

	private int _taskFailureCount;

	private string _taskFailureKey = string.Empty;

	private readonly HashSet<Point> _abandonedTaskTilesToday = new HashSet<Point>();

	private FarmhandWorkerPhase _lastLoggedPhase = FarmhandWorkerPhase.OffDuty;

	private Point _farmGateTile;

	private Point _taskApproachTile;

	private string _returnLocationName = "Town";

	private Point _returnTile;

	private int _returnFacingDirection = 2;

	private int _idleRefreshTicks;

	private bool _hasScheduleOverride;

	private bool _commuteDutyLocked;

	private int _commuteArrivalTime;

	private int _commuteTimeoutTime;

	private Point _commuteArrivalTile;

	private bool _loggedCommuteFailureToday;

	private bool _lateCommuteAttempted;

	private bool _lateCommuteInProgress;

	private Queue<CommuteWalkLeg> _lateCommuteWalkLegs = new Queue<CommuteWalkLeg>();

	private string _activeInteriorLocationName = string.Empty;

	private Point _activeInteriorEntryTile;

	private Point _activeInteriorFarmReturnTile;

	private string _transitionTargetLocationName = string.Empty;

	private Point _transitionArrivalTile;

	private TransitionCompletionAction _transitionCompletionAction;

	private bool _departurePending;

	private int _departureRetryTicks;

	private Point _departureTargetTile;

	private const int DespawnHour = 17;

	private const int DepartureRetryIntervalTicks = 60;

	private const int TaskAnimationDuration = 30;

	private const int IdleRefreshIntervalTicks = 60;

	private const int MaxTaskFailures = 3;

	public string NpcId => _state.NpcId;

	public bool IsActive => _phase != FarmhandWorkerPhase.OffDuty;

	public FarmhandWorkerPhase Phase => _phase;

	public FarmhandWorkerState WorkerState => _state;

	public FarmhandWorker(FarmhandWorkerState state, IMonitor monitor, ScheduleOverrideService scheduleOverrideService)
	{
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		_state = state;
		_taskAI = new FarmhandTaskAI(state);
		_pathfinding = new FarmhandPathfinding(monitor);
		_monitor = monitor;
		_scheduleOverrideService = scheduleOverrideService;
		_farmGateTile = new Point(65, 15);
	}

	public bool OnDayStart(GameLocation? farm)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		_phase = FarmhandWorkerPhase.OffDuty;
		_taskQueue.Clear();
		_currentTask = null;
		_npc = null;
		_idleRefreshTicks = 0;
		_departurePending = false;
		_taskFailureCount = 0;
		_taskFailureKey = string.Empty;
		_abandonedTaskTilesToday.Clear();
		_loggedCommuteFailureToday = false;
		_lateCommuteAttempted = false;
		_lateCommuteInProgress = false;
		_lateCommuteWalkLegs.Clear();
		_hasScheduleOverride = false;
		_commuteDutyLocked = false;
		_commuteArrivalTime = 0;
		_commuteTimeoutTime = 0;
		_commuteArrivalTile = Point.Zero;
		ClearInteriorVisit();
		if (farm == null || !_state.IsHired || !ShouldWorkToday())
		{
			return false;
		}
		RebuildTaskQueue(farm);
		if (_taskQueue.Count == 0)
		{
			_phase = FarmhandWorkerPhase.Idle;
			_idleRefreshTicks = 0;
			return true;
		}
		if (!TryBeginCommuteToFarm(farm))
		{
			LogCommuteFailure();
			_phase = FarmhandWorkerPhase.OffDuty;
			return false;
		}
		return true;
	}

	public void Tick(GameLocation farm)
	{
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0455: Unknown result type (might be due to invalid IL or missing references)
		//IL_045b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0494: Unknown result type (might be due to invalid IL or missing references)
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06af: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d3: Unknown result type (might be due to invalid IL or missing references)
		if (_phase != _lastLoggedPhase)
		{
			IMonitor monitor = _monitor;
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(40, 6);
			defaultInterpolatedStringHandler.AppendLiteral("[farmhand] ");
			defaultInterpolatedStringHandler.AppendFormatted(_state.NpcId);
			defaultInterpolatedStringHandler.AppendLiteral(" phase ");
			defaultInterpolatedStringHandler.AppendFormatted(_lastLoggedPhase);
			defaultInterpolatedStringHandler.AppendLiteral(" -> ");
			defaultInterpolatedStringHandler.AppendFormatted(_phase);
			defaultInterpolatedStringHandler.AppendLiteral(" at ");
			defaultInterpolatedStringHandler.AppendFormatted(Game1.timeOfDay);
			defaultInterpolatedStringHandler.AppendLiteral(" npcLoc=");
			NPC? npc = _npc;
			object obj;
			if (npc == null)
			{
				obj = null;
			}
			else
			{
				GameLocation currentLocation = ((Character)npc).currentLocation;
				obj = ((currentLocation != null) ? currentLocation.Name : null);
			}
			if (obj == null)
			{
				obj = "(none)";
			}
			defaultInterpolatedStringHandler.AppendFormatted((string?)obj);
			defaultInterpolatedStringHandler.AppendLiteral(" tile=");
			defaultInterpolatedStringHandler.AppendFormatted((_npc == null) ? "-" : $"{((Character)_npc).TilePoint.X},{((Character)_npc).TilePoint.Y}");
			monitor.Log(defaultInterpolatedStringHandler.ToStringAndClear(), (LogLevel)1);
			_lastLoggedPhase = _phase;
		}
		if (_phase == FarmhandWorkerPhase.OffDuty)
		{
			return;
		}
		if (_phase == FarmhandWorkerPhase.CommutingToFarm)
		{
			UpdateCommuteToFarm(farm);
			return;
		}
		if (Game1.timeOfDay >= 1700)
		{
			if (_npc == null)
			{
				_phase = FarmhandWorkerPhase.OffDuty;
				return;
			}
			if (IsInActiveInterior(((Character)_npc).currentLocation))
			{
				_currentTask = null;
				if (_phase != FarmhandWorkerPhase.WalkingToTransition || !string.Equals(_transitionTargetLocationName, farm.Name, StringComparison.OrdinalIgnoreCase))
				{
					if (!TryBeginInteriorExit(farm, TransitionCompletionAction.BeginDeparture))
					{
						WarpBackToFarm(farm);
						BeginDeparture(farm);
					}
					return;
				}
			}
			else if (_phase != FarmhandWorkerPhase.WalkingToGate)
			{
				if (_phase == FarmhandWorkerPhase.WalkingToTransition && !string.Equals(_transitionTargetLocationName, farm.Name, StringComparison.OrdinalIgnoreCase))
				{
					_currentTask = null;
					_transitionTargetLocationName = string.Empty;
				}
				BeginDeparture(farm);
				return;
			}
		}
		if (_npc == null)
		{
			if (_phase == FarmhandWorkerPhase.Idle)
			{
				UpdateIdleStandby(farm);
			}
			return;
		}
		GameLocation currentLocation2 = ((Character)_npc).currentLocation;
		bool flag = string.Equals((currentLocation2 != null) ? currentLocation2.Name : null, farm.Name, StringComparison.OrdinalIgnoreCase);
		bool flag2 = IsInActiveInterior(((Character)_npc).currentLocation);
		if (!flag && !flag2)
		{
			if (_phase == FarmhandWorkerPhase.WalkingToGate)
			{
				ReleaseToHome();
				return;
			}
			if (!string.IsNullOrWhiteSpace(_activeInteriorLocationName))
			{
				if (_pathfinding.TryResolveLocationIdentity(_activeInteriorLocationName, out GameLocation location) && location != null)
				{
					Game1.warpCharacter(_npc, location, new Vector2((float)_activeInteriorEntryTile.X, (float)_activeInteriorEntryTile.Y));
				}
				else
				{
					Game1.warpCharacter(_npc, farm.Name, new Vector2((float)_farmGateTile.X, (float)_farmGateTile.Y));
				}
			}
			else
			{
				Game1.warpCharacter(_npc, farm.Name, new Vector2((float)_farmGateTile.X, (float)_farmGateTile.Y));
			}
		}
		switch (_phase)
		{
		case FarmhandWorkerPhase.CommutingToFarm:
			break;
		case FarmhandWorkerPhase.Spawning:
			AdvanceToNextTask(farm);
			break;
		case FarmhandWorkerPhase.WalkingToTransition:
			if (_pathfinding.IsPathComplete(_npc) || ((Character)_npc).TilePoint == _taskApproachTile)
			{
				CompleteLocationTransition(farm);
			}
			break;
		case FarmhandWorkerPhase.WalkingToTask:
			if (_pathfinding.IsPathComplete(_npc) || ((Character)_npc).TilePoint == _taskApproachTile)
			{
				_phase = FarmhandWorkerPhase.PerformingTask;
				_taskAnimationTicks = 0;
				((Character)_npc).controller = null;
				((Character)_npc).Halt();
				FarmhandAnimations.Play(_npc, _currentTask);
			}
			break;
		case FarmhandWorkerPhase.PerformingTask:
		{
			_taskAnimationTicks++;
			if (_taskAnimationTicks < 30)
			{
				break;
			}
			FarmhandAnimations.Stop(_npc);
			if (ExecuteTask(farm))
			{
				_state.CompletedWorkToday = true;
				AdvanceToNextTask(farm);
				break;
			}
			FarmhandTask currentTask = _currentTask;
			_currentTask = null;
			string taskFailureKey = GetTaskFailureKey(currentTask);
			if (!string.Equals(taskFailureKey, _taskFailureKey, StringComparison.Ordinal))
			{
				_taskFailureKey = taskFailureKey;
				_taskFailureCount = 0;
			}
			_taskFailureCount++;
			if (_taskFailureCount >= 3)
			{
				if (currentTask != null)
				{
					_abandonedTaskTilesToday.Add(new Point((int)currentTask.Tile.X, (int)currentTask.Tile.Y));
				}
				AdvanceToNextTask(farm);
				break;
			}
			if (currentTask != null && IsAnimalTask(currentTask.Type))
			{
				if (!TryRetargetCurrentAnimalTask(((Character)_npc).currentLocation ?? farm, currentTask, out FarmhandTask refreshedTask) || !TryStartTaskInLocation(((Character)_npc).currentLocation ?? farm, refreshedTask))
				{
					AdvanceToNextTask(farm);
				}
				break;
			}
			if (currentTask != null)
			{
				_taskQueue.Enqueue(currentTask);
			}
			_phase = FarmhandWorkerPhase.Idle;
			_idleRefreshTicks = 0;
			break;
		}
		case FarmhandWorkerPhase.WalkingToGate:
			if (_departurePending)
			{
				UpdatePendingDeparture(farm);
			}
			else if (_pathfinding.IsPathComplete(_npc) || ((Character)_npc).TilePoint == _departureTargetTile)
			{
				ReleaseToHome();
			}
			break;
		case FarmhandWorkerPhase.Idle:
			UpdateIdleStandby(farm);
			break;
		case FarmhandWorkerPhase.OffDuty:
			break;
		}
	}

	public void DismissNow()
	{
		if (_npc == null)
		{
			_hasScheduleOverride = false;
			_phase = FarmhandWorkerPhase.OffDuty;
			return;
		}
		if (_phase == FarmhandWorkerPhase.CommutingToFarm)
		{
			RestoreVanillaScheduleAndResume();
			_npc = null;
			_phase = FarmhandWorkerPhase.OffDuty;
			return;
		}
		Farm farm = Game1.getFarm();
		if (farm != null && IsInActiveInterior(((Character)_npc).currentLocation))
		{
			_currentTask = null;
			if (TryBeginInteriorExit((GameLocation)(object)farm, TransitionCompletionAction.ReleaseToSchedule))
			{
				return;
			}
		}
		ReleaseToHome();
	}

	private void RebuildTaskQueue(GameLocation farm)
	{
		List<FarmhandTask> list = _taskAI.BuildTaskQueue(farm);
		if (_abandonedTaskTilesToday.Count > 0)
		{
			list = list.Where((FarmhandTask task) =>
			{
				//IL_0007: Unknown result type (might be due to invalid IL or missing references)
				//IL_0013: Unknown result type (might be due to invalid IL or missing references)
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				return !_abandonedTaskTilesToday.Contains(new Point((int)task.Tile.X, (int)task.Tile.Y));
			}).ToList();
		}
		_taskQueue = new Queue<FarmhandTask>(list);
		_currentTask = null;
	}

	private void UpdateIdleStandby(GameLocation farm)
	{
		_idleRefreshTicks++;
		if (_idleRefreshTicks < 60 || Game1.timeOfDay >= 1700)
		{
			return;
		}
		_idleRefreshTicks = 0;
		RebuildTaskQueue(farm);
		if (_taskQueue.Count != 0)
		{
			if (_npc != null)
			{
				_phase = FarmhandWorkerPhase.Spawning;
			}
			else
			{
				TryRetryCommuteToFarm(farm);
			}
		}
	}

	private void TryRetryCommuteToFarm(GameLocation farm)
	{
		NPC val = ResolveNpc(_state.NpcId);
		if (val != null)
		{
			GameLocation currentLocation = ((Character)val).currentLocation;
			if (string.Equals((currentLocation != null) ? currentLocation.Name : null, farm.Name, StringComparison.OrdinalIgnoreCase))
			{
				_npc = val;
				_pathfinding.TakeControlForDuty(val);
				BeginDutyOnFarm();
				return;
			}
		}
		int commuteArrivalTime = 0;
		bool flag = val != null && TryResolveCommuteSlot(val, out commuteArrivalTime, out string _);
		bool flag2 = flag && Game1.timeOfDay < commuteArrivalTime;
		if (flag2 && TryBeginCommuteToFarm(farm))
		{
			return;
		}
		if (val != null && !_lateCommuteAttempted && Game1.timeOfDay < 1500)
		{
			GameLocation currentLocation2 = ((Character)val).currentLocation;
			if (!string.Equals((currentLocation2 != null) ? currentLocation2.Name : null, farm.Name, StringComparison.OrdinalIgnoreCase) && !IsInActiveInterior(((Character)val).currentLocation) && TryBeginLateCommuteToFarm(farm, val))
			{
				return;
			}
		}
		IMonitor monitor = _monitor;
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(100, 8);
		defaultInterpolatedStringHandler.AppendLiteral("Farmhand commute retry skipped for ");
		defaultInterpolatedStringHandler.AppendFormatted(_state.NpcId);
		defaultInterpolatedStringHandler.AppendLiteral(" at ");
		defaultInterpolatedStringHandler.AppendFormatted(Game1.timeOfDay);
		defaultInterpolatedStringHandler.AppendLiteral(": npcFound=");
		defaultInterpolatedStringHandler.AppendFormatted(val != null);
		defaultInterpolatedStringHandler.AppendLiteral(" npcLoc=");
		object obj;
		if (val == null)
		{
			obj = null;
		}
		else
		{
			GameLocation currentLocation3 = ((Character)val).currentLocation;
			obj = ((currentLocation3 != null) ? currentLocation3.Name : null);
		}
		if (obj == null)
		{
			obj = "-";
		}
		defaultInterpolatedStringHandler.AppendFormatted((string?)obj);
		defaultInterpolatedStringHandler.AppendLiteral(" schedule=");
		defaultInterpolatedStringHandler.AppendFormatted((((val != null) ? val.Schedule : null) == null) ? (-1) : val.Schedule.Count);
		defaultInterpolatedStringHandler.AppendLiteral(" slotResolved=");
		defaultInterpolatedStringHandler.AppendFormatted(flag);
		defaultInterpolatedStringHandler.AppendLiteral(" slot=");
		defaultInterpolatedStringHandler.AppendFormatted(commuteArrivalTime);
		defaultInterpolatedStringHandler.AppendLiteral(" stillOpen=");
		defaultInterpolatedStringHandler.AppendFormatted(flag2);
		defaultInterpolatedStringHandler.AppendLiteral(".");
		monitor.Log(defaultInterpolatedStringHandler.ToStringAndClear(), (LogLevel)0);
	}

	private bool TryBeginCommuteToFarm(GameLocation farm)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		if (_npc != null)
		{
			return false;
		}
		NPC val = ResolveNpc(_state.NpcId);
		if (val == null)
		{
			return false;
		}
		if (!ReloadTodayScheduleForCommute(val))
		{
			_monitor.Log("Farmhand commute schedule reload failed for " + _state.NpcId + ".", (LogLevel)1);
			return false;
		}
		if (_pathfinding.TryResolveFarmEntryTile(farm, val, out var tile))
		{
			_farmGateTile = tile;
		}
		if (!TryResolveCommuteSlot(val, out int commuteArrivalTime, out string destinationLocation))
		{
			_monitor.Log("Farmhand commute slot resolution failed for " + _state.NpcId + ".", (LogLevel)1);
			return false;
		}
		if (Game1.timeOfDay >= commuteArrivalTime)
		{
			_monitor.Log($"Farmhand commute patch skipped for {_state.NpcId}: time {Game1.timeOfDay} is already past arrival slot {commuteArrivalTime}.", (LogLevel)1);
			return false;
		}
		return LaunchCommutePatch(val, farm, commuteArrivalTime, destinationLocation);
	}

	private bool TryBeginLateCommuteToFarm(GameLocation farm, NPC npc)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		_lateCommuteAttempted = true;
		if (!ReloadTodayScheduleForCommute(npc))
		{
			_monitor.Log("Farmhand late commute schedule reload failed for " + _state.NpcId + ".", (LogLevel)1);
			return false;
		}
		if (_pathfinding.TryResolveFarmEntryTile(farm, npc, out var tile))
		{
			_farmGateTile = tile;
		}
		int num = Math.Min(AddTime(Game1.timeOfDay, 30), 1690);
		int num2 = (num % 100 + 9) / 10 * 10;
		num = ((num2 >= 60) ? ((num / 100 + 1) * 100) : (num / 100 * 100 + num2));
		_lateCommuteInProgress = true;
		int commuteArrivalTime = num;
		GameLocation currentLocation = ((Character)npc).currentLocation;
		if (!LaunchCommutePatch(npc, farm, commuteArrivalTime, (((currentLocation != null) ? currentLocation.Name : null) ?? "(unknown)") + " (late commute)"))
		{
			return false;
		}
		TryBeginLateCommuteWalk(npc, farm, num);
		return true;
	}

	private void TryBeginLateCommuteWalk(NPC npc, GameLocation farm, int commuteArrivalTime)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		GameLocation currentLocation = ((Character)npc).currentLocation;
		if (currentLocation != null && _pathfinding.TryPlanWarpGraphRoute(currentLocation.Name, farm, _farmGateTile, out List<CommuteWalkLeg> legs) && legs.Count != 0 && _pathfinding.TryStartPath(npc, currentLocation, legs[0].TargetTile))
		{
			_lateCommuteWalkLegs = new Queue<CommuteWalkLeg>(legs);
			_commuteTimeoutTime = AddTime(commuteArrivalTime, 240);
			_monitor.Log($"Farmhand {_state.NpcId} late commute walking {legs.Count} legs from {currentLocation.Name}.", (LogLevel)1);
		}
	}

	private bool LaunchCommutePatch(NPC npc, GameLocation farm, int commuteArrivalTime, string originalDestinationLabel)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		_scheduleOverrideService.RestoreVanillaSchedule(npc, releaseBackup: true);
		if (!_scheduleOverrideService.TryPatchSingleEntry(npc, commuteArrivalTime, farm, _farmGateTile))
		{
			_scheduleOverrideService.CommitVanillaRestore(((Character)npc).Name);
			string value = farm.NameOrUniqueName ?? farm.Name ?? "(unknown)";
			_monitor.Log($"Farmhand commute patch failed for {_state.NpcId}: destination={value}, requestedTile=({_farmGateTile.X},{_farmGateTile.Y}).", (LogLevel)1);
			return false;
		}
		_monitor.Log($"Farmhand commute patch applied for {_state.NpcId}: {originalDestinationLabel} at {commuteArrivalTime} -> Farm ({_farmGateTile.X},{_farmGateTile.Y}).", (LogLevel)1);
		_npc = npc;
		_hasScheduleOverride = true;
		_commuteDutyLocked = false;
		_commuteArrivalTime = commuteArrivalTime;
		_commuteTimeoutTime = AddTime(commuteArrivalTime, 120);
		_commuteArrivalTile = _farmGateTile;
		CaptureReturnPoint(npc);
		_phase = FarmhandWorkerPhase.CommutingToFarm;
		_pathfinding.ResumeScheduleFromCurrentLocation(npc, Game1.timeOfDay);
		return true;
	}

	private void UpdateCommuteToFarm(GameLocation farm)
	{
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null)
		{
			_phase = FarmhandWorkerPhase.Idle;
			return;
		}
		if (!_commuteDutyLocked && HasVisibleCommuteStarted())
		{
			LockDutyForToday();
		}
		if (Game1.timeOfDay >= 1700)
		{
			AbortCommute();
		}
		else if (HasCommuteTimedOut())
		{
			if (_lateCommuteWalkLegs.Count > 0)
			{
				DegradeLateCommuteWalkToFarmGate(farm);
			}
			else
			{
				AbortCommute();
			}
		}
		else
		{
			if (_lateCommuteWalkLegs.Count > 0 && TryAdvanceLateCommuteWalk())
			{
				return;
			}
			GameLocation currentLocation = ((Character)_npc).currentLocation;
			string text = ((currentLocation != null) ? currentLocation.Name : null);
			bool flag = (text?.IndexOf("WarpRoom", StringComparison.OrdinalIgnoreCase) ?? (-1)) >= 0;
			bool flag2 = string.Equals(text, farm.Name, StringComparison.OrdinalIgnoreCase);
			if (Game1.timeOfDay >= _commuteArrivalTime && (flag || (_lateCommuteInProgress && !flag2)))
			{
				_monitor.Log("Farmhand " + _state.NpcId + " commute: arriving at farm gate.", (LogLevel)1);
				_pathfinding.TakeControlForDuty(_npc);
				Game1.warpCharacter(_npc, farm, new Vector2((float)_farmGateTile.X, (float)_farmGateTile.Y));
				BeginDutyOnFarm();
				return;
			}
			GameLocation currentLocation2 = ((Character)_npc).currentLocation;
			if (string.Equals((currentLocation2 != null) ? currentLocation2.Name : null, farm.Name, StringComparison.OrdinalIgnoreCase))
			{
				int num = Math.Abs(((Character)_npc).TilePoint.X - _commuteArrivalTile.X);
				int num2 = Math.Abs(((Character)_npc).TilePoint.Y - _commuteArrivalTile.Y);
				if (num <= 1 && num2 <= 1)
				{
					_pathfinding.TakeControlForDuty(_npc);
					BeginDutyOnFarm();
				}
			}
		}
	}

	private bool TryAdvanceLateCommuteWalk()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		CommuteWalkLeg commuteWalkLeg = _lateCommuteWalkLegs.Peek();
		if (!_pathfinding.IsPathComplete(_npc) && ((Character)_npc).TilePoint != commuteWalkLeg.TargetTile)
		{
			return true;
		}
		_lateCommuteWalkLegs.Dequeue();
		if (_lateCommuteWalkLegs.Count == 0)
		{
			_pathfinding.TakeControlForDuty(_npc);
			BeginDutyOnFarm();
			return true;
		}
		if (!_pathfinding.TryResolveLocationIdentity(commuteWalkLeg.NextLocationName, out GameLocation location))
		{
			_lateCommuteWalkLegs.Clear();
			return false;
		}
		_monitor.Log($"Farmhand {_state.NpcId} late commute leg {commuteWalkLeg.LocationName}->{commuteWalkLeg.NextLocationName}.", (LogLevel)1);
		Game1.warpCharacter(_npc, location, new Vector2((float)commuteWalkLeg.NextEntryTile.X, (float)commuteWalkLeg.NextEntryTile.Y));
		CommuteWalkLeg commuteWalkLeg2 = _lateCommuteWalkLegs.Peek();
		if (!_pathfinding.TryStartPath(_npc, location, commuteWalkLeg2.TargetTile))
		{
			_lateCommuteWalkLegs.Clear();
			return false;
		}
		return true;
	}

	private void DegradeLateCommuteWalkToFarmGate(GameLocation farm)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		_monitor.Log("Farmhand " + _state.NpcId + " late commute stalled; arriving at farm gate.", (LogLevel)1);
		_lateCommuteWalkLegs.Clear();
		_pathfinding.TakeControlForDuty(_npc);
		Game1.warpCharacter(_npc, farm, new Vector2((float)_farmGateTile.X, (float)_farmGateTile.Y));
		BeginDutyOnFarm();
	}

	private void BeginDutyOnFarm()
	{
		if (_npc != null)
		{
			LockDutyForToday();
			_phase = FarmhandWorkerPhase.Spawning;
			_monitor.Log(I18n.Get("farmhand.worker.info.started_duty", $"Farmhand {_state.NpcId} started duty with {_taskQueue.Count} tasks.", new
			{
				npc = _state.NpcId,
				taskCount = _taskQueue.Count
			}), (LogLevel)1);
		}
	}

	private void LockDutyForToday()
	{
		if (!_commuteDutyLocked)
		{
			if (_state.HasPrepaidNextWorkday)
			{
				_state.IsPrepayLocked = true;
			}
			_state.WasOnDutyToday = true;
			_commuteDutyLocked = true;
		}
	}

	public void ShutdownForDayEnd()
	{
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		Farm farm = Game1.getFarm();
		if (farm != null)
		{
			TryDepositHarvestIntoChest((GameLocation)(object)farm);
		}
		if (_npc == null)
		{
			ResetCommuteState();
			_phase = FarmhandWorkerPhase.OffDuty;
			return;
		}
		if (_phase == FarmhandWorkerPhase.CommutingToFarm)
		{
			AbortCommute();
			return;
		}
		if (farm != null && IsInActiveInterior(((Character)_npc).currentLocation))
		{
			WarpBackToFarm((GameLocation)(object)farm);
		}
		if (_hasScheduleOverride)
		{
			RestoreVanillaScheduleAndResume();
		}
		else if (!string.IsNullOrWhiteSpace(_returnLocationName))
		{
			_pathfinding.ReleaseToSchedule(_npc, _returnLocationName, _returnTile, _returnFacingDirection, Game1.timeOfDay);
		}
		_npc = null;
		ClearInteriorVisit();
		_phase = FarmhandWorkerPhase.OffDuty;
	}

	private void AdvanceToNextTask(GameLocation farm)
	{
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null)
		{
			_phase = FarmhandWorkerPhase.OffDuty;
			return;
		}
		GameLocation val = ((Character)_npc).currentLocation ?? farm;
		if (IsInActiveInterior(val))
		{
			FarmhandTask task;
			while (TryTakeNextInteriorAnimalTask(_activeInteriorLocationName, out task))
			{
				if (TryStartTaskInLocation(val, task))
				{
					return;
				}
			}
			if (TryBeginInteriorExit(farm, TransitionCompletionAction.ResumeQueue))
			{
				return;
			}
			WarpBackToFarm(farm);
			val = farm;
		}
		FarmhandTask task2;
		while (TryTakeNextQueuedTask(out task2))
		{
			if (task2.RequiresInteriorVisit && !string.IsNullOrWhiteSpace(task2.TargetLocationName) && !string.Equals(GetLocationIdentity(val), task2.TargetLocationName, StringComparison.OrdinalIgnoreCase))
			{
				if (TryBeginInteriorVisit(farm, task2))
				{
					return;
				}
				_currentTask = null;
				continue;
			}
			if (TryStartTaskInLocation(val, task2))
			{
				return;
			}
			_monitor.Log($"[farmhand] {_state.NpcId} task start failed: {task2.Type} at {val.Name} ({(int)task2.Tile.X},{(int)task2.Tile.Y})", (LogLevel)1);
		}
		_phase = FarmhandWorkerPhase.Idle;
		_idleRefreshTicks = 0;
	}

	private void BeginDeparture(GameLocation farm)
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null)
		{
			return;
		}
		if (IsInActiveInterior(((Character)_npc).currentLocation))
		{
			_currentTask = null;
			if (TryBeginInteriorExit(farm, TransitionCompletionAction.BeginDeparture))
			{
				return;
			}
			WarpBackToFarm(farm);
		}
		_currentTask = null;
		((Character)_npc).Halt();
		_phase = FarmhandWorkerPhase.WalkingToGate;
		if (_pathfinding.TryResolveFarmExitWarpTile(farm, _farmGateTile, out var tile) && ((Character)_npc).TilePoint == tile)
		{
			ReleaseToHome();
		}
		else if (!TryStartDepartureWalk(farm))
		{
			LogDepartureBlocked(farm);
			_departurePending = true;
			_departureRetryTicks = 0;
		}
	}

	private void UpdatePendingDeparture(GameLocation farm)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null)
		{
			return;
		}
		_departureRetryTicks++;
		if (_departureRetryTicks >= 60)
		{
			_departureRetryTicks = 0;
			if (TryStartDepartureWalk(farm))
			{
				_departurePending = false;
			}
			else if (!Utility.isOnScreen(((Character)_npc).TilePoint, 128, ((Character)_npc).currentLocation))
			{
				_monitor.Log("[farmhand] " + _state.NpcId + " still has no route to the gate; leaving off-screen.", (LogLevel)1);
				ReleaseToHome();
			}
		}
	}

	private bool TryStartDepartureWalk(GameLocation farm)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null)
		{
			return false;
		}
		foreach (Point departureCandidateTile in GetDepartureCandidateTiles(farm))
		{
			if (_pathfinding.IsTileBlockedForNpc(farm, departureCandidateTile, _npc) || !_pathfinding.TryStartPath(_npc, farm, departureCandidateTile, logFailure: false))
			{
				continue;
			}
			_departureTargetTile = departureCandidateTile;
			return true;
		}
		return false;
	}

	private IEnumerable<Point> GetDepartureCandidateTiles(GameLocation farm)
	{
		if (_pathfinding.TryResolveFarmExitWarpTile(farm, _farmGateTile, out var exitWarpTile))
		{
			yield return exitWarpTile;
		}
		yield return _farmGateTile;
		for (int dy = -1; dy <= 1; dy++)
		{
			for (int dx = -1; dx <= 1; dx++)
			{
				if (dx != 0 || dy != 0)
				{
					yield return new Point(_farmGateTile.X + dx, _farmGateTile.Y + dy);
				}
			}
		}
	}

	private void LogDepartureBlocked(GameLocation farm)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		if (_npc != null)
		{
			bool value = _pathfinding.IsTileBlockedForNpc(farm, _farmGateTile, _npc);
			Point tilePoint = ((Character)Game1.player).TilePoint;
			bool value2 = ((Character)Game1.player).currentLocation == farm && Math.Abs(tilePoint.X - _farmGateTile.X) <= 2 && Math.Abs(tilePoint.Y - _farmGateTile.Y) <= 2;
			Point tilePoint2 = ((Character)_npc).TilePoint;
			int value3 = ((IEnumerable<Point>)new Point[4]
			{
				new Point(tilePoint2.X + 1, tilePoint2.Y),
				new Point(tilePoint2.X - 1, tilePoint2.Y),
				new Point(tilePoint2.X, tilePoint2.Y + 1),
				new Point(tilePoint2.X, tilePoint2.Y - 1)
			}).Count((Func<Point, bool>)((Point tile) =>
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				return !_pathfinding.IsTileBlockedForNpc(farm, tile, _npc);
			}));
			_monitor.Log($"[farmhand] {_state.NpcId} has no route to the gate ({_farmGateTile.X},{_farmGateTile.Y}) from ({tilePoint2.X},{tilePoint2.Y}) at {Game1.timeOfDay}: gateBlocked={value} playerNearGate={value2} openNeighbours={value3}/4; waiting to retry.", (LogLevel)1);
		}
	}

	private void ReleaseToHome()
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		_departurePending = false;
		Farm farm = Game1.getFarm();
		if (farm != null)
		{
			TryDepositHarvestIntoChest((GameLocation)(object)farm);
		}
		if (_npc != null)
		{
			if (_hasScheduleOverride)
			{
				_scheduleOverrideService.RestoreVanillaSchedule(_npc);
				ResetCommuteState();
			}
			_pathfinding.ReleaseToSchedule(_npc, _returnLocationName, _returnTile, _returnFacingDirection, Game1.timeOfDay);
			_npc = null;
		}
		ClearInteriorVisit();
		_phase = FarmhandWorkerPhase.OffDuty;
	}

	private bool TryTakeNextQueuedTask(out FarmhandTask task)
	{
		if (_taskQueue.Count > 0)
		{
			task = _taskQueue.Dequeue();
			return true;
		}
		task = null;
		return false;
	}

	private bool TryTakeNextInteriorAnimalTask(string interiorLocationName, out FarmhandTask task)
	{
		List<FarmhandTask> list = _taskQueue.ToList();
		int num = list.FindIndex((FarmhandTask candidate) => candidate.RequiresInteriorVisit && string.Equals(candidate.TargetLocationName, interiorLocationName, StringComparison.OrdinalIgnoreCase));
		if (num < 0)
		{
			task = null;
			return false;
		}
		task = list[num];
		list.RemoveAt(num);
		_taskQueue = new Queue<FarmhandTask>(list);
		return true;
	}

	private bool TryStartTaskInLocation(GameLocation location, FarmhandTask task)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null)
		{
			return false;
		}
		if ((task.Type == FarmhandTaskType.FeedAnimal || task.Type == FarmhandTaskType.PetAnimal) && !TryRefreshAnimalTaskForLocation(location, task, out task))
		{
			return false;
		}
		Point targetTile = new Point((int)task.Tile.X, (int)task.Tile.Y);
		if (!_pathfinding.TryResolveApproachTile(location, targetTile, _npc, out _taskApproachTile))
		{
			return false;
		}
		_currentTask = task;
		if (((Character)_npc).TilePoint == _taskApproachTile)
		{
			_phase = FarmhandWorkerPhase.PerformingTask;
			_taskAnimationTicks = 0;
			((Character)_npc).controller = null;
			((Character)_npc).Halt();
			FarmhandAnimations.Play(_npc, _currentTask);
			return true;
		}
		if (_pathfinding.TryStartPath(_npc, location, _taskApproachTile))
		{
			_phase = FarmhandWorkerPhase.WalkingToTask;
			return true;
		}
		_currentTask = null;
		return false;
	}

	private bool TryBeginInteriorVisit(GameLocation farm, FarmhandTask task)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null || string.IsNullOrWhiteSpace(task.TargetLocationName))
		{
			return false;
		}
		if (!_pathfinding.TryResolveLocationTransition(farm, task.TargetLocationName, _npc, out var fromTile, out var toTile))
		{
			return false;
		}
		if (!_pathfinding.TryResolveApproachTile(farm, fromTile, _npc, out _taskApproachTile))
		{
			return false;
		}
		_currentTask = task;
		_activeInteriorFarmReturnTile = fromTile;
		_transitionTargetLocationName = task.TargetLocationName;
		_transitionArrivalTile = toTile;
		_transitionCompletionAction = TransitionCompletionAction.ResumeCurrentTask;
		if (((Character)_npc).TilePoint == _taskApproachTile)
		{
			_phase = FarmhandWorkerPhase.WalkingToTransition;
			CompleteLocationTransition(farm);
			return true;
		}
		if (_pathfinding.TryStartPath(_npc, farm, _taskApproachTile))
		{
			_phase = FarmhandWorkerPhase.WalkingToTransition;
			return true;
		}
		_currentTask = null;
		_transitionTargetLocationName = string.Empty;
		_transitionArrivalTile = Point.Zero;
		return false;
	}

	private bool TryBeginInteriorExit(GameLocation farm, TransitionCompletionAction action)
	{
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null || string.IsNullOrWhiteSpace(_activeInteriorLocationName))
		{
			return false;
		}
		GameLocation currentLocation = ((Character)_npc).currentLocation;
		if (currentLocation == null)
		{
			return false;
		}
		if (!_pathfinding.TryResolveLocationTransition(currentLocation, farm.Name, _npc, out var fromTile, out var toTile))
		{
			return false;
		}
		if (!_pathfinding.TryResolveApproachTile(currentLocation, fromTile, _npc, out _taskApproachTile))
		{
			return false;
		}
		_transitionTargetLocationName = farm.Name;
		_transitionArrivalTile = ((toTile == Point.Zero) ? GetInteriorReturnTile() : toTile);
		_transitionCompletionAction = action;
		if (((Character)_npc).TilePoint == _taskApproachTile)
		{
			_phase = FarmhandWorkerPhase.WalkingToTransition;
			CompleteLocationTransition(farm);
			return true;
		}
		if (_pathfinding.TryStartPath(_npc, currentLocation, _taskApproachTile))
		{
			_phase = FarmhandWorkerPhase.WalkingToTransition;
			return true;
		}
		return false;
	}

	private void CompleteLocationTransition(GameLocation farm)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		if (_npc == null || string.IsNullOrWhiteSpace(_transitionTargetLocationName))
		{
			_phase = FarmhandWorkerPhase.Idle;
			return;
		}
		string transitionTargetLocationName = _transitionTargetLocationName;
		Point val;
		if (_transitionArrivalTile == Point.Zero)
		{
			val = (string.Equals(transitionTargetLocationName, farm.Name, StringComparison.OrdinalIgnoreCase) ? GetInteriorReturnTile() : _taskApproachTile);
		}
		else
		{
			val = _transitionArrivalTile;
		}
		GameLocation val2 = (_pathfinding.TryResolveLocationIdentity(transitionTargetLocationName, out GameLocation location) ? location : null);
		bool flag = val2 == null;
		if (val2 != null)
		{
			Game1.warpCharacter(_npc, val2, new Vector2((float)val.X, (float)val.Y));
			transitionTargetLocationName = GetLocationIdentity(val2);
		}
		else
		{
			Game1.warpCharacter(_npc, farm, new Vector2((float)GetInteriorReturnTile().X, (float)GetInteriorReturnTile().Y));
			transitionTargetLocationName = farm.Name;
		}
		((Character)_npc).faceDirection(2);
		TransitionCompletionAction transitionCompletionAction = _transitionCompletionAction;
		if (string.Equals(transitionTargetLocationName, farm.Name, StringComparison.OrdinalIgnoreCase))
		{
			ClearInteriorVisit();
		}
		else
		{
			_activeInteriorLocationName = transitionTargetLocationName;
			_activeInteriorEntryTile = val;
		}
		_transitionTargetLocationName = string.Empty;
		_transitionArrivalTile = Point.Zero;
		_transitionCompletionAction = TransitionCompletionAction.ResumeQueue;
		switch (transitionCompletionAction)
		{
		case TransitionCompletionAction.ResumeCurrentTask:
			if (flag)
			{
				_currentTask = null;
				AdvanceToNextTask(farm);
			}
			else if (_currentTask == null || !TryStartTaskInLocation(((Character)_npc).currentLocation ?? farm, _currentTask))
			{
				_currentTask = null;
				AdvanceToNextTask(farm);
			}
			break;
		case TransitionCompletionAction.BeginDeparture:
			_currentTask = null;
			BeginDeparture(farm);
			break;
		case TransitionCompletionAction.ReleaseToSchedule:
			_currentTask = null;
			ReleaseToHome();
			break;
		default:
			_currentTask = null;
			_phase = FarmhandWorkerPhase.Spawning;
			break;
		}
	}

	private bool IsInActiveInterior(GameLocation? location)
	{
		return location != null && !string.IsNullOrWhiteSpace(_activeInteriorLocationName) && string.Equals(GetLocationIdentity(location), _activeInteriorLocationName, StringComparison.OrdinalIgnoreCase);
	}

	private Point GetInteriorReturnTile()
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		return (_activeInteriorFarmReturnTile != Point.Zero) ? _activeInteriorFarmReturnTile : _farmGateTile;
	}

	private void WarpBackToFarm(GameLocation farm)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		if (_npc != null)
		{
			Game1.warpCharacter(_npc, farm.Name, new Vector2((float)GetInteriorReturnTile().X, (float)GetInteriorReturnTile().Y));
		}
		ClearInteriorVisit();
	}

	private void ClearInteriorVisit()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		_activeInteriorLocationName = string.Empty;
		_activeInteriorEntryTile = Point.Zero;
		_activeInteriorFarmReturnTile = Point.Zero;
		_transitionTargetLocationName = string.Empty;
		_transitionArrivalTile = Point.Zero;
		_transitionCompletionAction = TransitionCompletionAction.ResumeQueue;
	}

	private static string GetLocationIdentity(GameLocation? location)
	{
		return ((location != null) ? location.NameOrUniqueName : null) ?? ((location != null) ? location.Name : null) ?? string.Empty;
	}

	private bool ExecuteTask(GameLocation farm)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		if (_currentTask == null || _npc == null)
		{
			return false;
		}
		GameLocation currentLocation = ((Character)_npc).currentLocation ?? farm;
		Point tilePoint = ((Character)_npc).TilePoint;
		return _currentTask.Type switch
		{
			FarmhandTaskType.WaterCrop => IsWithinTaskRange(tilePoint, _currentTask.Tile, 2) && WaterCropAt(farm, _currentTask.Tile), 
			FarmhandTaskType.HarvestCrop => IsWithinTaskRange(tilePoint, _currentTask.Tile, 2) && HarvestCropAt(farm, _currentTask.Tile), 
			FarmhandTaskType.FeedAnimal => FeedAnimalAt(farm, currentLocation, tilePoint, _currentTask.TargetId), 
			FarmhandTaskType.PetAnimal => PetAnimalAt(farm, currentLocation, tilePoint, _currentTask.TargetId), 
			_ => false, 
		};
	}

	private static bool WaterCropAt(GameLocation farm, Vector2 tile)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		TerrainFeature val = default;
		if (((NetDictionary<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>>)(object)farm.terrainFeatures).TryGetValue(tile, ref val))
		{
			HoeDirt val2 = (HoeDirt)(object)((val is HoeDirt) ? val : null);
			if (val2 != null && val2.crop != null && !((NetFieldBase<bool, NetBool>)(object)val2.crop.dead).Value && ((NetFieldBase<int, NetInt>)(object)val2.state).Value == 0)
			{
				((NetFieldBase<int, NetInt>)(object)val2.state).Value = 1;
				return true;
			}
		}
		return false;
	}

	private bool HarvestCropAt(GameLocation farm, Vector2 tile)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Invalid comparison between Unknown and I4
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0368: Unknown result type (might be due to invalid IL or missing references)
		TerrainFeature val = default;
		if (((NetDictionary<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>>)(object)farm.terrainFeatures).TryGetValue(tile, ref val))
		{
			HoeDirt val2 = (HoeDirt)(object)((val is HoeDirt) ? val : null);
			if (val2 != null && val2.crop != null)
			{
				Crop crop = val2.crop;
				PlayerBagSnapshot snapshot = SnapshotPlayerBag();
				int num = Game1.player.freeSpotsInInventory();
				CropData data = crop.GetData();
				string text = data?.HarvestItemId;
				Nullable val3 = data?.HarvestMethod;
				if (!val3.HasValue || (int)val3.GetValueOrDefault() != 0)
				{
					bool flag = TryManualHarvestIntoWorkerInventory(val2, farm, tile);
					_monitor.Log($"[farmhand] {_state.NpcId} harvest manual (scythe) result={flag} at ({(int)tile.X},{(int)tile.Y}) freeSpots={num} workerItems={_state.HarvestInventory.Count}.", (LogLevel)1);
					return flag;
				}
				if (num <= 0 && (string.IsNullOrWhiteSpace(text) || !BagHasStackableRoomFor(text)))
				{
					bool flag2 = TryManualHarvestIntoWorkerInventory(val2, farm, tile);
					_monitor.Log($"[farmhand] {_state.NpcId} harvest manual (bag full) result={flag2} at ({(int)tile.X},{(int)tile.Y}) freeSpots={num} workerItems={_state.HarvestInventory.Count}.", (LogLevel)1);
					return flag2;
				}
				bool flag3 = TryInvokeCropHarvest(val2, farm, tile);
				int num2 = MoveBagHarvestDeltaToWorkerInventory(snapshot);
				if (!flag3 && num2 > 0)
				{
					if (val2.crop != null && !val2.crop.RegrowsAfterHarvest())
					{
						val2.destroyCrop(false);
					}
					flag3 = true;
				}
				_monitor.Log($"[farmhand] {_state.NpcId} harvest result={flag3} at ({(int)tile.X},{(int)tile.Y}) freeSpots={num} workerItems={num2} phase={((NetFieldBase<int, NetInt>)(object)crop.currentPhase).Value}/{((NetList<int, NetInt>)(object)crop.phaseDays).Count - 1} fullyGrown={((NetFieldBase<bool, NetBool>)(object)crop.fullyGrown).Value} dayOfPhase={((NetFieldBase<int, NetInt>)(object)crop.dayOfCurrentPhase).Value}.", (LogLevel)1);
				return flag3;
			}
		}
		return false;
	}

	private static PlayerBagSnapshot SnapshotPlayerBag()
	{
		PlayerBagSnapshot playerBagSnapshot = new PlayerBagSnapshot
		{
			NonNullItemCount = ((IEnumerable<Item>)Game1.player.Items).Count((Item item) => item != null)
		};
		foreach (Item item in Game1.player.Items)
		{
			if (item != null)
			{
				(string, int) key = (item.ItemId, item.Quality);
				playerBagSnapshot.StackTotals[key] = (playerBagSnapshot.StackTotals.TryGetValue(key, out var value) ? (value + item.Stack) : item.Stack);
			}
		}
		return playerBagSnapshot;
	}

	private static bool BagHasStackableRoomFor(string itemId)
	{
		foreach (Item item in Game1.player.Items)
		{
			if (item == null || !string.Equals(item.ItemId, itemId, StringComparison.OrdinalIgnoreCase) || item.Stack >= item.maximumStackSize())
			{
				continue;
			}
			return true;
		}
		return false;
	}

	private int MoveBagHarvestDeltaToWorkerInventory(PlayerBagSnapshot snapshot)
	{
		Dictionary<(string, int), int> dictionary = new Dictionary<(string, int), int>();
		foreach (Item item in Game1.player.Items)
		{
			if (item != null)
			{
				(string, int) key = (item.ItemId, item.Quality);
				dictionary[key] = (dictionary.TryGetValue(key, out var value) ? (value + item.Stack) : item.Stack);
			}
		}
		Dictionary<(string, int), int> dictionary2 = new Dictionary<(string, int), int>();
		foreach (KeyValuePair<(string, int), int> item2 in dictionary)
		{
			snapshot.StackTotals.TryGetValue(item2.Key, out var value2);
			if (item2.Value > value2)
			{
				dictionary2[item2.Key] = item2.Value - value2;
			}
		}
		if (dictionary2.Count == 0)
		{
			return 0;
		}
		Dictionary<(string, int), int> dictionary3 = new Dictionary<(string, int), int>();
		for (int i = 0; i < Game1.player.Items.Count; i++)
		{
			Item val = Game1.player.Items[i];
			if (val == null)
			{
				continue;
			}
			(string, int) key2 = (val.ItemId, val.Quality);
			if (dictionary2.TryGetValue(key2, out var value3) && value3 > 0)
			{
				int num = Math.Min(val.Stack, value3);
				val.Stack -= num;
				dictionary2[key2] = value3 - num;
				dictionary3[key2] = (dictionary3.TryGetValue(key2, out var value4) ? (value4 + num) : num);
				if (val.Stack <= 0)
				{
					Game1.player.Items[i] = null;
				}
			}
		}
		int num2 = 0;
		foreach (KeyValuePair<(string, int), int> item3 in dictionary3)
		{
			num2 += item3.Value;
			AddToHarvestInventory(item3.Key.Item1, item3.Key.Item2, item3.Value);
		}
		return num2;
	}

	private void AddToHarvestInventory(string itemId, int quality, int count)
	{
		FarmhandInventoryItem farmhandInventoryItem = _state.HarvestInventory.FirstOrDefault((FarmhandInventoryItem candidate) => string.Equals(candidate.ItemId, itemId, StringComparison.Ordinal) && candidate.Quality == quality);
		if (farmhandInventoryItem == null)
		{
			_state.HarvestInventory.Add(new FarmhandInventoryItem
			{
				ItemId = itemId,
				Quality = quality,
				Stack = count
			});
		}
		else
		{
			farmhandInventoryItem.Stack += count;
		}
	}

	private bool TryManualHarvestIntoWorkerInventory(HoeDirt dirt, GameLocation farm, Vector2 tile)
	{
		try
		{
			Crop crop = dirt.crop;
			if (crop == null)
			{
				return false;
			}
			CropData data = crop.GetData();
			if (data == null || string.IsNullOrWhiteSpace(data.HarvestItemId))
			{
				return false;
			}
			int num = Game1.random.Next(data.HarvestMinStack, data.HarvestMaxStack + 1);
			if (num < 1)
			{
				num = 1;
			}
			Item val = ItemRegistry.Create<Item>(data.HarvestItemId, num, 0, false);
			AddToHarvestInventory(val.ItemId, val.Quality, num);
			if (data.RegrowDays > 0)
			{
				((NetFieldBase<bool, NetBool>)(object)crop.fullyGrown).Value = true;
				((NetFieldBase<int, NetInt>)(object)crop.dayOfCurrentPhase).Value = data.RegrowDays;
			}
			else
			{
				dirt.destroyCrop(false);
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private void TryDepositHarvestIntoChest(GameLocation farm)
	{
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		if (_state.HarvestInventory.Count == 0)
		{
			return;
		}
		Chest val = null;
		foreach (KeyValuePair<Vector2, Object> pair in farm.objects.Pairs)
		{
			Object value = pair.Value;
			Chest val2 = (Chest)(object)((value is Chest) ? value : null);
			if (val2 != null)
			{
				NetBool playerChest = val2.playerChest;
				if (playerChest != null && ((NetFieldBase<bool, NetBool>)(object)playerChest).Value)
				{
					val = val2;
					break;
				}
			}
		}
		if (val == null && !(farm is Farm))
		{
			int value2 = _state.HarvestInventory.Sum((FarmhandInventoryItem entry) => entry.Stack);
			_monitor.Log($"[farmhand] {_state.NpcId} no chest on farm; keeping {value2} items in inventory.", (LogLevel)1);
			return;
		}
		string value3 = "chest";
		Func<Item, Item> func;
		if (val != null)
		{
			func = val.addItem;
		}
		else
		{
			IInventory shippingBin = ((Farm)farm).getShippingBin(Game1.player);
			func = (Item item) =>
			{
				((ICollection<Item>)shippingBin).Add(item);
				return (Item?)null;
			};
			value3 = "shipping bin";
		}
		List<string> list = new List<string>();
		int num = 0;
		for (int num2 = _state.HarvestInventory.Count - 1; num2 >= 0; num2--)
		{
			FarmhandInventoryItem farmhandInventoryItem = _state.HarvestInventory[num2];
			try
			{
				Item arg = ItemRegistry.Create<Item>(farmhandInventoryItem.ItemId, Math.Max(1, farmhandInventoryItem.Stack), farmhandInventoryItem.Quality, false);
				Item val3 = func(arg);
				int num3 = ((val3 == null) ? farmhandInventoryItem.Stack : (farmhandInventoryItem.Stack - val3.Stack));
				if (num3 <= 0)
				{
					num += farmhandInventoryItem.Stack;
				}
				else
				{
					list.Add($"{num3}x {farmhandInventoryItem.ItemId}");
					if (val3 == null)
					{
						_state.HarvestInventory.RemoveAt(num2);
					}
					else
					{
						farmhandInventoryItem.Stack = val3.Stack;
						num += val3.Stack;
					}
				}
			}
			catch
			{
				num += farmhandInventoryItem.Stack;
			}
		}
		if (list.Count == 0)
		{
			_monitor.Log($"[farmhand] {_state.NpcId} {value3} deposit left {num} items in inventory.", (LogLevel)1);
		}
		else
		{
			_monitor.Log($"[farmhand] {_state.NpcId} deposited {string.Join(", ", list)} into {value3}; leftovers kept: {num}.", (LogLevel)2);
		}
	}

	private static bool FeedAnimalAt(GameLocation farm, GameLocation currentLocation, Point workerTile, string? targetId)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		Farm val = (Farm)(object)((farm is Farm) ? farm : null);
		if (val == null)
		{
			return false;
		}
		if (!TryResolveAnimalById(val, targetId, out FarmAnimal animal, out GameLocation location) || animal == null || location == null)
		{
			return false;
		}
		if (!MatchesLocationIdentity(currentLocation, location) || !IsWithinTaskRange(workerTile, ((Character)animal).Tile))
		{
			return false;
		}
		if (!TryConsumeHayFromFarm(val) && !ReadNetBoolLikeValue(animal, "ateGrass"))
		{
			return false;
		}
		TrySetNetIntLikeValue(animal, "fullness", 255);
		TrySetNetIntLikeValue(animal, "happiness", ReadNetIntLikeValue(animal, "happiness") + 10);
		return true;
	}

	private static bool PetAnimalAt(GameLocation farm, GameLocation currentLocation, Point workerTile, string? targetId)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		Farm val = (Farm)(object)((farm is Farm) ? farm : null);
		if (val == null)
		{
			return false;
		}
		if (!TryResolveAnimalById(val, targetId, out FarmAnimal animal, out GameLocation location) || animal == null || location == null)
		{
			return false;
		}
		if (!MatchesLocationIdentity(currentLocation, location) || !IsWithinTaskRange(workerTile, ((Character)animal).Tile))
		{
			return false;
		}
		if (!((NetFieldBase<bool, NetBool>)(object)animal.wasPet).Value)
		{
			((NetFieldBase<bool, NetBool>)(object)animal.wasPet).Value = true;
			TrySetNetIntLikeValue(animal, "friendshipTowardFarmer", Math.Min(1000, ReadNetIntLikeValue(animal, "friendshipTowardFarmer") + 15));
			TrySetNetIntLikeValue(animal, "happiness", ReadNetIntLikeValue(animal, "happiness") + 20);
			return true;
		}
		return false;
	}

	private void CaptureReturnPoint(NPC npc)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		GameLocation currentLocation = ((Character)npc).currentLocation;
		_returnLocationName = ((currentLocation != null) ? currentLocation.Name : null) ?? npc.DefaultMap ?? "Town";
		_returnTile = (Point)((((Character)npc).TilePoint == Point.Zero) ? new Point(0, 0) : ((Character)npc).TilePoint);
		_returnFacingDirection = ((Character)npc).FacingDirection;
	}

	private void RestoreVanillaScheduleAndResume()
	{
		if (_npc != null)
		{
			if (_hasScheduleOverride)
			{
				_scheduleOverrideService.RestoreVanillaSchedule(_npc);
			}
			_pathfinding.ResumeScheduleFromCurrentLocation(_npc, Game1.timeOfDay);
			ResetCommuteState();
		}
	}

	private void AbortCommute()
	{
		if (_npc != null)
		{
			RestoreVanillaScheduleAndResume();
		}
		_npc = null;
		ClearInteriorVisit();
		_phase = FarmhandWorkerPhase.OffDuty;
	}

	private bool HasVisibleCommuteStarted()
	{
		if (_npc == null)
		{
			return false;
		}
		GameLocation currentLocation = ((Character)_npc).currentLocation;
		string text = ((currentLocation != null) ? currentLocation.Name : null);
		if (string.IsNullOrWhiteSpace(text) || text.IndexOf("WarpRoom", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return false;
		}
		return true;
	}

	private bool HasCommuteTimedOut()
	{
		return _commuteTimeoutTime > 0 && Game1.timeOfDay >= _commuteTimeoutTime;
	}

	private void ResetCommuteState()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		_hasScheduleOverride = false;
		_commuteDutyLocked = false;
		_commuteArrivalTime = 0;
		_commuteTimeoutTime = 0;
		_commuteArrivalTile = Point.Zero;
		_lateCommuteInProgress = false;
		_lateCommuteWalkLegs.Clear();
	}

	private void LogCommuteFailure()
	{
		if (!_loggedCommuteFailureToday)
		{
			_monitor.Log(I18n.Get("farmhand.worker.error.commute_failed", "Farmhand " + _state.NpcId + " could not start the BusStop-to-Farm commute today.", new
			{
				npc = _state.NpcId
			}), (LogLevel)3);
			_loggedCommuteFailureToday = true;
		}
	}

	private static bool TryResolveCommuteSlot(NPC npc, out int commuteArrivalTime, out string destinationLocation)
	{
		commuteArrivalTime = 0;
		destinationLocation = string.Empty;
		if (npc.Schedule == null || npc.Schedule.Count == 0)
		{
			return false;
		}
		KeyValuePair<int, SchedulePathDescription>[] array = (from entry in npc.Schedule
			where entry.Key >= 0
			orderby entry.Key
			select entry).ToArray();
		GameLocation currentLocation = ((Character)npc).currentLocation;
		bool flag = currentLocation != null && currentLocation.Name?.IndexOf("WarpRoom", StringComparison.OrdinalIgnoreCase) >= 0;
		for (int num = 0; num < array.Length; num++)
		{
			if (TryReadScheduleLocation(array[num].Value, out string locationId))
			{
				if (locationId.IndexOf("WarpRoom", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					flag = true;
				}
				else if (flag)
				{
					commuteArrivalTime = array[num].Key;
					destinationLocation = locationId;
					return commuteArrivalTime > 0;
				}
			}
		}
		return false;
	}

	private static NPC? ResolveNpc(string npcId)
	{
		return Game1.getCharacterFromName(npcId, true, false) ?? Utility.getAllCharacters().FirstOrDefault((NPC candidate) => candidate != null && string.Equals(((Character)candidate).Name, npcId, StringComparison.OrdinalIgnoreCase));
	}

	private bool ReloadTodayScheduleForCommute(NPC npc)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		GameLocation currentLocation = ((Character)npc).currentLocation;
		string text = ((currentLocation != null) ? currentLocation.Name : null);
		Point tilePoint = ((Character)npc).TilePoint;
		int facingDirection = ((Character)npc).FacingDirection;
		((Character)npc).controller = null;
		TrySetMemberValue(npc, "temporaryController", null);
		TrySetMemberValue(npc, "followSchedule", true);
		TrySetMemberValue(npc, "lastAttemptedSchedule", -1);
		TrySetMemberValue(npc, "previousEndPoint", ((Character)npc).TilePoint);
		npc.ClearSchedule();
		if (!npc.TryLoadSchedule() || npc.Schedule == null || npc.Schedule.Count == 0)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			GameLocation currentLocation2 = ((Character)npc).currentLocation;
			if (!string.Equals((currentLocation2 != null) ? currentLocation2.Name : null, text, StringComparison.OrdinalIgnoreCase))
			{
				Game1.warpCharacter(npc, text, new Vector2((float)tilePoint.X, (float)tilePoint.Y));
			}
			else
			{
				((Character)npc).setTileLocation(new Vector2((float)tilePoint.X, (float)tilePoint.Y));
			}
			((Character)npc).faceDirection(facingDirection);
		}
		return true;
	}

	private static bool IsAnimalTask(FarmhandTaskType taskType)
	{
		return taskType == FarmhandTaskType.FeedAnimal || taskType == FarmhandTaskType.PetAnimal;
	}

	private static string GetTaskFailureKey(FarmhandTask? task)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		if (task == null)
		{
			return string.Empty;
		}
		return (!string.IsNullOrEmpty(task.TargetId)) ? $"{task.Type}:{task.TargetId}" : $"{task.Type}:{(int)task.Tile.X},{(int)task.Tile.Y}";
	}

	private static bool NeedsFeed(FarmAnimal animal)
	{
		return ReadNetIntLikeValue(animal, "fullness") <= 0;
	}

	private static bool TryRefreshAnimalTaskForLocation(GameLocation location, FarmhandTask task, out FarmhandTask refreshedTask)
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		refreshedTask = task;
		Farm farm = Game1.getFarm();
		if (farm == null)
		{
			return false;
		}
		if (!TryResolveAnimalById(farm, task.TargetId, out FarmAnimal animal, out GameLocation location2) || animal == null || location2 == null)
		{
			return false;
		}
		if (task.Type == FarmhandTaskType.FeedAnimal && !NeedsFeed(animal))
		{
			return false;
		}
		if (task.Type == FarmhandTaskType.PetAnimal && ((NetFieldBase<bool, NetBool>)(object)animal.wasPet).Value)
		{
			return false;
		}
		if (!MatchesLocationIdentity(location, location2))
		{
			return false;
		}
		refreshedTask = new FarmhandTask
		{
			Type = task.Type,
			Tile = ((Character)animal).Tile,
			TargetId = task.TargetId,
			TargetLocationName = task.TargetLocationName,
			RequiresInteriorVisit = task.RequiresInteriorVisit,
			Priority = task.Priority
		};
		return true;
	}

	private bool TryRetargetCurrentAnimalTask(GameLocation location, FarmhandTask task, out FarmhandTask refreshedTask)
	{
		refreshedTask = task;
		if (!IsAnimalTask(task.Type))
		{
			return false;
		}
		return TryRefreshAnimalTaskForLocation(location, task, out refreshedTask);
	}

	private static bool TryResolveAnimalById(Farm farm, string? targetId, out FarmAnimal? animal, out GameLocation? location)
	{
		animal = null;
		location = null;
		if (!long.TryParse(targetId, out var result))
		{
			return false;
		}
		FarmAnimal val = default;
		if (((NetDictionary<long, FarmAnimal, NetRef<FarmAnimal>, SerializableDictionary<long, FarmAnimal>, NetLongDictionary<FarmAnimal, NetRef<FarmAnimal>>>)(object)((GameLocation)farm).animals).TryGetValue(result, ref val))
		{
			animal = val;
			location = (GameLocation?)(object)farm;
			return true;
		}
		foreach (Building building in ((GameLocation)farm).buildings)
		{
			GameLocation value = ((NetFieldBase<GameLocation, NetRef<GameLocation>>)(object)building.indoors).Value;
			if (value == null)
			{
				continue;
			}
			foreach (FarmAnimal item in TryReadIndoorAnimals(value))
			{
				if (((NetFieldBase<long, NetLong>)(object)item.myID).Value == result)
				{
					animal = item;
					location = value;
					return true;
				}
			}
		}
		return false;
	}

	private static bool MatchesLocationIdentity(GameLocation currentLocation, GameLocation targetLocation)
	{
		return string.Equals(currentLocation.NameOrUniqueName, targetLocation.NameOrUniqueName, StringComparison.OrdinalIgnoreCase) || string.Equals(currentLocation.Name, targetLocation.Name, StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsWithinTaskRange(Point workerTile, Vector2 targetTile, int maxDistance = 1)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		return Math.Abs(workerTile.X - (int)targetTile.X) <= maxDistance && Math.Abs(workerTile.Y - (int)targetTile.Y) <= maxDistance;
	}

	private static int AddTime(int timeOfDay, int minutes)
	{
		int num = timeOfDay / 100;
		int num2 = timeOfDay % 100;
		num2 += minutes;
		num += num2 / 60;
		num2 %= 60;
		return num * 100 + num2;
	}

	private static bool TrySetMemberValue(object instance, string memberName, object? value)
	{
		PropertyInfo property = instance.GetType().GetProperty(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null && property.CanWrite)
		{
			property.SetValue(instance, value);
			return true;
		}
		FieldInfo field = instance.GetType().GetField(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			field.SetValue(instance, value);
			return true;
		}
		return false;
	}

	private static bool TryInvokeCropHarvest(HoeDirt dirt, GameLocation farm, Vector2 tile)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		Crop crop = dirt.crop;
		if (crop == null)
		{
			return false;
		}
		MethodInfo[] array = (from method in ((object)crop).GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			where string.Equals(method.Name, "harvest", StringComparison.OrdinalIgnoreCase)
			orderby method.GetParameters().Length
			select method).ToArray();
		MethodInfo[] array2 = array;
		foreach (MethodInfo methodInfo in array2)
		{
			if (!TryBuildCropHarvestArguments(methodInfo.GetParameters(), dirt, farm, tile, out object[] args))
			{
				continue;
			}
			Crop crop2 = dirt.crop;
			int originalPhase = ((NetFieldBase<int, NetInt>)(object)crop2?.currentPhase).Value ?? (-1);
			int originalDayOfPhase = ((NetFieldBase<int, NetInt>)(object)crop2?.dayOfCurrentPhase).Value ?? (-1);
			try
			{
				if (methodInfo.Invoke(crop, args) is bool flag)
				{
					if (flag && DidCropStateChange(dirt, crop2, originalPhase, originalDayOfPhase))
					{
						return true;
					}
				}
				else if (DidCropStateChange(dirt, crop2, originalPhase, originalDayOfPhase))
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	private static bool TryBuildCropHarvestArguments(ParameterInfo[] parameters, HoeDirt dirt, GameLocation farm, Vector2 tile, out object?[] args)
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		args = new object[parameters.Length];
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < parameters.Length; i++)
		{
			ParameterInfo parameterInfo = parameters[i];
			Type parameterType = parameterInfo.ParameterType;
			if (parameterType == typeof(int))
			{
				if (!flag)
				{
					args[i] = (int)tile.X;
					flag = true;
				}
				else if (!flag2)
				{
					args[i] = (int)tile.Y;
					flag2 = true;
				}
				else
				{
					args[i] = 0;
				}
			}
			else if (parameterType.IsInstanceOfType(dirt))
			{
				args[i] = dirt;
			}
			else if (parameterType.IsInstanceOfType(farm))
			{
				args[i] = farm;
			}
			else if (typeof(Farmer).IsAssignableFrom(parameterType))
			{
				args[i] = Game1.player;
			}
			else if (parameterInfo.HasDefaultValue)
			{
				args[i] = parameterInfo.DefaultValue;
			}
			else if (parameterType == typeof(bool))
			{
				args[i] = false;
			}
			else if (!parameterType.IsValueType || (object)Nullable.GetUnderlyingType(parameterType) != null)
			{
				args[i] = null;
			}
			else
			{
				args[i] = Activator.CreateInstance(parameterType);
			}
		}
		return flag & flag2;
	}

	private static bool TrySetNetIntLikeValue(object instance, string memberName, int value)
	{
		PropertyInfo property = instance.GetType().GetProperty(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			return TryWriteValue(property.GetValue(instance), value);
		}
		FieldInfo field = instance.GetType().GetField(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			return TryWriteValue(field.GetValue(instance), value);
		}
		return false;
	}

	private static bool TryWriteValue(object? raw, int value)
	{
		if (raw == null)
		{
			return false;
		}
		if (raw is int)
		{
			return false;
		}
		PropertyInfo property = raw.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property == null || !property.CanWrite)
		{
			return false;
		}
		Type propertyType = property.PropertyType;
		if (propertyType == typeof(int))
		{
			property.SetValue(raw, value);
			return true;
		}
		if (propertyType == typeof(byte))
		{
			property.SetValue(raw, (byte)Math.Clamp(value, 0, 255));
			return true;
		}
		return false;
	}

	private static bool ReadNetBoolLikeValue(object instance, string memberName)
	{
		PropertyInfo property = instance.GetType().GetProperty(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			return ReadBoolValue(property.GetValue(instance));
		}
		FieldInfo field = instance.GetType().GetField(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			return ReadBoolValue(field.GetValue(instance));
		}
		return false;
	}

	private static int ReadNetIntLikeValue(object instance, string memberName)
	{
		PropertyInfo property = instance.GetType().GetProperty(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			return ReadValue(property.GetValue(instance));
		}
		FieldInfo field = instance.GetType().GetField(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			return ReadValue(field.GetValue(instance));
		}
		return 0;
	}

	private static int ReadValue(object? raw)
	{
		if (raw == null)
		{
			return 0;
		}
		if (raw is int result)
		{
			return result;
		}
		PropertyInfo property = raw.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property?.GetValue(raw) is int result2)
		{
			return result2;
		}
		if (property?.GetValue(raw) is byte result3)
		{
			return result3;
		}
		return 0;
	}

	private static bool ReadBoolValue(object? raw)
	{
		if (raw == null)
		{
			return false;
		}
		if (raw is bool result)
		{
			return result;
		}
		if (raw.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(raw) is bool result2)
		{
			return result2;
		}
		return false;
	}

	private static bool TryReadScheduleLocation(object scheduleEntry, out string locationId)
	{
		locationId = string.Empty;
		string[] array = new string[8] { "targetLocationName", "TargetLocationName", "locationName", "LocationName", "location", "Location", "locationId", "LocationId" };
		string[] array2 = array;
		foreach (string name in array2)
		{
			if (scheduleEntry.GetType().GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(scheduleEntry) is string text && !string.IsNullOrWhiteSpace(text))
			{
				locationId = text;
				return true;
			}
			if (scheduleEntry.GetType().GetField(name, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(scheduleEntry) is string text2 && !string.IsNullOrWhiteSpace(text2))
			{
				locationId = text2;
				return true;
			}
		}
		return false;
	}

	private static bool TryConsumeHayFromFarm(Farm farm)
	{
		PropertyInfo property = ((object)farm).GetType().GetProperty("piecesOfHay", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			return TryConsumeHayValue(property.GetValue(farm));
		}
		FieldInfo field = ((object)farm).GetType().GetField("piecesOfHay", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			return TryConsumeHayValue(field.GetValue(farm));
		}
		return false;
	}

	private static bool TryConsumeHayValue(object? raw)
	{
		if (raw == null)
		{
			return false;
		}
		PropertyInfo property = raw.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property?.GetValue(raw) is int num && property.CanWrite && num > 0)
		{
			property.SetValue(raw, num - 1);
			return true;
		}
		return false;
	}

	private static IEnumerable<FarmAnimal> TryReadIndoorAnimals(GameLocation indoors)
	{
		object obj = ((object)indoors).GetType().GetProperty("animals", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(indoors);
		if (!(obj is IDictionary dictionary))
		{
			yield break;
		}
		foreach (DictionaryEntry item in dictionary)
		{
			obj = item.Value;
			FarmAnimal animal = (FarmAnimal)((obj is FarmAnimal) ? obj : null);
			if (animal != null)
			{
				yield return animal;
			}
		}
	}

	private static bool DidCropStateChange(HoeDirt dirt, Crop? originalCrop, int originalPhase, int originalDayOfPhase)
	{
		if (originalCrop != dirt.crop)
		{
			return true;
		}
		Crop crop = dirt.crop;
		if (crop == null)
		{
			return originalCrop != null;
		}
		return ((NetFieldBase<int, NetInt>)(object)crop.currentPhase).Value != originalPhase || ((NetFieldBase<int, NetInt>)(object)crop.dayOfCurrentPhase).Value != originalDayOfPhase;
	}

	private static bool ShouldWorkToday()
	{
		int dayOfMonth = Game1.dayOfMonth;
		int num = (dayOfMonth - 1) % 7;
		if (num == 6)
		{
			return false;
		}
		if (Game1.isRaining)
		{
			return false;
		}
		if (Utility.isFestivalDay())
		{
			return false;
		}
		return true;
	}

	public static string? GetWorkBlockedReason()
	{
		int dayOfMonth = Game1.dayOfMonth;
		int num = (dayOfMonth - 1) % 7;
		if (num == 6)
		{
			return "day off";
		}
		if (Game1.isRaining)
		{
			return "rain";
		}
		if (Utility.isFestivalDay())
		{
			return "festival";
		}
		return null;
	}
}
