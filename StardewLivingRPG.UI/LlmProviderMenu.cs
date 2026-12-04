using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewLivingRPG.Utils;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class LlmProviderMenu : IClickableMenu
{
	public const string ProviderPlayer2 = "player2";

	public const string ProviderOpenRouter = "openrouter";

	public const string ProviderLocal = "local";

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

	private const int TabRowY = 96;

	private const int ActionRowY = 364;

	private const int ButtonRowStartX = 65;

	private const int ButtonWidth = 186;

	private const int ButtonHeight = 40;

	private const int ButtonGap = 16;

	private const int ButtonBleed = 4;

	private const int ButtonLabelPad = 6;

	private const int FirstLabelCapTop = 150;

	private const int FirstFieldY = 170;

	private const int SecondLabelCapTop = 210;

	private const int SecondFieldY = 230;

	private const int FieldWidth = 616;

	private const int FieldHeight = 30;

	private const int FieldBleed = 2;

	private const int FieldTextPadLeft = 12;

	private const int FieldTextBudget = 588;

	private const int MaskedKeyVisibleChars = 4;

	private const int PillY = 276;

	private const int PillWidth = 616;

	private const int PillHeight = 30;

	private const int PillBleed = 2;

	private const int PillTextBudget = 556;

	private const int SpinnerSize = 10;

	private const int SpinnerBleed = 2;

	private const int SpinnerInsetRight = 8;

	private const int SpinnerFrameCount = 4;

	private const int SpinnerTickMs = 200;

	private static readonly string[] TabProviders = new string[3] { "player2", "openrouter", "local" };

	private readonly BoothSkin? _skin;

	private readonly Func<LlmProviderDraft, Task<LlmProviderTestResult>> _onTest;

	private readonly Action<LlmProviderDraft> _onSave;

	private readonly Action<LlmProviderDraft>? _onConnectPlayer2;

	private readonly string _activeProviderStatus;

	private readonly TextBox _openRouterKeyBox = CreateTextBox();

	private readonly TextBox _openRouterModelBox = CreateTextBox();

	private readonly TextBox _localUrlBox = CreateTextBox();

	private readonly TextBox _localModelBox = CreateTextBox();

	private string _provider;

	private string _status;

	private bool _busy;

	private bool _saveAfterTest;

	private LlmProviderTestResult? _completedTest;

	private readonly object _completedTestLock = new object();

	private Rectangle _closeButton;

	private readonly Rectangle[] _tabs = new Rectangle[3];

	private Rectangle _firstField;

	private Rectangle _secondField;

	private Rectangle _testButton;

	private Rectangle _saveButton;

	private Rectangle _cancelButton;

	public LlmProviderMenu(LlmProviderDraft current, string activeProviderStatus, Func<LlmProviderDraft, Task<LlmProviderTestResult>> onTest, Action<LlmProviderDraft> onSave, BoothSkin? skin, Action<LlmProviderDraft>? onConnectPlayer2 = null)
		: base(Game1.uiViewport.Width / 2 - 360, Game1.uiViewport.Height / 2 - 220, 720, 440, true)
	{
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Expected Obj, but got Unknown
		_skin = skin;
		_onTest = onTest;
		_onSave = onSave;
		_onConnectPlayer2 = onConnectPlayer2;
		_activeProviderStatus = activeProviderStatus;
		_provider = current.Provider;
		_status = activeProviderStatus;
		_openRouterKeyBox.Text = current.OpenRouterApiKey;
		_openRouterModelBox.Text = current.OpenRouterModel;
		_localUrlBox.Text = current.LocalBaseUrl;
		_localModelBox.Text = current.LocalModel;
		TextBox[] array = new TextBox[4] { _openRouterKeyBox, _openRouterModelBox, _localUrlBox, _localModelBox };
		foreach (TextBox val in array)
		{
			val.OnEnterPressed += (TextBox _) =>
			{
				SetFocus(null);
			};
		}
		RebuildHitRects();
	}

	private static TextBox CreateTextBox()
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected Obj, but got Unknown
		return new TextBox((Texture2D)null, (Texture2D)null, Game1.smallFont, Color.Black)
		{
			limitWidth = false
		};
	}

	private void RebuildHitRects()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		_closeButton = new Rectangle(base.xPositionOnScreen + 665, base.yPositionOnScreen + 27, 28, 28);
		for (int i = 0; i < _tabs.Length; i++)
		{
			_tabs[i] = ButtonSlot(i, 96);
		}
		_firstField = new Rectangle(base.xPositionOnScreen + 52, base.yPositionOnScreen + 170, 616, 30);
		_secondField = new Rectangle(base.xPositionOnScreen + 52, base.yPositionOnScreen + 230, 616, 30);
		_testButton = ButtonSlot(0, 364);
		_saveButton = ButtonSlot(1, 364);
		_cancelButton = ButtonSlot(2, 364);
	}

	private Rectangle ButtonSlot(int index, int y)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(base.xPositionOnScreen + 65 + index * 202, base.yPositionOnScreen + y, 186, 40);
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
		RebuildHitRects();
	}

	private (TextBox? First, TextBox? Second) FieldsForProvider()
	{
		string provider = _provider;
		if (1 == 0)
		{
		}
		(TextBox, TextBox) result;
		if (provider == "openrouter")
		{
			result = (_openRouterKeyBox, _openRouterModelBox);
		}
		else
		{
			result = ((!(provider == "local")) ? (null, null) : (_localUrlBox, _localModelBox));
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private TextBox? FocusedBox()
	{
		TextBox[] array = new TextBox[4] { _openRouterKeyBox, _openRouterModelBox, _localUrlBox, _localModelBox };
		foreach (TextBox val in array)
		{
			if (val.Selected)
			{
				return val;
			}
		}
		return null;
	}

	private void SetFocus(TextBox? target)
	{
		TextBox[] array = new TextBox[4] { _openRouterKeyBox, _openRouterModelBox, _localUrlBox, _localModelBox };
		foreach (TextBox val in array)
		{
			if (val != target)
			{
				val.Selected = false;
			}
		}
		if (target != null)
		{
			target.Selected = true;
		}
	}

	private LlmProviderDraft BuildDraft()
	{
		return new LlmProviderDraft
		{
			Provider = _provider,
			OpenRouterApiKey = _openRouterKeyBox.Text.Trim(),
			OpenRouterModel = _openRouterModelBox.Text.Trim(),
			LocalBaseUrl = _localUrlBox.Text.Trim(),
			LocalModel = _localModelBox.Text.Trim()
		};
	}

	public override void update(GameTime time)
	{
		((IClickableMenu)this).update(time);
		LlmProviderTestResult completedTest;
		lock (_completedTestLock)
		{
			completedTest = _completedTest;
			_completedTest = null;
		}
		if ((object)completedTest != null)
		{
			_busy = false;
			_status = completedTest.Message;
			if (!string.IsNullOrWhiteSpace(completedTest.DetectedModel) && _provider == "local")
			{
				_localModelBox.Text = completedTest.DetectedModel;
			}
			if (_saveAfterTest && completedTest.Success)
			{
				SaveAndClose();
			}
			_saveAfterTest = false;
		}
	}

	private void StartTest(bool saveAfter)
	{
		if (_busy)
		{
			return;
		}
		SetFocus(null);
		_busy = true;
		_saveAfterTest = saveAfter;
		_status = I18n.Get("llm_provider.status.testing", "Checking connection...");
		LlmProviderDraft draft = BuildDraft();
		Task.Run(async () =>
		{
			LlmProviderTestResult result;
			try
			{
				result = await _onTest(draft);
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				result = new LlmProviderTestResult(Success: false, ex2.Message);
			}
			lock (_completedTestLock)
			{
				_completedTest = result;
			}
		});
	}

	private void SaveAndClose()
	{
		_onSave(BuildDraft());
		((IClickableMenu)this).exitThisMenuNoSound();
		Game1.playSound("newArtifact", (int?)null);
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		if (_closeButton.Contains(x, y) || _cancelButton.Contains(x, y))
		{
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("bigDeSelect", (int?)null);
			return;
		}
		for (int i = 0; i < _tabs.Length; i++)
		{
			if (_tabs[i].Contains(x, y) && !_busy)
			{
				if (_provider != TabProviders[i])
				{
					_provider = TabProviders[i];
					_status = _activeProviderStatus;
					SetFocus(null);
					Game1.playSound("smallSelect", (int?)null);
				}
				return;
			}
		}
		var (val, val2) = FieldsForProvider();
		if (val != null && _firstField.Contains(x, y))
		{
			SetFocus(val);
			return;
		}
		if (val2 != null && _secondField.Contains(x, y))
		{
			SetFocus(val2);
			return;
		}
		SetFocus(null);
		if (_testButton.Contains(x, y) && _provider != "player2")
		{
			StartTest(saveAfter: false);
			Game1.playSound("smallSelect", (int?)null);
		}
		else if (_testButton.Contains(x, y) && _provider == "player2" && _onConnectPlayer2 != null && !_busy)
		{
			LlmProviderDraft obj = BuildDraft();
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("newArtifact", (int?)null);
			_onConnectPlayer2(obj);
		}
		else if (_saveButton.Contains(x, y) && !_busy)
		{
			if (_provider == "player2")
			{
				SaveAndClose();
			}
			else
			{
				StartTest(saveAfter: true);
			}
		}
	}

	public override void receiveKeyPress(Keys key)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Invalid comparison between Unknown and I4
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		if ((int)key == 27)
		{
			if (FocusedBox() != null)
			{
				SetFocus(null);
				return;
			}
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("bigDeSelect", (int?)null);
		}
		else if (FocusedBox() == null)
		{
			((IClickableMenu)this).receiveKeyPress(key);
		}
	}

	protected override void cleanupBeforeExit()
	{
		SetFocus(null);
		((IClickableMenu)this).cleanupBeforeExit();
	}

	public override void draw(SpriteBatch b)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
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
		string text = I18n.Get("llm_provider.title", "AI Provider");
		_skin.DrawText(b, text, base.xPositionOnScreen + 360, base.yPositionOnScreen + 25, FontKind.Title, _skin.TitleInk, shadow: false, 1, _skin.FitTitle(text, 592));
		_skin.DrawPart(b, "subcard", base.xPositionOnScreen + 36 - 4, base.yPositionOnScreen + 80 - 4);
		DrawTabs(b);
		DrawProviderBody(b);
		DrawPill(b);
		if (_provider != "player2")
		{
			DrawFace(b, _testButton, "btn_secondary", I18n.Get("llm_provider.button.test", "Test"), _skin.Ink);
		}
		else if (_onConnectPlayer2 != null)
		{
			DrawFace(b, _testButton, "btn_secondary", I18n.Get("llm_provider.button.connect", "Connect"), _skin.Ink);
		}
		DrawFace(b, _saveButton, "btn_primary", I18n.Get("llm_provider.button.save", "Save & Use"), _skin.PlaceOnLabel);
		DrawFace(b, _cancelButton, "btn_cancel", I18n.Get("llm_provider.button.close", "Close"), _skin.PlaceOffLabel);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawTabs(SpriteBatch b)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < _tabs.Length; i++)
		{
			bool flag = _provider == TabProviders[i];
			string text = TabProviders[i];
			if (1 == 0)
			{
			}
			string text2;
			if (text == "openrouter")
			{
				text2 = I18n.Get("llm_provider.name.openrouter", "OpenRouter");
			}
			else
			{
				text2 = ((!(text == "local")) ? I18n.Get("llm_provider.name.player2", "Player2") : I18n.Get("llm_provider.name.local", "Local LLM"));
			}
			if (1 == 0)
			{
			}
			string label = text2;
			DrawFace(b, _tabs[i], flag ? "btn_primary" : "btn_secondary", label, flag ? _skin.PlaceOnLabel : _skin.Ink);
		}
	}

	private void DrawProviderBody(SpriteBatch b)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		int x = base.xPositionOnScreen + 52;
		string provider = _provider;
		string text = provider;
		if (!(text == "openrouter"))
		{
			if (text == "local")
			{
				DrawFieldLabel(b, I18n.Get("llm_provider.local.url_label", "Server address (LM Studio or Ollama on this PC)"), 150);
				DrawField(b, _firstField, _localUrlBox, mask: false, "http://127.0.0.1:1234/v1");
				DrawFieldLabel(b, I18n.Get("llm_provider.local.model_label", "Model (TEST fills this in)"), 210);
				DrawField(b, _secondField, _localModelBox, mask: false, string.Empty);
			}
			else
			{
				string text2 = I18n.Get("llm_provider.player2.line1", "Sign in once with your browser. No key needed.");
				string text3 = I18n.Get("llm_provider.player2.line2", "Default. To use the Player2 app instead: Settings > Player2 Connection.");
				_skin.DrawText(b, text2, x, base.yPositionOnScreen + 150 + 10, FontKind.Name19, _skin.Ink, shadow: false, 0, _skin.FitLabel(text2, FontKind.Name19, 616, 0.6875f));
				DrawWrappedLine(b, text3, x, base.yPositionOnScreen + 210 + 10);
			}
		}
		else
		{
			DrawFieldLabel(b, I18n.Get("llm_provider.openrouter.key_label", "API key (create one at openrouter.ai/keys)"), 150);
			DrawField(b, _firstField, _openRouterKeyBox, mask: true, "sk-or-v1-...");
			DrawFieldLabel(b, I18n.Get("llm_provider.openrouter.model_label", "Model"), 210);
			DrawField(b, _secondField, _openRouterModelBox, mask: false, "openrouter/free");
		}
	}

	private void DrawWrappedLine(SpriteBatch b, string text, int x, int y)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		string[] array = _skin.Wrap(text, FontKind.Body13, 616);
		if (array.Length > 2)
		{
			_skin.DrawText(b, text, x, y, FontKind.Body13, _skin.Ink, shadow: false, 0, _skin.FitLabel(text, FontKind.Body13, 616, 0.6875f));
			return;
		}
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			_skin.DrawText(b, text2, x, y, FontKind.Body13, _skin.Ink);
			y += _skin.LineAdvance(20, text2, FontKind.Body13, 1f);
		}
	}

	private void DrawFieldLabel(SpriteBatch b, string label, int capTop)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawText(b, label, base.xPositionOnScreen + 52, base.yPositionOnScreen + capTop, FontKind.Body13, _skin.Ink, shadow: false, 0, _skin.FitLabel(label, FontKind.Body13, 616, 0.6875f));
	}

	private void DrawField(SpriteBatch b, Rectangle field, TextBox box, bool mask, string placeholder)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawPart(b, "urlbar", field.X - 2, field.Y - 2);
		string text = box.Text ?? string.Empty;
		string text2 = (mask ? MaskSecret(text) : text);
		Color val = _skin.Ink;
		if (text2.Length == 0 && !box.Selected)
		{
			text2 = placeholder;
			val = _skin.MutedBrown;
		}
		while (text2.Length > 0 && _skin.MeasureText(text2, FontKind.Name19) > 588)
		{
			string text3 = text2;
			text2 = text3.Substring(1, text3.Length - 1);
		}
		int num = field.X + 12;
		if (text2.Length > 0)
		{
			_skin.DrawText(b, text2, num, _skin.OpticalCapTop(field.Y, 30, text2, FontKind.Name19, 1f), FontKind.Name19, val);
		}
		if (box.Selected && Game1.ticks / 30 % 2 == 0)
		{
			int num2 = num + ((!(val == _skin.MutedBrown)) ? _skin.MeasureText(text2, FontKind.Name19) : 0) + 2;
			b.Draw(Game1.staminaRect, new Rectangle(num2, field.Y + 6, 2, 18), _skin.Ink);
		}
	}

	private static string MaskSecret(string secret)
	{
		if (secret.Length <= 4)
		{
			return new string('*', secret.Length);
		}
		string text = new string('*', Math.Min(12, secret.Length - 4));
		int length = secret.Length;
		int num = length - 4;
		return text + secret.Substring(num, length - num);
	}

	private void DrawPill(SpriteBatch b)
	{
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawPart(b, "pill", base.xPositionOnScreen + 52 - 2, base.yPositionOnScreen + 276 - 2);
		if (_status.Length > 0)
		{
			float scale = BoothSkin.DeepFitScales[^1];
			float[] deepFitScales = BoothSkin.DeepFitScales;
			foreach (float num in deepFitScales)
			{
				if (_skin.MeasureText(_status, FontKind.Name19, num) <= 556)
				{
					scale = num;
					break;
				}
			}
			_skin.DrawText(b, _status, base.xPositionOnScreen + 52 + 308, _skin.OpticalCapTop(base.yPositionOnScreen + 276, 30, _status, FontKind.Name19, scale), FontKind.Name19, _skin.PlaceOnLabel, shadow: false, 1, scale);
		}
		if (_busy)
		{
			int num2 = Game1.ticks / 200 % 4;
			_skin.DrawPartRegion(b, "spinner", new Rectangle(2 + num2 * 10, 2, 10, 10), base.xPositionOnScreen + 52 + 616 - 8 - 10, base.yPositionOnScreen + 276 + 10);
		}
	}

	private void DrawFace(SpriteBatch b, Rectangle rect, string partName, string label, Color labelColor)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		string text = label.ToUpperInvariant();
		FontKind kind = _skin.ButtonFaceKind(text);
		float scale = _skin.FitLabel(text, kind, 174);
		_skin.DrawPart(b, partName, rect.X - 4, rect.Y - 4);
		_skin.DrawText(b, text, rect.X + 93, _skin.OpticalCapTop(rect.Y, rect.Height, text, kind, scale), kind, labelColor, shadow: false, 1, scale);
	}
}
