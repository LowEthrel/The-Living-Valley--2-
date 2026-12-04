using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewLivingRPG.Utils;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class Player2DeviceAuthMenu : IClickableMenu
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

	private const int ColumnLeft = 52;

	private const int StepOpenCapTop = 100;

	private const int StepCodeCapTop = 200;

	private const int UrlBarX = 52;

	private const int UrlBarY = 146;

	private const int UrlBarWidth = 616;

	private const int UrlBarHeight = 30;

	private const int UrlBarBleed = 2;

	private const int UrlTextPadLeft = 12;

	private const int UrlTextBudget = 560;

	private const int PillX = 52;

	private const int PillY = 246;

	private const int PillWidth = 616;

	private const int PillHeight = 30;

	private const int PillBleed = 2;

	private const int PillTextBudget = 556;

	private const int SpinnerSize = 10;

	private const int SpinnerBleed = 2;

	private const int SpinnerInsetRight = 8;

	private const int SpinnerFrameCount = 4;

	private const int SpinnerTickMs = 200;

	private const int MicroCopyCapTop = 298;

	private const int ButtonY = 364;

	private const int ButtonRowStartX = 65;

	private const int ButtonWidth = 186;

	private const int ButtonHeight = 40;

	private const int ButtonGap = 16;

	private const int ButtonBleed = 4;

	private const int ButtonLabelPad = 6;

	private readonly BoothSkin? _skin;

	private readonly Func<string> _getVerificationUrl;

	private readonly Func<string> _getUserCode;

	private readonly Func<string> _getStatus;

	private readonly Action _onOpenBrowser;

	private readonly Action _onCopyCode;

	private readonly Action _onCancel;

	private Rectangle _closeButton;

	private Rectangle _openBrowserButton;

	private Rectangle _copyCodeButton;

	private Rectangle _cancelButton;

	public Player2DeviceAuthMenu(Func<string> getVerificationUrl, Func<string> getUserCode, Func<string> getStatus, Action onOpenBrowser, Action onCopyCode, Action onCancel, BoothSkin? skin)
		: base(Game1.uiViewport.Width / 2 - 360, Game1.uiViewport.Height / 2 - 220, 720, 440, true)
	{
		_getVerificationUrl = getVerificationUrl;
		_getUserCode = getUserCode;
		_getStatus = getStatus;
		_onOpenBrowser = onOpenBrowser;
		_onCopyCode = onCopyCode;
		_onCancel = onCancel;
		_skin = skin;
		RebuildHitRects();
	}

	public void Relayout()
	{
		int num = (int)Math.Ceiling((float)Game1.viewport.Width * Game1.options.zoomLevel / Game1.options.uiScale);
		int num2 = (int)Math.Ceiling((float)Game1.viewport.Height * Game1.options.zoomLevel / Game1.options.uiScale);
		base.xPositionOnScreen = num / 2 - 360;
		base.yPositionOnScreen = num2 / 2 - 220;
		RebuildHitRects();
	}

	private void RebuildHitRects()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		_closeButton = new Rectangle(base.xPositionOnScreen + 665, base.yPositionOnScreen + 27, 28, 28);
		int num = 590;
		int num2 = base.xPositionOnScreen + 65;
		_openBrowserButton = new Rectangle(num2, base.yPositionOnScreen + 364, 186, 40);
		_copyCodeButton = new Rectangle(_openBrowserButton.Right + 16, base.yPositionOnScreen + 364, 186, 40);
		_cancelButton = new Rectangle(_copyCodeButton.Right + 16, base.yPositionOnScreen + 364, 186, 40);
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		Relayout();
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		((IClickableMenu)this).receiveLeftClick(x, y, playSound);
		if (_closeButton.Contains(x, y) || _cancelButton.Contains(x, y))
		{
			_onCancel();
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("bigDeSelect", (int?)null);
		}
		else if (_openBrowserButton.Contains(x, y))
		{
			_onOpenBrowser();
			Game1.playSound("smallSelect", (int?)null);
		}
		else if (_copyCodeButton.Contains(x, y))
		{
			_onCopyCode();
			Game1.playSound("smallSelect", (int?)null);
		}
	}

	public override void receiveKeyPress(Keys key)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Invalid comparison between Unknown and I4
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		if ((int)key == 27)
		{
			_onCancel();
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("bigDeSelect", (int?)null);
		}
		else
		{
			((IClickableMenu)this).receiveKeyPress(key);
		}
	}

	public override void draw(SpriteBatch b)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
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
		DrawTitle(b);
		DrawSteps(b);
		DrawActionButtons(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawTitle(SpriteBatch b)
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("player2_auth.title", "Local Insight Sign-In");
		float scale = _skin.FitTitle(text, 592);
		_skin.DrawText(b, text, base.xPositionOnScreen + 360, base.yPositionOnScreen + 25, FontKind.Title, _skin.TitleInk, shadow: false, 1, scale);
	}

	private void DrawSteps(SpriteBatch b)
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawPart(b, "subcard", base.xPositionOnScreen + 36 - 4, base.yPositionOnScreen + 80 - 4);
		_skin.DrawText(b, "1. " + I18n.Get("player2_auth.instructions.open_browser", "Open this page in your browser:"), base.xPositionOnScreen + 52, base.yPositionOnScreen + 100, FontKind.Name19, _skin.Ink);
		DrawUrlBar(b);
		string text = _getUserCode();
		_skin.DrawText(b, "2. " + I18n.Get("player2_auth.instructions.enter_code", "Enter code: " + text, new
		{
			code = text
		}), base.xPositionOnScreen + 52, base.yPositionOnScreen + 200, FontKind.Name19, _skin.Ink);
		DrawPill(b);
		_skin.DrawText(b, I18n.Get("player2_auth.hint.closes_on_sign_in", "This dialog closes once you sign in."), base.xPositionOnScreen + 52, base.yPositionOnScreen + 298, FontKind.Body13, _skin.Ink);
	}

	private void DrawUrlBar(SpriteBatch b)
	{
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawPart(b, "urlbar", base.xPositionOnScreen + 52 - 2, base.yPositionOnScreen + 146 - 2);
		string text = _getVerificationUrl();
		if (text.Length != 0)
		{
			float item = FitOneLine(text, FontKind.Name19, 560).Scale;
			_skin.DrawText(b, text, base.xPositionOnScreen + 52 + 12, _skin.OpticalCapTop(base.yPositionOnScreen + 146, 30, text, FontKind.Name19, item), FontKind.Name19, _skin.Ink, shadow: false, 0, item);
		}
	}

	private void DrawPill(SpriteBatch b)
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawPart(b, "pill", base.xPositionOnScreen + 52 - 2, base.yPositionOnScreen + 246 - 2);
		string text = _getStatus();
		if (text.Length > 0)
		{
			float item = FitOneLine(text, FontKind.Name19, 556).Scale;
			_skin.DrawText(b, text, base.xPositionOnScreen + 52 + 308, _skin.OpticalCapTop(base.yPositionOnScreen + 246, 30, text, FontKind.Name19, item), FontKind.Name19, _skin.PlaceOnLabel, shadow: false, 1, item);
		}
		int num = Game1.ticks / 200 % 4;
		_skin.DrawPartRegion(b, "spinner", new Rectangle(2 + num * 10, 2, 10, 10), base.xPositionOnScreen + 52 + 616 - 8 - 10, base.yPositionOnScreen + 246 + 10);
	}

	private void DrawActionButtons(SpriteBatch b)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		DrawActionButton(b, _openBrowserButton, "btn_primary", I18n.Get("player2_auth.button.open_browser", "Open Browser"), _skin.PlaceOnLabel);
		DrawActionButton(b, _copyCodeButton, "btn_secondary", I18n.Get("player2_auth.button.copy_code", "Copy Code"), _skin.Ink);
		DrawActionButton(b, _cancelButton, "btn_cancel", I18n.Get("player2_auth.button.cancel", "Cancel"), _skin.PlaceOffLabel);
	}

	private void DrawActionButton(SpriteBatch b, Rectangle rect, string partName, string label, Color labelColor)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		string text = label.ToUpperInvariant();
		int maxWidth = 174;
		float scale = _skin.FitLabel(text, FontKind.Name19, maxWidth);
		int x = rect.X + 93;
		_skin.DrawPart(b, partName, rect.X - 4, rect.Y - 4);
		_skin.DrawText(b, text, x, _skin.OpticalCapTop(rect.Y, rect.Height, text, FontKind.Name19, scale), FontKind.Name19, labelColor, shadow: false, 1, scale);
	}

	private (string Line, float Scale) FitOneLine(string text, FontKind kind, int maxWidth)
	{
		float[] deepFitScales = BoothSkin.DeepFitScales;
		float[] array = deepFitScales;
		foreach (float num in array)
		{
			if (_skin.MeasureText(text, kind, num) <= maxWidth)
			{
				return (Line: text, Scale: num);
			}
		}
		return (Line: text, Scale: deepFitScales[^1]);
	}
}
