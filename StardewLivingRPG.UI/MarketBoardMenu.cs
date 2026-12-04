using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class MarketBoardMenu : IClickableMenu
{
	private readonly SaveState _state;

	private readonly BoothSkin? _skin;

	private readonly ClickableTextureComponent _closeButton;

	private readonly List<(Rectangle Rect, string Text)> _causeHintHotspots = new List<(Rectangle, string)>();

	private const int MastheadHeight = 100;

	private const int ColumnCount = 2;

	private const int RowCount = 4;

	private const int CropEntryWidth = 270;

	private const int CropEntryHeight = 126;

	private const int ColumnGap = 20;

	private const int RowGap = 20;

	private static readonly Color CauseIconBackgroundColor = new Color(220, 123, 5);

	private static readonly Color CauseIconBorderColor = new Color(133, 54, 5);

	private static readonly Color CauseIconMarkerColor = new Color(225, 228, 161);

	private const float CauseIconMarkerYOffset = 3f;

	public MarketBoardMenu(SaveState state, BoothSkin? skin = null)
		: base(Game1.uiViewport.Width / 2 - 320, Game1.uiViewport.Height / 2 - 391, 640, 782, true)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Obj, but got Unknown
		_state = state;
		_skin = skin;
		_closeButton = new ClickableTextureComponent(new Rectangle(base.xPositionOnScreen + base.width - 56, base.yPositionOnScreen + 28, 32, 32), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), 4f, false);
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		((ClickableComponent)_closeButton).bounds = new Rectangle(base.xPositionOnScreen + base.width - 56, base.yPositionOnScreen + 28, 32, 32);
	}

	public override void performHoverAction(int x, int y)
	{
		((IClickableMenu)this).performHoverAction(x, y);
		_closeButton.tryHover(x, y, 0.1f);
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		((IClickableMenu)this).receiveLeftClick(x, y, playSound);
		if (((ClickableComponent)_closeButton).containsPoint(x, y))
		{
			((IClickableMenu)this).exitThisMenu(playSound);
		}
	}

	public override void draw(SpriteBatch b)
	{
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		if (_skin == null)
		{
			DrawLegacy(b);
			return;
		}
		_skin.DrawPart(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7);
		_skin.DrawPart(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen);
		Rectangle val = new Rectangle(base.xPositionOnScreen + 32, base.yPositionOnScreen + 100, base.width - 64, 650);
		_skin.DrawPart(b, "market_board", val.X - 4, val.Y - 4);
		DrawMastheadSkinned(b, val);
		int startY = val.Y + 64;
		_causeHintHotspots.Clear();
		DrawCropsGridSkinned(b, val, startY);
		DrawCauseHintTooltip(b);
		_skin.DrawPart(b, "close_x", ((ClickableComponent)_closeButton).bounds.X - 4, ((ClickableComponent)_closeButton).bounds.Y - 4);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawLegacy(SpriteBatch b)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		Game1.drawDialogueBox(base.xPositionOnScreen, base.yPositionOnScreen, base.width, base.height, false, true, (string)null, false, true, -1, -1, -1);
		Rectangle val = new Rectangle(base.xPositionOnScreen + 32, base.yPositionOnScreen + 96, base.width - 64, base.height - 128);
		b.Draw(Game1.staminaRect, val, new Color(250, 228, 187));
		DrawMasthead(b, val);
		int startY = val.Y + 100 + 20;
		_causeHintHotspots.Clear();
		DrawCropsGrid(b, val, startY);
		DrawCauseHintTooltip(b);
		_closeButton.draw(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawMasthead(SpriteBatch b, Rectangle paperRect)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		int x = paperRect.Center.X;
		int num = paperRect.Y + 20;
		GameLocation currentLocation = Game1.currentLocation;
		TownProfile townProfile = TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
		string text = I18n.Get("market_board.title", townProfile.MarketBoardTitle);
		Vector2 val = Game1.dialogueFont.MeasureString(text);
		Vector2 val2 = new Vector2((float)x - val.X / 2f, (float)num);
		b.DrawString(Game1.dialogueFont, text, val2 + new Vector2(2f, 2f), new Color(100, 80, 60, 100));
		b.DrawString(Game1.dialogueFont, text, val2, new Color(60, 40, 20));
		string text2 = CalendarDisplayHelper.FormatSeasonDayYearShort(_state.Calendar.Day);
		string text3 = I18n.Get("market_board.subtitle", text2 + " - Price: Free", new
		{
			date = text2
		});
		Vector2 val3 = Game1.smallFont.MeasureString(text3);
		b.DrawString(Game1.smallFont, text3, new Vector2((float)x - val3.X / 2f, (float)(num + 45)), new Color(80, 60, 40));
		int num2 = num + 80;
		b.Draw(Game1.staminaRect, new Rectangle(paperRect.X + 20, num2, paperRect.Width - 40, 2), Color.Black * 0.6f);
		b.Draw(Game1.staminaRect, new Rectangle(paperRect.X + 20, num2 + 4, paperRect.Width - 40, 1), Color.Black * 0.4f);
	}

	private void DrawMastheadSkinned(SpriteBatch b, Rectangle paperRect)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		BoothSkin skin = _skin;
		int x = paperRect.Center.X;
		GameLocation currentLocation = Game1.currentLocation;
		TownProfile townProfile = TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
		string text = I18n.Get("market_board.title", townProfile.MarketBoardTitle);
		skin.DrawText(b, text, base.xPositionOnScreen + 320, base.yPositionOnScreen + 34, FontKind.Title, skin.TitleInk, shadow: false, 1, skin.FitTitle(text, 460));
		string text2 = CalendarDisplayHelper.FormatSeasonDayYearShort(_state.Calendar.Day);
		string text3 = I18n.Get("market_board.subtitle", text2 + " - Price: Free", new
		{
			date = text2
		});
		skin.DrawText(b, text3, x, paperRect.Y + 9, FontKind.Body13, skin.NewsDatelineInk, shadow: false, 1);
		int num = paperRect.Y + 44;
		skin.DrawPartStretched(b, "rule_double", new Rectangle(paperRect.X + 20, num, paperRect.Width - 40, 5));
	}

	private void DrawCropsGridSkinned(SpriteBatch b, Rectangle paperRect, int startY)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		List<KeyValuePair<string, CropEconomyEntry>> list = SelectTopBoardEntries();
		int num = paperRect.X + (paperRect.Width - 560) / 2;
		for (int i = 0; i < list.Count; i++)
		{
			int num2 = i % 2;
			int num3 = i / 2;
			int num4 = num + num2 * 290;
			int num5 = startY + num3 * 146;
			string key = list[i].Key;
			CropEconomyEntry value = list[i].Value;
			DrawCropEntrySkinned(b, key, value, new Rectangle(num4, num5, 270, 126));
		}
	}

	private void DrawCropEntrySkinned(SpriteBatch b, string cropName, CropEconomyEntry entry, Rectangle bounds)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		BoothSkin skin = _skin;
		int x = bounds.X;
		int y = bounds.Y;
		skin.DrawPart(b, "price_slip", x - 8, y - 8);
		if (entry.TrendEma > 0.02f)
		{
			skin.DrawPart(b, "notch_up", x - 3, y + 37);
		}
		else if (entry.TrendEma < -0.02f)
		{
			skin.DrawPart(b, "notch_down", x - 3, y + 37);
		}
		Vector2 position = new Vector2((float)(x + 10), (float)(y + 12));
		CropSpriteHelper.DrawCropSpriteWithBorder(b, cropName, position);
		int num = x + 60;
		int num2 = y + 8;
		string localizedObjectDisplayName = QuestTextHelper.GetLocalizedObjectDisplayName(cropName);
		float scale = skin.FitLabel(localizedObjectDisplayName, FontKind.Name19, 170);
		skin.DrawText(b, localizedObjectDisplayName, num, skin.OpticalCapTop(y + 8, 16, localizedObjectDisplayName, FontKind.Name19, scale, y + 8), FontKind.Name19, skin.Ink, shadow: false, 0, scale);
		string text = $"{entry.PriceToday}g";
		Color priceColorSkinned = GetPriceColorSkinned(entry);
		int num3 = num2 + 24;
		skin.DrawText(b, text, num, num3, FontKind.Odds26, priceColorSkinned);
		string trendArrow = GetTrendArrow(entry);
		int num4 = num + 96;
		int num5 = num3 + 4;
		skin.DrawPart(b, GetTrendArrowPart(trendArrow), num4 - 1, num5 - 1, GetTrendColorSkinned(entry));
		DrawPriceBarChartSkinned(b, entry, new Rectangle(x + 10, y + 66, 250, 30));
		string item = BuildPublicMarketCause(cropName, entry);
		Rectangle val = new Rectangle(x + 238, y + 10, 22, 22);
		skin.DrawPart(b, "cause_seal", val.X - 2, val.Y - 2);
		skin.DrawText(b, "?", val.Center.X, skin.OpticalCapTop(val.Y, val.Height, "?", FontKind.Tag12, 1f), FontKind.Tag12, skin.TagLightText, shadow: false, 1);
		_causeHintHotspots.Add((val, item));
	}

	private void DrawPriceBarChartSkinned(SpriteBatch b, CropEconomyEntry entry, Rectangle bounds)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0303: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0393: Unknown result type (might be due to invalid IL or missing references)
		//IL_0398: Unknown result type (might be due to invalid IL or missing references)
		BoothSkin skin = _skin;
		skin.DrawPart(b, "chart_groove", bounds.X, bounds.Y);
		List<int> history = entry.PriceHistory7D.ToList();
		int n = history.Count;
		if (n == 0)
		{
			return;
		}
		int fieldX = bounds.X + 4;
		int fieldW = bounds.Width - 8;
		int fieldY = bounds.Y + 4;
		int fieldH = bounds.Height - 8;
		int max = history.Max();
		int num = history.Min();
		int range = max - num;
		for (int i = 0; i < n; i++)
		{
			int num2 = ((i == 0) ? history[0] : history[i - 1]);
			int num3 = Math.Min(PyAt(num2), PyAt(history[i]));
			int num4 = Math.Max(2, Math.Abs(PyAt(num2) - PyAt(history[i])));
			Color val;
			if (i != 0)
			{
				if (history[i] > num2)
				{
					val = skin.PriceUp;
				}
				else
				{
					val = ((history[i] < num2) ? skin.PriceDown : skin.PriceFlat);
				}
			}
			else
			{
				val = skin.PriceFlat;
			}
			b.Draw(Game1.staminaRect, new Rectangle(Px(i) - 2, num3, 6, num4), val);
		}
		Color val2;
		if (history[n - 1] > history[0])
		{
			val2 = skin.PriceUp;
		}
		else
		{
			val2 = ((history[n - 1] < history[0]) ? skin.PriceDown : skin.PriceFlat);
		}
		for (int j = 0; j < n; j++)
		{
			b.Draw(Game1.staminaRect, new Rectangle(Px(j), Py(j), 2, 2), val2);
		}
		if (n != 1)
		{
			for (int k = 1; k < n; k++)
			{
				int num5 = Px(k - 1);
				int num6 = Py(k - 1);
				int num7 = Px(k);
				int num8 = Py(k);
				int num9 = num5 + (num7 - num5) / 2;
				b.Draw(Game1.staminaRect, new Rectangle(num5, num6, num9 - num5, 2), val2);
				b.Draw(Game1.staminaRect, new Rectangle(num9, Math.Min(num6, num8), 2, Math.Abs(num8 - num6) + 2), val2);
				b.Draw(Game1.staminaRect, new Rectangle(num9, num8, num7 - num9, 2), val2);
			}
			b.Draw(Game1.staminaRect, new Rectangle(Px(0), Py(0), 2, 2), skin.PriceFlat);
			b.Draw(Game1.staminaRect, new Rectangle(Px(n - 1) - 1, Py(n - 1) - 1, 4, 4), val2);
		}
		int Px(int num10)
		{
			return fieldX + (int)MathF.Round((float)(num10 * (fieldW - 1)) / (float)Math.Max(1, n - 1));
		}
		int Py(int index)
		{
			return PyAt(history[index]);
		}
		int PyAt(float price)
		{
			return (range > 0) ? (fieldY + (int)MathF.Round(((float)max - price) / (float)range * (float)(fieldH - 1))) : (fieldY + fieldH / 2);
		}
	}

	private Color GetPriceColorSkinned(CropEconomyEntry entry)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		if (entry.PriceToday > entry.PriceYesterday)
		{
			return _skin.PriceUp;
		}
		if (entry.PriceToday < entry.PriceYesterday)
		{
			return _skin.PriceDown;
		}
		return _skin.PriceFlat;
	}

	private Color GetTrendColorSkinned(CropEconomyEntry entry)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		if (entry.TrendEma > 0.02f)
		{
			return _skin.PriceUp;
		}
		if (entry.TrendEma < -0.02f)
		{
			return _skin.PriceDown;
		}
		return _skin.PriceFlat;
	}

	private void DrawCropsGrid(SpriteBatch b, Rectangle paperRect, int startY)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		List<KeyValuePair<string, CropEconomyEntry>> list = SelectTopBoardEntries();
		int num = paperRect.X + (paperRect.Width - 560) / 2;
		for (int i = 0; i < list.Count; i++)
		{
			int num2 = i % 2;
			int num3 = i / 2;
			int num4 = num + num2 * 290;
			int num5 = startY + num3 * 146;
			string key = list[i].Key;
			CropEconomyEntry value = list[i].Value;
			DrawCropEntry(b, key, value, new Rectangle(num4, num5, 270, 126));
		}
	}

	private void DrawCropEntry(SpriteBatch b, string cropName, CropEconomyEntry entry, Rectangle bounds)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		int x = bounds.X;
		int y = bounds.Y;
		b.Draw(Game1.staminaRect, bounds, new Color(245, 223, 182) * 0.5f);
		b.Draw(Game1.staminaRect, new Rectangle(x, y, bounds.Width, 1), Color.Black * 0.2f);
		Vector2 position = new Vector2((float)(x + 10), (float)(y + 12));
		CropSpriteHelper.DrawCropSpriteWithBorder(b, cropName, position);
		int num = x + 60;
		int num2 = y + 8;
		string localizedObjectDisplayName = QuestTextHelper.GetLocalizedObjectDisplayName(cropName);
		b.DrawString(Game1.smallFont, localizedObjectDisplayName, new Vector2((float)num, (float)num2), new Color(60, 40, 20));
		string text = $"{entry.PriceToday}g";
		Color priceColor = GetPriceColor(entry);
		int num3 = num2 + 24;
		b.DrawString(Game1.dialogueFont, text, new Vector2((float)num, (float)num3), priceColor);
		string trendArrow = GetTrendArrow(entry);
		b.DrawString(Game1.smallFont, trendArrow, new Vector2((float)(num + 100), (float)(num2 + 30)), GetTrendColor(entry));
		int num4 = num;
		int num5 = 100;
		int num6 = 22;
		int num7 = (int)Game1.dialogueFont.MeasureString(text).Y;
		int num8 = num3 + num7 + 6;
		int num9 = bounds.Bottom - num6 - 6;
		if (num8 > num9)
		{
			num8 = num9;
		}
		DrawPriceBarChart(b, entry, new Rectangle(num4, num8, num5, num6));
		string item = BuildPublicMarketCause(cropName, entry);
		Rectangle val = new Rectangle(num4 + num5 + 8, num8, 22, 22);
		b.Draw(Game1.staminaRect, val, CauseIconBackgroundColor);
		b.Draw(Game1.staminaRect, new Rectangle(val.X, val.Y, val.Width, 1), CauseIconBorderColor);
		b.Draw(Game1.staminaRect, new Rectangle(val.X, val.Bottom - 1, val.Width, 1), CauseIconBorderColor);
		b.Draw(Game1.staminaRect, new Rectangle(val.X, val.Y, 1, val.Height), CauseIconBorderColor);
		b.Draw(Game1.staminaRect, new Rectangle(val.Right - 1, val.Y, 1, val.Height), CauseIconBorderColor);
		string text2 = "?";
		Vector2 val2 = Game1.smallFont.MeasureString(text2) * 0.85f;
		b.DrawString(Game1.smallFont, text2, new Vector2((float)val.X + ((float)val.Width - val2.X) / 2f, (float)val.Y + ((float)val.Height - val2.Y) / 2f - 0.5f + 3f), CauseIconMarkerColor, 0f, Vector2.Zero, 0.85f, (SpriteEffects)0, 0f);
		_causeHintHotspots.Add((val, item));
	}

	private void DrawCauseHintTooltip(SpriteBatch b)
	{
		int mouseX = Game1.getMouseX();
		int mouseY = Game1.getMouseY();
		for (int i = 0; i < _causeHintHotspots.Count; i++)
		{
			(Rectangle, string) tuple = _causeHintHotspots[i];
			if (tuple.Item1.Contains(mouseX, mouseY))
			{
				IClickableMenu.drawHoverText(b, tuple.Item2, Game1.smallFont, 0, 0, -1, (string)null, -1, (string[])null, (Item)null, 0, (string)null, -1, -1, -1, 1f, (CraftingRecipe)null, (IList<Item>)null, (Texture2D)null, (Nullable)null, (Nullable)null, (Nullable)null, 1f, -1, -1);
				break;
			}
		}
	}

	private void DrawPriceBarChart(SpriteBatch b, CropEconomyEntry entry, Rectangle bounds)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		if (entry.PriceHistory7D.Count != 0)
		{
			List<int> list = entry.PriceHistory7D.ToList();
			int num = list.Max();
			int num2 = list.Min();
			int num3 = num - num2;
			float num4 = ((float)bounds.Width - 6f) / (float)Math.Max(7, list.Count);
			for (int i = 0; i < list.Count; i++)
			{
				int num5 = list[i];
				float num6 = ((num3 > 0) ? ((float)((num5 - num2) / num3) * (float)bounds.Height) : ((float)bounds.Height / 2f));
				num6 = MathHelper.Clamp(num6, 2f, (float)bounds.Height);
				float num7 = (float)(bounds.X + 3) + (float)i * num4;
				float num8 = (float)(bounds.Y + bounds.Height) - num6;
				Color val;
				if (i != 0)
				{
					if (num5 > list[i - 1])
					{
						val = new Color(80, 160, 80);
					}
					else
					{
						val = (Color)((num5 < list[i - 1]) ? new Color(180, 80, 80) : Color.Gray);
					}
				}
				else
				{
					val = Color.Gray;
				}
				b.Draw(Game1.staminaRect, new Rectangle((int)num7, (int)num8, (int)(num4 - 1f), (int)num6), val);
			}
			b.Draw(Game1.staminaRect, bounds, Color.Black * 0.1f);
		}
	}

	private static Color GetPriceColor(CropEconomyEntry entry)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		if (entry.PriceToday > entry.PriceYesterday)
		{
			return new Color(60, 140, 60);
		}
		if (entry.PriceToday < entry.PriceYesterday)
		{
			return new Color(180, 60, 60);
		}
		return new Color(60, 40, 20);
	}

	private static Color GetTrendColor(CropEconomyEntry entry)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		if (entry.TrendEma > 0.02f)
		{
			return new Color(60, 140, 60);
		}
		if (entry.TrendEma < -0.02f)
		{
			return new Color(180, 60, 60);
		}
		return new Color(100, 80, 70);
	}

	private static string GetTrendArrow(CropEconomyEntry entry)
	{
		if (entry.TrendEma > 0.05f)
		{
			return "^^^";
		}
		if (entry.TrendEma > 0.02f)
		{
			return "^^";
		}
		if (entry.TrendEma > 0f)
		{
			return "^";
		}
		if (entry.TrendEma < -0.05f)
		{
			return "vvv";
		}
		if (entry.TrendEma < -0.02f)
		{
			return "vv";
		}
		if (entry.TrendEma < 0f)
		{
			return "v";
		}
		return "->";
	}

	private static string GetTrendArrowPart(string trendArrow)
	{
		if (1 == 0)
		{
		}
		string result;
		switch (trendArrow)
		{
		case "^^^":
		case "^^":
			result = "arrow_up2";
			break;
		case "^":
			result = "arrow_up";
			break;
		case "vvv":
		case "vv":
			result = "arrow_down2";
			break;
		case "v":
			result = "arrow_down";
			break;
		default:
			result = "arrow_flat";
			break;
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private string BuildPublicMarketCause(string cropName, CropEconomyEntry entry)
	{
		MarketEventEntry marketEventEntry = (from ev in _state.Economy.MarketEvents
			where ev.Crop.Equals(cropName, StringComparison.OrdinalIgnoreCase) && _state.Calendar.Day >= ev.StartDay && _state.Calendar.Day <= ev.EndDay
			orderby Math.Abs(ev.DeltaPct) descending
			select ev).FirstOrDefault();
		if (marketEventEntry != null)
		{
			return DescribeMarketEventCause(marketEventEntry);
		}
		if (entry.PriceToday > entry.PriceYesterday && entry.ScarcityBonus >= 0.03f)
		{
			return I18n.Get("market_board.cause.short_supply", "Cause: short supply raised demand.");
		}
		if (entry.PriceToday < entry.PriceYesterday && entry.SupplyPressureFactor <= 0.95f)
		{
			return I18n.Get("market_board.cause.extra_stock", "Cause: extra stock softened prices.");
		}
		if (entry.TrendEma > 0.03f)
		{
			return I18n.Get("market_board.cause.steady_buying", "Cause: steady local buying.");
		}
		if (entry.TrendEma < -0.03f)
		{
			return I18n.Get("market_board.cause.slower_buying", "Cause: slower buying this week.");
		}
		return I18n.Get("market_board.cause.normal", "Cause: normal market chatter.");
	}

	private static string DescribeMarketEventCause(MarketEventEntry marketEvent)
	{
		string text = (marketEvent.Type ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result;
		if (text == "npc_market_modifier")
		{
			result = ((marketEvent.DeltaPct >= 0f) ? I18n.Get("market_board.cause.event.town_request", "Cause: town request boosted demand.") : I18n.Get("market_board.cause.event.oversupply_rumor", "Cause: oversupply rumor eased prices."));
		}
		else
		{
			result = ((marketEvent.DeltaPct >= 0f) ? I18n.Get("market_board.cause.event.market_up", "Cause: market buzz pushed prices up.") : I18n.Get("market_board.cause.event.market_down", "Cause: market buzz pushed prices down."));
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private List<KeyValuePair<string, CropEconomyEntry>> SelectTopBoardEntries()
	{
		return (from x in (from kv in _state.Economy.Crops
				select new
				{
					Key = kv.Key,
					Value = kv.Value,
					Score = ComputeBoardRelevance(kv.Value),
					TieBreaker = ComputeDailyTieBreaker(kv.Key, _state.Calendar.Day)
				} into x
				orderby x.Score descending, Math.Abs(x.Value.PriceToday - x.Value.PriceYesterday) descending, Math.Abs(x.Value.TrendEma) descending, x.TieBreaker descending
				select x).Take(8)
			select new KeyValuePair<string, CropEconomyEntry>(x.Key, x.Value)).ToList();
	}

	private static float ComputeBoardRelevance(CropEconomyEntry entry)
	{
		int num = Math.Max(1, entry.PriceYesterday);
		float num2 = (float)Math.Abs(entry.PriceToday - entry.PriceYesterday) / (float)num;
		float num3 = Math.Abs(entry.TrendEma);
		float num4 = Math.Abs(entry.DemandFactor - 1f);
		float num5 = Math.Abs(entry.SupplyPressureFactor - 1f);
		float num6 = Math.Abs(entry.ScarcityBonus);
		return num2 * 6f + num3 * 4f + num4 * 2f + num5 * 2f + num6 * 2f;
	}

	private static int ComputeDailyTieBreaker(string value, int day)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return 0;
		}
		uint num = 2166136261u;
		foreach (char c in value)
		{
			num ^= c;
			num *= 16777619;
		}
		num ^= (uint)(day * 16777619);
		num *= 2246822519u;
		return (int)(num & 0x7FFFFFFF);
	}

	static MarketBoardMenu()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
	}
}
