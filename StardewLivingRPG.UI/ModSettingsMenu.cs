using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewLivingRPG.Config;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class ModSettingsMenu : IClickableMenu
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

	private const int TabX = 52;

	private const int TabY = 92;

	private const int TabGap = 8;

	private const int ButtonWidth = 186;

	private const int ButtonHeight = 40;

	private const int ButtonBleed = 4;

	private const int ButtonLabelPad = 6;

	private const int PanelX = 254;

	private const int PanelWidth = 414;

	private const int RowsY = 92;

	private const int RowHeight = 50;

	private const int ControlRightInset = 8;

	private const int LabelPadLeft = 8;

	private const int HelpCapTop = 298;

	private const int HelpMaxLines = 2;

	private const int RowsPerPage = 4;

	private const int PagedRowsPerPage = 3;

	private const int CheckboxSize = 40;

	private const int GlyphPixelSize = 3;

	private const int ArrowWidth = 48;

	private const int ArrowHeight = 44;

	private const int ValueWidth = 116;

	private const int FieldWidth = 200;

	private const int FieldHeight = 36;

	private const int SmallButtonWidth = 150;

	private const int ActionRowY = 364;

	private const int BakedSectionCount = 5;

	private const int FrameSplitY = 200;

	private const int SubCardSplitY = 131;

	private const int ButtonRowStartX = 65;

	private const int ButtonGap = 16;

	private const int TabIdBase = 100;

	private const int RowIdBase = 200;

	private const int PageRowId = 250;

	private const int ResetId = 300;

	private const int SaveId = 301;

	private const int CancelId = 302;

	private readonly BoothSkin? _skin;

	private readonly ModConfig _draft;

	private readonly Func<ModConfig> _createDefaults;

	private readonly Action<ModConfig> _onSave;

	private readonly List<(string Key, string Fallback, List<SettingOption> Options)> _sections;

	private readonly Dictionary<string, TextBox> _textBoxes = new Dictionary<string, TextBox>(StringComparer.Ordinal);

	private int _sectionIndex;

	private int _pageIndex;

	private int _selectedRow = -1;

	private bool _dirty;

	private bool _closeArmed;

	private SettingOption? _capturingKey;

	private string _status = string.Empty;

	private Rectangle _closeButton;

	private Rectangle[] _tabRects = Array.Empty<Rectangle>();

	private Rectangle _resetButton;

	private Rectangle _saveButton;

	private Rectangle _cancelButton;

	private List<SettingOption> SectionOptions => (_sections.Count == 0) ? new List<SettingOption>() : _sections[_sectionIndex].Options;

	private bool IsPaged => SectionOptions.Count > 4;

	private int PageCount => (!IsPaged) ? 1 : ((SectionOptions.Count + 3 - 1) / 3);

	private List<SettingOption> CurrentOptions => IsPaged ? SectionOptions.Skip(_pageIndex * 3).Take(3).ToList() : SectionOptions;

	private Rectangle PageRowRect
	{
		get
		{
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			return RowRect(3);
		}
	}

	private int ExtraHeight => base.height - 440;

	public ModSettingsMenu(IReadOnlyList<SettingOption> options, ModConfig draft, Func<ModConfig> createDefaults, Action<ModConfig> onSave, BoothSkin? skin)
		: base(Game1.uiViewport.Width / 2 - 360, Game1.uiViewport.Height / 2 - (440 + ExtraHeightFor(options)) / 2, 720, 440 + ExtraHeightFor(options), true)
	{
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Expected Obj, but got Unknown
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Expected Obj, but got Unknown
		_draft = draft;
		_createDefaults = createDefaults;
		_onSave = onSave;
		_skin = skin;
		_sections = (from option in options
			where option.ShowInSettingsMenu
			group option by option.SectionKey into @group
			select (Key: @group.Key, SectionFallback: @group.First().SectionFallback, @group.ToList())).ToList();
		foreach (SettingOption item in options.Where((SettingOption option) => option.ShowInSettingsMenu && option.Kind == SettingKind.Text))
		{
			TextBox val = new TextBox((Texture2D)null, (Texture2D)null, Game1.smallFont, Color.Black)
			{
				limitWidth = false,
				Text = (item.GetText?.Invoke(_draft) ?? string.Empty)
			};
			val.OnEnterPressed += (TextBox _) =>
			{
				SetFocus(null);
			};
			_textBoxes[item.Id] = val;
		}
		RebuildLayout();
	}

	private void RebuildLayout()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		_closeButton = new Rectangle(base.xPositionOnScreen + 665, base.yPositionOnScreen + 27, 28, 28);
		_tabRects = ((IEnumerable<(string, string, List<SettingOption>)>)_sections).Select((Func<(string, string, List<SettingOption>), int, Rectangle>)(((string Key, string Fallback, List<SettingOption> Options) _, int index) =>
		{
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			return new Rectangle(base.xPositionOnScreen + 52, base.yPositionOnScreen + 92 + index * 48, 186, 40);
		})).ToArray();
		_resetButton = ActionSlot(0);
		_saveButton = ActionSlot(1);
		_cancelButton = ActionSlot(2);
		RebuildComponents();
	}

	private Rectangle ActionSlot(int index)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(base.xPositionOnScreen + 65 + index * 202, base.yPositionOnScreen + 364 + ExtraHeight, 186, 40);
	}

	private static int ExtraHeightFor(IReadOnlyList<SettingOption> options)
	{
		int num = (from option in options
			where option.ShowInSettingsMenu
			select option.SectionKey).Distinct().Count();
		return Math.Max(0, num - 5) * 48;
	}

	private Rectangle RowRect(int row)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(base.xPositionOnScreen + 254, base.yPositionOnScreen + 92 + row * 50, 414, 50);
	}

	private void RebuildComponents()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Expected Obj, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected Obj, but got Unknown
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Expected Obj, but got Unknown
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Expected Obj, but got Unknown
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Expected Obj, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Expected Obj, but got Unknown
		List<ClickableComponent> list = new List<ClickableComponent>();
		for (int i = 0; i < _tabRects.Length; i++)
		{
			list.Add(new ClickableComponent(_tabRects[i], $"tab{i}")
			{
				myID = 100 + i
			});
		}
		for (int j = 0; j < CurrentOptions.Count; j++)
		{
			list.Add(new ClickableComponent(RowRect(j), $"row{j}")
			{
				myID = 200 + j
			});
		}
		if (IsPaged)
		{
			list.Add(new ClickableComponent(PageRowRect, "page")
			{
				myID = 250
			});
		}
		list.Add(new ClickableComponent(_resetButton, "reset")
		{
			myID = 300
		});
		list.Add(new ClickableComponent(_saveButton, "save")
		{
			myID = 301
		});
		list.Add(new ClickableComponent(_cancelButton, "cancel")
		{
			myID = 302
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
		base.currentlySnappedComponent = ((IClickableMenu)this).getComponentWithID((CurrentOptions.Count > 0) ? 200 : 100);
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
		base.yPositionOnScreen = num2 / 2 - base.height / 2;
		RebuildLayout();
	}

	public override void update(GameTime time)
	{
		((IClickableMenu)this).update(time);
		foreach (SettingOption item in CurrentOptions.Where((SettingOption option) => option.Kind == SettingKind.Text))
		{
			if (_textBoxes.TryGetValue(item.Id, out TextBox value) && value.Selected)
			{
				string text = value.Text ?? string.Empty;
				if (text.Length > item.MaxTextLength)
				{
					text = (value.Text = text.Substring(0, item.MaxTextLength));
				}
				if (!string.Equals(item.GetText(_draft), text, StringComparison.Ordinal))
				{
					item.SetText(_draft, text);
					MarkDirty();
				}
			}
		}
	}

	public override void performHoverAction(int x, int y)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).performHoverAction(x, y);
		Rectangle val;
		for (int i = 0; i < CurrentOptions.Count; i++)
		{
			val = RowRect(i);
			if (val.Contains(x, y))
			{
				_selectedRow = i;
				return;
			}
		}
		if (IsPaged)
		{
			val = PageRowRect;
			if (val.Contains(x, y))
			{
				_selectedRow = -1;
			}
		}
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		if (_capturingKey != null)
		{
			_capturingKey = null;
			_status = string.Empty;
		}
		if (_closeButton.Contains(x, y) || _cancelButton.Contains(x, y))
		{
			RequestClose();
			return;
		}
		if (_saveButton.Contains(x, y))
		{
			SetFocus(null);
			_onSave(_draft);
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("newArtifact", (int?)null);
			return;
		}
		if (_resetButton.Contains(x, y))
		{
			ResetVisibleOptionsToDefaults();
			Game1.playSound("smallSelect", (int?)null);
			return;
		}
		for (int i = 0; i < _tabRects.Length; i++)
		{
			if (_tabRects[i].Contains(x, y) && i != _sectionIndex)
			{
				SetFocus(null);
				_sectionIndex = i;
				_pageIndex = 0;
				_selectedRow = -1;
				_status = string.Empty;
				RebuildComponents();
				Game1.playSound("smallSelect", (int?)null);
				return;
			}
		}
		Rectangle val;
		for (int j = 0; j < CurrentOptions.Count; j++)
		{
			val = RowRect(j);
			if (val.Contains(x, y))
			{
				_selectedRow = j;
				HandleRowClick(CurrentOptions[j], RowRect(j), x);
				return;
			}
		}
		if (IsPaged)
		{
			val = PageRowRect;
			if (val.Contains(x, y))
			{
				SetFocus(null);
				val = ValueRect(PageRowRect);
				int num = ((x >= val.Center.X) ? 1 : (-1));
				_pageIndex = (_pageIndex + num + PageCount) % PageCount;
				_selectedRow = -1;
				RebuildComponents();
				base.currentlySnappedComponent = ((IClickableMenu)this).getComponentWithID(250);
				if (Game1.options.SnappyMenus)
				{
					((IClickableMenu)this).snapCursorToCurrentSnappedComponent();
				}
				Game1.playSound("shwip", (int?)null);
				return;
			}
		}
		SetFocus(null);
	}

	private void HandleRowClick(SettingOption option, Rectangle row, int x)
	{
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		if (option.Kind != SettingKind.Text)
		{
			SetFocus(null);
		}
		Rectangle val;
		switch (option.Kind)
		{
		case SettingKind.Toggle:
			option.SetBool(_draft, !option.GetBool(_draft));
			MarkDirty();
			Game1.playSound("drumkit6", (int?)null);
			break;
		case SettingKind.Number:
		{
			val = ValueRect(row);
			int num3 = ((x >= val.Center.X) ? 1 : (-1));
			float value = (float)Math.Round(option.GetNumber(_draft) + (float)num3 * option.Step, 4);
			option.SetNumber(_draft, Math.Clamp(value, option.Min, option.Max));
			MarkDirty();
			Game1.playSound("shwip", (int?)null);
			break;
		}
		case SettingKind.Choice:
		{
			string[] array = option.Choices?.Invoke() ?? Array.Empty<string>();
			if (array.Length != 0)
			{
				val = ValueRect(row);
				int num = ((x >= val.Center.X) ? 1 : (-1));
				int num2 = Array.IndexOf(array, option.GetText(_draft));
				num2 = ((num2 >= 0) ? ((num2 + num + array.Length) % array.Length) : 0);
				option.SetText(_draft, array[num2]);
				MarkDirty();
				Game1.playSound("shwip", (int?)null);
			}
			break;
		}
		case SettingKind.Text:
		{
			if (_textBoxes.TryGetValue(option.Id, out TextBox value2))
			{
				SetFocus(value2);
			}
			break;
		}
		case SettingKind.Keybind:
			_capturingKey = option;
			_status = I18n.Get("settings.status.press_key", "Press a key for this action (Esc cancels).");
			Game1.playSound("smallSelect", (int?)null);
			break;
		case SettingKind.Action:
			if (option.ApplyToDraft != null)
			{
				option.ApplyToDraft(_draft);
				MarkDirty();
				_status = I18n.Get("settings.status.preset_applied", "Done. Press SAVE to keep it.");
				Game1.playSound("drumkit6", (int?)null);
			}
			else if (_dirty)
			{
				_status = I18n.Get("settings.status.save_first", "Save or close your changes first.");
			}
			else
			{
				((IClickableMenu)this).exitThisMenuNoSound();
				option.RunAction?.Invoke();
			}
			break;
		}
	}

	private void ResetVisibleOptionsToDefaults()
	{
		ModConfig modConfig = _createDefaults();
		foreach (SettingOption item in _sections.SelectMany(((string Key, string Fallback, List<SettingOption> Options) section) => section.Options))
		{
			item.CopyValue(modConfig, _draft);
		}
		foreach (KeyValuePair<string, TextBox> textBox in _textBoxes)
		{
			var (id, val2) = textBox;
			SettingOption settingOption = _sections.SelectMany(((string Key, string Fallback, List<SettingOption> Options) section) => section.Options).First((SettingOption candidate) => candidate.Id == id);
			val2.Text = settingOption.GetText?.Invoke(_draft) ?? string.Empty;
		}
		MarkDirty();
		_status = I18n.Get("settings.status.defaults_restored", "Defaults restored. Press SAVE to keep them.");
	}

	private void MarkDirty()
	{
		_dirty = true;
		_closeArmed = false;
		if (_capturingKey == null)
		{
			_status = string.Empty;
		}
	}

	private void RequestClose()
	{
		if (_dirty && !_closeArmed)
		{
			_closeArmed = true;
			_status = I18n.Get("settings.status.unsaved", "You have unsaved changes. Press CLOSE again to discard them.");
			Game1.playSound("cancel", (int?)null);
		}
		else
		{
			((IClickableMenu)this).exitThisMenuNoSound();
			Game1.playSound("bigDeSelect", (int?)null);
		}
	}

	private TextBox? FocusedBox()
	{
		return _textBoxes.Values.FirstOrDefault((TextBox box) => box.Selected);
	}

	private void SetFocus(TextBox? target)
	{
		foreach (TextBox value in _textBoxes.Values)
		{
			if (value != target)
			{
				value.Selected = false;
			}
		}
		if (target != null)
		{
			target.Selected = true;
		}
	}

	public override void receiveKeyPress(Keys key)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Invalid comparison between Unknown and I4
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Invalid comparison between Unknown and I4
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		if (_capturingKey != null)
		{
			if ((int)key != 27)
			{
				_capturingKey.SetKey(_draft, SButtonExtensions.ToSButton(key));
				MarkDirty();
				Game1.playSound("coin", (int?)null);
			}
			_capturingKey = null;
			_status = string.Empty;
		}
		else if (FocusedBox() != null)
		{
			if ((int)key == 27)
			{
				SetFocus(null);
			}
		}
		else if ((int)key == 27 || Game1.options.doesInputListContain(Game1.options.menuButton, key))
		{
			RequestClose();
		}
	}

	public override void receiveGamePadButton(Buttons button)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Invalid comparison between Unknown and I4
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		if ((int)button == 8192)
		{
			if (_capturingKey != null)
			{
				_capturingKey = null;
				_status = string.Empty;
			}
			else if (FocusedBox() != null)
			{
				SetFocus(null);
			}
			else
			{
				RequestClose();
			}
		}
		else
		{
			((IClickableMenu)this).receiveGamePadButton(button);
		}
	}

	protected override void cleanupBeforeExit()
	{
		SetFocus(null);
		_capturingKey = null;
		((IClickableMenu)this).cleanupBeforeExit();
	}

	private static int ControlRight(Rectangle row)
	{
		return row.Right - 8;
	}

	private static Rectangle ValueRect(Rectangle row)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(ControlRight(row) - 48 - 116, row.Y + (row.Height - 44) / 2, 116, 44);
	}

	private static int ControlWidth(SettingOption option)
	{
		SettingKind kind = option.Kind;
		if (1 == 0)
		{
		}
		int result;
		switch (kind)
		{
		case SettingKind.Toggle:
			result = 40;
			break;
		case SettingKind.Number:
		case SettingKind.Choice:
			result = 212;
			break;
		case SettingKind.Text:
			result = 200;
			break;
		default:
			result = 150;
			break;
		}
		if (1 == 0)
		{
		}
		return result;
	}

	public override void draw(SpriteBatch b)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		if (_skin == null)
		{
			((IClickableMenu)this).drawMouse(b, false, -1);
			return;
		}
		Texture2D fadeToBlackRect = Game1.fadeToBlackRect;
		Viewport viewport = Game1.graphics.GraphicsDevice.Viewport;
		b.Draw(fadeToBlackRect, viewport.Bounds, Color.Black * 0.5f);
		_skin.DrawPartTaller(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7, ExtraHeight, 200);
		_skin.DrawPartTaller(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen, ExtraHeight, 200);
		string text = I18n.Get("settings.title", "Settings");
		_skin.DrawText(b, text, base.xPositionOnScreen + 360, base.yPositionOnScreen + 25, FontKind.Title, _skin.TitleInk, shadow: false, 1, _skin.FitTitle(text, 592));
		_skin.DrawPartTaller(b, "subcard", base.xPositionOnScreen + 36 - 4, base.yPositionOnScreen + 80 - 4, ExtraHeight, 131);
		for (int i = 0; i < _tabRects.Length; i++)
		{
			bool flag = i == _sectionIndex;
			DrawFace(b, _tabRects[i], flag ? "btn_primary" : "btn_secondary", _sections[i].Options[0].SectionName?.Invoke() ?? I18n.Get(_sections[i].Key, _sections[i].Fallback), flag ? _skin.PlaceOnLabel : _skin.Ink);
		}
		for (int j = 0; j < CurrentOptions.Count; j++)
		{
			DrawRow(b, CurrentOptions[j], RowRect(j), j == _selectedRow);
		}
		if (IsPaged)
		{
			DrawPageRow(b);
		}
		DrawHelp(b);
		DrawFace(b, _resetButton, "btn_secondary", I18n.Get("settings.button.reset", "Reset"), _skin.Ink);
		DrawFace(b, _saveButton, "btn_primary", I18n.Get("settings.button.save", "Save"), _skin.PlaceOnLabel);
		DrawFace(b, _cancelButton, "btn_cancel", I18n.Get("settings.button.close", "Close"), _skin.PlaceOffLabel);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawRow(SpriteBatch b, SettingOption option, Rectangle row, bool selected)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		if (selected)
		{
			b.Draw(Game1.staminaRect, new Rectangle(row.X, row.Y + 2, row.Width, row.Height - 4), _skin.Ink * 0.08f);
		}
		string text = option.Name?.Invoke() ?? I18n.Get(option.NameKey, option.NameFallback);
		int maxWidth = row.Width - 8 - ControlWidth(option) - 8 - 12;
		float scale = _skin.FitLabel(text, FontKind.Body14, maxWidth);
		_skin.DrawText(b, text, row.X + 8, _skin.OpticalCapTop(row.Y, row.Height, text, FontKind.Body14, scale), FontKind.Body14, _skin.Ink, shadow: false, 0, scale);
		int num = ControlRight(row);
		switch (option.Kind)
		{
		case SettingKind.Toggle:
		{
			bool flag = option.GetBool(_draft);
			Rectangle val = new Rectangle(num - 40, row.Y + (row.Height - 40) / 2, 40, 40);
			DrawNarrowFace(b, flag ? "btn_primary" : "btn_secondary", val);
			if (flag)
			{
				DrawGlyph(b, PixelIcons.CheckGlyph, val, _skin.PlaceOnLabel);
			}
			break;
		}
		case SettingKind.Number:
		{
			float num2 = option.GetNumber(_draft);
			DrawStepper(b, row, option.FormatNumber?.Invoke(num2) ?? num2.ToString("0.##"), num2 > option.Min + 0.0001f, num2 < option.Max - 0.0001f);
			break;
		}
		case SettingKind.Choice:
		{
			string text2 = option.GetText(_draft);
			DrawStepper(b, row, option.FormatChoice?.Invoke(text2) ?? text2, canDecrease: true, canIncrease: true);
			break;
		}
		case SettingKind.Text:
			DrawTextField(b, option, new Rectangle(num - 200, row.Y + (row.Height - 36) / 2, 200, 36));
			break;
		case SettingKind.Keybind:
		{
			string label = ((_capturingKey == option) ? I18n.Get("settings.key.waiting", "...") : ((object)option.GetKey(_draft)/*cast due to constrained. prefix*/).ToString());
			DrawSmallButton(b, new Rectangle(num - 150, row.Y + (row.Height - 40) / 2, 150, 40), label);
			break;
		}
		case SettingKind.Action:
			DrawSmallButton(b, new Rectangle(num - 150, row.Y + (row.Height - 40) / 2, 150, 40), (option.ApplyToDraft != null) ? I18n.Get("settings.button.apply", "Apply") : I18n.Get("settings.button.open", "Open"));
			break;
		}
	}

	private void DrawPageRow(SpriteBatch b)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		Rectangle pageRowRect = PageRowRect;
		string text = I18n.Get("settings.page.label", "More");
		float scale = _skin.FitLabel(text, FontKind.Body14, pageRowRect.Width - 8 - 212 - 8 - 12);
		_skin.DrawText(b, text, pageRowRect.X + 8, _skin.OpticalCapTop(pageRowRect.Y, pageRowRect.Height, text, FontKind.Body14, scale), FontKind.Body14, _skin.MutedBrown, shadow: false, 0, scale);
		DrawStepper(b, pageRowRect, $"{_pageIndex + 1} / {PageCount}", canDecrease: true, canIncrease: true);
	}

	private void DrawStepper(SpriteBatch b, Rectangle row, string valueText, bool canDecrease, bool canIncrease)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = ValueRect(row);
		int num = row.Y + (row.Height - 40) / 2;
		int num2 = 4;
		Rectangle val2 = new Rectangle(val.X - 48 + num2, num, 40, 40);
		Rectangle val3 = new Rectangle(val.Right + num2, num, 40, 40);
		DrawNarrowFace(b, "btn_secondary", val2);
		DrawNarrowFace(b, "btn_secondary", val3);
		DrawGlyph(b, PixelIcons.ArrowLeftGlyph, val2, _skin.Ink * (canDecrease ? 1f : 0.3f));
		DrawGlyph(b, PixelIcons.ArrowRightGlyph, val3, _skin.Ink * (canIncrease ? 1f : 0.3f));
		float scale = _skin.FitLabel(valueText, FontKind.Body14, val.Width - 8);
		_skin.DrawText(b, valueText, val.Center.X, _skin.OpticalCapTop(val.Y, val.Height, valueText, FontKind.Body14, scale), FontKind.Body14, _skin.Ink, shadow: false, 1, scale);
	}

	private void DrawTextField(SpriteBatch b, SettingOption option, Rectangle field)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		bool flag = _textBoxes.TryGetValue(option.Id, out TextBox value) && value.Selected;
		Color val = (flag ? _skin.Ink : _skin.MutedBrown);
		b.Draw(Game1.staminaRect, field, val);
		b.Draw(Game1.staminaRect, new Rectangle(field.X + 2, field.Y + 2, field.Width - 4, field.Height - 4), _skin.HoverTint);
		string text = option.GetText(_draft);
		string text2 = ((option.MaskText && text.Length > 0) ? new string('*', Math.Min(12, text.Length)) : text);
		Color val2 = _skin.Ink;
		if (text2.Length == 0 && !flag)
		{
			text2 = I18n.Get("settings.text.empty", "(empty)");
			val2 = _skin.MutedBrown;
		}
		while (text2.Length > 0 && _skin.MeasureText(text2, FontKind.Body14) > field.Width - 16)
		{
			string text3 = text2;
			text2 = text3.Substring(1, text3.Length - 1);
		}
		int num = field.X + 8;
		if (text2.Length > 0)
		{
			_skin.DrawText(b, text2, num, _skin.OpticalCapTop(field.Y, field.Height, text2, FontKind.Body14, 1f), FontKind.Body14, val2);
		}
		if (flag && Game1.ticks / 30 % 2 == 0)
		{
			int num2 = num + ((!(val2 == _skin.MutedBrown)) ? _skin.MeasureText(text2, FontKind.Body14) : 0) + 2;
			b.Draw(Game1.staminaRect, new Rectangle(num2, field.Y + 7, 2, field.Height - 14), _skin.Ink);
		}
	}

	private void DrawSmallButton(SpriteBatch b, Rectangle rect, string label)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		DrawNarrowFace(b, "btn_secondary", rect);
		float scale = _skin.FitLabel(label, FontKind.Body14, rect.Width - 16);
		_skin.DrawText(b, label, rect.Center.X, _skin.OpticalCapTop(rect.Y, rect.Height, label, FontKind.Body14, scale), FontKind.Body14, _skin.Ink, shadow: false, 1, scale);
	}

	private void DrawNarrowFace(SpriteBatch b, string partName, Rectangle rect)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = _skin.Part(partName);
		int num = rect.Width / 2;
		int num2 = rect.Width - num;
		_skin.DrawPartRegion(b, partName, new Rectangle(4, 4, num, 40), rect.X, rect.Y);
		_skin.DrawPartRegion(b, partName, new Rectangle(val.Width - 4 - num2, 4, num2, 40), rect.X + num, rect.Y);
	}

	private static void DrawGlyph(SpriteBatch b, PixelIcon glyph, Rectangle face, Color color)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		int num = glyph.Width * 3;
		int num2 = glyph.Size * 3;
		glyph.DrawMask(b, face.X + (face.Width - num) / 2, face.Y + (face.Height - num2) / 2, 3, color);
	}

	private void DrawHelp(SpriteBatch b)
	{
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		string text = _status;
		if (string.IsNullOrWhiteSpace(text) && _selectedRow >= 0 && _selectedRow < CurrentOptions.Count)
		{
			SettingOption settingOption = CurrentOptions[_selectedRow];
			text = settingOption.Tooltip?.Invoke() ?? I18n.Get(settingOption.TooltipKey, settingOption.TooltipFallback);
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			(List<string> Lines, float Scale) tuple = WrapToLines(text, FontKind.Body13, 398, 2);
			List<string> item = tuple.Lines;
			float item2 = tuple.Scale;
			int num = (int)Math.Ceiling(17f * item2);
			for (int i = 0; i < item.Count; i++)
			{
				_skin.DrawText(b, item[i], base.xPositionOnScreen + 254 + 8, base.yPositionOnScreen + 298 + i * num, FontKind.Body13, _skin.MutedBrown, shadow: false, 0, item2);
			}
		}
	}

	private (List<string> Lines, float Scale) WrapToLines(string text, FontKind kind, int maxWidth, int maxLines)
	{
		float[] deepFitScales = BoothSkin.DeepFitScales;
		foreach (float num in deepFitScales)
		{
			List<string> list = new List<string>();
			string text2 = string.Empty;
			string[] array = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			foreach (string text3 in array)
			{
				string text4 = ((text2.Length == 0) ? text3 : (text2 + " " + text3));
				if (_skin.MeasureText(text4, kind, num) <= maxWidth)
				{
					text2 = text4;
					continue;
				}
				if (text2.Length > 0)
				{
					list.Add(text2);
				}
				text2 = string.Empty;
				if (_skin.MeasureText(text3, kind, num) <= maxWidth)
				{
					text2 = text3;
					continue;
				}
				string text5 = text3;
				for (int k = 0; k < text5.Length; k++)
				{
					char c = text5[k];
					string text6 = text2 + c;
					if (_skin.MeasureText(text6, kind, num) > maxWidth && text2.Length > 0)
					{
						list.Add(text2);
						text2 = c.ToString();
					}
					else
					{
						text2 = text6;
					}
				}
			}
			if (text2.Length > 0)
			{
				list.Add(text2);
			}
			if (list.Count <= maxLines || num == BoothSkin.DeepFitScales[^1])
			{
				return (Lines: list.Take(maxLines).ToList(), Scale: num);
			}
		}
		return (Lines: new List<string> { text }, Scale: 1f);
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
