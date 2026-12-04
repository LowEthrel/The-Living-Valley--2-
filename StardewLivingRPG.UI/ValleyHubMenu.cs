using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewLivingRPG.Utils;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class ValleyHubMenu : IClickableMenu
{
	private const int BoardWidth = 720;

	private const int BoardHeight = 440;

	private const int CloseX = 665;

	private const int CloseY = 27;

	private const int CloseSize = 28;

	private const int TitleCapTopY = 25;

	private const int TitleMaxWidth = 592;

	private const int SubCardX = 36;

	private const int SubCardY = 80;

	private const int SubCardBleed = 4;

	private const int Columns = 3;

	private const int MaxRows = 2;

	private const int TileStartX = 65;

	private const int TileStartY = 92;

	private const int TileWidth = 186;

	private const int TileHeight = 116;

	private const int TileGapX = 16;

	private const int TileGapY = 6;

	private const int IconPixelSize = 4;

	private const int NewsDotPixelSize = 2;

	private const int FaceOffsetY = 72;

	private const int FaceHeight = 40;

	private const int FaceBleed = 4;

	private const int FaceLabelPad = 6;

	private const int ActionRowY = 364;

	private const int ButtonWidth = 186;

	private const int ButtonHeight = 40;

	private readonly BoothSkin? _skin;

	private readonly IReadOnlyList<ValleyHubTile> _tiles;

	private readonly Rectangle[] _tileRects;

	private Rectangle _closeButton;

	private Rectangle _closeFace;

	public ValleyHubMenu(IReadOnlyList<ValleyHubTile> tiles, BoothSkin? skin)
		: base(Game1.uiViewport.Width / 2 - 360, Game1.uiViewport.Height / 2 - 220, 720, 440, true)
	{
		_tiles = tiles;
		_skin = skin;
		_tileRects = new Rectangle[tiles.Count];
		RebuildLayout();
	}

	private void RebuildLayout()
	{
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Expected Obj, but got Unknown
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Expected Obj, but got Unknown
		int num = (_tiles.Count + 3 - 1) / 3;
		int num2 = Math.Max(0, 2 - num) * 122 / 2;
		for (int i = 0; i < _tiles.Count; i++)
		{
			int num3 = i % 3;
			int num4 = i / 3;
			int num5 = Math.Min(3, _tiles.Count - num4 * 3);
			int num6 = (3 - num5) * 202 / 2;
			_tileRects[i] = new Rectangle(base.xPositionOnScreen + 65 + num6 + num3 * 202, base.yPositionOnScreen + 92 + num2 + num4 * 122, 186, 116);
		}
		_closeButton = new Rectangle(base.xPositionOnScreen + 665, base.yPositionOnScreen + 27, 28, 28);
		_closeFace = new Rectangle(base.xPositionOnScreen + 360 - 93, base.yPositionOnScreen + 364, 186, 40);
		List<ClickableComponent> list = new List<ClickableComponent>();
		for (int j = 0; j < _tileRects.Length; j++)
		{
			list.Add(new ClickableComponent(_tileRects[j], $"tile{j}")
			{
				myID = 1000 + j
			});
		}
		list.Add(new ClickableComponent(_closeFace, "close")
		{
			myID = 1999
		});
		MenuNavigation.LinkByPosition(list);
		base.allClickableComponents = list;
		if (Game1.options.SnappyMenus)
		{
			((IClickableMenu)this).snapToDefaultClickableComponent();
		}
	}

	public override void snapToDefaultClickableComponent()
	{
		base.currentlySnappedComponent = ((IClickableMenu)this).getComponentWithID(1000);
		((IClickableMenu)this).snapCursorToCurrentSnappedComponent();
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		int num = (int)Math.Ceiling((float)Game1.viewport.Width * Game1.options.zoomLevel / Game1.options.uiScale);
		int num2 = (int)Math.Ceiling((float)Game1.viewport.Height * Game1.options.zoomLevel / Game1.options.uiScale);
		base.xPositionOnScreen = num / 2 - 360;
		base.yPositionOnScreen = num2 / 2 - 220;
		RebuildLayout();
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		if (_closeButton.Contains(x, y) || _closeFace.Contains(x, y))
		{
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("bigDeSelect", (int?)null);
			return;
		}
		for (int i = 0; i < _tileRects.Length; i++)
		{
			if (_tileRects[i].Contains(x, y))
			{
				((IClickableMenu)this).exitThisMenuNoSound();
				Game1.playSound("smallSelect", (int?)null);
				_tiles[i].Open();
				return;
			}
		}
		Rectangle val = new Rectangle(base.xPositionOnScreen, base.yPositionOnScreen, 720, 440);
		if (!val.Contains(x, y))
		{
			((IClickableMenu)this).exitThisMenuNoSound();
		}
	}

	public override void draw(SpriteBatch b)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		if (_skin == null)
		{
			((IClickableMenu)this).drawMouse(b, false, -1);
			return;
		}
		Texture2D fadeToBlackRect = Game1.fadeToBlackRect;
		Viewport viewport = Game1.graphics.GraphicsDevice.Viewport;
		b.Draw(fadeToBlackRect, viewport.Bounds, Color.Black * 0.5f);
		_skin.DrawPart(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7);
		_skin.DrawPart(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen);
		string text = I18n.Get("hub.title", "Living Valley");
		_skin.DrawText(b, text, base.xPositionOnScreen + 360, base.yPositionOnScreen + 25, FontKind.Title, _skin.TitleInk, shadow: false, 1, _skin.FitTitle(text, 592));
		_skin.DrawPart(b, "subcard", base.xPositionOnScreen + 36 - 4, base.yPositionOnScreen + 80 - 4);
		Point val = new Point(Game1.getMouseX(), Game1.getMouseY());
		for (int i = 0; i < _tiles.Count; i++)
		{
			DrawTile(b, _tiles[i], _tileRects[i], _tileRects[i].Contains(val));
		}
		DrawFace(b, _closeFace, "btn_cancel", I18n.Get("hub.button.close", "Close"), _skin.PlaceOffLabel);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawTile(SpriteBatch b, ValleyHubTile tile, Rectangle rect, bool hovered)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		int num = tile.Icon.Size * 4;
		int num2 = rect.X + (rect.Width - num) / 2;
		int num3 = rect.Y + 2 - (hovered ? 2 : 0);
		tile.Icon.Draw(b, num2, num3, 4);
		if (tile.HasNews())
		{
			PixelIcons.NewsDot.Draw(b, num2 + num - 8, num3 - 4, 2);
		}
		string text = tile.Hotkey();
		if (!string.IsNullOrWhiteSpace(text))
		{
			_skin.DrawText(b, text, rect.Right - 8, rect.Y + 4, FontKind.Body13, _skin.MutedBrown, shadow: false, 2);
		}
		Rectangle rect2 = new Rectangle(rect.X, rect.Y + 72, rect.Width, 40);
		DrawFace(b, rect2, hovered ? "btn_primary" : "btn_secondary", I18n.Get(tile.NameKey, tile.NameFallback), hovered ? _skin.PlaceOnLabel : _skin.Ink);
	}

	private void DrawFace(SpriteBatch b, Rectangle rect, string partName, string label, Color labelColor)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		string text = label.ToUpperInvariant();
		FontKind kind = _skin.ButtonFaceKind(text);
		float scale = _skin.FitLabel(text, kind, rect.Width - 12);
		_skin.DrawPart(b, partName, rect.X - 4, rect.Y - 4);
		_skin.DrawText(b, text, rect.X + rect.Width / 2, _skin.OpticalCapTop(rect.Y, rect.Height, text, kind, scale), kind, labelColor, shadow: false, 1, scale);
	}
}
