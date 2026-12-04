using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewLivingRPG.State;
using StardewLivingRPG.Systems;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class RumorBoardMenu : IClickableMenu
{
	private const int BoardWidth = 1040;

	private const int BoardHeight = 698;

	private readonly SaveState _state;

	private readonly RumorBoardService _rumorBoardService;

	private readonly IMonitor _monitor;

	private readonly Action _onAskMayorForWork;

	private readonly Func<string>? _getExternalStatus;

	private readonly RumorBoardFocusContext? _focusContext;

	private readonly BoothSkin? _skin;

	private readonly List<(QuestEntry Quest, Rectangle Rect)> _availableRows = new List<(QuestEntry, Rectangle)>();

	private readonly List<(QuestEntry Quest, Rectangle Rect)> _activeRows = new List<(QuestEntry, Rectangle)>();

	private int _availableScrollOffset;

	private int _activeScrollOffset;

	private int _detailScrollOffset;

	private int _detailContentHeight;

	private Rectangle _detailTextViewport;

	private Rectangle _detailScrollTrackRegion;

	private Rectangle _detailScrollThumbRegion;

	private bool _detailScrollThumbHeld;

	private int _detailScrollThumbDragOffset;

	private QuestEntry? _selectedQuest;

	private string _statusMessage = string.Empty;

	private bool _awaitingBoardSearchResult;

	private int _searchStartAvailableCount;

	private int _lastAvailableCount;

	private int _lastActiveCount;

	private int _lastCalendarDay;

	private bool _showAllTownRequestsFromFocus;

	private Rectangle _acceptButton;

	private Rectangle _completeButton;

	private Rectangle _askWorkButton;

	private readonly ClickableTextureComponent _closeButton;

	private const int VisibleQuestRows = 4;

	private const int SectionLeftMargin = 36;

	private const int SectionTopY = 116;

	private const int SectionWidth = 460;

	private const int SectionRowHeight = 44;

	private const int SectionRowGap = 8;

	private const int SectionRowsStartOffset = 36;

	private const int DetailPanelHeight = 288;

	private const int DetailBottomPadding = 36;

	private const int DetailLineHeight = 30;

	private const int DetailHeaderHeight = 58;

	private const int DetailProgressSectionHeight = 48;

	private const int DetailProgressBarHeight = 38;

	private const int DetailInterestFlavorTopPadding = 6;

	private const int DetailScrollbarWidth = 14;

	private const int DetailScrollbarGap = 8;

	private const int TitleCapTopY = 41;

	private const int RowChipHeight = 21;

	private const int RowChipTextPad = 18;

	private static string DefaultDetailMessage => I18n.Get("rumor_board.detail.default", "Select a request to view details.");

	private static string SearchingDetailMessage => I18n.Get("rumor_board.detail.searching", "Searching the board for new requests...");

	private static string DailyCapDetailMessage => I18n.Get("rumor_board.detail.daily_cap", "No new posting right now. Check back tomorrow.");

	private static string NoRequestDetailMessage => I18n.Get("rumor_board.detail.none_available", "No one has a new posting right now.");

	private static string NoPostingCreatedDetailMessage => I18n.Get("rumor_board.detail.none_created", "No posting was added from that reply.");

	private bool IsNpcFocusActive => _focusContext != null && !_showAllTownRequestsFromFocus;

	public RumorBoardMenu(SaveState state, RumorBoardService rumorBoardService, IMonitor monitor, Action onAskMayorForWork, Func<string>? getExternalStatus = null, RumorBoardFocusContext? focusContext = null, BoothSkin? skin = null)
		: base(Game1.uiViewport.Width / 2 - 520, Game1.uiViewport.Height / 2 - 349, 1040, 698, true)
	{
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Expected Obj, but got Unknown
		_state = state;
		_rumorBoardService = rumorBoardService;
		_monitor = monitor;
		_onAskMayorForWork = onAskMayorForWork;
		_getExternalStatus = getExternalStatus;
		_focusContext = focusContext;
		_skin = skin;
		_closeButton = new ClickableTextureComponent(new Rectangle(base.xPositionOnScreen + base.width - 56, base.yPositionOnScreen + 28, 32, 32), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), 4f, false);
		_lastAvailableCount = _state.Quests.Available.Count;
		_lastActiveCount = _state.Quests.Active.Count;
		_lastCalendarDay = _state.Calendar.Day;
		_statusMessage = (IsNpcFocusActive ? BuildNpcFocusStatusMessage() : DefaultDetailMessage);
		BuildLayout();
	}

	private void BuildLayout()
	{
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		_rumorBoardService.ExpireOverdueQuests(_state);
		_availableRows.Clear();
		_activeRows.Clear();
		ClampScrollOffsets();
		int num = base.xPositionOnScreen + 36;
		int num2 = base.yPositionOnScreen + 116;
		List<QuestEntry> list = GetAvailableQuestsForCurrentView().ToList();
		List<QuestEntry> list2 = GetActiveQuestsForCurrentView().ToList();
		int num3 = num2 + 36;
		foreach (QuestEntry item in list.Skip(_availableScrollOffset).Take(4))
		{
			_availableRows.Add((item, new Rectangle(num, num3, 460, 44)));
			num3 += 52;
		}
		int num4 = base.xPositionOnScreen + base.width - 460 - 36;
		int num5 = num2 + 36;
		foreach (QuestEntry item2 in list2.Skip(_activeScrollOffset).Take(4))
		{
			_activeRows.Add((item2, new Rectangle(num4, num5, 460, 44)));
			num5 += 52;
		}
		Rectangle detailPanelBounds = GetDetailPanelBounds();
		int num6 = detailPanelBounds.Bottom - 52;
		_acceptButton = new Rectangle(base.xPositionOnScreen + 50, num6, 160, 44);
		_completeButton = new Rectangle(base.xPositionOnScreen + 225, num6, 190, 44);
		_askWorkButton = new Rectangle(base.xPositionOnScreen + base.width - 265, num6, 210, 44);
		SyncSelectionForCurrentView(list, list2);
	}

	private void ClampScrollOffsets()
	{
		int num = GetAvailableQuestsForCurrentView().Count();
		int num2 = GetActiveQuestsForCurrentView().Count();
		int max = Math.Max(0, num - 4);
		int max2 = Math.Max(0, num2 - 4);
		_availableScrollOffset = Math.Clamp(_availableScrollOffset, 0, max);
		_activeScrollOffset = Math.Clamp(_activeScrollOffset, 0, max2);
	}

	private IEnumerable<QuestEntry> GetAvailableQuestsForCurrentView()
	{
		IEnumerable<QuestEntry> enumerable = from q in _state.Quests.Available
			where q.Status.Equals("available", StringComparison.OrdinalIgnoreCase)
			where q.ExpiresDay <= 0 || q.ExpiresDay >= _state.Calendar.Day
			select q;
		return IsNpcFocusActive ? enumerable.Where(IsQuestRelevantToFocusedNpc) : enumerable;
	}

	private IEnumerable<QuestEntry> GetActiveQuestsForCurrentView()
	{
		IEnumerable<QuestEntry> enumerable = from q in _state.Quests.Active
			where q.Status.Equals("active", StringComparison.OrdinalIgnoreCase)
			where q.ExpiresDay <= 0 || q.ExpiresDay >= _state.Calendar.Day
			select q;
		return IsNpcFocusActive ? enumerable.Where(IsQuestRelevantToFocusedNpc) : enumerable;
	}

	private bool IsQuestRelevantToFocusedNpc(QuestEntry quest)
	{
		if (_focusContext == null)
		{
			return true;
		}
		if (MatchesFocusedNpc(quest.Issuer))
		{
			return true;
		}
		return quest.Status.Equals("active", StringComparison.OrdinalIgnoreCase) && quest.TemplateId.Equals("social_visit", StringComparison.OrdinalIgnoreCase) && MatchesFocusedNpc(quest.TargetItem);
	}

	private bool MatchesFocusedNpc(string? rawValue)
	{
		if (_focusContext == null || string.IsNullOrWhiteSpace(rawValue))
		{
			return false;
		}
		string text = rawValue.Trim();
		return text.Equals(_focusContext.NpcName, StringComparison.OrdinalIgnoreCase) || text.Equals(_focusContext.NpcDisplayName, StringComparison.OrdinalIgnoreCase) || QuestTextHelper.PrettyName(text).Equals(_focusContext.NpcDisplayName, StringComparison.OrdinalIgnoreCase);
	}

	private void SyncSelectionForCurrentView(IReadOnlyList<QuestEntry> availableQuests, IReadOnlyList<QuestEntry> activeQuests)
	{
		HashSet<string> hashSet = new HashSet<string>(activeQuests.Select((QuestEntry q) => q.QuestId).Concat(availableQuests.Select((QuestEntry q) => q.QuestId)), StringComparer.OrdinalIgnoreCase);
		if (_selectedQuest != null && !hashSet.Contains(_selectedQuest.QuestId))
		{
			_selectedQuest = null;
		}
		if (_selectedQuest == null && IsNpcFocusActive)
		{
			_selectedQuest = activeQuests.FirstOrDefault() ?? availableQuests.FirstOrDefault();
		}
		if (IsNpcFocusActive && _selectedQuest == null)
		{
			_statusMessage = BuildNpcFocusStatusMessage();
		}
		else if (!IsNpcFocusActive && string.IsNullOrWhiteSpace(_statusMessage))
		{
			_statusMessage = DefaultDetailMessage;
		}
	}

	private string BuildNpcFocusStatusMessage()
	{
		if (_focusContext == null)
		{
			return DefaultDetailMessage;
		}
		return I18n.Get("rumor_board.detail.focus_none", "Nothing from " + _focusContext.NpcDisplayName + " right now. You can still open all town requests from here.", new
		{
			npc = _focusContext.NpcDisplayName
		});
	}

	private string GetBoardTitle()
	{
		if (!IsNpcFocusActive || _focusContext == null)
		{
			return I18n.Get("rumor_board.title", "Town Request Board");
		}
		return I18n.Get("rumor_board.title.focused", "Town Requests: " + _focusContext.NpcDisplayName, new
		{
			npc = _focusContext.NpcDisplayName
		});
	}

	private string GetViewToggleLabel()
	{
		if (_focusContext == null)
		{
			return I18n.Get("rumor_board.button.new_postings", "New Postings");
		}
		return IsNpcFocusActive ? I18n.Get("rumor_board.button.show_all", "Show All") : I18n.Get("rumor_board.button.back_to_npc", "Back to " + _focusContext.NpcDisplayName, new
		{
			npc = _focusContext.NpcDisplayName
		});
	}

	private string GetEmptySectionText(bool isActiveSection)
	{
		if (!IsNpcFocusActive || _focusContext == null)
		{
			return isActiveSection ? I18n.Get("rumor_board.empty.active", "No active requests.") : I18n.Get("rumor_board.empty.available", "No requests posted today.");
		}
		return isActiveSection ? I18n.Get("rumor_board.empty.focus_active", "No active tasks tied to " + _focusContext.NpcDisplayName + ".", new
		{
			npc = _focusContext.NpcDisplayName
		}) : I18n.Get("rumor_board.empty.focus_available", "No requests from " + _focusContext.NpcDisplayName + " right now.", new
		{
			npc = _focusContext.NpcDisplayName
		});
	}

	private Rectangle GetAvailableListBounds()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		int num = base.xPositionOnScreen + 36;
		int num2 = base.yPositionOnScreen + 116 + 36;
		int num3 = 200;
		return new Rectangle(num, num2, 460, num3);
	}

	private Rectangle GetActiveListBounds()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		int num = base.xPositionOnScreen + base.width - 460 - 36;
		int num2 = base.yPositionOnScreen + 116 + 36;
		int num3 = 200;
		return new Rectangle(num, num2, 460, num3);
	}

	private Rectangle GetDetailPanelBounds()
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(base.xPositionOnScreen + 32, base.yPositionOnScreen + base.height - 288 - 36, base.width - 64, 288);
	}

	private Rectangle GetDetailTextViewportBounds(Rectangle detailPanel, bool reserveScrollbarSpace)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		int num = detailPanel.Y + 16 + 58;
		int num2 = _acceptButton.Y - 48 - 14;
		int num3 = Math.Max(40, num2 - num);
		int num4 = detailPanel.Width - 48;
		if (reserveScrollbarSpace)
		{
			num4 = Math.Max(120, num4 - 14 - 8);
		}
		return new Rectangle(detailPanel.X + 24, num, num4, num3);
	}

	private int GetMaxDetailScroll()
	{
		return Math.Max(0, _detailContentHeight - _detailTextViewport.Height);
	}

	private bool CanScrollDetailContent()
	{
		return _detailContentHeight > _detailTextViewport.Height;
	}

	private void ClampDetailScrollOffset()
	{
		_detailScrollOffset = Math.Clamp(_detailScrollOffset, 0, GetMaxDetailScroll());
	}

	private void ScrollDetailBy(int delta)
	{
		_detailScrollOffset = Math.Clamp(_detailScrollOffset + delta, 0, GetMaxDetailScroll());
		UpdateDetailScrollThumbRegion();
	}

	private void UpdateDetailScrollThumbRegion()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		if (!CanScrollDetailContent())
		{
			_detailScrollThumbRegion = Rectangle.Empty;
			return;
		}
		int maxDetailScroll = GetMaxDetailScroll();
		float num = (float)_detailTextViewport.Height / (float)_detailContentHeight;
		int num2 = Math.Max(20, (int)((float)_detailScrollTrackRegion.Height * num));
		float num3 = ((maxDetailScroll > 0) ? ((float)_detailScrollOffset / (float)maxDetailScroll) : 0f);
		int num4 = _detailScrollTrackRegion.Y + (int)((float)(_detailScrollTrackRegion.Height - num2) * num3);
		_detailScrollThumbRegion = new Rectangle(_detailScrollTrackRegion.X, num4, _detailScrollTrackRegion.Width, num2);
	}

	public override void receiveScrollWheelAction(int direction)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).receiveScrollWheelAction(direction);
		if (direction == 0)
		{
			return;
		}
		int num = ((direction <= 0) ? 1 : (-1));
		int mouseX = Game1.getMouseX();
		int mouseY = Game1.getMouseY();
		Rectangle val = GetAvailableListBounds();
		if (val.Contains(mouseX, mouseY))
		{
			int num2 = Enumerable.Count(_state.Quests.Available, (QuestEntry q) => q.Status.Equals("available", StringComparison.OrdinalIgnoreCase) && (q.ExpiresDay <= 0 || q.ExpiresDay >= _state.Calendar.Day));
			int max = Math.Max(0, num2 - 4);
			int num3 = Math.Clamp(_availableScrollOffset + num, 0, max);
			if (num3 != _availableScrollOffset)
			{
				_availableScrollOffset = num3;
				BuildLayout();
			}
			return;
		}
		val = GetActiveListBounds();
		if (val.Contains(mouseX, mouseY))
		{
			int num4 = Enumerable.Count(_state.Quests.Active, (QuestEntry q) => q.Status.Equals("active", StringComparison.OrdinalIgnoreCase) && (q.ExpiresDay <= 0 || q.ExpiresDay >= _state.Calendar.Day));
			int max2 = Math.Max(0, num4 - 4);
			int num5 = Math.Clamp(_activeScrollOffset + num, 0, max2);
			if (num5 != _activeScrollOffset)
			{
				_activeScrollOffset = num5;
				BuildLayout();
			}
		}
		else if (_selectedQuest != null && (_detailTextViewport.Contains(mouseX, mouseY) || _detailScrollTrackRegion.Contains(mouseX, mouseY)))
		{
			int delta = ((direction > 0) ? (-60) : 60);
			ScrollDetailBy(delta);
		}
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).receiveLeftClick(x, y, playSound);
		if (_selectedQuest != null && _detailScrollThumbRegion.Contains(x, y) && CanScrollDetailContent())
		{
			_detailScrollThumbHeld = true;
			_detailScrollThumbDragOffset = y - _detailScrollThumbRegion.Y;
			return;
		}
		if (_selectedQuest != null && _detailScrollTrackRegion.Contains(x, y) && CanScrollDetailContent())
		{
			if (y < _detailScrollThumbRegion.Y)
			{
				ScrollDetailBy(-Math.Max(60, _detailTextViewport.Height / 2));
			}
			else if (y > _detailScrollThumbRegion.Bottom)
			{
				ScrollDetailBy(Math.Max(60, _detailTextViewport.Height / 2));
			}
			return;
		}
		if (((ClickableComponent)_closeButton).containsPoint(x, y))
		{
			((IClickableMenu)this).exitThisMenu(playSound);
			return;
		}
		foreach (var availableRow in _availableRows)
		{
			var (selectedQuest, val) = availableRow;
			if (!val.Contains(x, y))
			{
				continue;
			}
			_selectedQuest = selectedQuest;
			_detailScrollOffset = 0;
			_detailScrollThumbHeld = false;
			Game1.playSound("smallSelect", (int?)null);
			return;
		}
		foreach (var activeRow in _activeRows)
		{
			var (selectedQuest2, val2) = activeRow;
			if (!val2.Contains(x, y))
			{
				continue;
			}
			_selectedQuest = selectedQuest2;
			_detailScrollOffset = 0;
			_detailScrollThumbHeld = false;
			Game1.playSound("smallSelect", (int?)null);
			return;
		}
		if (_askWorkButton.Contains(x, y))
		{
			if (_focusContext != null)
			{
				_showAllTownRequestsFromFocus = !_showAllTownRequestsFromFocus;
				_selectedQuest = null;
				_detailScrollOffset = 0;
				_detailScrollThumbHeld = false;
				_statusMessage = (IsNpcFocusActive ? BuildNpcFocusStatusMessage() : DefaultDetailMessage);
				BuildLayout();
				Game1.playSound("smallSelect", (int?)null);
			}
			else if (_selectedQuest != null && _selectedQuest.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
			{
				CheckSelectedQuestProgress();
				Game1.playSound("smallSelect", (int?)null);
			}
			else
			{
				_searchStartAvailableCount = _state.Quests.Available.Count;
				_lastAvailableCount = _state.Quests.Available.Count;
				_lastActiveCount = _state.Quests.Active.Count;
				_onAskMayorForWork();
				_statusMessage = SearchingDetailMessage;
				_awaitingBoardSearchResult = true;
				SyncDetailMessageFromExternalStatus();
				Game1.playSound("newArtifact", (int?)null);
			}
		}
		else
		{
			if (_selectedQuest == null)
			{
				return;
			}
			if (_acceptButton.Contains(x, y) && _selectedQuest.Status.Equals("available", StringComparison.OrdinalIgnoreCase))
			{
				string title = QuestTextHelper.BuildQuestTitle(_selectedQuest);
				bool flag = _rumorBoardService.AcceptQuest(_state, _selectedQuest.QuestId);
				_statusMessage = (flag ? QuestTextHelper.BuildAcceptedMessage(title) : I18n.Get("rumor_board.status.accept_failed", "Could not accept request."));
				if (flag)
				{
					string text = InterestTextHelper.BuildQuestAcceptLine(_selectedQuest);
					if (!string.IsNullOrWhiteSpace(text))
					{
						_statusMessage = _statusMessage + " " + text;
					}
					_monitor.Log(_statusMessage, (LogLevel)2);
					Game1.playSound("coin", (int?)null);
				}
				else
				{
					Game1.playSound("cancel", (int?)null);
				}
				_selectedQuest = null;
				_detailScrollOffset = 0;
				_detailScrollThumbHeld = false;
				BuildLayout();
			}
			else
			{
				if (!_completeButton.Contains(x, y) || !_selectedQuest.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
				{
					return;
				}
				QuestProgressResult questProgress = _rumorBoardService.GetQuestProgress(_state, _selectedQuest.QuestId, Game1.player);
				if (!questProgress.IsReadyToComplete)
				{
					Game1.playSound("cancel", (int?)null);
					_statusMessage = I18n.Get("rumor_board.status.refresh_not_ready", "This request is not ready to turn in yet.");
					return;
				}
				QuestCompletionResult questCompletionResult = _rumorBoardService.CompleteQuestWithChecks(_state, _selectedQuest.QuestId, Game1.player);
				_statusMessage = questCompletionResult.Message;
				if (questCompletionResult.Success)
				{
					string text2 = InterestTextHelper.BuildQuestCompleteLine(_selectedQuest);
					if (!string.IsNullOrWhiteSpace(text2))
					{
						_statusMessage = _statusMessage + " " + text2;
					}
					_monitor.Log(questCompletionResult.Message, (LogLevel)2);
					Game1.playSound("reward", (int?)null);
				}
				else
				{
					Game1.playSound("cancel", (int?)null);
				}
				_selectedQuest = null;
				_detailScrollOffset = 0;
				_detailScrollThumbHeld = false;
				BuildLayout();
			}
		}
	}

	public override void performHoverAction(int x, int y)
	{
		((IClickableMenu)this).performHoverAction(x, y);
		_closeButton.tryHover(x, y, 0.1f);
	}

	public override void leftClickHeld(int x, int y)
	{
		((IClickableMenu)this).leftClickHeld(x, y);
		if (_detailScrollThumbHeld && CanScrollDetailContent())
		{
			int num = _detailScrollTrackRegion.Height - _detailScrollThumbRegion.Height;
			if (num <= 0)
			{
				_detailScrollOffset = 0;
				return;
			}
			int num2 = Math.Clamp(y - _detailScrollThumbDragOffset, _detailScrollTrackRegion.Y, _detailScrollTrackRegion.Y + num);
			float num3 = (float)(num2 - _detailScrollTrackRegion.Y) / (float)num;
			_detailScrollOffset = (int)(num3 * (float)GetMaxDetailScroll());
		}
	}

	public override void releaseLeftClick(int x, int y)
	{
		((IClickableMenu)this).releaseLeftClick(x, y);
		_detailScrollThumbHeld = false;
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		base.xPositionOnScreen = Game1.uiViewport.Width / 2 - base.width / 2;
		base.yPositionOnScreen = Game1.uiViewport.Height / 2 - base.height / 2;
		((ClickableComponent)_closeButton).bounds = new Rectangle(base.xPositionOnScreen + base.width - 56, base.yPositionOnScreen + 28, 32, 32);
		BuildLayout();
	}

	private void CheckSelectedQuestProgress()
	{
		if (_selectedQuest == null || !_selectedQuest.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
		{
			_statusMessage = I18n.Get("rumor_board.status.refresh_requires_active", "Select an active request to check progress.");
			return;
		}
		QuestProgressResult questProgress = _rumorBoardService.GetQuestProgress(_state, _selectedQuest.QuestId, Game1.player);
		if (!questProgress.Exists)
		{
			_statusMessage = I18n.Get("rumor_board.status.refresh_missing", "That request is no longer active.");
		}
		else if (questProgress.IsReadyToComplete)
		{
			string title = QuestTextHelper.BuildQuestTitle(questProgress.Quest);
			_statusMessage = QuestTextHelper.BuildProgressReadyMessage(title);
		}
		else if (questProgress.RequiresItems)
		{
			string questTargetDisplayName = QuestTextHelper.GetQuestTargetDisplayName(questProgress.Quest);
			_statusMessage = QuestTextHelper.BuildProgressItemsMessage(questProgress.HaveCount, questProgress.NeedCount, questTargetDisplayName);
		}
		else
		{
			string questTargetDisplayName2 = QuestTextHelper.GetQuestTargetDisplayName(questProgress.Quest);
			_statusMessage = QuestTextHelper.BuildProgressVisitMessage(questTargetDisplayName2);
		}
	}

	public override void draw(SpriteBatch b)
	{
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		SyncDetailMessageFromExternalStatus();
		if (_lastCalendarDay != _state.Calendar.Day || _lastAvailableCount != _state.Quests.Available.Count || _lastActiveCount != _state.Quests.Active.Count)
		{
			_lastCalendarDay = _state.Calendar.Day;
			_lastAvailableCount = _state.Quests.Available.Count;
			_lastActiveCount = _state.Quests.Active.Count;
			BuildLayout();
		}
		if (_skin == null)
		{
			DrawLegacy(b);
			return;
		}
		Texture2D fadeToBlackRect = Game1.fadeToBlackRect;
		Viewport viewport = Game1.graphics.GraphicsDevice.Viewport;
		b.Draw(fadeToBlackRect, viewport.Bounds, Color.Black * 0.4f);
		_skin.DrawPart(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7);
		_skin.DrawPart(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen);
		string boardTitle = GetBoardTitle();
		_skin.DrawText(b, boardTitle, base.xPositionOnScreen + base.width / 2, base.yPositionOnScreen + 41, FontKind.Title, _skin.TitleInk, shadow: false, 1, _skin.FitTitle(boardTitle, 880));
		DrawSectionSkinned(b, I18n.Get("rumor_board.section.available", "Available"), _availableRows, isActiveSection: false);
		DrawSectionSkinned(b, I18n.Get("rumor_board.section.active", "Active"), _activeRows, isActiveSection: true);
		DrawDetailPanelSkinned(b);
		_skin.DrawPart(b, "close_x", ((ClickableComponent)_closeButton).bounds.X - 4, ((ClickableComponent)_closeButton).bounds.Y - 4);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawLegacy(SpriteBatch b)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		Texture2D fadeToBlackRect = Game1.fadeToBlackRect;
		Viewport viewport = Game1.graphics.GraphicsDevice.Viewport;
		b.Draw(fadeToBlackRect, viewport.Bounds, Color.Black * 0.4f);
		Game1.drawDialogueBox(base.xPositionOnScreen, base.yPositionOnScreen, base.width, base.height, false, true, (string)null, false, true, -1, -1, -1);
		SpriteText.drawStringWithScrollCenteredAt(b, GetBoardTitle(), base.xPositionOnScreen + base.width / 2, base.yPositionOnScreen + 16, "", 1f, (Nullable)null, 0, 0.88f, false);
		DrawSection(b, I18n.Get("rumor_board.section.available", "Available"), _availableRows, isActiveSection: false);
		DrawSection(b, I18n.Get("rumor_board.section.active", "Active"), _activeRows, isActiveSection: true);
		DrawDetailPanel(b);
		_closeButton.draw(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawSection(SpriteBatch b, string label, List<(QuestEntry Quest, Rectangle Rect)> rows, bool isActiveSection)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0455: Unknown result type (might be due to invalid IL or missing references)
		//IL_045a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0464: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0288: Unknown result type (might be due to invalid IL or missing references)
		//IL_028f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0294: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_031e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_0333: Unknown result type (might be due to invalid IL or missing references)
		//IL_033e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0401: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_0410: Unknown result type (might be due to invalid IL or missing references)
		//IL_0412: Unknown result type (might be due to invalid IL or missing references)
		int num;
		if (rows.Count > 0)
		{
			num = rows[0].Rect.X;
		}
		else
		{
			num = (isActiveSection ? (base.xPositionOnScreen + base.width - 460 - 36) : (base.xPositionOnScreen + 36));
		}
		num += 20;
		int num2 = ((rows.Count > 0) ? (rows[0].Rect.Y - 32) : (base.yPositionOnScreen + 116 + 6));
		Vector2 val = new Vector2((float)num, (float)num2);
		Utility.drawTextWithShadow(b, label, Game1.smallFont, val, Game1.textColor, 1f, -1f, -1, -1, 0.5f, 3);
		Point val2 = new Point(Game1.getMouseX(), Game1.getMouseY());
		if (rows.Count > 0)
		{
			foreach (var row in rows)
			{
				QuestEntry item = row.Quest;
				Rectangle item2 = row.Rect;
				bool flag = item2.Contains(val2);
				bool flag2 = _selectedQuest?.QuestId == item.QuestId;
				b.Draw(Game1.staminaRect, new Rectangle(item2.X + 4, item2.Y + 4, item2.Width, item2.Height), Color.Black * 0.15f);
				Color val3;
				if (flag2)
				{
					val3 = new Color(255, 250, 220);
				}
				else
				{
					val3 = (flag ? new Color(255, 245, 205) : new Color(255, 238, 191));
				}
				b.Draw(Game1.staminaRect, item2, val3);
				Color val4 = (flag2 ? new Color(220, 120, 40) : new Color(130, 80, 40));
				int num3 = (flag2 ? 3 : 2);
				b.Draw(Game1.staminaRect, new Rectangle(item2.X, item2.Y, item2.Width, num3), val4);
				b.Draw(Game1.staminaRect, new Rectangle(item2.X, item2.Y + item2.Height - num3, item2.Width, num3), val4);
				b.Draw(Game1.staminaRect, new Rectangle(item2.X, item2.Y, num3, item2.Height), val4);
				b.Draw(Game1.staminaRect, new Rectangle(item2.X + item2.Width - num3, item2.Y, num3, item2.Height), val4);
				string text = QuestTextHelper.BuildQuestTitle(item);
				int num4 = 120;
				string text2 = TrimTextToWidth(Game1.smallFont, text, item2.Width - 44 - num4);
				if (isActiveSection)
				{
					DrawClockIcon(b, item2.X + 20, item2.Y + 14);
				}
				else
				{
					DrawCoinIcon(b, item2.X + 20, item2.Y + 14);
				}
				Color val5 = (flag2 ? Game1.textColor : (Game1.textColor * 0.9f));
				b.DrawString(Game1.smallFont, text2, new Vector2((float)(item2.X + 44), (float)(item2.Y + 10)), val5);
				string text3;
				if (isActiveSection)
				{
					text3 = ((item.ExpiresDay > 0) ? CalendarDisplayHelper.FormatWeekdayDay(item.ExpiresDay) : "No limit");
				}
				else
				{
					text3 = $"+{item.RewardGold}g";
				}
				Vector2 val6 = Game1.smallFont.MeasureString(text3);
				Vector2 val7 = new Vector2((float)(item2.X + item2.Width) - val6.X - 20f, (float)(item2.Y + 10));
				Color val8 = (isActiveSection ? new Color(150, 50, 50) : new Color(40, 110, 40));
				b.DrawString(Game1.smallFont, text3, val7, val8);
			}
			return;
		}
		string emptySectionText = GetEmptySectionText(isActiveSection);
		b.DrawString(Game1.smallFont, emptySectionText, new Vector2((float)num, (float)(num2 + 45)), Game1.textColor * 0.7f);
	}

	private void DrawSectionSkinned(SpriteBatch b, string label, List<(QuestEntry Quest, Rectangle Rect)> rows, bool isActiveSection)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		int num;
		if (rows.Count > 0)
		{
			num = rows[0].Rect.X;
		}
		else
		{
			num = (isActiveSection ? (base.xPositionOnScreen + base.width - 460 - 36) : (base.xPositionOnScreen + 36));
		}
		num += 20;
		int num2 = ((rows.Count > 0) ? (rows[0].Rect.Y - 32) : (base.yPositionOnScreen + 116 + 6));
		_skin.DrawText(b, label, num, num2, FontKind.Name19, _skin.TitleInk, shadow: false, 0, _skin.FitLabel(label, FontKind.Name19, 460));
		Point val = new Point(Game1.getMouseX(), Game1.getMouseY());
		if (rows.Count > 0)
		{
			foreach (var row in rows)
			{
				QuestEntry item = row.Quest;
				Rectangle item2 = row.Rect;
				bool flag = item2.Contains(val);
				string name;
				if (_selectedQuest?.QuestId == item.QuestId)
				{
					name = "row_selected";
				}
				else
				{
					name = (flag ? "row_hover" : "row_normal");
				}
				_skin.DrawPart(b, name, item2.X - 10, item2.Y - 10);
				string name2 = (isActiveSection ? "icon_clock" : "icon_coin");
				_skin.DrawPart(b, name2, item2.X + 20 - 2, item2.Y + 14 - 2);
				string text;
				if (isActiveSection)
				{
					text = ((item.ExpiresDay > 0) ? CalendarDisplayHelper.FormatWeekdayDay(item.ExpiresDay) : "No limit");
				}
				else
				{
					text = $"+{item.RewardGold}g";
				}
				string text2 = text.ToUpperInvariant();
				float scale = _skin.FitLabel(text2, FontKind.Tag12, item2.Width - 44 - 12 - 60);
				int num3 = _skin.MeasureText(text2, FontKind.Tag12, scale) + 18;
				Rectangle val2 = new Rectangle(item2.X + item2.Width - 8 - num3, item2.Y + 11, num3, 21);
				_skin.DrawSlice9(b, "tag_l", "tag_m", "tag_r", val2, isActiveSection ? _skin.Firebrick : _skin.BetTint);
				_skin.DrawText(b, text2, val2.X + num3 / 2, _skin.OpticalCapTop(val2.Y, val2.Height, text2, FontKind.Tag12, scale), FontKind.Tag12, isActiveSection ? _skin.TagLightText : _skin.TagDarkText, shadow: false, 1, scale);
				string text3 = QuestTextHelper.BuildQuestTitle(item);
				string text4 = TrimTextToSkinWidth(text3, item2.Width - 44 - num3 - 12);
				_skin.DrawText(b, text4, item2.X + 44, _skin.OpticalCapTop(item2.Y, item2.Height, text3, FontKind.Name19, 1f), FontKind.Name19, _skin.Ink);
			}
			return;
		}
		string emptySectionText = GetEmptySectionText(isActiveSection);
		_skin.DrawText(b, emptySectionText, num, num2 + 45, FontKind.Body13, _skin.MutedBrown);
	}

	private void DrawDetailPanel(SpriteBatch b)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Expected Obj, but got Unknown
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0298: Unknown result type (might be due to invalid IL or missing references)
		//IL_0411: Unknown result type (might be due to invalid IL or missing references)
		//IL_043e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0376: Unknown result type (might be due to invalid IL or missing references)
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0476: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		Rectangle detailPanelBounds = GetDetailPanelBounds();
		IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 396, 15, 15), detailPanelBounds.X, detailPanelBounds.Y, detailPanelBounds.Width, detailPanelBounds.Height, Color.White, 4f, false, -1f);
		if (_selectedQuest == null)
		{
			_detailScrollOffset = 0;
			_detailContentHeight = 0;
			_detailTextViewport = Rectangle.Empty;
			_detailScrollTrackRegion = Rectangle.Empty;
			_detailScrollThumbRegion = Rectangle.Empty;
			_detailScrollThumbHeld = false;
			DrawWrappedStatusMessage(b, detailPanelBounds, _statusMessage);
			DrawButton(b, _askWorkButton, GetViewToggleLabel(), enabled: true);
			return;
		}
		QuestEntry selectedQuest = _selectedQuest;
		QuestProgressResult questProgress = _rumorBoardService.GetQuestProgress(_state, selectedQuest.QuestId, Game1.player);
		List<string> list = BuildDetailLines(selectedQuest, questProgress);
		string text = InterestTextHelper.BuildQuestDetailLine(selectedQuest);
		DrawDetailHeader(b, selectedQuest, detailPanelBounds);
		_detailTextViewport = GetDetailTextViewportBounds(detailPanelBounds, reserveScrollbarSpace: false);
		List<string> list2 = WrapDetailLines(list, _detailTextViewport.Width);
		_detailContentHeight = CalculateDetailContentHeight(list2.Count, text);
		if (_detailContentHeight > _detailTextViewport.Height)
		{
			_detailTextViewport = GetDetailTextViewportBounds(detailPanelBounds, reserveScrollbarSpace: true);
		}
		list2 = WrapDetailLines(list, _detailTextViewport.Width);
		_detailContentHeight = CalculateDetailContentHeight(list2.Count, text);
		_detailScrollTrackRegion = (Rectangle)(CanScrollDetailContent() ? new Rectangle(_detailTextViewport.Right + 8, _detailTextViewport.Y, 14, _detailTextViewport.Height) : Rectangle.Empty);
		ClampDetailScrollOffset();
		UpdateDetailScrollThumbRegion();
		Rectangle scissorRectangle = Game1.graphics.GraphicsDevice.ScissorRectangle;
		RasterizerState val = new RasterizerState
		{
			ScissorTestEnable = true
		};
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, val, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = _detailTextViewport;
		int num = _detailTextViewport.Y - _detailScrollOffset;
		foreach (string item in list)
		{
			string[] array = TextWrapHelper.WrapText(Game1.smallFont, item, _detailTextViewport.Width);
			if (array.Length == 0)
			{
				array = new string[1] { string.Empty };
			}
			bool flag = string.Equals(item, text, StringComparison.Ordinal);
			Color val2 = (Color)(flag ? new Color(150, 50, 50) : Game1.textColor);
			if (flag)
			{
				num += 6;
			}
			string[] array2 = array;
			foreach (string text2 in array2)
			{
				b.DrawString(Game1.smallFont, text2, new Vector2((float)_detailTextViewport.X, (float)num), val2);
				num += 30;
			}
		}
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, (RasterizerState)null, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = scissorRectangle;
		if (CanScrollDetailContent())
		{
			b.Draw(Game1.staminaRect, _detailScrollTrackRegion, new Color(100, 70, 40) * 0.5f);
			Color val3 = (_detailScrollThumbHeld ? Color.White : Color.LightGray);
			IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), _detailScrollThumbRegion.X, _detailScrollThumbRegion.Y, _detailScrollThumbRegion.Width, _detailScrollThumbRegion.Height, val3, 4f, false, -1f);
		}
		DrawProgressSection(b, selectedQuest, questProgress);
		DrawButton(b, _acceptButton, I18n.Get("rumor_board.button.accept", "Accept"), selectedQuest.Status.Equals("available", StringComparison.OrdinalIgnoreCase));
		DrawButton(b, _completeButton, I18n.Get("rumor_board.button.complete", "Complete"), selectedQuest.Status.Equals("active", StringComparison.OrdinalIgnoreCase) && questProgress.IsReadyToComplete);
		DrawButton(b, _askWorkButton, (_focusContext == null) ? I18n.Get("rumor_board.button.refresh", "Refresh") : GetViewToggleLabel(), enabled: true);
	}

	private void DrawDetailPanelSkinned(SpriteBatch b)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Expected Obj, but got Unknown
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0354: Unknown result type (might be due to invalid IL or missing references)
		//IL_0290: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0376: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_0431: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		Rectangle detailPanelBounds = GetDetailPanelBounds();
		_skin.DrawPart(b, "detail_panel", detailPanelBounds.X - 4, detailPanelBounds.Y - 4);
		if (_selectedQuest == null)
		{
			_detailScrollOffset = 0;
			_detailContentHeight = 0;
			_detailTextViewport = Rectangle.Empty;
			_detailScrollTrackRegion = Rectangle.Empty;
			_detailScrollThumbRegion = Rectangle.Empty;
			_detailScrollThumbHeld = false;
			DrawWrappedStatusMessageSkinned(b, detailPanelBounds, _statusMessage);
			DrawButtonSkinned(b, _askWorkButton, GetViewToggleLabel(), enabled: true);
			return;
		}
		QuestEntry selectedQuest = _selectedQuest;
		QuestProgressResult questProgress = _rumorBoardService.GetQuestProgress(_state, selectedQuest.QuestId, Game1.player);
		List<string> list = BuildDetailLines(selectedQuest, questProgress);
		string text = InterestTextHelper.BuildQuestDetailLine(selectedQuest);
		DrawDetailHeaderSkinned(b, selectedQuest, detailPanelBounds);
		_detailTextViewport = GetDetailTextViewportBounds(detailPanelBounds, reserveScrollbarSpace: false);
		List<string> list2 = WrapDetailLinesSkin(list, _detailTextViewport.Width);
		_detailContentHeight = CalculateDetailContentHeight(list2.Count, text);
		if (_detailContentHeight > _detailTextViewport.Height)
		{
			_detailTextViewport = GetDetailTextViewportBounds(detailPanelBounds, reserveScrollbarSpace: true);
		}
		list2 = WrapDetailLinesSkin(list, _detailTextViewport.Width);
		_detailContentHeight = CalculateDetailContentHeight(list2.Count, text);
		_detailScrollTrackRegion = (Rectangle)(CanScrollDetailContent() ? new Rectangle(_detailTextViewport.Right + 8, _detailTextViewport.Y, 14, _detailTextViewport.Height) : Rectangle.Empty);
		ClampDetailScrollOffset();
		UpdateDetailScrollThumbRegion();
		Rectangle scissorRectangle = Game1.graphics.GraphicsDevice.ScissorRectangle;
		RasterizerState val = new RasterizerState
		{
			ScissorTestEnable = true
		};
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, val, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = _detailTextViewport;
		int num = _detailTextViewport.Y - _detailScrollOffset;
		foreach (string item in list)
		{
			string[] array = WrapTextToSkinWidth(item, _detailTextViewport.Width);
			if (array.Length == 0)
			{
				array = new string[1] { string.Empty };
			}
			bool flag = string.Equals(item, text, StringComparison.Ordinal);
			Color color = (flag ? _skin.Firebrick : _skin.Ink);
			if (flag)
			{
				num += 6;
			}
			string[] array2 = array;
			foreach (string text2 in array2)
			{
				_skin.DrawText(b, text2, _detailTextViewport.X, num, FontKind.Body13, color);
				num += _skin.LineAdvance(30, text2, FontKind.Body13, 1f);
			}
		}
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, (RasterizerState)null, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = scissorRectangle;
		if (CanScrollDetailContent())
		{
			_skin.DrawPartStretched(b, "scroll_track", _detailScrollTrackRegion);
			_skin.DrawPartStretched(b, _detailScrollThumbHeld ? "scroll_thumb_held" : "scroll_thumb", _detailScrollThumbRegion);
		}
		DrawProgressSectionSkinned(b, selectedQuest, questProgress);
		DrawButtonSkinned(b, _acceptButton, I18n.Get("rumor_board.button.accept", "Accept"), selectedQuest.Status.Equals("available", StringComparison.OrdinalIgnoreCase));
		DrawButtonSkinned(b, _completeButton, I18n.Get("rumor_board.button.complete", "Complete"), selectedQuest.Status.Equals("active", StringComparison.OrdinalIgnoreCase) && questProgress.IsReadyToComplete);
		DrawButtonSkinned(b, _askWorkButton, (_focusContext == null) ? I18n.Get("rumor_board.button.refresh", "Refresh") : GetViewToggleLabel(), enabled: true);
	}

	private void DrawWrappedStatusMessageSkinned(SpriteBatch b, Rectangle panel, string message)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		List<string> list = WrapDetailLinesSkin(new string[1] { message }, panel.Width - 48);
		int num = list.Count * 30;
		int num2 = panel.Y + Math.Max(16, (panel.Height - 56 - num) / 2);
		foreach (string item in list)
		{
			float num3 = (float)panel.X + (float)panel.Width / 2f - (float)_skin.MeasureText(item, FontKind.Body13) / 2f;
			_skin.DrawText(b, item, (int)num3, num2, FontKind.Body13, _skin.MutedBrown);
			num2 += 30;
		}
	}

	private void DrawDetailHeaderSkinned(SpriteBatch b, QuestEntry q, Rectangle panel)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		int num = panel.X + 24;
		string text = QuestTextHelper.BuildQuestTitle(q);
		_skin.DrawText(b, text, num, panel.Y + 16, FontKind.Name19, _skin.Ink);
		int num2 = panel.Y + 16 + 30;
		float num3 = DrawMetadataPairSkinned(b, I18n.Get("rumor_board.detail.client_label", "Client:"), QuestTextHelper.GetQuestIssuerDisplayName(q.Issuer), new Vector2((float)num, (float)num2), _skin.Ink);
		float num4 = (float)num + num3 + 28f;
		float num5 = DrawMetadataPairSkinned(b, I18n.Get("rumor_board.detail.reward_label", "Reward:"), $"+{q.RewardGold}g".ToUpperInvariant(), new Vector2(num4, (float)num2), _skin.Topaz);
		float num6 = num4 + num5 + 28f;
		DrawMetadataPairSkinned(b, I18n.Get("rumor_board.detail.deadline_label", "Deadline:"), (q.ExpiresDay > 0) ? CalendarDisplayHelper.FormatWeekdayDay(q.ExpiresDay).ToUpperInvariant() : I18n.Get("rumor_board.deadline.none", "No deadline"), new Vector2(num6, (float)num2), _skin.Firebrick);
	}

	private float DrawMetadataPairSkinned(SpriteBatch b, string label, string value, Vector2 position, Color valueColor)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		_skin.DrawText(b, label, (int)position.X, (int)position.Y, FontKind.Body13, _skin.MutedBrown);
		float num = _skin.MeasureText(label, FontKind.Body13);
		Vector2 val = new Vector2(position.X + num + 6f, position.Y);
		_skin.DrawText(b, value, (int)val.X, (int)val.Y, FontKind.Body13, valueColor);
		return num + 6f + (float)_skin.MeasureText(value, FontKind.Body13);
	}

	private void DrawProgressSectionSkinned(SpriteBatch b, QuestEntry quest, QuestProgressResult progress)
	{
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		if (progress.Exists)
		{
			int num = _detailTextViewport.Width;
			if (CanScrollDetailContent())
			{
				num = (_detailScrollTrackRegion.IsEmpty ? num : Math.Max(160, _detailScrollTrackRegion.X - 8 - _detailTextViewport.X));
			}
			Rectangle val = new Rectangle(_detailTextViewport.X, _acceptButton.Y - 48, num, 38);
			_skin.DrawPartStretched(b, "progress_track", val);
			int num2 = 3;
			Rectangle val2 = new Rectangle(val.X + num2, val.Y + num2, Math.Max(0, val.Width - num2 * 2), Math.Max(0, val.Height - num2 * 2));
			float num3;
			if (progress.NeedCount > 0)
			{
				num3 = Math.Clamp((float)progress.HaveCount / (float)Math.Max(1, progress.NeedCount), 0f, 1f);
			}
			else
			{
				num3 = (progress.IsReadyToComplete ? 1f : 0f);
			}
			int num4 = (int)((float)val2.Width * num3);
			if (num4 > 0)
			{
				Rectangle dest = new Rectangle(val2.X, val2.Y, num4, val2.Height);
				_skin.DrawPartStretched(b, progress.IsReadyToComplete ? "progress_fill_ready" : "progress_fill_progress", dest);
			}
			string text = QuestTextHelper.BuildProgressBarText(quest, progress);
			Vector2 val3 = new Vector2((float)_skin.MeasureText(text, FontKind.Tag12), (float)_skin.LineBoxHeight(text, FontKind.Tag12, 1f));
			Vector2 val4 = new Vector2((float)val.X + Math.Max(8f, ((float)val.Width - val3.X) / 2f), (float)val2.Y + Math.Max(3f, ((float)val2.Height - val3.Y) / 2f));
			_skin.DrawText(b, text, (int)val4.X, (int)val4.Y, FontKind.Tag12, _skin.TagDarkText);
		}
	}

	private static void DrawWrappedStatusMessage(SpriteBatch b, Rectangle panel, string message)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		string[] array = TextWrapHelper.WrapText(Game1.smallFont, message, panel.Width - 48);
		int num = array.Length * 30;
		int num2 = panel.Y + Math.Max(16, (panel.Height - 56 - num) / 2);
		string[] array2 = array;
		foreach (string text in array2)
		{
			Vector2 val = Game1.smallFont.MeasureString(text);
			float num3 = (float)panel.X + (float)panel.Width / 2f - val.X / 2f;
			b.DrawString(Game1.smallFont, text, new Vector2(num3, (float)num2), Game1.textColor * 0.5f);
			num2 += 30;
		}
	}

	private static List<string> BuildDetailLines(QuestEntry q, QuestProgressResult progress)
	{
		List<string> list = new List<string> { QuestTextHelper.BuildQuestSummary(q) };
		string text = InterestTextHelper.BuildQuestDetailLine(q);
		if (!string.IsNullOrWhiteSpace(text))
		{
			list.Add(text);
		}
		return list;
	}

	private static void DrawDetailHeader(SpriteBatch b, QuestEntry q, Rectangle panel)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		int num = panel.X + 24;
		string text = QuestTextHelper.BuildQuestTitle(q);
		b.DrawString(Game1.smallFont, text, new Vector2((float)num, (float)(panel.Y + 16)), Game1.textColor);
		int num2 = panel.Y + 16 + 30;
		float num3 = DrawMetadataPair(b, I18n.Get("rumor_board.detail.client_label", "Client:"), QuestTextHelper.GetQuestIssuerDisplayName(q.Issuer), new Vector2((float)num, (float)num2), Game1.textColor * 0.8f, new Color(116, 82, 164));
		float num4 = (float)num + num3 + 28f;
		float num5 = DrawMetadataPair(b, I18n.Get("rumor_board.detail.reward_label", "Reward:"), $"+{q.RewardGold}g", new Vector2(num4, (float)num2), Game1.textColor * 0.8f, new Color(48, 128, 52));
		float num6 = num4 + num5 + 28f;
		DrawMetadataPair(b, I18n.Get("rumor_board.detail.deadline_label", "Deadline:"), (q.ExpiresDay > 0) ? CalendarDisplayHelper.FormatWeekdayDay(q.ExpiresDay) : I18n.Get("rumor_board.deadline.none", "No deadline"), new Vector2(num6, (float)num2), Game1.textColor * 0.8f, new Color(150, 50, 50));
	}

	private static float DrawMetadataPair(SpriteBatch b, string label, string value, Vector2 position, Color labelColor, Color valueColor)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		b.DrawString(Game1.smallFont, label, position, labelColor);
		float x = Game1.smallFont.MeasureString(label).X;
		Vector2 val = new Vector2(position.X + x + 6f, position.Y);
		b.DrawString(Game1.smallFont, value, val, valueColor);
		return x + 6f + Game1.smallFont.MeasureString(value).X;
	}

	private static int CalculateDetailContentHeight(int wrappedLineCount, string? interestFlavor)
	{
		int num = wrappedLineCount * 30;
		if (!string.IsNullOrWhiteSpace(interestFlavor))
		{
			num += 6;
		}
		return num;
	}

	private void DrawProgressSection(SpriteBatch b, QuestEntry quest, QuestProgressResult progress)
	{
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		if (progress.Exists)
		{
			int num = _detailTextViewport.Width;
			if (CanScrollDetailContent())
			{
				num = (_detailScrollTrackRegion.IsEmpty ? num : Math.Max(160, _detailScrollTrackRegion.X - 8 - _detailTextViewport.X));
			}
			Rectangle val = new Rectangle(_detailTextViewport.X, _acceptButton.Y - 48, num, 38);
			b.Draw(Game1.staminaRect, val, new Color(96, 76, 48));
			int num2 = 3;
			Rectangle val2 = new Rectangle(val.X + num2, val.Y + num2, Math.Max(0, val.Width - num2 * 2), Math.Max(0, val.Height - num2 * 2));
			b.Draw(Game1.staminaRect, val2, new Color(226, 214, 188));
			float num3;
			if (progress.NeedCount > 0)
			{
				num3 = Math.Clamp((float)progress.HaveCount / (float)Math.Max(1, progress.NeedCount), 0f, 1f);
			}
			else
			{
				num3 = (progress.IsReadyToComplete ? 1f : 0f);
			}
			int num4 = (int)((float)val2.Width * num3);
			if (num4 > 0)
			{
				Rectangle val3 = new Rectangle(val2.X, val2.Y, num4, val2.Height);
				b.Draw(Game1.staminaRect, val3, progress.IsReadyToComplete ? new Color(84, 156, 78) : new Color(214, 174, 70));
			}
			string text = QuestTextHelper.BuildProgressBarText(quest, progress);
			Vector2 val4 = Game1.smallFont.MeasureString(text);
			Vector2 val5 = new Vector2((float)val.X + Math.Max(8f, ((float)val.Width - val4.X) / 2f), (float)val2.Y + Math.Max(3f, ((float)val2.Height - val4.Y) / 2f));
			b.DrawString(Game1.smallFont, text, val5, new Color(58, 42, 25));
		}
	}

	private static List<string> WrapDetailLines(IEnumerable<string> lines, int width)
	{
		List<string> list = new List<string>();
		foreach (string line in lines)
		{
			string[] array = TextWrapHelper.WrapText(Game1.smallFont, line, width);
			if (array.Length == 0)
			{
				list.Add(string.Empty);
			}
			else
			{
				list.AddRange(array);
			}
		}
		return list;
	}

	private void SyncDetailMessageFromExternalStatus()
	{
		if (!_awaitingBoardSearchResult || _focusContext != null)
		{
			return;
		}
		string text = (_getExternalStatus?.Invoke() ?? string.Empty).Trim();
		if (_state.Quests.Available.Count > _searchStartAvailableCount)
		{
			_statusMessage = DefaultDetailMessage;
			_awaitingBoardSearchResult = false;
		}
		else if (!string.IsNullOrWhiteSpace(text))
		{
			if (text.IndexOf("No new postings right now", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				_statusMessage = DailyCapDetailMessage;
				_awaitingBoardSearchResult = false;
			}
			else if (text.IndexOf("New posting added to the board", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				_statusMessage = DefaultDetailMessage;
				_awaitingBoardSearchResult = false;
			}
			else if (text.IndexOf("No one has a new posting right now", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				_statusMessage = NoRequestDetailMessage;
				_awaitingBoardSearchResult = false;
			}
			else if (text.IndexOf("No posting was added", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				_statusMessage = NoPostingCreatedDetailMessage;
				_awaitingBoardSearchResult = false;
			}
			else if (IsImmediateBoardGateStatus(text))
			{
				_statusMessage = text;
				_awaitingBoardSearchResult = false;
			}
		}
	}

	private static bool IsImmediateBoardGateStatus(string status)
	{
		return status.IndexOf("Work request already in progress", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("Please wait ", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("Board is full", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("connect failed", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("disabled: missing game client id", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static void DrawButton(SpriteBatch b, Rectangle rect, string text, bool enabled)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), rect.X, rect.Y, rect.Width, rect.Height, enabled ? Color.White : (Color.Gray * 0.8f), 4f, false, -1f);
		Vector2 val = Game1.smallFont.MeasureString(text);
		Vector2 val2 = new Vector2((float)rect.X + ((float)rect.Width - val.X) / 2f, (float)rect.Y + ((float)rect.Height - val.Y) / 2f);
		if (enabled)
		{
			Utility.drawTextWithShadow(b, text, Game1.smallFont, val2, Game1.textColor, 1f, -1f, -1, -1, 0.5f, 3);
		}
		else
		{
			b.DrawString(Game1.smallFont, text, val2, Game1.textColor * 0.4f);
		}
	}

	private void DrawButtonSkinned(SpriteBatch b, Rectangle rect, string text, bool enabled)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		string text2;
		if (rect == _acceptButton)
		{
			text2 = "btn_accept";
		}
		else
		{
			text2 = ((rect == _completeButton) ? "btn_complete" : "btn_toggle");
		}
		string text3 = text.ToUpperInvariant();
		float scale = _skin.FitLabel(text3, FontKind.ButtonLabel, rect.Width - 8);
		Color color;
		if (enabled)
		{
			color = ((text2 == "btn_toggle") ? _skin.Ink : _skin.PlaceOnLabel);
		}
		else
		{
			color = _skin.TagLightText;
		}
		_skin.DrawPart(b, enabled ? (text2 + "_on") : (text2 + "_off"), rect.X - 4, rect.Y - 4);
		_skin.DrawText(b, text3, rect.X + rect.Width / 2, _skin.OpticalCapTop(rect.Y, rect.Height, text3, FontKind.ButtonLabel, scale), FontKind.ButtonLabel, color, shadow: false, 1, scale);
	}

	private string TrimTextToSkinWidth(string text, int maxWidth)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		if (_skin.MeasureText(text, FontKind.Name19) <= maxWidth)
		{
			return text;
		}
		string text2 = text.TrimEnd();
		while (text2.Length > 0 && _skin.MeasureText(text2 + "...", FontKind.Name19) > maxWidth)
		{
			string text3 = text2;
			text2 = text3.Substring(0, text3.Length - 1);
		}
		return string.IsNullOrWhiteSpace(text2) ? "..." : (text2 + "...");
	}

	private List<string> WrapDetailLinesSkin(IEnumerable<string> lines, int width)
	{
		List<string> list = new List<string>();
		foreach (string line in lines)
		{
			string[] array = WrapTextToSkinWidth(line, width);
			if (array.Length == 0)
			{
				list.Add(string.Empty);
			}
			else
			{
				list.AddRange(array);
			}
		}
		return list;
	}

	private string[] WrapTextToSkinWidth(string text, int maxWidth)
	{
		if (string.IsNullOrWhiteSpace(text) || maxWidth <= 0)
		{
			return new string[1] { text ?? string.Empty };
		}
		string[] array = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		List<string> list = new List<string>();
		string text2 = string.Empty;
		string[] array2 = array;
		foreach (string text3 in array2)
		{
			string text4 = (string.IsNullOrEmpty(text2) ? text3 : (text2 + " " + text3));
			if (_skin.MeasureText(text4, FontKind.Body13) <= maxWidth)
			{
				text2 = text4;
				continue;
			}
			if (!string.IsNullOrEmpty(text2))
			{
				list.Add(text2);
				text2 = string.Empty;
			}
			if (_skin.MeasureText(text3, FontKind.Body13) <= maxWidth)
			{
				text2 = text3;
				continue;
			}
			string text5 = string.Empty;
			string text6 = text3;
			for (int j = 0; j < text6.Length; j++)
			{
				char c = text6[j];
				string text7 = text5 + c;
				if (_skin.MeasureText(text7, FontKind.Body13) > maxWidth && text5.Length > 0)
				{
					list.Add(text5);
					text5 = c.ToString();
				}
				else
				{
					text5 = text7;
				}
			}
			text2 = text5;
		}
		if (!string.IsNullOrEmpty(text2))
		{
			list.Add(text2);
		}
		return (list.Count != 0) ? list.ToArray() : new string[1] { string.Empty };
	}

	private static string TrimTextToWidth(SpriteFont font, string text, int maxWidth)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		if (font.MeasureString(text).X <= (float)maxWidth)
		{
			return text;
		}
		string text2 = text.TrimEnd();
		while (text2.Length > 0 && font.MeasureString(text2 + "...").X > (float)maxWidth)
		{
			string text3 = text2;
			text2 = text3.Substring(0, text3.Length - 1);
		}
		return string.IsNullOrWhiteSpace(text2) ? "..." : (text2 + "...");
	}

	private static void DrawCoinIcon(SpriteBatch b, int x, int y)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		b.Draw(Game1.staminaRect, new Rectangle(x, y, 12, 12), new Color(196, 142, 32));
		b.Draw(Game1.staminaRect, new Rectangle(x + 1, y + 1, 10, 10), new Color(233, 190, 77));
		b.Draw(Game1.staminaRect, new Rectangle(x + 3, y + 3, 4, 4), new Color(255, 234, 160));
	}

	private static void DrawClockIcon(SpriteBatch b, int x, int y)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		b.Draw(Game1.staminaRect, new Rectangle(x, y, 12, 12), new Color(60, 50, 40));
		b.Draw(Game1.staminaRect, new Rectangle(x + 1, y + 1, 10, 10), new Color(235, 230, 215));
		b.Draw(Game1.staminaRect, new Rectangle(x + 5, y + 3, 1, 4), new Color(90, 75, 55));
		b.Draw(Game1.staminaRect, new Rectangle(x + 5, y + 5, 3, 1), new Color(90, 75, 55));
	}
}
