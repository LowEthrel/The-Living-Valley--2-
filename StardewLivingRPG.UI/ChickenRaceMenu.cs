using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewLivingRPG.State;
using StardewLivingRPG.Systems;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class ChickenRaceMenu : IClickableMenu
{
	private const int MenuWidth = 900;

	private const int MenuHeight = 600;

	private const int CloseX = 844;

	private const int CloseY = 40;

	private const int CloseSize = 32;

	private const int TitleCapTopY = 48;

	private const int TitleSpanLeft = 24;

	private const int TitleSpanRight = 828;

	private const int RacePillRight = 828;

	private const int RacePillY = 42;

	private const int RacePillHeight = 28;

	private const int RosterX = 24;

	private const int RosterPadX = 13;

	private const int RowFirstY = 134;

	private const int RowWidth = 524;

	private const int RowHeight = 75;

	private const int RowGap = 5;

	private const int RowBleedX = 10;

	private const int RowBleedY = 4;

	private const int RowAvatarX = 12;

	private const int RowInfoX = 68;

	private const int NameMaxWidth = 352;

	private const int OddsDividerX = 428;

	private const int OddsRight = 512;

	private const int RowNameTopMargin = 2;

	private const int RowNameY = 9;

	private const int RowNameArchetypePitch = 23;

	private const int RowArchetypeTagsPitch = 16;

	private const int TagChipHeight = 22;

	private const int RowTextInnerTop = 3;

	private const int RowTextInnerBottom = 71;

	private const int RowTextInnerCenter = 37;

	private const int SlipContentX = 602;

	private const int SlipContentWidth = 258;

	private const int SlipRuleLeft = 600;

	private const int SlipRuleHeadWidth = 38;

	private const int SlipRuleWidth = 262;

	private const int SlipRuleThickness = 3;

	private const int SlipRuleTailInkR = 51;

	private const int SlipRuleTailInkG = 36;

	private const int SlipRuleTailInkB = 26;

	private const float SlipRuleTailInkAlpha = 0.14f;

	private const int SlipFaceSampleX = 700;

	private const int SlipFaceSampleY = 126;

	private const int SlipGoldRowCenterY = 159;

	private const int SlipPickTopY = 178;

	private const int SlipPickHeight = 64;

	private const int SlipChipsY = 250;

	private const int ChipWidth = 60;

	private const int ChipGap = 6;

	private const int ChipHeight = 32;

	private const int SlipStakeCenterY = 299;

	private const int SlipStakeBandTop = 282;

	private const int SlipStakeBandHeight = 35;

	private const int SlipPlaceBetY = 317;

	private const int SlipPlaceBetHeight = 46;

	private const int SlipStartRaceY = 371;

	private const int SlipStartRaceHeight = 42;

	private static readonly Rectangle PlaceCoinRegion = new Rectangle(126, 20, 14, 15);

	private static readonly Rectangle StartFlagRegion = new Rectangle(128, 18, 10, 14);

	private const int ButtonIconLabelGap = 10;

	private const int ButtonUnitEdgePad = 14;

	private const int ButtonFaceSampleX = 200;

	private const int ButtonBakeBleed = 4;

	private const int SignBoardY = 440;

	private const int SignBoardWidth = 258;

	private const int SignBoardHeight = 76;

	private const int FooterStripBottom = 576;

	private const int FooterBottomAnchor = 12;

	private const int FooterStripInnerTop = 545;

	private const int FooterStripInnerHeight = 28;

	private const int FooterStat1X = 250;

	private const int FooterStat2X = 464;

	private const int FooterStat3X = 676;

	private const int CardLabelX = 50;

	private const int OddsLabelRightX = 547;

	private const int ColumnLabelCapTopY = 112;

	private const int ColumnLabelBandTop = 108;

	private const int ColumnLabelBandHeight = 16;

	private const int SlipHeaderCapTopY = 114;

	private const int MinBet = 100;

	private const int MaxBet = 5000;

	private const int IdleFramesPerStep = 20;

	private readonly SaveState _state;

	private readonly ChickenRaceService _service;

	private readonly IMonitor _monitor;

	private readonly Texture2D? _racerSheet;

	private readonly BoothSkin? _boothSkin;

	private readonly Action? _onClose;

	private readonly Action<RaceSession>? _onStartRace;

	private RaceSession? _session;

	private int _selectedChickenIndex = -1;

	private int _betAmount;

	private int _raceNumber = 1;

	private int _idleTick;

	private readonly List<Rectangle> _chickenRowRects = new List<Rectangle>();

	private readonly List<bool> _rowHovered = new List<bool>();

	private readonly Rectangle[] _chipRects = new Rectangle[4];

	private readonly bool[] _chipHovered = new bool[4];

	private Rectangle _placeBetButton;

	private Rectangle _startRaceButton;

	private bool _placeBetHovered;

	private bool _startRaceHovered;

	private Rectangle _closeButtonRect;

	private string _statusMessage = string.Empty;

	private int _slipDividerBottom;

	private static readonly float[] BoothSkinLadder = new float[4] { 1f, 0.875f, 0.75f, 0.6875f };

	private static readonly float[] RosterCardFitScales = BoothSkin.DeepFitScales;

	private int IdleFrame => _idleTick / 20 % 4;

	public ChickenRaceMenu(SaveState state, ChickenRaceService service, IMonitor monitor, Texture2D? racerSheet = null, BoothSkin? boothSkin = null, Action? onClose = null, Action<RaceSession>? onStartRace = null)
		: base(Game1.uiViewport.Width / 2 - 450, Game1.uiViewport.Height / 2 - 300, 900, 600, true)
	{
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		_state = state;
		_service = service;
		_monitor = monitor;
		_racerSheet = racerSheet;
		_boothSkin = boothSkin;
		_onClose = onClose;
		_onStartRace = onStartRace;
		_closeButtonRect = new Rectangle(base.xPositionOnScreen + 844, base.yPositionOnScreen + 40, 32, 32);
		_service.SyncForToday(_state);
		InitializeNewRace();
		BuildLayout();
	}

	private void InitializeNewRace()
	{
		int raceNumber = _state.MiniGames.ChickenRace.RacesToday + 1;
		_session = _service.CreateNewRace(_state, raceNumber);
		_raceNumber = raceNumber;
		_selectedChickenIndex = -1;
		_betAmount = 100;
		_statusMessage = I18n.Get("chickenrace.status.pick_prompt", "Pick your bet!");
	}

	private void BuildLayout()
	{
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		_chickenRowRects.Clear();
		_rowHovered.Clear();
		int num = base.yPositionOnScreen + 134;
		if (_session != null)
		{
			foreach (ChickenRacer racer in _session.Racers)
			{
				_chickenRowRects.Add(new Rectangle(base.xPositionOnScreen + 24 + 13, num, 524, 75));
				_rowHovered.Add(item: false);
				num += 80;
			}
		}
		int num2 = base.yPositionOnScreen + 250;
		for (int i = 0; i < _chipRects.Length; i++)
		{
			_chipRects[i] = new Rectangle(base.xPositionOnScreen + 602 + i * 66, num2, 60, 32);
		}
		_placeBetButton = new Rectangle(base.xPositionOnScreen + 602, base.yPositionOnScreen + 317, 258, 46);
		_startRaceButton = new Rectangle(base.xPositionOnScreen + 602, base.yPositionOnScreen + 371, 258, 42);
	}

	public void Relayout()
	{
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)Math.Ceiling((float)Game1.viewport.Width * Game1.options.zoomLevel / Game1.options.uiScale);
		int num2 = (int)Math.Ceiling((float)Game1.viewport.Height * Game1.options.zoomLevel / Game1.options.uiScale);
		base.xPositionOnScreen = num / 2 - 450;
		base.yPositionOnScreen = num2 / 2 - 300;
		bool[] array = new bool[_rowHovered.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = _rowHovered[i];
		}
		_closeButtonRect = new Rectangle(base.xPositionOnScreen + 844, base.yPositionOnScreen + 40, 32, 32);
		BuildLayout();
		if (_rowHovered.Count == array.Length)
		{
			for (int j = 0; j < array.Length; j++)
			{
				_rowHovered[j] = array[j];
			}
		}
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		if (_closeButtonRect.Contains(x, y))
		{
			((IClickableMenu)this).exitThisMenu(playSound);
			_onClose?.Invoke();
		}
		else
		{
			if (_session == null)
			{
				return;
			}
			for (int i = 0; i < _chickenRowRects.Count; i++)
			{
				Rectangle val = _chickenRowRects[i];
				if (val.Contains(x, y))
				{
					_selectedChickenIndex = i;
					Game1.playSound("smallSelect", (int?)null);
					return;
				}
			}
			if (_chipRects[0].Contains(x, y))
			{
				_betAmount = Math.Max(100, _betAmount);
				Game1.playSound("smallSelect", (int?)null);
			}
			else if (_chipRects[1].Contains(x, y))
			{
				_betAmount = 500;
				Game1.playSound("smallSelect", (int?)null);
			}
			else if (_chipRects[2].Contains(x, y))
			{
				_betAmount = 1000;
				Game1.playSound("smallSelect", (int?)null);
			}
			else if (_chipRects[3].Contains(x, y))
			{
				_betAmount = Math.Max(100, Math.Min(5000, Game1.player.Money));
				Game1.playSound("smallSelect", (int?)null);
			}
			if (_placeBetButton.Contains(x, y) && _selectedChickenIndex >= 0)
			{
				_monitor.Log($"[chickenrace] place-bet click: idx={_selectedChickenIndex} contains={_placeBetButton.Contains(x, y)} money={Game1.player.Money} bet={_betAmount}", (LogLevel)0);
				bool flag = _service.PlaceBet(_session, _selectedChickenIndex, _betAmount, _state);
				_monitor.Log($"[chickenrace] place-bet result: placed={flag}", (LogLevel)0);
				if (flag)
				{
					_statusMessage = I18n.Get("chickenrace.status.bet_placed", "Bet {{amount}}g on {{name}}!", new
					{
						amount = _betAmount,
						name = _session.Racers[_selectedChickenIndex].Name
					});
					Game1.playSound("money", (int?)null);
				}
				else
				{
					_statusMessage = I18n.Get("chickenrace.status.not_enough_gold", "Not enough gold!");
					Game1.playSound("cancel", (int?)null);
				}
			}
			if (_startRaceButton.Contains(x, y) && _session.PlayerBetIndex >= 0)
			{
				if (_onStartRace == null)
				{
					_statusMessage = I18n.Get("chickenrace.status.track_only", "The race can only start at the track.");
					return;
				}
				_service.StartRace(_session, _state);
				_statusMessage = I18n.Get("chickenrace.status.race_is_on", "The race is on!");
				Game1.playSound("drumkit6", (int?)null);
				_onStartRace(_session);
				((IClickableMenu)this).exitThisMenu(true);
			}
		}
	}

	public override void draw(SpriteBatch b)
	{
		_idleTick++;
		if (_boothSkin == null)
		{
			((IClickableMenu)this).drawMouse(b, false, -1);
			return;
		}
		_boothSkin.DrawPart(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7);
		_boothSkin.DrawPart(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen);
		DrawColumnLabels(b);
		(float, Rectangle) pill = RacePillLayout();
		DrawTitle(b, pill);
		DrawRacePill(b, pill);
		if (_session != null)
		{
			for (int i = 0; i < _session.Racers.Count; i++)
			{
				DrawRacerRow(b, i, _session.Racers[i]);
			}
			DrawBettingSlip(b);
			DrawSign(b);
		}
		DrawFooter(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawColumnLabels(SpriteBatch b)
	{
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("chickenrace.card_header", "THE CARD").ToUpperInvariant();
		float scale = _boothSkin.FitLabel(text, FontKind.Tag12, 481);
		int num = _boothSkin.MeasureText(text, FontKind.Tag12, scale);
		int y = _boothSkin.OpticalCapTop(base.yPositionOnScreen + 108, 16, text, FontKind.Tag12, scale, base.yPositionOnScreen + 112);
		_boothSkin.DrawText(b, text, base.xPositionOnScreen + 50, y, FontKind.Tag12, _boothSkin.PickHelpBrown, shadow: false, 0, scale);
		string text2 = I18n.Get("chickenrace.odds_header", "ODDS").ToUpperInvariant();
		int maxWidth = 497 - num - 16;
		float scale2 = _boothSkin.FitLabel(text2, FontKind.Tag12, maxWidth);
		_boothSkin.DrawText(b, text2, base.xPositionOnScreen + 547, y, FontKind.Tag12, _boothSkin.PickHelpBrown, shadow: false, 2, scale2);
		string text3 = I18n.Get("chickenrace.betting_slip", "BETTING SLIP");
		float scale3 = _boothSkin.FitLabel(text3, FontKind.Name19, 258);
		int num2 = 114 + _boothSkin.InkBottomOffset(text3, FontKind.Name19, scale3) + 6;
		_slipDividerBottom = base.yPositionOnScreen + num2 + 3;
		Color val = _boothSkin.PixelAt(700, 126);
		Color val2 = new Color((int)Math.Round((float)(int)val.R * 0.86f + 7.14f), (int)Math.Round((float)(int)val.G * 0.86f + 5.04f), (int)Math.Round((float)(int)val.B * 0.86f + 3.64f));
		b.Draw(Game1.staminaRect, new Rectangle(base.xPositionOnScreen + 600, base.yPositionOnScreen + num2, 38, 3), _boothSkin.Amber);
		b.Draw(Game1.staminaRect, new Rectangle(base.xPositionOnScreen + 600 + 38, base.yPositionOnScreen + num2, 224, 3), val2);
		_boothSkin.DrawText(b, text3, base.xPositionOnScreen + 602 - 1, base.yPositionOnScreen + 114, FontKind.Name19, _boothSkin.Ink, shadow: false, 0, scale3);
	}

	private (float Scale, Rectangle Rect) RacePillLayout()
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		ChickenRaceState chickenRace = _state.MiniGames.ChickenRace;
		int total = chickenRace.RacesToday + _service.RacesRemainingToday(_state);
		string text = I18n.Get("chickenrace.race_count_compact", "Race {{number}} of {{total}} today", new
		{
			number = _raceNumber,
			total = total
		});
		float num = _boothSkin.FitLabel(text, FontKind.Body14, 776);
		int num2 = _boothSkin.MeasureText(text, FontKind.Body14, num) + 28;
		int num3 = _boothSkin.FaceHeight(text, FontKind.Body14, num, 28);
		Rectangle item = new Rectangle(base.xPositionOnScreen + 828 - num2, base.yPositionOnScreen + 42 - (num3 - 28) / 2, num2, num3);
		return (Scale: num, Rect: item);
	}

	private void DrawTitle(SpriteBatch b, (float Scale, Rectangle Rect) pill)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("chickenrace.title", "CHICKEN RACES");
		int num = pill.Rect.X - base.xPositionOnScreen;
		float scale = _boothSkin.FitTitle(text, num - 24 - 12);
		_boothSkin.DrawText(b, text, base.xPositionOnScreen + 24, base.yPositionOnScreen + 48, FontKind.Title, _boothSkin.TitleInk, shadow: false, 0, scale);
	}

	private void DrawRacePill(SpriteBatch b, (float Scale, Rectangle Rect) pill)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		ChickenRaceState chickenRace = _state.MiniGames.ChickenRace;
		int total = chickenRace.RacesToday + _service.RacesRemainingToday(_state);
		string text = I18n.Get("chickenrace.race_count_compact", "Race {{number}} of {{total}} today", new
		{
			number = _raceNumber,
			total = total
		});
		_boothSkin.DrawPartStretched(b, "pill", pill.Rect, _boothSkin.MutedBrown);
		_boothSkin.DrawText(b, text, pill.Rect.Center.X, _boothSkin.OpticalCapTop(pill.Rect.Y, pill.Rect.Height, text, FontKind.Body14, pill.Scale), FontKind.Body14, _boothSkin.PillCream, shadow: false, 1, pill.Scale);
	}

	private void DrawRacerRow(SpriteBatch b, int index, ChickenRacer racer)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_0323: Unknown result type (might be due to invalid IL or missing references)
		//IL_034e: Unknown result type (might be due to invalid IL or missing references)
		//IL_035d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = _chickenRowRects[index];
		bool flag = index == _selectedChickenIndex;
		bool flag2 = _session != null && index == _session.PlayerBetIndex;
		bool isFeatured = string.Equals(racer.ChickenId, _state.MiniGames.ChickenRace.DailyFeaturedChickenId, StringComparison.Ordinal);
		string name;
		if (flag2)
		{
			name = "row_bet";
		}
		else if (flag)
		{
			name = "row_selected";
		}
		else
		{
			name = (_rowHovered[index] ? "row_hover" : "row_normal");
		}
		_boothSkin.DrawPart(b, name, val.X - 10, val.Y - 4);
		_boothSkin.DrawPartStretched(b, "chip_m", new Rectangle(val.X + 428, val.Y + 8, 1, 59), _boothSkin.PickHelpBrown);
		DrawRacerSprite(b, racer, new Rectangle(val.X + 12, val.Y + 17, 40, 40));
		string text = TrimNameToFit(racer.Name);
		(string Key, string Fallback) tuple = ResolveArchetypeText(racer.Archetype);
		string item = tuple.Key;
		string item2 = tuple.Fallback;
		string text2 = ((item.Length == 0) ? string.Empty : I18n.Get(item, item2));
		List<(string, Color, bool)> list = BuildRacerTags(racer, isFeatured);
		(float, int, int, int, float, float) tuple2 = FitRosterRow(text, text2, (list.Count > 0) ? list[0].Item1 : null);
		_boothSkin.DrawText(b, text, val.X + 68, val.Y + tuple2.Item2, FontKind.Name19, _boothSkin.Ink, shadow: false, 0, tuple2.Item5);
		if (text2.Length > 0)
		{
			_boothSkin.DrawText(b, text2, val.X + 68, val.Y + tuple2.Item3, FontKind.Body13, _boothSkin.MutedBrown, shadow: false, 0, tuple2.Item6);
		}
		DrawStatusTags(b, val, list, tuple2.Item4, tuple2.Item1);
		string text3 = $"{racer.Odds:F1}x";
		_boothSkin.DrawText(b, text3, val.X + 512, val.Y + (75 - _boothSkin.CapHeight(FontKind.Odds26)) / 2, FontKind.Odds26, _boothSkin.Amber, shadow: false, 2);
		if (flag2)
		{
			string text4 = I18n.Get("chickenrace.bet_badge", "BET");
			int maxWidth = 66;
			float scale = _boothSkin.FitLabel(text4, FontKind.Tag12, maxWidth);
			int num = Math.Max(44, _boothSkin.MeasureText(text4, FontKind.Tag12, scale) + 16);
			int num2 = val.X + 524 - 10 - num;
			_boothSkin.DrawPartStretched(b, "bet_badge", new Rectangle(num2 - 4, val.Y - 3 - 4, num + 8, 32));
			_boothSkin.DrawText(b, text4, num2 + num / 2, _boothSkin.OpticalCapTop(val.Y - 7, 32, text4, FontKind.Tag12, scale, val.Y - 3 + 10 - _boothSkin.CapHeight(FontKind.Tag12) / 2), FontKind.Tag12, _boothSkin.PlaceOnLabel, shadow: false, 1, scale);
		}
	}

	private void DrawRacerSprite(SpriteBatch b, ChickenRacer racer, Rectangle dest)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		if (_racerSheet != null)
		{
			int num = dest.Width;
			int num2 = dest.Height;
			if (racer.BodyType == 1)
			{
				num += 4;
				num2 -= 4;
			}
			else if (racer.BodyType == 2)
			{
				num -= 5;
				num2 += 3;
			}
			Rectangle val = new Rectangle(dest.X + (dest.Width - num) / 2, dest.Y + dest.Height - num2, num, num2);
			Rectangle value = new Rectangle(IdleFrame * 16, racer.ColorVariant % 8 * 16, 16, 16);
			b.Draw(_racerSheet, val, (Nullable)value, Color.White, 0f, Vector2.Zero, (SpriteEffects)1, 1f);
		}
	}

	private static (string Key, string Fallback) ResolveArchetypeText(string archetype)
	{
		string text = archetype.Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		(string, string) result = text switch
		{
			"sprinter" => ("chickenrace.archetype.sprinter", "Fast starter, fades late"), 
			"closer" => ("chickenrace.archetype.closer", "Slow start, strong finish"), 
			"steady" => ("chickenrace.archetype.steady", "Consistent runner"), 
			"wild" => ("chickenrace.archetype.wild", "Unpredictable"), 
			"bully" => ("chickenrace.archetype.bully", "Ruffles her rivals"), 
			"lucky" => ("chickenrace.archetype.lucky", "Fortune follows her"), 
			_ => (string.Empty, string.Empty), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private (float Scale, int NameY, int ArchetypeY, int TagsY, float NameScale, float ArchetypeScale) FitRosterRow(string name, string archetype, string? firstTag)
	{
		float archetypeFit = _boothSkin.FitLabel(archetype, FontKind.Body13, 352);
		float[] rosterCardFitScales = RosterCardFitScales;
		foreach (float scale in rosterCardFitScales)
		{
			(float, int, int, int, float, float)? tuple = RosterRowLayout(scale, archetypeFit, name, archetype, firstTag);
			if (tuple.HasValue)
			{
				(float, int, int, int, float, float) valueOrDefault = tuple.GetValueOrDefault();
				if (true)
				{
					return valueOrDefault;
				}
			}
		}
		return RosterRowLayout(RosterCardFitScales[RosterCardFitScales.Length - 1], archetypeFit, name, archetype, firstTag, allowClamped: true).Value;
	}

	private (float Scale, int NameY, int ArchetypeY, int TagsY, float NameScale, float ArchetypeScale)? RosterRowLayout(float scale, float archetypeFit, string name, string archetype, string? firstTag, bool allowClamped = false)
	{
		float num = Math.Min(archetypeFit, scale);
		int nextInkTop = (int)Math.Round(_boothSkin.InkBox(archetype, FontKind.Body13, num).Top);
		int num2 = 9 + _boothSkin.LineAdvanceWithGap(23, name, FontKind.Name19, 1f, nextInkTop);
		int num3 = num2 + _boothSkin.LineAdvanceWithGap(16, archetype, FontKind.Body13, num, 0);
		int num4 = 0;
		if (_boothSkin.HasCjkRun(name, FontKind.Name19) || _boothSkin.HasCjkRun(archetype, FontKind.Body13) || (firstTag != null && _boothSkin.HasCjkRun(firstTag, FontKind.Tag12)))
		{
			int num5 = 9 + (int)Math.Round(_boothSkin.InkBox(name, FontKind.Name19, 1f).Top);
			int num6 = ((firstTag == null) ? (num2 + (int)Math.Ceiling(_boothSkin.InkBox(archetype, FontKind.Body13, num).Bottom)) : (num3 + _boothSkin.FaceHeight(firstTag, FontKind.Tag12, scale, 22)));
			int value = (int)Math.Round(37f - (float)(num5 + num6) / 2f);
			int num7 = 5 - num5;
			int num8 = 69 - num6;
			if (num7 > num8 && !allowClamped)
			{
				return null;
			}
			num4 = Math.Clamp(value, Math.Min(num7, num8), Math.Max(num7, num8));
		}
		else if (firstTag != null && num3 + 22 > 75)
		{
			return null;
		}
		return (scale, 9 + num4, num2 + num4, num3 + num4, 1f, num);
	}

	private static (string Key, string Fallback) ResolveFormText(string descriptor)
	{
		string text = descriptor.Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		(string, string) result = text switch
		{
			"looking sharp" => ("chickenrace.form.looking_sharp", descriptor), 
			"off today" => ("chickenrace.form.off_today", descriptor), 
			"ready to run" => ("chickenrace.form.ready_to_run", descriptor), 
			"distracted lately" => ("chickenrace.form.distracted", descriptor), 
			"crowd favorite" => ("chickenrace.form.crowd_favorite", descriptor), 
			"flying under the radar" => ("chickenrace.form.under_radar", descriptor), 
			_ => (string.Empty, descriptor), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private List<(string Label, Color Tint, bool DarkTint)> BuildRacerTags(ChickenRacer racer, bool isFeatured)
	{
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		ChickenRaceState chickenRace = _state.MiniGames.ChickenRace;
		string text = _service.TryGetDailyForm(chickenRace, racer.ChickenId)?.Descriptor ?? string.Empty;
		(string Key, string Fallback) tuple = ResolveFormText(text);
		string item = tuple.Key;
		string item2 = tuple.Fallback;
		string text2 = ((item.Length > 0) ? I18n.Get(item, item2) : text);
		List<(string, Color, bool)> list = new List<(string, Color, bool)>();
		if (isFeatured)
		{
			list.Add((I18n.Get("chickenrace.featured", "Featured"), _boothSkin.SelectedTint, false));
		}
		if (text2.Length > 0)
		{
			list.Add((text2, _boothSkin.HoverTint, false));
		}
		if (_service.IsOnHotStreak(chickenRace, racer.ChickenId))
		{
			list.Add((I18n.Get("chickenrace.streak.hot", "Hot streak!"), Color.Lerp(_boothSkin.Firebrick, Color.White, 0.25f), true));
		}
		else if (_service.IsOnColdStreak(chickenRace, racer.ChickenId))
		{
			list.Add((I18n.Get("chickenrace.streak.cold", "Cold streak"), Color.Lerp(_boothSkin.DeepBlue, Color.White, 0.25f), true));
		}
		return list;
	}

	private void DrawStatusTags(SpriteBatch b, Rectangle rect, List<(string Label, Color Tint, bool DarkTint)> tags, int tagsY, float scaleCap)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		if (tags.Count == 0)
		{
			return;
		}
		int num = rect.X + 68;
		int num2 = rect.Y + tagsY;
		int num3 = rect.X + 428;
		foreach (var tag in tags)
		{
			string text = tag.Label.ToUpperInvariant();
			float scale = Math.Min(_boothSkin.FitLabel(text, FontKind.Tag12, num3 - num - 16), scaleCap);
			int num4 = _boothSkin.MeasureText(text, FontKind.Tag12, scale);
			int num5 = num4 + 16;
			if (num + num5 > num3)
			{
				break;
			}
			int num6 = _boothSkin.FaceHeight(text, FontKind.Tag12, scale, 22);
			_boothSkin.DrawSlice9(b, "tag_l", "tag_m", "tag_r", new Rectangle(num, num2, num5, num6), tag.Tint);
			_boothSkin.DrawText(b, text, num + num5 / 2, _boothSkin.OpticalCapTop(num2, num6, text, FontKind.Tag12, scale), FontKind.Tag12, tag.DarkTint ? _boothSkin.TagLightText : _boothSkin.TagDarkText, shadow: false, 1, scale);
			num += num5 + 6;
		}
	}

	private string TrimNameToFit(string name)
	{
		string text = name;
		while (_boothSkin.MeasureText(text, FontKind.Name19) > 352)
		{
			int num = text.LastIndexOf(' ');
			if (num <= 0)
			{
				break;
			}
			text = text.Substring(0, num);
		}
		bool flag;
		do
		{
			flag = false;
			string[] array = new string[4] { " the", " a", " an", " of" };
			foreach (string text2 in array)
			{
				if (text.Length > text2.Length && string.Equals(text.Substring(text.Length - text2.Length), text2, StringComparison.OrdinalIgnoreCase))
				{
					text = text.Substring(0, text.Length - text2.Length);
					flag = true;
					break;
				}
			}
		}
		while (flag);
		return text;
	}

	private void DrawBettingSlip(SpriteBatch b)
	{
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_046d: Unknown result type (might be due to invalid IL or missing references)
		//IL_073e: Unknown result type (might be due to invalid IL or missing references)
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0530: Unknown result type (might be due to invalid IL or missing references)
		//IL_0538: Unknown result type (might be due to invalid IL or missing references)
		//IL_053d: Unknown result type (might be due to invalid IL or missing references)
		//IL_057e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0583: Unknown result type (might be due to invalid IL or missing references)
		//IL_058d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0592: Unknown result type (might be due to invalid IL or missing references)
		//IL_059a: Unknown result type (might be due to invalid IL or missing references)
		//IL_059f: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0551: Unknown result type (might be due to invalid IL or missing references)
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_0560: Unknown result type (might be due to invalid IL or missing references)
		//IL_0565: Unknown result type (might be due to invalid IL or missing references)
		//IL_056d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0572: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05be: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_060d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0614: Unknown result type (might be due to invalid IL or missing references)
		//IL_0624: Unknown result type (might be due to invalid IL or missing references)
		//IL_062b: Unknown result type (might be due to invalid IL or missing references)
		//IL_063a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0659: Unknown result type (might be due to invalid IL or missing references)
		//IL_0781: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_07af: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0829: Unknown result type (might be due to invalid IL or missing references)
		//IL_081c: Unknown result type (might be due to invalid IL or missing references)
		//IL_082e: Unknown result type (might be due to invalid IL or missing references)
		if (_session == null)
		{
			return;
		}
		int num = base.xPositionOnScreen + 602;
		string text = I18n.Get("chickenrace.your_gold", "Your gold");
		string text2 = $"{Game1.player.Money:N0}g";
		float scale = _boothSkin.FitLabel(text, FontKind.Body14, 174);
		int num2 = _boothSkin.MeasureText(text, FontKind.Body14, scale);
		int num3 = 159;
		int shapeY = base.yPositionOnScreen + 159 - 8;
		int num4 = 16;
		if (_boothSkin.HasCjkRun(text, FontKind.Body14))
		{
			int num5 = _slipDividerBottom - base.yPositionOnScreen;
			num4 = 178 - num5;
			shapeY = base.yPositionOnScreen + num5;
			int num6 = (int)Math.Ceiling(_boothSkin.InkBox(text, FontKind.Body14, scale).Bottom);
			float num7 = (float)num6 / 2f;
			float val = (float)num5 + (float)num4 / 2f;
			num3 = (int)Math.Max((float)(num5 + 2) + num7, Math.Min(val, 176f - num7));
		}
		int y = _boothSkin.OpticalCapTop(shapeY, num4, text, FontKind.Body14, scale, base.yPositionOnScreen + 159 - _boothSkin.CapHeight(FontKind.Body14) / 2);
		_boothSkin.DrawText(b, text, num, y, FontKind.Body14, _boothSkin.MutedBrown, shadow: false, 0, scale);
		int num8 = num + num2 + 8;
		_boothSkin.DrawPartStretched(b, "pill", new Rectangle(num8, base.yPositionOnScreen + num3 - 4, 10, 8), _boothSkin.Amber);
		_boothSkin.DrawText(b, text2, num8 + 18, base.yPositionOnScreen + num3 - _boothSkin.CapHeight(FontKind.Name19) / 2, FontKind.Name19, _boothSkin.Amber);
		int num9 = base.yPositionOnScreen + 178;
		ChickenRacer chickenRacer = ((_selectedChickenIndex >= 0) ? _session.Racers[_selectedChickenIndex] : null);
		if (chickenRacer == null)
		{
			string text3 = I18n.Get("chickenrace.pick_a_hen", "Pick a hen from the card");
			float scale2 = _boothSkin.FitLabel(text3, FontKind.Body13, 258);
			_boothSkin.DrawText(b, text3, num + 129, _boothSkin.OpticalCapTop(num9, 64, text3, FontKind.Body13, scale2, num9 + 32 - _boothSkin.CapHeight(FontKind.Body13) / 2), FontKind.Body13, _boothSkin.PickHelpBrown, shadow: false, 1, scale2);
		}
		else
		{
			DrawRacerSprite(b, chickenRacer, new Rectangle(num + 10, num9 + 14, 32, 32));
			int num10 = num + 10 + 32 + 10;
			_boothSkin.DrawText(b, TrimNameToFit(chickenRacer.Name), num10, num9 + 6, FontKind.Name19, _boothSkin.Ink);
			string text4 = $"{chickenRacer.Odds:F1}x";
			int num11 = _boothSkin.MeasureText(text4, FontKind.Odds26);
			int num12 = num9 + 40;
			_boothSkin.DrawText(b, text4, num10, num12 - _boothSkin.CapHeight(FontKind.Odds26) / 2, FontKind.Odds26, _boothSkin.Amber);
			if (_session.PlayerBetIndex < 0)
			{
				int amount = (int)(Math.Round((double)((float)_betAmount * chickenRacer.Odds) / 10.0) * 10.0);
				string text5 = I18n.Get("chickenrace.pays", "Pays {{amount}}g", new { amount });
				int val2 = 258 - (num10 - num) - num11 - 8;
				float scale3 = _boothSkin.FitLabel(text5, FontKind.Body13, Math.Max(40, val2));
				_boothSkin.DrawText(b, text5, num10 + num11 + 8, _boothSkin.OpticalCapTop(num12 - 8, 16, text5, FontKind.Body13, scale3, num12 - _boothSkin.CapHeight(FontKind.Body13) / 2), FontKind.Body13, _boothSkin.Amber, shadow: false, 0, scale3);
			}
		}
		int num13 = Math.Max(100, Math.Min(5000, Game1.player.Money));
		string[] array = new string[4]
		{
			"100",
			"500",
			"1K",
			I18n.Get("chickenrace.max", "MAX")
		};
		int[] array2 = new int[4] { 100, 500, 1000, num13 };
		for (int i = 0; i < _chipRects.Length; i++)
		{
			bool flag = Game1.player.Money >= ((i == 3) ? 100 : array2[i]);
			Color tint;
			Color color;
			if (_betAmount == array2[i])
			{
				tint = _boothSkin.Amber;
				color = _boothSkin.TagDarkText;
			}
			else if (flag)
			{
				tint = Color.Lerp(_boothSkin.Cream, Color.White, 0.2f);
				color = _boothSkin.TagDarkText;
			}
			else
			{
				tint = Color.Lerp(_boothSkin.MutedBrown, Color.White, 0.15f);
				color = Color.Lerp(_boothSkin.Ink, Color.White, 0.25f);
			}
			Rectangle val3 = _chipRects[i];
			float scale4 = _boothSkin.FitLabel(array[i], FontKind.Body13, val3.Width - 8);
			_boothSkin.DrawSlice9(b, "chip_l", "chip_m", "chip_r", val3, tint);
			_boothSkin.DrawText(b, array[i], val3.X + val3.Width / 2, _boothSkin.OpticalCapTop(val3.Y, val3.Height, array[i], FontKind.Body13, scale4, val3.Y + 16 - _boothSkin.CapHeight(FontKind.Body13) / 2), FontKind.Body13, color, shadow: false, 1, scale4);
		}
		string text6 = ((_session.PlayerBetIndex >= 0 && _session.BetAmount > 0) ? I18n.Get("chickenrace.bet_placed_line", "Placed: {{amount}}g", new
		{
			amount = _session.BetAmount
		}) : I18n.Get("chickenrace.stake", "Stake {{amount}}g", new
		{
			amount = _betAmount
		}));
		float scale5 = _boothSkin.FitLabel(text6, FontKind.Body14, 258);
		_boothSkin.DrawText(b, text6, num, _boothSkin.OpticalCapTop(base.yPositionOnScreen + 282, 35, text6, FontKind.Body14, scale5, base.yPositionOnScreen + 299 - _boothSkin.CapHeight(FontKind.Body14) / 2), FontKind.Body14, _boothSkin.Ink, shadow: false, 0, scale5);
		bool flag2 = _selectedChickenIndex >= 0 && _session.PlayerBetIndex < 0 && Game1.player.Money >= _betAmount;
		DrawSlipButton(b, _placeBetButton, flag2 ? "btn_place_on" : "btn_place_off", I18n.Get("chickenrace.place_bet", "PLACE BET"), flag2 ? _boothSkin.PlaceOnLabel : _boothSkin.PlaceOffLabel, PlaceCoinRegion);
		bool flag3 = _session.PlayerBetIndex >= 0 && _onStartRace != null;
		DrawSlipButton(b, _startRaceButton, flag3 ? "btn_start_on" : "btn_start_off", I18n.Get("chickenrace.start_race", "START RACE"), flag3 ? _boothSkin.StartArmedLabel : _boothSkin.PlaceOffLabel, StartFlagRegion);
	}

	private void DrawSlipButton(SpriteBatch b, Rectangle hitRect, string partName, string label, Color labelColor, Rectangle iconRegion)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		_boothSkin.DrawPart(b, partName, hitRect.X - 4, hitRect.Y - 4);
		int maxWidth = hitRect.Width - 28 - iconRegion.Width - 10;
		float scale = _boothSkin.FitLabel(label, FontKind.ButtonLabel, maxWidth);
		int num = _boothSkin.MeasureText(label, FontKind.ButtonLabel, scale);
		int num2 = iconRegion.Width + 10 + num;
		int num3 = hitRect.X + (hitRect.Width - num2) / 2;
		Rectangle val = _boothSkin.Part(partName);
		Point location = val.Location;
		int num4 = hitRect.Y - 4 + iconRegion.Y;
		_boothSkin.DrawFaceStrip(b, 200, location.Y + iconRegion.Y - 1, new Rectangle(hitRect.X - 4 + iconRegion.X - 1, num4 - 1, iconRegion.Width + 2, iconRegion.Height + 2));
		_boothSkin.DrawPartRegion(b, partName, iconRegion, num3, num4);
		_boothSkin.DrawText(b, label, num3 + iconRegion.Width + 10, _boothSkin.OpticalCapTop(hitRect.Y, hitRect.Height, label, FontKind.ButtonLabel, scale), FontKind.ButtonLabel, labelColor, shadow: false, 0, scale);
	}

	private void DrawSign(SpriteBatch b)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		if (_session == null)
		{
			return;
		}
		Rectangle val = new Rectangle(base.xPositionOnScreen + 602, base.yPositionOnScreen + 440, 258, 76);
		_boothSkin.DrawPart(b, "sign_board", val.X - 4, val.Y - 4);
		if (_racerSheet != null)
		{
			int num = ((_selectedChickenIndex >= 0) ? (_session.Racers[_selectedChickenIndex].ColorVariant % 8) : 5);
			b.Draw(_racerSheet, new Rectangle(val.X + 8, val.Y + 2 - 20, 20, 20), (Nullable)new Rectangle(0, num * 16, 16, 16), Color.White);
		}
		string text;
		if (_statusMessage.Length > 0)
		{
			text = _statusMessage;
		}
		else
		{
			text = ((_session.PlayerBetIndex < 0) ? I18n.Get("chickenrace.status.pick_prompt", "Pick your bet!") : I18n.Get("chickenrace.ready_to_race", "{{name}} is ready to race!", new
			{
				name = _session.Racers[_session.PlayerBetIndex].Name
			}));
		}
		(string[] Lines, float Scale) tuple = FitSignLines(text, 226);
		string[] item = tuple.Lines;
		float item2 = tuple.Scale;
		int num2 = _boothSkin.LineAdvance(20, text, FontKind.Name19, item2);
		if (_boothSkin.HasCjkRun(text, FontKind.Name19))
		{
			(float, float)[] array = new (float, float)[item.Length];
			float num3 = 0f;
			for (int i = 0; i < item.Length; i++)
			{
				array[i] = _boothSkin.InkBox(item[i], FontKind.Name19, item2);
				num3 = Math.Max(num3, array[i].Item2 - array[i].Item1);
			}
			float num4 = (float)((item.Length - 1) * num2) + num3;
			float num5 = (float)(val.Y + 2) + ((float)(val.Height - 4) - num4) / 2f;
			for (int j = 0; j < item.Length; j++)
			{
				_boothSkin.DrawText(b, item[j], val.Center.X, (int)Math.Round(num5 + (float)(j * num2) - array[j].Item1), FontKind.Name19, _boothSkin.SignCream, shadow: false, 1, item2);
			}
		}
		else
		{
			float num6 = (float)val.Center.Y - (float)((item.Length - 1) * num2) / 2f;
			string[] array2 = item;
			foreach (string text2 in array2)
			{
				_boothSkin.DrawText(b, text2, val.Center.X, (int)Math.Round(num6 - (float)_boothSkin.CapHeight(FontKind.Name19) / 2f), FontKind.Name19, _boothSkin.SignCream, shadow: false, 1, item2);
				num6 += (float)num2;
			}
		}
	}

	private (string[] Lines, float Scale) FitSignLines(string text, int maxWidth)
	{
		float[] boothSkinLadder = BoothSkinLadder;
		foreach (float num in boothSkinLadder)
		{
			if (_boothSkin.MeasureText(text, FontKind.Name19, num) <= maxWidth)
			{
				return (Lines: new string[1] { text }, Scale: num);
			}
			(string, string)? tuple = BestTwoLineSplit(text, FontKind.Name19, num, maxWidth, spaceOnly: true) ?? BestTwoLineSplit(text, FontKind.Name19, num, maxWidth, spaceOnly: false);
			if (tuple.HasValue)
			{
				return (Lines: new string[2]
				{
					tuple.Value.Item1,
					tuple.Value.Item2
				}, Scale: num);
			}
		}
		float num2 = BoothSkinLadder[BoothSkinLadder.Length - 1];
		while (text.Length > 0 && _boothSkin.MeasureText(text + "...", FontKind.Name19, num2) > maxWidth)
		{
			text = text.Substring(0, text.Length - 1);
		}
		return (Lines: new string[1] { text + "..." }, Scale: num2);
	}

	private (string Left, string Right)? BestTwoLineSplit(string text, FontKind kind, float scale, int maxWidth, bool spaceOnly)
	{
		string text2 = null;
		string item = null;
		int num = int.MaxValue;
		for (int i = 1; i < text.Length; i++)
		{
			if (spaceOnly && text[i - 1] != ' ')
			{
				continue;
			}
			string text3 = text.Substring(0, spaceOnly ? (i - 1) : i);
			string text4 = text.Substring(i);
			if (_boothSkin.MeasureText(text3, kind, scale) <= maxWidth && _boothSkin.MeasureText(text4, kind, scale) <= maxWidth)
			{
				int num2 = Math.Abs(_boothSkin.MeasureText(text3, kind, scale) - _boothSkin.MeasureText(text4, kind, scale));
				if (num2 < num)
				{
					num = num2;
					text2 = text3;
					item = text4;
				}
			}
		}
		if (text2 == null)
		{
			return null;
		}
		return (text2, item);
	}

	private void DrawFooter(SpriteBatch b)
	{
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		ChickenRaceState chickenRace = _state.MiniGames.ChickenRace;
		int num = _service.RacesRemainingToday(_state);
		int cap = num + chickenRace.RacesToday;
		long num2 = chickenRace.TotalGoldWon - chickenRace.TotalGoldLost;
		string net = ((num2 > 0) ? $"+{num2}" : $"{num2}");
		int num3 = base.yPositionOnScreen + 576 - 12;
		int latinY = num3 - _boothSkin.CapHeight(FontKind.Body13);
		int shapeY = base.yPositionOnScreen + 545;
		string text = I18n.Get("chickenrace.form_line", "Today {{today}}/{{cap}} races · Record {{wins}} wins in {{entered}} · All-time {{net}}g", new
		{
			today = chickenRace.RacesToday,
			cap = cap,
			wins = chickenRace.RacesWon,
			entered = chickenRace.RacesEntered,
			net = net
		});
		string[] array = text.Split(" · ");
		if (array.Length != 3)
		{
			float scale = _boothSkin.FitLabel(text, FontKind.Body13, 820);
			_boothSkin.DrawText(b, text, base.xPositionOnScreen + 450, _boothSkin.OpticalCapTop(shapeY, 28, text, FontKind.Body13, scale, latinY), FontKind.Body13, _boothSkin.FooterCream, shadow: false, 1, scale);
			return;
		}
		int[] array2 = new int[3] { 250, 464, 676 };
		string[] array3 = new string[3];
		float[] array4 = new float[3];
		int[] array5 = new int[3];
		for (int i = 0; i < 3; i++)
		{
			int num4 = ((i < 2) ? (array2[i + 1] - 14) : 860);
			array4[i] = _boothSkin.FitLabel(array[i], FontKind.Body13, num4 - array2[i]);
			array3[i] = array[i];
			array5[i] = _boothSkin.OpticalCapTop(shapeY, 28, array3[i], FontKind.Body13, array4[i], latinY);
		}
		for (int j = 0; j < 3; j++)
		{
			_boothSkin.DrawText(b, array3[j], base.xPositionOnScreen + array2[j], array5[j], FontKind.Body13, _boothSkin.FooterCream, shadow: false, 0, array4[j]);
		}
		for (int k = 0; k < 2; k++)
		{
			int num5 = base.xPositionOnScreen + array2[k] + _boothSkin.MeasureText(array3[k], FontKind.Body13, array4[k]);
			int num6 = base.xPositionOnScreen + array2[k + 1] - 12;
			_boothSkin.DrawText(b, "·", (num5 + num6) / 2, _boothSkin.OpticalCapTop(shapeY, 28, "·", FontKind.Body13, 1f, latinY), FontKind.Body13, _boothSkin.FooterSep, shadow: false, 1);
		}
	}

	public override void performHoverAction(int x, int y)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < _chickenRowRects.Count; i++)
		{
			List<bool> rowHovered = _rowHovered;
			int index = i;
			Rectangle val = _chickenRowRects[i];
			rowHovered[index] = val.Contains(x, y);
		}
		for (int j = 0; j < _chipRects.Length; j++)
		{
			_chipHovered[j] = _chipRects[j].Contains(x, y);
		}
		_placeBetHovered = _placeBetButton.Contains(x, y);
		_startRaceHovered = _startRaceButton.Contains(x, y);
	}

	static ChickenRaceMenu()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
	}
}
