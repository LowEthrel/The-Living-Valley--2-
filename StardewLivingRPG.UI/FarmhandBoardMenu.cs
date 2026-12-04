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

public sealed class FarmhandBoardMenu : IClickableMenu
{
	private const int BoardWidth = 900;

	private const int BoardHeight = 600;

	private const int SidePadding = 24;

	private const int HeaderBottom = 88;

	private const int StackMarginTop = 10;

	private const int CardWidth = 852;

	private const int CardHeight = 120;

	private const int CardBleed = 10;

	private const int CardPitch = 148;

	private const int MaxCards = 4;

	private const int CloseX = 844;

	private const int CloseY = 40;

	private const int CloseSize = 32;

	private const int TitleCapTopY = 48;

	private const int TitleSpanLeft = 24;

	private const int TitleSpanRight = 828;

	private const int PillRight = 828;

	private const int PillY = 42;

	private const int PillHeight = 28;

	private const int PortraitX = 16;

	private const int PortraitY = 28;

	private const int PortraitSize = 64;

	private const int PortraitImageInset = 4;

	private const int PortraitImageSize = 56;

	private const int InfoX = 94;

	private const int NameTopMargin = 2;

	private const int NameY = 18;

	private const int DescY = 40;

	private const int SkillsY = 58;

	private const int TagY = 80;

	private const int InfoMaxWidth = 634;

	private const int CardTextInnerTop = 5;

	private const int CardTextInnerBottom = 117;

	private const int CardTextInnerCenter = 61;

	private const int NameDescPitch = 22;

	private const int DescSkillsPitch = 18;

	private const int SkillsTagPitch = 22;

	private const int DescSkillsPitchCjk = 20;

	private const int TagHeight = 21;

	private const int TagTextPad = 18;

	private const float TagBandNominalInk = 12f;

	private const float TagHiredMaxScale = 0.875f;

	private const int ButtonWidth = 96;

	private const int ButtonHeight = 34;

	private const int ButtonFromRight = 16;

	private const int ButtonBleed = 4;

	private const int ToastFromCardLeft = 14;

	private const int ToastGap = 4;

	private const int ToastHeight = 28;

	private const int ToastBleed = 4;

	private const int ToastTextPad = 24;

	private const int FooterTextX = 38;

	private const int FooterLineHeight = 17;

	private const int FooterTextWidth = 824;

	private const int FooterBandTop = 530;

	private const int FooterBandBottom = 575;

	private const int FooterBandBudget = 45;

	private const int FooterBottomAnchor = 12;

	private readonly FarmhandState _state;

	private readonly FarmhandService _service;

	private readonly IMonitor _monitor;

	private readonly BoothSkin? _skin;

	private readonly Func<string, Texture2D?>? _portraitResolver;

	private readonly Action _onClose;

	private readonly List<Rectangle> _cardRects = new List<Rectangle>();

	private readonly List<bool> _cardHovered = new List<bool>();

	private readonly List<Rectangle> _hireButtons = new List<Rectangle>();

	private readonly List<Rectangle> _fireButtons = new List<Rectangle>();

	private readonly List<string> _buttonNpcIds = new List<string>();

	private Rectangle _closeButton;

	private string _statusMessage = string.Empty;

	private string _statusNpcId = string.Empty;

	private bool _loggedTruncatedTemplates;

	private static readonly float[] FooterFitScales = new float[9] { 1f, 0.875f, 0.75f, 0.6875f, 0.625f, 0.5625f, 0.5f, 0.4375f, 0.375f };

	private const int FooterMaxLineAdvance = 28;

	private static readonly float[] CardFitScales = BoothSkin.DeepFitScales;

	public FarmhandBoardMenu(FarmhandState state, FarmhandService service, IMonitor monitor, BoothSkin? skin, Func<string, Texture2D?>? portraitResolver, Action onClose)
		: base(Game1.uiViewport.Width / 2 - 450, Game1.uiViewport.Height / 2 - 300, 900, 600, true)
	{
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		_state = state;
		_service = service;
		_monitor = monitor;
		_skin = skin;
		_portraitResolver = portraitResolver;
		_onClose = onClose;
		_closeButton = new Rectangle(base.xPositionOnScreen + 844, base.yPositionOnScreen + 40, 32, 32);
		BuildButtons();
	}

	private void BuildButtons()
	{
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		_cardRects.Clear();
		_cardHovered.Clear();
		_hireButtons.Clear();
		_fireButtons.Clear();
		_buttonNpcIds.Clear();
		IReadOnlyDictionary<string, FarmhandWorkerTemplate> templates = _service.GetTemplates();
		int num = 0;
		foreach (KeyValuePair<string, FarmhandWorkerTemplate> item2 in templates)
		{
			if (num >= 4)
			{
				if (!_loggedTruncatedTemplates)
				{
					_loggedTruncatedTemplates = true;
					_monitor.Log($"Farmhand board shows only the first {4} worker templates (got {templates.Count}).", (LogLevel)3);
				}
				break;
			}
			int num2 = base.xPositionOnScreen + 24;
			int num3 = base.yPositionOnScreen + 88 + 10 + num * 148;
			_cardRects.Add(new Rectangle(num2, num3, 852, 120));
			_cardHovered.Add(item: false);
			_buttonNpcIds.Add(item2.Key);
			Rectangle item = new Rectangle(num2 + 852 - 16 - 96, num3 + 43, 96, 34);
			if (_state.Workers.TryGetValue(item2.Key, out FarmhandWorkerState value) && value.IsHired)
			{
				_fireButtons.Add(item);
				_hireButtons.Add(Rectangle.Empty);
			}
			else
			{
				_hireButtons.Add(item);
				_fireButtons.Add(Rectangle.Empty);
			}
			num++;
		}
	}

	public void Relayout()
	{
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)Math.Ceiling((float)Game1.viewport.Width * Game1.options.zoomLevel / Game1.options.uiScale);
		int num2 = (int)Math.Ceiling((float)Game1.viewport.Height * Game1.options.zoomLevel / Game1.options.uiScale);
		base.xPositionOnScreen = num / 2 - 450;
		base.yPositionOnScreen = num2 / 2 - 300;
		bool[] array = new bool[_cardHovered.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = _cardHovered[i];
		}
		_closeButton = new Rectangle(base.xPositionOnScreen + 844, base.yPositionOnScreen + 40, 32, 32);
		BuildButtons();
		if (_cardHovered.Count == array.Length)
		{
			for (int j = 0; j < array.Length; j++)
			{
				_cardHovered[j] = array[j];
			}
		}
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		if (_closeButton.Contains(x, y))
		{
			if (playSound)
			{
				Game1.playSound("bigDeSelect", (int?)null);
			}
			_onClose();
			return;
		}
		for (int i = 0; i < _buttonNpcIds.Count; i++)
		{
			Rectangle val = _hireButtons[i];
			if (val.Contains(x, y))
			{
				if (_service.TryHire(_state, _buttonNpcIds[i]))
				{
					string npcDisplayName = GetNpcDisplayName(_buttonNpcIds[i]);
					_statusMessage = I18n.Get("farmhand.board.feedback.hired", "Hired " + npcDisplayName + "!", new
					{
						npc = npcDisplayName
					});
					_statusNpcId = _buttonNpcIds[i];
					Game1.playSound("coin", (int?)null);
					BuildButtons();
				}
				else
				{
					_statusMessage = I18n.Get("farmhand.board.feedback.hire_failed", "Could not hire.");
					_statusNpcId = _buttonNpcIds[i];
					Game1.playSound("cancel", (int?)null);
				}
				break;
			}
			val = _fireButtons[i];
			if (val.Contains(x, y))
			{
				if (_service.TryFire(_state, _buttonNpcIds[i]))
				{
					string npcDisplayName2 = GetNpcDisplayName(_buttonNpcIds[i]);
					_statusMessage = I18n.Get("farmhand.board.feedback.fired", "Let " + npcDisplayName2 + " go.", new
					{
						npc = npcDisplayName2
					});
					_statusNpcId = _buttonNpcIds[i];
					Game1.playSound("bigDeSelect", (int?)null);
					BuildButtons();
				}
				else
				{
					_statusMessage = I18n.Get("farmhand.board.feedback.fire_failed", "Could not let them go.");
					_statusNpcId = _buttonNpcIds[i];
					Game1.playSound("cancel", (int?)null);
				}
				break;
			}
		}
	}

	public override void performHoverAction(int x, int y)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < _cardRects.Count; i++)
		{
			List<bool> cardHovered = _cardHovered;
			int index = i;
			Rectangle val = _cardRects[i];
			cardHovered[index] = val.Contains(x, y);
		}
	}

	public override void draw(SpriteBatch b)
	{
		if (_skin == null)
		{
			((IClickableMenu)this).drawMouse(b, false, -1);
			return;
		}
		_skin.DrawPart(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7);
		_skin.DrawPart(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen);
		(float, Rectangle) pill = MaxWorkersPillLayout();
		DrawTitle(b, pill);
		DrawMaxWorkersPill(b, pill);
		IReadOnlyDictionary<string, FarmhandWorkerTemplate> templates = _service.GetTemplates();
		int num = 0;
		foreach (KeyValuePair<string, FarmhandWorkerTemplate> item in templates)
		{
			if (num >= _cardRects.Count)
			{
				break;
			}
			DrawWorkerCard(b, num, item.Key, item.Value);
			num++;
		}
		DrawFooter(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawTitle(SpriteBatch b, (float Scale, Rectangle Rect) pill)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("farmhand.board.title", "Farmhand Board");
		int num = pill.Rect.X - base.xPositionOnScreen;
		float scale = _skin.FitTitle(text, num - 24 - 12);
		_skin.DrawText(b, text, base.xPositionOnScreen + 24, base.yPositionOnScreen + 48, FontKind.Title, _skin.TitleInk, shadow: false, 0, scale);
	}

	private (float Scale, Rectangle Rect) MaxWorkersPillLayout()
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("farmhand.board.max_workers", $"Max workers: {_service.GetMaxWorkers()}", new
		{
			maxWorkers = _service.GetMaxWorkers()
		});
		float num = _skin.FitLabel(text, FontKind.Body14, 776);
		int num2 = _skin.MeasureText(text, FontKind.Body14, num) + 28;
		int num3 = _skin.FaceHeight(text, FontKind.Body14, num, 28);
		Rectangle item = new Rectangle(base.xPositionOnScreen + 828 - num2, base.yPositionOnScreen + 42 - (num3 - 28) / 2, num2, num3);
		return (Scale: num, Rect: item);
	}

	private void DrawMaxWorkersPill(SpriteBatch b, (float Scale, Rectangle Rect) pill)
	{
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("farmhand.board.max_workers", $"Max workers: {_service.GetMaxWorkers()}", new
		{
			maxWorkers = _service.GetMaxWorkers()
		});
		_skin.DrawPartStretched(b, "pill", pill.Rect, _skin.MutedBrown);
		_skin.DrawText(b, text, pill.Rect.Center.X, _skin.OpticalCapTop(pill.Rect.Y, pill.Rect.Height, text, FontKind.Body14, pill.Scale), FontKind.Body14, _skin.PillCream, shadow: false, 1, pill.Scale);
	}

	private void DrawWorkerCard(SpriteBatch b, int index, string npcId, FarmhandWorkerTemplate template)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = _cardRects[index];
		bool flag = _state.Workers.TryGetValue(npcId, out FarmhandWorkerState value) && value.IsHired;
		string name;
		if (flag)
		{
			name = "card_hired";
		}
		else
		{
			name = (_cardHovered[index] ? "card_hover" : "card_normal");
		}
		_skin.DrawPart(b, name, val.X - 10, val.Y - 10);
		DrawPortrait(b, npcId, val);
		string npcDisplayName = GetNpcDisplayName(npcId);
		string templateDescription = _service.GetTemplateDescription(npcId);
		int num = _service.CalculateWage(npcId);
		string text = I18n.Get("farmhand.board.skills_wage", $"Farming {template.FarmingSkill} | Ranching {template.RanchingSkill} | Wage: {num}g/workday", new
		{
			farming = template.FarmingSkill,
			ranching = template.RanchingSkill,
			wage = num
		});
		string statusLabel = StatusLabel(flag, value);
		(float, int, int, int, int, float, float, float) tuple = FitWorkerCardRows(npcDisplayName, templateDescription, text, statusLabel);
		_skin.DrawText(b, npcDisplayName, val.X + 94, val.Y + tuple.Item2, FontKind.Name19, _skin.Ink, shadow: false, 0, tuple.Item6);
		Color color = (flag ? Color.Lerp(_skin.Ink, Color.Black, 0.25f) : _skin.MutedBrown);
		_skin.DrawText(b, templateDescription, val.X + 94, val.Y + tuple.Item3, FontKind.Body13, color, shadow: false, 0, tuple.Item7);
		_skin.DrawText(b, text, val.X + 94, val.Y + tuple.Item4, FontKind.Body13, color, shadow: false, 0, tuple.Item8);
		DrawStatusTag(b, val, flag, value, statusLabel, tuple.Item5, tuple.Item1);
		DrawActionButton(b, index, val, flag);
		DrawStatusToast(b, val, npcId);
	}

	private string StatusLabel(bool isHired, FarmhandWorkerState? worker)
	{
		return isHired ? I18n.Get("farmhand.board.status.hired", $"Hired - Day {worker.DaysWorked}", new
		{
			day = worker.DaysWorked
		}) : I18n.Get("farmhand.board.status.available", "Available");
	}

	private (float Scale, int NameY, int DescY, int SkillsY, int TagY, float NameScale, float DescScale, float SkillsScale) FitWorkerCardRows(string name, string desc, string skills, string statusLabel)
	{
		float descFit = _skin.FitLabel(desc, FontKind.Body13, 634);
		float skillsFit = _skin.FitLabel(skills, FontKind.Body13, 634);
		float[] cardFitScales = CardFitScales;
		foreach (float scale in cardFitScales)
		{
			(float, int, int, int, int, float, float, float)? tuple = WorkerRowLayout(scale, descFit, skillsFit, name, desc, skills, statusLabel);
			if (tuple.HasValue)
			{
				(float, int, int, int, int, float, float, float) valueOrDefault = tuple.GetValueOrDefault();
				if (true)
				{
					return valueOrDefault;
				}
			}
		}
		return WorkerRowLayout(CardFitScales[CardFitScales.Length - 1], descFit, skillsFit, name, desc, skills, statusLabel, allowClamped: true).Value;
	}

	private (float Scale, int NameY, int DescY, int SkillsY, int TagY, float NameScale, float DescScale, float SkillsScale)? WorkerRowLayout(float scale, float descFit, float skillsFit, string name, string desc, string skills, string statusLabel, bool allowClamped = false)
	{
		float num = Math.Min(descFit, scale);
		float num2 = Math.Min(skillsFit, scale);
		int nextInkTop = (int)Math.Round(_skin.InkBox(desc, FontKind.Body13, num).Top);
		int nextInkTop2 = (int)Math.Round(_skin.InkBox(skills, FontKind.Body13, num2).Top);
		int num3 = 18 + _skin.LineAdvanceWithGap(22, name, FontKind.Name19, 1f, nextInkTop);
		int designLineHeight = (_skin.HasCjkRun(desc, FontKind.Body13) ? 20 : 18);
		int num4 = num3 + _skin.LineAdvanceWithGap(designLineHeight, desc, FontKind.Body13, num, nextInkTop2);
		int num5 = num4 + _skin.LineAdvanceWithGap(22, skills, FontKind.Body13, num2, 0);
		int num6 = 0;
		if (_skin.HasCjkRun(name, FontKind.Name19) || _skin.HasCjkRun(desc, FontKind.Body13) || _skin.HasCjkRun(skills, FontKind.Body13) || _skin.HasCjkRun(statusLabel, FontKind.Tag12))
		{
			int num7 = 18 + (int)Math.Round(_skin.InkBox(name, FontKind.Name19, 1f).Top);
			int num8 = num5 + 21;
			int value = (int)Math.Round(61f - (float)(num7 + num8) / 2f);
			int num9 = 7 - num7;
			int num10 = 115 - num8;
			if (num9 > num10 && !allowClamped)
			{
				return null;
			}
			num6 = Math.Clamp(value, Math.Min(num9, num10), Math.Max(num9, num10));
		}
		else if (num5 + 21 > 120)
		{
			return null;
		}
		return (scale, 18 + num6, num3 + num6, num4 + num6, num5 + num6, 1f, num, num2);
	}

	private void DrawPortrait(SpriteBatch b, string npcId, Rectangle rect)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = _portraitResolver?.Invoke(npcId);
		if (val != null)
		{
			b.Draw(val, new Rectangle(rect.X + 16 + 4, rect.Y + 28 + 4, 56, 56), Color.White);
		}
	}

	private void DrawStatusTag(SpriteBatch b, Rectangle rect, bool isHired, FarmhandWorkerState? worker, string statusLabel, int tagY, float scaleCap)
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		string text = statusLabel.ToUpperInvariant();
		float num = Math.Min(_skin.FitLabel(text, FontKind.Tag12, 634), scaleCap);
		if (isHired && _skin.HasCjkRun(text, FontKind.Tag12))
		{
			(float, float) tuple = _skin.InkBox(text, FontKind.Tag12, num);
			if (Math.Ceiling(tuple.Item2 - tuple.Item1) > 12.0)
			{
				num = Math.Min(num, 0.875f);
			}
		}
		int num2 = _skin.MeasureText(text, FontKind.Tag12, num) + 18;
		int num3 = _skin.FaceHeight(text, FontKind.Tag12, num, 21);
		Rectangle val = new Rectangle(rect.X + 94, rect.Y + tagY, num2, num3);
		_skin.DrawSlice9(b, "tag_l", "tag_m", "tag_r", val, isHired ? _skin.BetTint : _skin.HoverTint);
		int shapeH = (isHired ? Math.Min(num3, 21) : num3);
		_skin.DrawText(b, text, val.X + num2 / 2, _skin.OpticalCapTop(val.Y, shapeH, text, FontKind.Tag12, num), FontKind.Tag12, _skin.TagDarkText, shadow: false, 1, num);
	}

	private void DrawActionButton(SpriteBatch b, int index, Rectangle rect, bool isHired)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = (isHired ? _fireButtons[index] : _hireButtons[index]);
		if (!val.IsEmpty)
		{
			string name;
			Color placeOffLabel;
			if (isHired)
			{
				name = "btn_fire_on";
				placeOffLabel = _skin.PlaceOffLabel;
			}
			else
			{
				name = ((CountHiredWorkers() >= _service.GetMaxWorkers()) ? "btn_hire_off" : "btn_hire_on");
				placeOffLabel = _skin.PlaceOffLabel;
			}
			string text = I18n.Get(isHired ? "farmhand.board.button.fire" : "farmhand.board.button.hire", isHired ? "Fire" : "Hire").ToUpperInvariant();
			float scale = _skin.FitLabel(text, FontKind.ButtonLabel, 88);
			_skin.DrawPart(b, name, val.X - 4, val.Y - 4);
			_skin.DrawText(b, text, val.X + val.Width / 2, _skin.OpticalCapTop(val.Y, val.Height, text, FontKind.ButtonLabel, scale), FontKind.ButtonLabel, placeOffLabel, shadow: false, 1, scale);
		}
	}

	private void DrawStatusToast(SpriteBatch b, Rectangle rect, string npcId)
	{
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		if (_statusMessage.Length != 0 && string.Equals(_statusNpcId, npcId, StringComparison.OrdinalIgnoreCase))
		{
			int maxWidth = 814;
			float scale = _skin.FitLabel(_statusMessage, FontKind.Body13, maxWidth);
			int num = _skin.MeasureText(_statusMessage, FontKind.Body13, scale) + 24;
			int num2 = _skin.FaceHeight(_statusMessage, FontKind.Body13, scale, 28);
			Rectangle val = new Rectangle(rect.X + 14, rect.Bottom + 4, num, num2);
			_skin.DrawPartStretched(b, "toast_strip", val);
			_skin.DrawText(b, _statusMessage, val.Center.X, _skin.OpticalCapTop(val.Y, num2, _statusMessage, FontKind.Body13, scale), FontKind.Body13, _skin.Firebrick, shadow: false, 1, scale);
		}
	}

	private void DrawFooter(SpriteBatch b)
	{
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("farmhand.board.prepay_policy", $"Hiring prepays the first worked day. Cancel before they report for duty to get that prepay back; once they start a shift, it is locked. Max workers: {_service.GetMaxWorkers()} (farmhouse upgrade, max 3).", new
		{
			maxWorkers = _service.GetMaxWorkers(),
			maxCap = 3
		});
		(string[] Lines, float Scale) tuple = FitFooterCaption(text, 824);
		string[] item = tuple.Lines;
		float item2 = tuple.Scale;
		int num = _skin.LineAdvance(17, text, FontKind.Tag12, item2);
		if (_skin.HasCjkRun(text, FontKind.Tag12))
		{
			(float, float)[] array = new (float, float)[item.Length];
			for (int i = 0; i < item.Length; i++)
			{
				array[i] = _skin.InkBox(item[i], FontKind.Tag12, item2);
			}
			float num2 = (float)((item.Length - 1) * num) + array[item.Length - 1].Item2;
			int num3 = base.yPositionOnScreen + 530 + 3;
			int num4 = base.yPositionOnScreen + 575 - 3;
			float num5 = (float)num3 + ((float)(num4 - num3) - num2) / 2f;
			for (int j = 0; j < item.Length; j++)
			{
				int y = (int)Math.Round(num5 + (float)(j * num) - array[j].Item1);
				_skin.DrawText(b, item[j], base.xPositionOnScreen + 38, y, FontKind.Tag12, _skin.MutedBrown, shadow: false, 0, item2);
			}
		}
		else
		{
			int num6 = base.yPositionOnScreen + 575 - 12 - _skin.CapHeight(FontKind.Tag12);
			for (int k = 0; k < item.Length; k++)
			{
				int y2 = num6 - (item.Length - 1 - k) * num;
				_skin.DrawText(b, item[k], base.xPositionOnScreen + 38, y2, FontKind.Tag12, _skin.MutedBrown, shadow: false, 0, item2);
			}
		}
	}

	private int CountHiredWorkers()
	{
		int num = 0;
		foreach (FarmhandWorkerState value in _state.Workers.Values)
		{
			if (value.IsHired)
			{
				num++;
			}
		}
		return num;
	}

	private static string GetNpcDisplayName(string npcId)
	{
		NPC characterFromName = Game1.getCharacterFromName(npcId, true, false);
		return ((characterFromName != null) ? ((Character)characterFromName).displayName : null) ?? npcId;
	}

	private (string[] Lines, float Scale) FitFooterCaption(string text, int maxWidth)
	{
		text = text.Trim();
		float[] footerFitScales = FooterFitScales;
		foreach (float num in footerFitScales)
		{
			int num2 = _skin.LineAdvance(17, text, FontKind.Tag12, num);
			if (num2 > 28)
			{
				continue;
			}
			if (_skin.MeasureText(text, FontKind.Tag12, num) <= maxWidth)
			{
				int num3 = _skin.LineBoxHeight(text, FontKind.Tag12, num);
				if (num3 <= 39)
				{
					return (Lines: new string[1] { text }, Scale: num);
				}
				continue;
			}
			(string, string)? tuple = GreedyTwoLineSplit(text, num, maxWidth, spaceOnly: true) ?? GreedyTwoLineSplit(text, num, maxWidth, spaceOnly: false);
			if (tuple.HasValue && 2 * num2 <= 39)
			{
				return (Lines: new string[2]
				{
					tuple.Value.Item1,
					tuple.Value.Item2
				}, Scale: num);
			}
		}
		float num4 = FooterFitScales[FooterFitScales.Length - 1];
		string text2 = string.Empty;
		string[] array = text.Split(' ');
		foreach (string text3 in array)
		{
			string text4 = ((text2.Length == 0) ? text3 : (text2 + " " + text3));
			if (_skin.MeasureText(text4, FontKind.Tag12, num4) > maxWidth)
			{
				break;
			}
			text2 = text4;
		}
		string text5 = text.Substring(Math.Min(text2.Length, text.Length)).TrimStart();
		while (text5.Length > 0 && _skin.MeasureText(text5 + "...", FontKind.Tag12, num4) > maxWidth)
		{
			text5 = text5.Substring(0, text5.Length - 1);
		}
		return (Lines: new string[2]
		{
			text2,
			(text5.Length > 0) ? (text5 + "...") : text5
		}, Scale: num4);
	}

	private (string Left, string Right)? GreedyTwoLineSplit(string text, float scale, int maxWidth, bool spaceOnly)
	{
		for (int num = text.Length - 1; num >= 1; num--)
		{
			if (!spaceOnly || text[num - 1] == ' ')
			{
				string text2 = text.Substring(0, spaceOnly ? (num - 1) : num);
				string text3 = text.Substring(num);
				if (_skin.MeasureText(text2, FontKind.Tag12, scale) <= maxWidth)
				{
					if (_skin.MeasureText(text3, FontKind.Tag12, scale) > maxWidth)
					{
						return null;
					}
					return (text2, text3);
				}
			}
		}
		return null;
	}
}
