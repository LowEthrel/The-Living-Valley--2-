using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewLivingRPG.Integrations;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class ModelPickerMenu : IClickableMenu
{
	private const int MenuWidth = 780;

	private const int MenuHeight = 660;

	private const int MainPadding = 24;

	private const int TitleHeight = 64;

	private const int SearchBoxHeight = 56;

	private const int RowHeight = 52;

	private const int ScrollBarWidth = 24;

	private const string SearchPlaceholder = "Type to search models...";

	private const string LoadingText = "Loading models...";

	private const string OfflineSuffix = "(offline list)";

	private const string NoMatchText = "No models match.";

	private static readonly Color PaperColor = new Color(250, 228, 187);

	private static readonly Color RowColor = new Color(255, 238, 191);

	private static readonly Color RowHoverColor = new Color(255, 245, 205);

	private static readonly Color RowSelectedColor = new Color(255, 250, 220);

	private static readonly Color RowBorderColor = new Color(130, 80, 40);

	private static readonly Color RowSelectedBorderColor = new Color(220, 120, 40);

	private static readonly Color CurrentAccentColor = new Color(60, 140, 60);

	private static readonly Color FreeBadgeColor = new Color(40, 110, 40);

	private static readonly Color PaidBadgeColor = new Color(110, 90, 70);

	private static readonly Color TextColor = new Color(60, 40, 20);

	private static readonly Color SubTextColor = new Color(110, 85, 60);

	private readonly OpenRouterClient _openRouterClient;

	private readonly Action<string> _onSelect;

	private readonly string _currentModelId;

	private readonly string[] _curatedFallbackModels;

	private readonly TextBox _searchBox;

	private readonly ClickableTextureComponent _closeButton;

	private Rectangle _searchRegion;

	private Rectangle _listRegion;

	private Rectangle _scrollTrackRegion;

	private Rectangle _scrollThumbRegion;

	private Rectangle _statusRegion;

	private List<OpenRouterModelInfo> _models = new List<OpenRouterModelInfo>();

	private List<OpenRouterModelInfo> _visibleModels = new List<OpenRouterModelInfo>();

	private bool _loaded;

	private bool _offlineList;

	private string? _loadFailure;

	private string _lastFilterText = string.Empty;

	private int _scrollRowOffset;

	private int _selectedRowIndex;

	private bool _scrollThumbHeld;

	private int _scrollThumbDragOffset;

	private int VisibleRows => Math.Max(1, _listRegion.Height / 52);

	private int MaxScrollRowOffset => Math.Max(0, _visibleModels.Count - VisibleRows);

	public ModelPickerMenu(OpenRouterClient openRouterClient, string[] curatedFallbackModels, string? currentModelId, Action<string> onSelect)
		: base(Game1.uiViewport.Width / 2 - 390, Game1.uiViewport.Height / 2 - 330, 780, 660, true)
	{
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Expected Obj, but got Unknown
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected Obj, but got Unknown
		_openRouterClient = openRouterClient ?? throw new ArgumentNullException("openRouterClient");
		_curatedFallbackModels = curatedFallbackModels ?? throw new ArgumentNullException("curatedFallbackModels");
		_currentModelId = (currentModelId ?? string.Empty).Trim();
		_onSelect = onSelect ?? throw new ArgumentNullException("onSelect");
		_searchBox = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), (Texture2D)null, Game1.smallFont, Color.Black)
		{
			Selected = true
		};
		_searchBox.limitWidth = false;
		_closeButton = new ClickableTextureComponent(new Rectangle(0, 0, 48, 48), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), 4f, false);
		RecalculateLayout();
		SetSearchFocus(focused: true);
		BeginModelFetch();
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		RecalculateLayout();
	}

	private void RecalculateLayout()
	{
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		base.xPositionOnScreen = Game1.uiViewport.Width / 2 - 390;
		base.yPositionOnScreen = Game1.uiViewport.Height / 2 - 330;
		base.width = 780;
		base.height = 660;
		int num = base.xPositionOnScreen + 24;
		int num2 = base.yPositionOnScreen + 64;
		_searchRegion = new Rectangle(num, num2, base.width - 48, 56);
		_searchBox.X = _searchRegion.X;
		_searchBox.Y = _searchRegion.Y;
		_searchBox.Width = _searchRegion.Width;
		_searchBox.Height = _searchRegion.Height;
		int num3 = _searchRegion.Bottom + 8;
		_statusRegion = new Rectangle(num, num3, _searchRegion.Width, 24);
		int num4 = _statusRegion.Bottom + 8;
		_listRegion = new Rectangle(num, num4, base.width - 48, base.yPositionOnScreen + base.height - 24 - num4);
		_scrollTrackRegion = new Rectangle(_listRegion.Right - 24, _listRegion.Y, 24, _listRegion.Height);
		UpdateScrollThumbRegion();
		((ClickableComponent)_closeButton).bounds = new Rectangle(base.xPositionOnScreen + base.width - 68, base.yPositionOnScreen + 12, 48, 48);
	}

	private void UpdateScrollThumbRegion()
	{
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		if (!CanScroll())
		{
			_scrollThumbRegion = Rectangle.Empty;
			return;
		}
		int num = Math.Max(1, _visibleModels.Count - VisibleRows);
		int num2 = Math.Max(20, (int)((float)_scrollTrackRegion.Height * (float)VisibleRows / (float)_visibleModels.Count));
		float num3 = (float)_scrollRowOffset / (float)num;
		int num4 = _scrollTrackRegion.Y + (int)((float)(_scrollTrackRegion.Height - num2) * num3);
		_scrollThumbRegion = new Rectangle(_scrollTrackRegion.X, num4, _scrollTrackRegion.Width, num2);
	}

	public override void update(GameTime time)
	{
		((IClickableMenu)this).update(time);
		_searchBox.Update();
		if (!_searchBox.Selected)
		{
			_searchBox.Selected = true;
		}
		if (Game1.keyboardDispatcher != null && (object)Game1.keyboardDispatcher.Subscriber != _searchBox)
		{
			Game1.keyboardDispatcher.Subscriber = (IKeyboardSubscriber)(object)_searchBox;
		}
		string text = _searchBox.Text ?? string.Empty;
		if (!string.Equals(text, _lastFilterText, StringComparison.Ordinal))
		{
			_lastFilterText = text;
			ApplyFilter();
		}
	}

	private void BeginModelFetch()
	{
		Task.Run(async () =>
		{
			try
			{
				using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(60.0));
				List<OpenRouterModelInfo> models = await _openRouterClient.GetModelsAsync(cts.Token);
				SortModels(models);
				_models = models;
				_loaded = true;
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				List<OpenRouterModelInfo> fallback = _curatedFallbackModels.Select((string id) => new OpenRouterModelInfo(id, id, 0L, id.EndsWith(":free", StringComparison.OrdinalIgnoreCase))).ToList();
				SortModels(fallback);
				_models = fallback;
				_offlineList = true;
				_loadFailure = ex2.Message;
				_loaded = true;
			}
		});
	}

	private static void SortModels(List<OpenRouterModelInfo> models)
	{
		models.Sort((OpenRouterModelInfo a, OpenRouterModelInfo b) =>
		{
			int num = b.IsFree.CompareTo(a.IsFree);
			if (num != 0)
			{
				return num;
			}
			int num2 = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
			return (num2 != 0) ? num2 : string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
		});
	}

	private void ApplyFilter()
	{
		string query = (_searchBox.Text ?? string.Empty).Trim();
		_visibleModels = (string.IsNullOrWhiteSpace(query) ? _models.ToList() : _models.Where((OpenRouterModelInfo m) => m.Id.Contains(query, StringComparison.OrdinalIgnoreCase) || m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList());
		int num = _visibleModels.FindIndex((OpenRouterModelInfo m) => m.Id.Equals(_currentModelId, StringComparison.OrdinalIgnoreCase));
		_selectedRowIndex = ((query.Length == 0 && num >= 0) ? num : 0);
		_scrollRowOffset = 0;
		ClampScrollToSelection();
		UpdateScrollThumbRegion();
	}

	public override void receiveScrollWheelAction(int direction)
	{
		((IClickableMenu)this).receiveScrollWheelAction(direction);
		if (direction != 0)
		{
			ScrollRows((direction <= 0) ? 1 : (-1));
		}
	}

	private bool CanScroll()
	{
		return _visibleModels.Count > VisibleRows;
	}

	private void ScrollRows(int deltaRows)
	{
		int num = Math.Clamp(_scrollRowOffset + deltaRows, 0, MaxScrollRowOffset);
		if (num != _scrollRowOffset)
		{
			_scrollRowOffset = num;
			UpdateScrollThumbRegion();
		}
	}

	private void MoveSelection(int deltaRows)
	{
		if (_visibleModels.Count != 0)
		{
			_selectedRowIndex = Math.Clamp(_selectedRowIndex + deltaRows, 0, _visibleModels.Count - 1);
			ClampScrollToSelection();
			UpdateScrollThumbRegion();
		}
	}

	private void ClampScrollToSelection()
	{
		_scrollRowOffset = Math.Clamp(_scrollRowOffset, 0, MaxScrollRowOffset);
		if (_selectedRowIndex < _scrollRowOffset)
		{
			_scrollRowOffset = _selectedRowIndex;
		}
		else if (_selectedRowIndex >= _scrollRowOffset + VisibleRows)
		{
			_scrollRowOffset = _selectedRowIndex - VisibleRows + 1;
		}
	}

	public override void receiveKeyPress(Keys key)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Invalid comparison between Unknown and I4
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Invalid comparison between Unknown and I4
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Invalid comparison between Unknown and I4
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Invalid comparison between Unknown and I4
		if ((int)key == 27)
		{
			Cancel();
		}
		else if ((int)key == 13)
		{
			SelectCurrentRow();
		}
		else if ((int)key == 38)
		{
			MoveSelection(-1);
		}
		else if ((int)key == 40)
		{
			MoveSelection(1);
		}
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		((IClickableMenu)this).receiveLeftClick(x, y, playSound);
		if (((ClickableComponent)_closeButton).containsPoint(x, y))
		{
			Cancel();
			return;
		}
		if (_scrollThumbRegion.Contains(x, y) && CanScroll())
		{
			_scrollThumbHeld = true;
			_scrollThumbDragOffset = y - _scrollThumbRegion.Y;
			return;
		}
		if (_scrollTrackRegion.Contains(x, y) && CanScroll())
		{
			ScrollRows((y < _scrollThumbRegion.Y) ? (-VisibleRows) : VisibleRows);
			return;
		}
		int num = HitTestRow(x, y);
		if (num >= 0)
		{
			_selectedRowIndex = num;
			SelectCurrentRow();
		}
	}

	public override void leftClickHeld(int x, int y)
	{
		((IClickableMenu)this).leftClickHeld(x, y);
		if (_scrollThumbHeld && CanScroll())
		{
			int num = _scrollTrackRegion.Height - _scrollThumbRegion.Height;
			int num2 = Math.Clamp(y - _scrollThumbDragOffset, _scrollTrackRegion.Y, _scrollTrackRegion.Y + num);
			float num3 = ((num > 0) ? ((float)(num2 - _scrollTrackRegion.Y) / (float)num) : 0f);
			_scrollRowOffset = (int)Math.Round(num3 * (float)MaxScrollRowOffset);
			UpdateScrollThumbRegion();
		}
	}

	public override void releaseLeftClick(int x, int y)
	{
		((IClickableMenu)this).releaseLeftClick(x, y);
		_scrollThumbHeld = false;
	}

	public override void receiveRightClick(int x, int y, bool playSound = true)
	{
		((IClickableMenu)this).receiveRightClick(x, y, playSound);
		Cancel();
	}

	public override void performHoverAction(int x, int y)
	{
		((IClickableMenu)this).performHoverAction(x, y);
		_closeButton.tryHover(x, y, 0.1f);
	}

	private int HitTestRow(int x, int y)
	{
		if (!_listRegion.Contains(x, y))
		{
			return -1;
		}
		if (x >= _listRegion.Right - 24 - 8)
		{
			return -1;
		}
		int num = y - _listRegion.Y;
		int num2 = num / 52;
		int num3 = _scrollRowOffset + num2;
		return (num3 >= 0 && num3 < _visibleModels.Count) ? num3 : (-1);
	}

	private void SelectCurrentRow()
	{
		if (_selectedRowIndex >= 0 && _selectedRowIndex < _visibleModels.Count)
		{
			OpenRouterModelInfo openRouterModelInfo = _visibleModels[_selectedRowIndex];
			Game1.playSound("smallSelect", (int?)null);
			DetachSearchFocus();
			_onSelect(openRouterModelInfo.Id);
			((IClickableMenu)this).exitThisMenu(false);
		}
	}

	private void Cancel()
	{
		Game1.playSound("bigDeSelect", (int?)null);
		DetachSearchFocus();
		((IClickableMenu)this).exitThisMenu(false);
	}

	private void DetachSearchFocus()
	{
		_searchBox.Selected = false;
		KeyboardDispatcher keyboardDispatcher = Game1.keyboardDispatcher;
		if ((object)((keyboardDispatcher != null) ? keyboardDispatcher.Subscriber : null) == _searchBox)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
	}

	private void SetSearchFocus(bool focused)
	{
		_searchBox.Selected = focused;
		if (focused)
		{
			_searchBox.SelectMe();
			if ((object)Game1.keyboardDispatcher.Subscriber != _searchBox)
			{
				Game1.keyboardDispatcher.Subscriber = (IKeyboardSubscriber)(object)_searchBox;
			}
		}
	}

	public override void draw(SpriteBatch b)
	{
		Game1.drawDialogueBox(base.xPositionOnScreen, base.yPositionOnScreen, base.width, base.height, false, true, (string)null, false, true, -1, -1, -1);
		SpriteText.drawStringWithScrollCenteredAt(b, "Choose AI Model", base.xPositionOnScreen + base.width / 2, base.yPositionOnScreen + 16, "", 1f, (Nullable)null, 0, 0.88f, false);
		DrawSearchBox(b);
		DrawStatusLine(b);
		DrawModelList(b);
		_closeButton.draw(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawSearchBox(SpriteBatch b)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), _searchRegion.X, _searchRegion.Y, _searchRegion.Width, _searchRegion.Height, Color.White, 1f, false, -1f);
		string text = _searchBox.Text ?? string.Empty;
		if (text.Length == 0)
		{
			b.DrawString(Game1.smallFont, "Type to search models...", new Vector2((float)(_searchRegion.X + 16), (float)(_searchRegion.Y + 14)), SubTextColor);
		}
		else
		{
			b.DrawString(Game1.smallFont, text, new Vector2((float)(_searchRegion.X + 16), (float)(_searchRegion.Y + 14)), TextColor);
		}
	}

	private void DrawStatusLine(SpriteBatch b)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		Color val = SubTextColor;
		string text;
		if (!_loaded)
		{
			text = "Loading models...";
		}
		else if (_visibleModels.Count == 0)
		{
			text = "No models match.";
		}
		else if (_offlineList)
		{
			text = $"{_visibleModels.Count} models {"(offline list)"}";
		}
		else
		{
			text = $"{_visibleModels.Count} models";
			val = TextColor;
		}
		b.DrawString(Game1.smallFont, text, new Vector2((float)_statusRegion.X, (float)_statusRegion.Y), val);
	}

	private void DrawModelList(SpriteBatch b)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_0439: Unknown result type (might be due to invalid IL or missing references)
		//IL_0443: Unknown result type (might be due to invalid IL or missing references)
		//IL_0455: Unknown result type (might be due to invalid IL or missing references)
		//IL_045a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0464: Unknown result type (might be due to invalid IL or missing references)
		//IL_0410: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_041f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0301: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_033d: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0355: Unknown result type (might be due to invalid IL or missing references)
		//IL_0362: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Unknown result type (might be due to invalid IL or missing references)
		//IL_0398: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		b.Draw(Game1.staminaRect, _listRegion, PaperColor * 0.6f);
		if (!_loaded)
		{
			DrawCenteredListText(b, "Loading models...");
			return;
		}
		if (_visibleModels.Count == 0)
		{
			DrawCenteredListText(b, "No models match.");
			return;
		}
		Point val = new Point(Game1.getMouseX(), Game1.getMouseY());
		int num = Math.Min(_visibleModels.Count, _scrollRowOffset + VisibleRows);
		for (int i = _scrollRowOffset; i < num; i++)
		{
			OpenRouterModelInfo openRouterModelInfo = _visibleModels[i];
			Rectangle val2 = new Rectangle(_listRegion.X, _listRegion.Y + (i - _scrollRowOffset) * 52, _listRegion.Width - 24 - 8, 48);
			bool flag = val2.Contains(val);
			bool flag2 = i == _selectedRowIndex;
			bool flag3 = openRouterModelInfo.Id.Equals(_currentModelId, StringComparison.OrdinalIgnoreCase);
			Color val3;
			if (flag2)
			{
				val3 = RowSelectedColor;
			}
			else
			{
				val3 = (flag ? RowHoverColor : RowColor);
			}
			b.Draw(Game1.staminaRect, val2, val3);
			Color val4 = (flag2 ? RowSelectedBorderColor : RowBorderColor);
			b.Draw(Game1.staminaRect, new Rectangle(val2.X, val2.Y, val2.Width, 1), val4);
			b.Draw(Game1.staminaRect, new Rectangle(val2.X, val2.Bottom - 1, val2.Width, 1), val4);
			b.Draw(Game1.staminaRect, new Rectangle(val2.X, val2.Y, 1, val2.Height), val4);
			b.Draw(Game1.staminaRect, new Rectangle(val2.Right - 1, val2.Y, 1, val2.Height), val4);
			if (flag3)
			{
				b.Draw(Game1.staminaRect, new Rectangle(val2.X, val2.Y, 4, val2.Height), CurrentAccentColor);
			}
			string text = (openRouterModelInfo.IsFree ? "FREE" : "paid");
			Color val5 = (openRouterModelInfo.IsFree ? FreeBadgeColor : PaidBadgeColor);
			Vector2 val6 = Game1.smallFont.MeasureString(text);
			float maxWidth = (float)(val2.Width - 16) - val6.X - 28f;
			string text2 = TrimTextToWidth(Game1.smallFont, openRouterModelInfo.Name, maxWidth);
			b.DrawString(Game1.smallFont, text2, new Vector2((float)(val2.X + 16), (float)(val2.Y + 6)), TextColor);
			int num2 = val2.Width - 16 - 150;
			string text3 = TrimTextToWidth(Game1.tinyFont, openRouterModelInfo.Id, num2);
			Color val7 = (flag3 ? CurrentAccentColor : SubTextColor);
			b.DrawString(Game1.tinyFont, text3, new Vector2((float)(val2.X + 16), (float)(val2.Y + 28)), val7);
			Vector2 val8 = new Vector2((float)val2.Right - val6.X - 14f, (float)(val2.Y + 6));
			b.DrawString(Game1.smallFont, text, val8, val5);
			string text4 = DescribeContextLength(openRouterModelInfo.ContextLength);
			Vector2 val9 = Game1.tinyFont.MeasureString(text4);
			b.DrawString(Game1.tinyFont, text4, new Vector2((float)val2.Right - val9.X - 14f, (float)(val2.Y + 30)), SubTextColor);
		}
		if (_scrollThumbRegion.IsEmpty)
		{
			b.Draw(Game1.staminaRect, new Rectangle(_scrollTrackRegion.X, _scrollTrackRegion.Y, 24, _scrollTrackRegion.Height), Color.Black * 0.1f);
			return;
		}
		b.Draw(Game1.staminaRect, _scrollTrackRegion, Color.Black * 0.15f);
		b.Draw(Game1.staminaRect, _scrollThumbRegion, RowBorderColor * 0.8f);
	}

	private void DrawCenteredListText(SpriteBatch b, string text)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		Vector2 val = Game1.smallFont.MeasureString(text);
		b.DrawString(Game1.smallFont, text, new Vector2((float)_listRegion.X + ((float)_listRegion.Width - val.X) / 2f, (float)_listRegion.Y + ((float)_listRegion.Height - val.Y) / 2f), SubTextColor);
	}

	private static string DescribeContextLength(long contextLength)
	{
		if (contextLength <= 0)
		{
			return string.Empty;
		}
		return (contextLength >= 1000) ? $"{contextLength / 1000}k ctx" : $"{contextLength} ctx";
	}

	private static string TrimTextToWidth(SpriteFont font, string text, float maxWidth)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= maxWidth)
		{
			return text;
		}
		while (text.Length > 1 && font.MeasureString(text + "...").X > maxWidth)
		{
			string text2 = text;
			text = text2.Substring(0, text2.Length - 1);
		}
		return text + "...";
	}

	static ModelPickerMenu()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
	}
}
