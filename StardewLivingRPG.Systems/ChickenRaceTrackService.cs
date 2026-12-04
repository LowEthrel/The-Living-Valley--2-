using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewLivingRPG.State;
using StardewLivingRPG.UI;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using xTile.ObjectModel;

namespace StardewLivingRPG.Systems;

public sealed class ChickenRaceTrackService
{
	private const string TrackLocationName = "Custom_ChickenRaceTrack";

	private const int BoothCenterTileX = 23;

	private const int BoothCenterTileY = 12;

	private const int TicksPerRaceUpdate = 2;

	private const int FinishDelayTicks = 120;

	private const int RacerSheetRowCount = 8;

	private const int WalkFrameCount = 4;

	private const int TicksPerWalkFrame = 8;

	private const int FrameSize = 16;

	private readonly IMonitor _monitor;

	private readonly ChickenRaceService _raceService;

	private readonly Texture2D _racerSheet;

	private readonly Texture2D _checkeredFlag;

	private readonly Texture2D _ambientSheet;

	private readonly Func<BoothSkin?>? _boothSkinProvider;

	private RaceSession? _activeSession;

	private SaveState? _activeState;

	private int _startX;

	private int _finishX;

	private int[] _laneYs = Array.Empty<int>();

	private int _raceTick;

	private int _finishDelayTicksRemaining;

	private bool _promptShownThisVisit;

	private HashSet<Point>? _boothTiles;

	private readonly HashSet<string> _commentedRaceEvents = new HashSet<string>(StringComparer.Ordinal);

	public static ChickenRaceTrackService? Instance { get; private set; }

	public ChickenRaceTrackService(IMonitor monitor, ChickenRaceService raceService, Texture2D racerSheet, Texture2D checkeredFlag, Texture2D ambientSheet, Func<BoothSkin?>? boothSkinProvider = null)
	{
		_monitor = monitor;
		_raceService = raceService;
		_racerSheet = racerSheet;
		_checkeredFlag = checkeredFlag;
		_ambientSheet = ambientSheet;
		_boothSkinProvider = boothSkinProvider;
		Instance = this;
	}

	public void OnUpdateTicked(SaveState state)
	{
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Expected Obj, but got Unknown
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Expected Obj, but got Unknown
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Expected Obj, but got Unknown
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		if (_activeSession != null)
		{
			UpdateActiveRace();
		}
		GameLocation currentLocation = Game1.currentLocation;
		if (((currentLocation != null) ? currentLocation.Name : null) != "Custom_ChickenRaceTrack")
		{
			if (_promptShownThisVisit)
			{
				ResetVisitState();
			}
		}
		else
		{
			if (_promptShownThisVisit || _activeSession != null || Game1.activeClickableMenu != null || currentLocation.currentEvent != null || Game1.fadeToBlackAlpha > 0f || !_raceService.CanRaceToday(state))
			{
				return;
			}
			HashSet<Point> boothTiles = GetBoothTiles(currentLocation);
			if (boothTiles == null || boothTiles.Count == 0)
			{
				return;
			}
			Point tilePoint = ((Character)Game1.player).TilePoint;
			if (!boothTiles.Contains(tilePoint))
			{
				return;
			}
			_promptShownThisVisit = true;
			currentLocation.createQuestionDialogue("Place a bet on the chicken races?", new Response[2]
			{
				new Response("bet", "Place a bet"),
				new Response("later", "Not now")
			}, (afterQuestionBehavior)((Farmer who, string answer) =>
			{
				if (answer == "bet")
				{
					OpenBettingMenu(state);
				}
			}), (NPC)null);
			_monitor.Log($"[chickenrace] betting prompt shown at tile {tilePoint.X},{tilePoint.Y}", (LogLevel)1);
		}
	}

	public void ResetVisitState()
	{
		_promptShownThisVisit = false;
		_boothTiles = null;
	}

	public void BeginTrackRace(RaceSession session, SaveState state)
	{
		GameLocation currentLocation = Game1.currentLocation;
		if (!(((currentLocation != null) ? currentLocation.Name : null) != "Custom_ChickenRaceTrack"))
		{
			if (!TryReadTrackLayout(currentLocation, out int startX, out int finishX, out int[] laneYs))
			{
				_monitor.Log("[chickenrace] track layout properties missing or invalid; race continues without sprites.", (LogLevel)3);
			}
			_activeSession = session;
			_activeState = state;
			_startX = startX;
			_finishX = finishX;
			_laneYs = laneYs;
			_raceTick = 0;
			_finishDelayTicksRemaining = 120;
			_monitor.Log($"[chickenrace] track race started: raceNumber={session.RaceNumber} racers={session.Racers.Count} betIndex={session.PlayerBetIndex} betAmount={session.BetAmount} startX={startX} finishX={finishX} lanes={string.Join(",", laneYs)}", (LogLevel)1);
			_commentedRaceEvents.Clear();
			Game1.addHUDMessage((HUDMessage)(object)new RaceHUDMessage(I18n.Get("chickenrace.commentary.start", "They're off!"), _checkeredFlag, 0, animate: false, 3500f, _monitor));
		}
	}

	private void OpenTrackBettingMenu(SaveState state)
	{
		GameLocation currentLocation = Game1.currentLocation;
		if (!(((currentLocation != null) ? currentLocation.Name : null) != "Custom_ChickenRaceTrack"))
		{
			OpenBettingMenu(state);
		}
	}

	public void OpenBettingMenu(SaveState state)
	{
		GameLocation currentLocation = Game1.currentLocation;
		if (((currentLocation != null) ? currentLocation.Name : null) != "Custom_ChickenRaceTrack")
		{
			Game1.warpFarmer("Custom_ChickenRaceTrack", 23, 12, false);
		}
		Game1.activeClickableMenu = (IClickableMenu)(object)new ChickenRaceMenu(state, _raceService, _monitor, _racerSheet, _boothSkinProvider?.Invoke(), null, (RaceSession session) =>
		{
			BeginTrackRace(session, state);
		});
		_monitor.Log("[chickenrace] betting menu opened", (LogLevel)1);
	}

	private void UpdateActiveRace()
	{
		RaceSession activeSession = _activeSession;
		SaveState activeState = _activeState;
		if (activeSession == null || activeState == null)
		{
			return;
		}
		if (activeSession.RaceInProgress)
		{
			_raceTick++;
			if (_raceTick % 2 == 0)
			{
				float[] preTickPositions = (float[])activeSession.Positions.Clone();
				bool flag = _raceService.UpdateRace(activeSession);
				AnnounceRaceEvents(activeSession, preTickPositions);
				if (flag && activeSession.RaceFinished && activeSession.WinnerIndex >= 0)
				{
					_monitor.Log("[chickenrace] race finished: winner=" + activeSession.Racers[activeSession.WinnerIndex].Name, (LogLevel)1);
				}
			}
		}
		else if (!activeSession.RaceFinished)
		{
			_activeSession = null;
			_activeState = null;
		}
		else
		{
			_finishDelayTicksRemaining--;
			if (_finishDelayTicksRemaining <= 0)
			{
				CompleteTrackRace(activeSession, activeState);
			}
		}
	}

	private void AnnounceRaceEvents(RaceSession session, float[] preTickPositions)
	{
		List<RaceEvent> eventTimeline = session.EventTimeline;
		if (eventTimeline == null || eventTimeline.Count <= 0)
		{
			return;
		}
		foreach (RaceEvent item2 in session.EventTimeline)
		{
			if (item2.TimeStep != session.RaceTick)
			{
				continue;
			}
			int num = FindEntrantIndex(session.Racers, item2.TargetChickenId);
			if (num < 0 || num >= preTickPositions.Length || preTickPositions[num] >= 1f || (item2.Type == "OvertakeBoost" && !CrossedAnOpponent(session, preTickPositions, num)))
			{
				continue;
			}
			string item = $"{item2.TimeStep}:{item2.Type}:{item2.TargetChickenId}";
			if (_commentedRaceEvents.Add(item))
			{
				string name = session.Racers[num].Name;
				string type = item2.Type;
				if (1 == 0)
				{
				}
				string text = type switch
				{
					"Stumble" => I18n.Get("chickenrace.commentary.stumble", "{{name}} stumbles!", new { name }), 
					"Surge" => I18n.Get("chickenrace.commentary.surge", "{{name}} surges ahead!", new { name }), 
					"Distraction" => I18n.Get("chickenrace.commentary.distraction", "{{name}} spotted something shiny!", new { name }), 
					"OvertakeBoost" => I18n.Get("chickenrace.commentary.overtake", "{{name}} charges past!", new { name }), 
					"Exhaustion" => I18n.Get("chickenrace.commentary.exhaustion", "{{name}} is running out of steam!", new { name }), 
					_ => null, 
				};
				if (1 == 0)
				{
				}
				string text2 = text;
				if (text2 != null)
				{
					Game1.addHUDMessage((HUDMessage)(object)new RaceHUDMessage(text2, _racerSheet, session.Racers[num].ColorVariant, animate: true, 3500f, _monitor));
				}
			}
		}
	}

	private static bool CrossedAnOpponent(RaceSession session, float[] preTickPositions, int targetIndex)
	{
		for (int i = 0; i < session.Racers.Count && i < preTickPositions.Length; i++)
		{
			if (i != targetIndex && preTickPositions[targetIndex] <= preTickPositions[i] && session.Positions[targetIndex] > session.Positions[i])
			{
				return true;
			}
		}
		return false;
	}

	private static int FindEntrantIndex(List<ChickenRacer> racers, string chickenId)
	{
		for (int i = 0; i < racers.Count; i++)
		{
			if (string.Equals(racers[i].ChickenId, chickenId, StringComparison.Ordinal))
			{
				return i;
			}
		}
		return -1;
	}

	private void CompleteTrackRace(RaceSession session, SaveState state)
	{
		int playerBetIndex = session.PlayerBetIndex;
		long num = _raceService.ClaimWinnings(session, state);
		string text = ((session.WinnerIndex >= 0) ? session.Racers[session.WinnerIndex].Name : "No chicken");
		float num2 = ((session.WinnerIndex >= 0) ? session.Racers[session.WinnerIndex].Odds : 0f);
		string text2;
		if (playerBetIndex < 0)
		{
			text2 = I18n.Get("chickenrace.commentary.win_spectator", "{{name}} wins the race!", new
			{
				name = text
			});
		}
		else
		{
			text2 = ((playerBetIndex == session.WinnerIndex) ? I18n.Get("chickenrace.commentary.win_bet", "{{name}} wins! You won {{payout}}g.", new
			{
				name = text,
				payout = num
			}) : I18n.Get("chickenrace.commentary.win_lost", "{{name}} wins! Better luck next race.", new
			{
				name = text
			}));
		}
		if (session.IsPhotoFinish)
		{
			text2 = I18n.Get("chickenrace.commentary.photofinish", "Photo finish! ") + text2;
		}
		if (num2 >= 5f)
		{
			text2 += I18n.Get("chickenrace.commentary.upset", " (What an upset!)");
		}
		if (_raceService.RacesRemainingToday(state) == 0)
		{
			text2 += I18n.Get("chickenrace.commentary.last_race", " (That was the last race today.)");
		}
		Game1.addHUDMessage((HUDMessage)(object)new RaceHUDMessage(text2, _racerSheet, (session.WinnerIndex >= 0) ? session.Racers[session.WinnerIndex].ColorVariant : 0, animate: true, 5250f, _monitor));
		_monitor.Log($"[chickenrace] track race complete: winner={text} betIndex={playerBetIndex} payout={num}g", (LogLevel)1);
		_activeSession = null;
		_activeState = null;
	}

	public void DrawAmbientAnimations(SpriteBatch b)
	{
		GameLocation currentLocation = Game1.currentLocation;
		int frame;
		int viewportX;
		int viewportY;
		if (!(((currentLocation != null) ? currentLocation.Name : null) != "Custom_ChickenRaceTrack"))
		{
			frame = (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 240.0) % 4;
			viewportX = Game1.viewport.X;
			viewportY = Game1.viewport.Y;
			int[] array = new int[4] { 8, 17, 26, 35 };
			foreach (int tileX in array)
			{
				DrawFrame(tileX, 4, 0);
			}
			(int, int)[] array2 = new (int, int)[6]
			{
				(7, 23),
				(16, 23),
				(32, 23),
				(40, 23),
				(10, 24),
				(39, 24)
			};
			for (int j = 0; j < array2.Length; j++)
			{
				var (tileX2, tileY) = array2[j];
				DrawFrame(tileX2, tileY, 1);
			}
		}
		void DrawFrame(int num, int num2, int row)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_004b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			Rectangle value = new Rectangle(frame * 16, row * 16, 16, 16);
			Rectangle val = new Rectangle(num * 64 - viewportX, num2 * 64 - viewportY, 64, 64);
			b.Draw(_ambientSheet, val, (Nullable)value, Color.White);
		}
	}

	public void DrawRacers(SpriteBatch b)
	{
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		RaceSession activeSession = _activeSession;
		GameLocation currentLocation = Game1.currentLocation;
		if (activeSession == null || ((currentLocation != null) ? currentLocation.Name : null) != "Custom_ChickenRaceTrack" || _laneYs.Length == 0)
		{
			return;
		}
		int num = _raceTick / 8 % 4;
		for (int i = 0; i < activeSession.Racers.Count && i < _laneYs.Length; i++)
		{
			ChickenRacer chickenRacer = activeSession.Racers[i];
			int num2 = chickenRacer.ColorVariant % 8;
			int num3 = _startX + (int)((float)(_finishX - _startX) * activeSession.Positions[i]);
			int num4 = num3 * 64 - Game1.viewport.X;
			int num5 = _laneYs[Math.Max(0, _laneYs.Length - 1 - i)] * 64 - Game1.viewport.Y + 64;
			int num6 = 64;
			int num7 = 64;
			if (chickenRacer.BodyType == 1)
			{
				num6 = 74;
				num7 = 54;
			}
			else if (chickenRacer.BodyType == 2)
			{
				num6 = 50;
				num7 = 68;
			}
			Rectangle val = new Rectangle(num4 + (64 - num6) / 2, num5 - num7, num6, num7);
			Rectangle value = new Rectangle(num * 16, num2 * 16, 16, 16);
			b.Draw(_racerSheet, val, (Nullable)value, Color.White);
		}
	}

	private HashSet<Point>? GetBoothTiles(GameLocation location)
	{
		if (_boothTiles != null)
		{
			return _boothTiles;
		}
		if (!TryReadTilePairs(location, "RaceBoothTiles", out HashSet<Point> tiles))
		{
			return null;
		}
		_boothTiles = tiles;
		_monitor.Log($"[chickenrace] booth tiles loaded: {tiles.Count} tiles", (LogLevel)1);
		return _boothTiles;
	}

	private static bool TryReadTrackLayout(GameLocation location, out int startX, out int finishX, out int[] laneYs)
	{
		startX = 0;
		finishX = 0;
		laneYs = Array.Empty<int>();
		if (!TryReadInt(location, "RaceStartX", out startX))
		{
			return false;
		}
		if (!TryReadInt(location, "RaceFinishX", out finishX))
		{
			return false;
		}
		string[] array = ReadPropertyWords(location, "RaceLaneYs");
		List<int> list = new List<int>();
		string[] array2 = array;
		foreach (string s in array2)
		{
			if (int.TryParse(s, out var result))
			{
				list.Add(result);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		laneYs = list.ToArray();
		return true;
	}

	private static bool TryReadTilePairs(GameLocation location, string propertyName, out HashSet<Point>? tiles)
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		tiles = null;
		string[] array = ReadPropertyWords(location, propertyName);
		if (array.Length == 0)
		{
			return false;
		}
		tiles = new HashSet<Point>();
		for (int i = 0; i + 1 < array.Length; i += 2)
		{
			if (int.TryParse(array[i], out var result) && int.TryParse(array[i + 1], out var result2))
			{
				tiles.Add(new Point(result, result2));
			}
		}
		return true;
	}

	private static bool TryReadInt(GameLocation location, string propertyName, out int value)
	{
		value = 0;
		if (!((IDictionary<string, PropertyValue>)((Component)location.Map).Properties).TryGetValue(propertyName, out PropertyValue value2))
		{
			return false;
		}
		return int.TryParse(((object)value2).ToString(), out value);
	}

	private static string[] ReadPropertyWords(GameLocation location, string propertyName)
	{
		if (!((IDictionary<string, PropertyValue>)((Component)location.Map).Properties).TryGetValue(propertyName, out PropertyValue value))
		{
			return Array.Empty<string>();
		}
		return ((object)value).ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
	}
}
