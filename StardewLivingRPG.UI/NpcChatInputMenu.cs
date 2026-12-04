using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewLivingRPG.Systems;
using StardewLivingRPG.Utils;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public sealed class NpcChatInputMenu : IClickableMenu, IDisposable
{
	private enum PortraitEmotion
	{
		Neutral,
		Happy,
		Content,
		Blush,
		Sad,
		Angry,
		Surprised,
		Worried
	}

	private readonly struct PortraitFrameProfile(int neutral, int happy, int content, int blush, int sad, int angry, int surprised, int worried)
	{
		public int Neutral { get; } = neutral;

		public int Happy { get; } = happy;

		public int Content { get; } = content;

		public int Blush { get; } = blush;

		public int Sad { get; } = sad;

		public int Angry { get; } = angry;

		public int Surprised { get; } = surprised;

		public int Worried { get; } = worried;
	}

	private const int DefaultPortraitFrameSize = 64;

	private const int DefaultPortraitIndexNeutral = 0;

	private const int DefaultPortraitIndexHappy = 1;

	private const int DefaultPortraitIndexSad = 2;

	private const int DefaultPortraitIndexContent = 3;

	private const int DefaultPortraitIndexBlush = 4;

	private const int DefaultPortraitIndexAngry = 5;

	private const int DefaultPortraitIndexSurprised = 7;

	private static readonly BindingFlags NpcPortraitIndexBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly FieldInfo? NpcPortraitNeutralIndexField = typeof(NPC).GetField("portrait_neutral_index", NpcPortraitIndexBindingFlags);

	private static readonly FieldInfo? NpcPortraitHappyIndexField = typeof(NPC).GetField("portrait_happy_index", NpcPortraitIndexBindingFlags);

	private static readonly FieldInfo? NpcPortraitSadIndexField = typeof(NPC).GetField("portrait_sad_index", NpcPortraitIndexBindingFlags);

	private static readonly FieldInfo? NpcPortraitAngryIndexField = typeof(NPC).GetField("portrait_angry_index", NpcPortraitIndexBindingFlags);

	private static readonly FieldInfo? NpcPortraitCustomIndexField = typeof(NPC).GetField("portrait_custom_index", NpcPortraitIndexBindingFlags);

	private static readonly FieldInfo? NpcPortraitBlushIndexField = typeof(NPC).GetField("portrait_blush_index", NpcPortraitIndexBindingFlags);

	private static readonly TimeSpan LivePortraitRefreshInterval = TimeSpan.FromMilliseconds(350.0);

	private static readonly TimeSpan EmotionNeutralDecay = TimeSpan.FromSeconds(8.0);

	private static readonly string[] HappyEmotionTokens = new string[10] { "happy", "glad", "great", "wonderful", "excited", "delighted", "thanks", "thank you", "haha", "heh" };

	private static readonly string[] ContentEmotionTokens = new string[4] { "content", "satisfied", "at ease", "comfortable" };

	private static readonly string[] BlushEmotionTokens = new string[6] { "blush", "blushes", "blushing", "bashful", "shy", "flustered" };

	private static readonly string[] SadEmotionTokens = new string[7] { "sad", "sorry", "down", "unhappy", "regret", "sigh", "disappointed" };

	private static readonly string[] AngryEmotionTokens = new string[8] { "angry", "mad", "furious", "annoyed", "frustrated", "irritated", "grr", "ugh" };

	private static readonly string[] SurprisedEmotionTokens = new string[6] { "wow", "whoa", "really", "what", "surprised", "unexpected" };

	private static readonly string[] WorriedEmotionTokens = new string[11]
	{
		"worried", "concerned", "nervous", "anxious", "unsure", "not sure", "uncertain", "hmm", "pensive", "thoughtful",
		"contemplative"
	};

	private static readonly PortraitFrameProfile DefaultPortraitFrameProfile = new PortraitFrameProfile(0, 1, 3, 4, 2, 5, 7, 2);

	private readonly string _npcDisplayName;

	private readonly string _npcKey;

	private readonly string _portraitAssetName;

	private readonly int _heartLevel;

	private readonly Action<string> _onSend;

	private readonly Func<string?>? _pollIncoming;

	private readonly Func<bool>? _isThinking;

	private readonly Func<NPC?>? _resolveLiveNpc;

	private readonly Func<NPC?, string?, string, int?>? _resolveProfilePortraitIndex;

	public const string ChatNoticeTag = "<notice>";

	private static readonly Color NoticeInk = new Color(150, 62, 48);

	private string? _lastNpcMessage;

	private bool _lastNpcMessageIsNotice;

	private string? _lastPlayerMessage;

	private bool _hasReceivedNpcReplyInSession;

	private int _thinkFrame;

	private readonly TextBox _input;

	private bool _inputHasFocus = true;

	private const int GestureButtonSize = 48;

	private const int GestureButtonInset = 10;

	private const int GestureTraySlotSize = 56;

	private const int GestureTrayPadding = 12;

	private const int IdleGestureIconIndex = 17;

	private static readonly Rectangle DoModeIconSource = new Rectangle(64, 16, 16, 16);

	private static readonly Color ActionInk = new Color(150, 92, 38);

	private static readonly TimeSpan ReactionEmoteDuration = TimeSpan.FromSeconds(3.0);

	private readonly Texture2D _emoteMenuTexture;

	private Rectangle _gestureButtonBounds;

	private Rectangle _gestureTrayBounds;

	private readonly Rectangle[] _gestureTraySlots = new Rectangle[ChatGestureCatalog.All.Length + 1];

	private bool _gestureTrayOpen;

	private bool _gestureButtonHovered;

	private int _hoveredGestureTraySlot = -1;

	private ChatGesture? _pendingGesture;

	private bool _doMode;

	private bool _lastTurnHadAction;

	private ChatGesture? _lastSentGesture;

	private bool _awaitingActionReply;

	private int _npcReactionEmote = -1;

	private DateTime _npcReactionEmoteStartUtc;

	private readonly BoothSkin? _skin;

	private Rectangle _sendButtonBounds;

	private bool _sendButtonHovered;

	private readonly ClickableTextureComponent _closeButton;

	private Texture2D? _fallbackPortraitTexture;

	private Texture2D? _activePortraitTexture;

	private NPC? _activeLiveNpc;

	private Rectangle _portraitSource = new Rectangle(0, 0, 64, 64);

	private PortraitEmotion _currentPortraitEmotion = PortraitEmotion.Neutral;

	private DateTime _lastEmotionUpdateUtc = DateTime.UtcNow;

	private DateTime _nextPortraitRefreshUtc;

	private static readonly Rectangle EmptyHeartSource = new Rectangle(218, 428, 7, 6);

	private static readonly Rectangle FilledHeartSource = new Rectangle(211, 428, 7, 6);

	private const int MenuWidth = 880;

	private const int MenuHeight = 620;

	private const int MainPadding = 50;

	private Rectangle _parchmentRegion;

	private Rectangle _portraitRegion;

	private Rectangle _heartRowRegion;

	private Rectangle _chatRegion;

	private Rectangle _inputRegion;

	private int _chatScrollOffset = 0;

	private int _chatContentHeight = 0;

	private Rectangle _scrollTrackRegion;

	private Rectangle _scrollThumbRegion;

	private bool _scrollThumbHeld = false;

	private int _scrollThumbDragOffset = 0;

	private string? _lastNpcMessageForScroll;

	public string NpcName => _npcDisplayName;

	public string NpcKey => _npcKey;

	public NpcChatInputMenu(string npcName, Action<string> onSend, Func<string?>? pollIncoming = null, Func<bool>? isThinking = null, int heartLevel = 0, string? initialPlayerMessage = null, bool autoSendInitialPlayerMessage = false, string? portraitAssetName = null, string? npcKey = null, Func<NPC?>? resolveLiveNpc = null, Func<NPC?, string?, string, int?>? resolveProfilePortraitIndex = null, BoothSkin? skin = null)
		: base(Game1.uiViewport.Width / 2 - 440, Game1.uiViewport.Height / 2 - 310, 880, 620, true)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Expected Obj, but got Unknown
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Expected Obj, but got Unknown
		_npcDisplayName = npcName;
		_npcKey = (string.IsNullOrWhiteSpace(npcKey) ? npcName : npcKey.Trim());
		_portraitAssetName = (string.IsNullOrWhiteSpace(portraitAssetName) ? _npcKey : portraitAssetName.Trim());
		_heartLevel = Math.Max(0, heartLevel);
		_onSend = onSend;
		_pollIncoming = pollIncoming;
		_isThinking = isThinking;
		_resolveLiveNpc = resolveLiveNpc;
		_resolveProfilePortraitIndex = resolveProfilePortraitIndex;
		_skin = skin;
		_nextPortraitRefreshUtc = DateTime.UtcNow;
		_activePortraitTexture = TryResolveLivePortrait();
		if (_activePortraitTexture == null)
		{
			TryEnsureFallbackPortraitTextureLoaded();
		}
		if (_activePortraitTexture == null)
		{
			_activePortraitTexture = _fallbackPortraitTexture;
		}
		RefreshPortraitTexture(force: true);
		_input = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), (Texture2D)null, Game1.smallFont, Color.Black)
		{
			Selected = true
		};
		_input.limitWidth = false;
		_emoteMenuTexture = Game1.content.Load<Texture2D>("LooseSprites\\EmoteMenu");
		_closeButton = new ClickableTextureComponent(new Rectangle(0, 0, 48, 48), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), 4f, false);
		RecalculateLayout();
		SetInputFocus(focused: true);
		if (!string.IsNullOrWhiteSpace(initialPlayerMessage))
		{
			string obj = (_lastPlayerMessage = initialPlayerMessage.Trim());
			_lastNpcMessage = null;
			if (autoSendInitialPlayerMessage)
			{
				_onSend(obj);
			}
		}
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
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		base.xPositionOnScreen = Game1.uiViewport.Width / 2 - 440;
		base.yPositionOnScreen = Game1.uiViewport.Height / 2 - 310;
		base.width = 880;
		base.height = 620;
		int num = 14;
		int num2 = 68;
		int num3 = 100;
		int num4 = 32;
		int num5 = 60;
		int num6 = base.xPositionOnScreen + 50;
		int num7 = base.yPositionOnScreen + 50;
		int num8 = base.width - 100;
		int num9 = base.height - 100;
		int num10 = num9 - num2 - num - num5;
		_parchmentRegion = new Rectangle(num6, num7 + num5, num8, num10);
		int num11 = 256;
		int num12 = 32;
		_portraitRegion = new Rectangle(_parchmentRegion.X + num12, _parchmentRegion.Y + (_parchmentRegion.Height - num11) / 2, num11, num11);
		int num13 = 24;
		int num14 = _portraitRegion.Right + 32;
		_chatRegion = new Rectangle(num14, _parchmentRegion.Y + 32, _parchmentRegion.Right - num14 - 32 - num13 - 8, _parchmentRegion.Height - 64);
		_scrollTrackRegion = new Rectangle(_chatRegion.Right + 8, _chatRegion.Y, num13, _chatRegion.Height);
		_heartRowRegion = new Rectangle(_portraitRegion.X, _portraitRegion.Bottom + 12, _portraitRegion.Width, 32);
		_inputRegion = new Rectangle(num6, _parchmentRegion.Bottom + num, num8 - num3 - num4, num2);
		_input.X = _inputRegion.X;
		_input.Y = _inputRegion.Y;
		_input.Width = _inputRegion.Width;
		_input.Height = _inputRegion.Height;
		_gestureButtonBounds = new Rectangle(_inputRegion.X + 10, _inputRegion.Y + (_inputRegion.Height - 48) / 2, 48, 48);
		int num15 = 80;
		_gestureTrayBounds = new Rectangle(_inputRegion.X, _inputRegion.Y - num15 - 6, _gestureTraySlots.Length * 56 + 24, num15);
		for (int i = 0; i < _gestureTraySlots.Length; i++)
		{
			_gestureTraySlots[i] = new Rectangle(_gestureTrayBounds.X + 12 + i * 56, _gestureTrayBounds.Y + 12, 56, 56);
		}
		((ClickableComponent)_closeButton).bounds = new Rectangle(base.xPositionOnScreen + base.width - 48, base.yPositionOnScreen + 64, 48, 48);
		_sendButtonBounds = new Rectangle(_inputRegion.Right + num4, _inputRegion.Y, num3, _inputRegion.Height);
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		((IClickableMenu)this).receiveLeftClick(x, y, playSound);
		if (_gestureTrayOpen)
		{
			for (int i = 0; i < _gestureTraySlots.Length; i++)
			{
				if (_gestureTraySlots[i].Contains(x, y))
				{
					SelectGestureTraySlot(i);
					return;
				}
			}
			_gestureTrayOpen = false;
			if (_gestureTrayBounds.Contains(x, y) || _gestureButtonBounds.Contains(x, y))
			{
				SetInputFocus(focused: true);
				return;
			}
		}
		else if (_gestureButtonBounds.Contains(x, y))
		{
			_gestureTrayOpen = true;
			Game1.playSound("shwip", (int?)null);
			SetInputFocus(focused: true);
			return;
		}
		if (_scrollThumbRegion.Contains(x, y) && CanScroll())
		{
			_scrollThumbHeld = true;
			_scrollThumbDragOffset = y - _scrollThumbRegion.Y;
		}
		else if (_scrollTrackRegion.Contains(x, y) && CanScroll())
		{
			if (y < _scrollThumbRegion.Y)
			{
				ScrollBy(-_chatRegion.Height / 2);
			}
			else if (y > _scrollThumbRegion.Bottom)
			{
				ScrollBy(_chatRegion.Height / 2);
			}
		}
		else if (_sendButtonBounds.Contains(x, y))
		{
			Submit();
			SetInputFocus(focused: true);
		}
		else if (((ClickableComponent)_closeButton).containsPoint(x, y))
		{
			CloseMenu();
			Game1.playSound("bigDeSelect", (int?)null);
		}
		else if (_inputRegion.Contains(x, y))
		{
			SetInputFocus(focused: true);
		}
		else
		{
			SetInputFocus(focused: false);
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
			int num4 = Math.Max(0, _chatContentHeight - _chatRegion.Height);
			_chatScrollOffset = (int)(num3 * (float)num4);
		}
	}

	public override void releaseLeftClick(int x, int y)
	{
		((IClickableMenu)this).releaseLeftClick(x, y);
		_scrollThumbHeld = false;
	}

	public override void receiveScrollWheelAction(int direction)
	{
		((IClickableMenu)this).receiveScrollWheelAction(direction);
		if (_chatRegion.Contains(Game1.getMouseX(), Game1.getMouseY()) || _scrollTrackRegion.Contains(Game1.getMouseX(), Game1.getMouseY()))
		{
			ScrollBy(-direction * Game1.smallFont.LineSpacing * 2);
		}
	}

	private void SelectGestureTraySlot(int slot)
	{
		if (slot < ChatGestureCatalog.All.Length)
		{
			ChatGesture chatGesture = ChatGestureCatalog.All[slot];
			_pendingGesture = ((_pendingGesture == chatGesture) ? null : chatGesture);
			_doMode = false;
		}
		else
		{
			_doMode = !_doMode;
			_pendingGesture = null;
		}
		_gestureTrayOpen = false;
		Game1.playSound("smallSelect", (int?)null);
		SetInputFocus(focused: true);
	}

	private bool CanScroll()
	{
		return _chatContentHeight > _chatRegion.Height;
	}

	private void ScrollBy(int delta)
	{
		int max = Math.Max(0, _chatContentHeight - _chatRegion.Height);
		_chatScrollOffset = Math.Clamp(_chatScrollOffset + delta, 0, max);
	}

	public override void performHoverAction(int x, int y)
	{
		((IClickableMenu)this).performHoverAction(x, y);
		_sendButtonHovered = _sendButtonBounds.Contains(x, y);
		_closeButton.tryHover(x, y, 0.1f);
		_gestureButtonHovered = _gestureButtonBounds.Contains(x, y);
		_hoveredGestureTraySlot = -1;
		if (!_gestureTrayOpen)
		{
			return;
		}
		for (int i = 0; i < _gestureTraySlots.Length; i++)
		{
			if (_gestureTraySlots[i].Contains(x, y))
			{
				_hoveredGestureTraySlot = i;
			}
		}
	}

	public override void receiveKeyPress(Keys key)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Invalid comparison between Unknown and I4
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Invalid comparison between Unknown and I4
		if ((int)key == 13)
		{
			Submit();
		}
		else if ((int)key == 27)
		{
			if (_gestureTrayOpen)
			{
				_gestureTrayOpen = false;
				return;
			}
			CloseMenu();
			Game1.playSound("bigDeSelect", (int?)null);
		}
	}

	public override void update(GameTime time)
	{
		((IClickableMenu)this).update(time);
		_input.Update();
		RefreshPortraitTexture();
		if (_input.Selected != _inputHasFocus)
		{
			_input.Selected = _inputHasFocus;
		}
		if (_inputHasFocus && (object)Game1.keyboardDispatcher.Subscriber != _input)
		{
			Game1.keyboardDispatcher.Subscriber = (IKeyboardSubscriber)(object)_input;
		}
		_thinkFrame++;
		if (_currentPortraitEmotion != PortraitEmotion.Neutral && DateTime.UtcNow - _lastEmotionUpdateUtc >= EmotionNeutralDecay && !IsThinking())
		{
			SetPortraitEmotion(PortraitEmotion.Neutral);
		}
		if (_pollIncoming == null)
		{
			return;
		}
		string text = _pollIncoming();
		if (text != null && text.StartsWith("<notice>", StringComparison.Ordinal))
		{
			_awaitingActionReply = false;
			_lastTurnHadAction = false;
			string text2 = text;
			int length = "<notice>".Length;
			_lastNpcMessage = text2.Substring(length, text2.Length - length).Trim();
			_lastNpcMessageIsNotice = true;
			_lastNpcMessageForScroll = _lastNpcMessage;
			_chatScrollOffset = Math.Max(0, _chatContentHeight - _chatRegion.Height);
		}
		else
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				return;
			}
			(string Message, PortraitEmotion? ExplicitEmotion) tuple = ParseIncomingNpcMessage(text);
			string item = tuple.Message;
			PortraitEmotion? item2 = tuple.ExplicitEmotion;
			bool flag = !_hasReceivedNpcReplyInSession && !_awaitingActionReply;
			PortraitEmotion? portraitEmotion = ResolveStageDirectionEmotion(item);
			bool hasValue = portraitEmotion.HasValue;
			bool flag2 = hasValue;
			if (flag2)
			{
				bool flag3 = ((!item2.HasValue || item2.GetValueOrDefault() == PortraitEmotion.Neutral) ? true : false);
				flag2 = flag3;
			}
			PortraitEmotion portraitEmotion2 = (flag2 ? portraitEmotion.Value : ((!flag) ? (item2 ?? InferEmotionFromText(item)) : PortraitEmotion.Neutral));
			if (_awaitingActionReply && portraitEmotion2 == PortraitEmotion.Neutral)
			{
				portraitEmotion2 = ResolveNeutralActionReplyEmotion(item);
			}
			SetPortraitEmotion(portraitEmotion2);
			_hasReceivedNpcReplyInSession = true;
			if (_awaitingActionReply)
			{
				_awaitingActionReply = false;
				_npcReactionEmote = ResolveReactionEmote(portraitEmotion2, _lastSentGesture);
				_npcReactionEmoteStartUtc = DateTime.UtcNow;
				if (_npcReactionEmote >= 0)
				{
					Game1.playSound("dwop", (int?)null);
				}
			}
			if (item != _lastNpcMessageForScroll)
			{
				_lastNpcMessage = item;
				_lastNpcMessageIsNotice = false;
				_lastNpcMessageForScroll = item;
				_chatScrollOffset = Math.Max(0, _chatContentHeight - _chatRegion.Height);
			}
		}
	}

	private static int ResolveReactionEmote(PortraitEmotion emotion, ChatGesture? gesture)
	{
		if (1 == 0)
		{
		}
		int result;
		switch (emotion)
		{
		case PortraitEmotion.Happy:
		case PortraitEmotion.Content:
			result = 32;
			break;
		case PortraitEmotion.Blush:
			result = ((gesture?.Id == "hug") ? 20 : 60);
			break;
		case PortraitEmotion.Sad:
			result = 28;
			break;
		case PortraitEmotion.Angry:
			result = 12;
			break;
		case PortraitEmotion.Surprised:
			result = 16;
			break;
		case PortraitEmotion.Worried:
			result = 40;
			break;
		default:
			result = -1;
			break;
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private (string Message, PortraitEmotion? ExplicitEmotion) ParseIncomingNpcMessage(string raw)
	{
		string text = (raw ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return (Message: string.Empty, ExplicitEmotion: null);
		}
		PortraitEmotion? explicitEmotion = null;
		while (true)
		{
			Match match = Regex.Match(text, "^\\<(?<tag>[^>]+)\\>\\s*", RegexOptions.CultureInvariant);
			if (!match.Success || match.Length <= 0)
			{
				break;
			}
			string value = match.Groups["tag"].Value;
			if (TryParseEmotionTag(value, out var emotion))
			{
				explicitEmotion = emotion;
			}
			string text2 = text;
			int length = match.Length;
			text = text2.Substring(length, text2.Length - length).TrimStart();
		}
		text = StripInlineEmotionTags(text, ref explicitEmotion);
		if (!string.IsNullOrWhiteSpace(_npcDisplayName))
		{
			string text3 = _npcDisplayName.Trim();
			if (!string.IsNullOrWhiteSpace(text3) && text.StartsWith(text3 + ":", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = text;
				int length = text3.Length + 1;
				text = text2.Substring(length, text2.Length - length).TrimStart();
			}
		}
		return (Message: text, ExplicitEmotion: explicitEmotion);
	}

	private void RefreshPortraitTexture(bool force = false)
	{
		DateTime utcNow = DateTime.UtcNow;
		if (force || !(utcNow < _nextPortraitRefreshUtc))
		{
			_nextPortraitRefreshUtc = utcNow + LivePortraitRefreshInterval;
			Texture2D val = TryResolveLivePortrait();
			if (val == null)
			{
				TryEnsureFallbackPortraitTextureLoaded();
			}
			_activePortraitTexture = val ?? _activePortraitTexture ?? _fallbackPortraitTexture;
			UpdatePortraitSourceRect();
		}
	}

	private Texture2D? TryResolveLivePortrait()
	{
		if (_resolveLiveNpc == null)
		{
			_activeLiveNpc = null;
			return null;
		}
		try
		{
			_activeLiveNpc = _resolveLiveNpc();
			NPC? activeLiveNpc = _activeLiveNpc;
			return (activeLiveNpc != null) ? activeLiveNpc.Portrait : null;
		}
		catch
		{
			_activeLiveNpc = null;
			return null;
		}
	}

	private void TryEnsureFallbackPortraitTextureLoaded()
	{
		if (_fallbackPortraitTexture != null || string.IsNullOrWhiteSpace(_portraitAssetName))
		{
			return;
		}
		try
		{
			_fallbackPortraitTexture = Game1.content.Load<Texture2D>("Portraits\\" + _portraitAssetName);
		}
		catch
		{
			_fallbackPortraitTexture = null;
		}
	}

	private void SetPortraitEmotion(PortraitEmotion emotion)
	{
		if (_currentPortraitEmotion == emotion)
		{
			_lastEmotionUpdateUtc = DateTime.UtcNow;
			return;
		}
		_currentPortraitEmotion = emotion;
		_lastEmotionUpdateUtc = DateTime.UtcNow;
		UpdatePortraitSourceRect();
	}

	private void UpdatePortraitSourceRect()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = _activePortraitTexture ?? _fallbackPortraitTexture;
		if (val == null)
		{
			_portraitSource = new Rectangle(0, 0, 64, 64);
			return;
		}
		PortraitFrameProfile fallbackProfile = ResolvePortraitFrameProfile(_activeLiveNpc);
		int num = ResolveDesiredPortraitFrameIndex(_currentPortraitEmotion, fallbackProfile);
		int num2 = ResolvePortraitFrameSize(val, _activeLiveNpc);
		int num3 = Math.Max(1, val.Width / num2);
		int num4 = Math.Max(1, val.Height / num2);
		int num5 = Math.Max(1, num3 * num4);
		int num6 = ((fallbackProfile.Neutral >= 0 && fallbackProfile.Neutral < num5) ? fallbackProfile.Neutral : 0);
		int num7 = ((num >= 0 && num < num5) ? num : num6);
		int num8 = num7 % num3 * num2;
		int num9 = num7 / num3 * num2;
		if (num8 + num2 > val.Width || num9 + num2 > val.Height)
		{
			num8 = 0;
			num9 = 0;
		}
		_portraitSource = new Rectangle(num8, num9, num2, num2);
	}

	private static int ResolvePortraitFrameSize(Texture2D texture, NPC? npc)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		if (npc != null)
		{
			try
			{
				Rectangle mugShotSourceRect = npc.getMugShotSourceRect();
				if (mugShotSourceRect.Width > 0 && mugShotSourceRect.Height > 0 && mugShotSourceRect.Width == mugShotSourceRect.Height)
				{
					return mugShotSourceRect.Width;
				}
			}
			catch
			{
			}
		}
		int num = texture.Width / 2;
		if (num >= 64 && texture.Width % 2 == 0 && texture.Height % num == 0)
		{
			return num;
		}
		if (texture.Width >= 64 && texture.Height >= 64)
		{
			return 64;
		}
		return Math.Max(1, Math.Min(texture.Width, texture.Height));
	}

	private static int GetPortraitFrameIndex(PortraitEmotion emotion, PortraitFrameProfile profile)
	{
		if (1 == 0)
		{
		}
		int result = emotion switch
		{
			PortraitEmotion.Happy => profile.Happy, 
			PortraitEmotion.Content => profile.Content, 
			PortraitEmotion.Blush => profile.Blush, 
			PortraitEmotion.Sad => profile.Sad, 
			PortraitEmotion.Worried => profile.Worried, 
			PortraitEmotion.Angry => profile.Angry, 
			PortraitEmotion.Surprised => profile.Surprised, 
			_ => profile.Neutral, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private int ResolveDesiredPortraitFrameIndex(PortraitEmotion emotion, PortraitFrameProfile fallbackProfile)
	{
		if (_resolveProfilePortraitIndex != null)
		{
			try
			{
				int? num = _resolveProfilePortraitIndex(_activeLiveNpc, _portraitAssetName, NormalizeEmotionKey(emotion));
				if (num.HasValue && num.Value >= 0)
				{
					return num.Value;
				}
			}
			catch
			{
			}
		}
		return GetPortraitFrameIndex(emotion, fallbackProfile);
	}

	private static string NormalizeEmotionKey(PortraitEmotion emotion)
	{
		if (1 == 0)
		{
		}
		string result = emotion switch
		{
			PortraitEmotion.Neutral => "neutral", 
			PortraitEmotion.Happy => "happy", 
			PortraitEmotion.Content => "content", 
			PortraitEmotion.Blush => "blush", 
			PortraitEmotion.Sad => "sad", 
			PortraitEmotion.Angry => "angry", 
			PortraitEmotion.Surprised => "surprised", 
			PortraitEmotion.Worried => "worried", 
			_ => "neutral", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static PortraitFrameProfile ResolvePortraitFrameProfile(NPC? npc)
	{
		if (npc == null)
		{
			return DefaultPortraitFrameProfile;
		}
		int neutral = ResolvePortraitIndexOrDefault(npc, NpcPortraitNeutralIndexField, 0, allowZero: true);
		int happy = ResolvePortraitIndexOrDefault(npc, NpcPortraitHappyIndexField, 1, allowZero: false);
		int num = ResolvePortraitIndexOrDefault(npc, NpcPortraitSadIndexField, 2, allowZero: false);
		int angry = ResolvePortraitIndexOrDefault(npc, NpcPortraitAngryIndexField, 5, allowZero: false);
		int num2 = ResolvePortraitIndexOrDefault(npc, NpcPortraitCustomIndexField, 3, allowZero: false);
		int num3 = ResolvePortraitIndexOrDefault(npc, NpcPortraitBlushIndexField, 4, allowZero: false);
		int worried = ((num2 > 0) ? num2 : num);
		int content = ((num2 > 0) ? num2 : num3);
		int blush = ((num3 > 0) ? num3 : num2);
		return new PortraitFrameProfile(neutral, happy, content, blush, num, angry, 7, worried);
	}

	private static int ResolvePortraitIndexOrDefault(NPC npc, FieldInfo? field, int fallbackIndex, bool allowZero)
	{
		if ((object)field == null)
		{
			return fallbackIndex;
		}
		try
		{
			if (field.GetValue(npc) is int num && true && (num > 0 || (allowZero && num == 0)))
			{
				return num;
			}
		}
		catch
		{
		}
		return fallbackIndex;
	}

	private PortraitEmotion ResolveNeutralActionReplyEmotion(string message)
	{
		PortraitEmotion portraitEmotion = InferEmotionFromText(message);
		if (portraitEmotion != PortraitEmotion.Neutral)
		{
			return portraitEmotion;
		}
		string text = _lastSentGesture?.MirroredEmotion ?? string.Empty;
		PortraitEmotion emotion;
		return (text.Length > 0 && TryParseEmotionTag("emotion:" + text, out emotion)) ? emotion : PortraitEmotion.Neutral;
	}

	private static PortraitEmotion? ResolveStageDirectionEmotion(string message)
	{
		if (!PlayerChatAction.TrySplitLeading(message, out string action, out string _))
		{
			return null;
		}
		string text = PlayerChatAction.InferStageDirectionMood(action);
		PortraitEmotion emotion;
		return (text.Length > 0 && TryParseEmotionTag("emotion:" + text, out emotion)) ? new PortraitEmotion?(emotion) : ((PortraitEmotion?)null);
	}

	private static bool TryParseEmotionTag(string rawTag, out PortraitEmotion emotion)
	{
		emotion = PortraitEmotion.Neutral;
		if (string.IsNullOrWhiteSpace(rawTag))
		{
			return false;
		}
		string text = rawTag.Trim().ToLowerInvariant();
		if (text.StartsWith("emotion:", StringComparison.Ordinal))
		{
			string text2 = text;
			int length = "emotion:".Length;
			text = text2.Substring(length, text2.Length - length).Trim();
			text = text.Replace("_", string.Empty, StringComparison.Ordinal);
			if (1 == 0)
			{
			}
			PortraitEmotion portraitEmotion;
			switch (text)
			{
			case "neutral":
			case "calm":
				portraitEmotion = PortraitEmotion.Neutral;
				break;
			case "happy":
			case "glad":
			case "cheerful":
			case "smile":
				portraitEmotion = PortraitEmotion.Happy;
				break;
			case "content":
				portraitEmotion = PortraitEmotion.Content;
				break;
			case "blush":
			case "blushes":
			case "blushing":
			case "bashful":
			case "shy":
			case "flustered":
				portraitEmotion = PortraitEmotion.Blush;
				break;
			case "sad":
			case "down":
			case "unhappy":
				portraitEmotion = PortraitEmotion.Sad;
				break;
			case "angry":
			case "mad":
			case "annoyed":
			case "frustrated":
				portraitEmotion = PortraitEmotion.Angry;
				break;
			case "surprised":
			case "shock":
				portraitEmotion = PortraitEmotion.Surprised;
				break;
			case "worried":
			case "concerned":
			case "nervous":
			case "anxious":
			case "unsure":
			case "pensive":
			case "thoughtful":
			case "contemplative":
				portraitEmotion = PortraitEmotion.Worried;
				break;
			default:
				portraitEmotion = PortraitEmotion.Neutral;
				break;
			}
			if (1 == 0)
			{
			}
			emotion = portraitEmotion;
			return true;
		}
		return false;
	}

	private static string StripInlineEmotionTags(string raw, ref PortraitEmotion? explicitEmotion)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return string.Empty;
		}
		PortraitEmotion? resolvedEmotion = explicitEmotion;
		string input = Regex.Replace(raw, "<\\s*emotion\\s*:\\s*(?<value>[a-zA-Z_]+)\\s*>", (Match match) =>
		{
			string value = match.Groups["value"].Value;
			if (TryParseEmotionTag("emotion:" + value, out var emotion))
			{
				resolvedEmotion = emotion;
			}
			return string.Empty;
		}, RegexOptions.CultureInvariant);
		explicitEmotion = resolvedEmotion;
		return Regex.Replace(input, "\\s{2,}", " ", RegexOptions.CultureInvariant).Trim();
	}

	private static PortraitEmotion InferEmotionFromText(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return PortraitEmotion.Neutral;
		}
		string text2 = text.Trim().ToLowerInvariant();
		if (ContainsAnyToken(text2, AngryEmotionTokens))
		{
			return PortraitEmotion.Angry;
		}
		if (ContainsAnyToken(text2, SadEmotionTokens))
		{
			return PortraitEmotion.Sad;
		}
		if (ContainsAnyToken(text2, WorriedEmotionTokens))
		{
			return PortraitEmotion.Worried;
		}
		if (ContainsAnyToken(text2, BlushEmotionTokens))
		{
			return PortraitEmotion.Blush;
		}
		if (ContainsAnyToken(text2, ContentEmotionTokens))
		{
			return PortraitEmotion.Content;
		}
		if (ContainsAnyToken(text2, HappyEmotionTokens))
		{
			return PortraitEmotion.Happy;
		}
		if (ContainsAnyToken(text2, SurprisedEmotionTokens) || text2.Contains("?!", StringComparison.Ordinal))
		{
			return PortraitEmotion.Surprised;
		}
		return PortraitEmotion.Neutral;
	}

	private static bool ContainsAnyToken(string normalizedText, string[] tokens)
	{
		foreach (string value in tokens)
		{
			if (normalizedText.Contains(value, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	public override void draw(SpriteBatch b)
	{
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		Game1.drawDialogueBox(base.xPositionOnScreen, base.yPositionOnScreen, base.width, base.height, false, true, (string)null, false, true, -1, -1, -1);
		DrawParchment(b);
		DrawNpcHeader(b);
		DrawPortrait(b);
		DrawHeartRow(b);
		DrawConversationText(b);
		DrawScrollbar(b);
		DrawInputBox(b);
		DrawGestureButton(b);
		_closeButton.draw(b);
		int num = (_sendButtonHovered ? 1 : 0);
		string text = I18n.Get("npc_chat.button.send", "SEND");
		if (_skin != null)
		{
			bool flag = !string.IsNullOrWhiteSpace(_input.Text) || (object)_pendingGesture != null;
			string text2 = text.ToUpperInvariant();
			float scale = _skin.FitLabel(text2, FontKind.ButtonLabel, _sendButtonBounds.Width - 8);
			Color color = (flag ? _skin.PlaceOnLabel : _skin.TagLightText);
			_skin.DrawPart(b, flag ? "btn_send_on" : "btn_send_off", _sendButtonBounds.X - 4 + num, _sendButtonBounds.Y - 4 + num);
			_skin.DrawText(b, text2, _sendButtonBounds.X + num + _sendButtonBounds.Width / 2, _skin.OpticalCapTop(_sendButtonBounds.Y + num, _sendButtonBounds.Height, text2, FontKind.ButtonLabel, scale), FontKind.ButtonLabel, color, shadow: false, 1, scale);
		}
		else
		{
			IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), _sendButtonBounds.X + num, _sendButtonBounds.Y + num, _sendButtonBounds.Width, _sendButtonBounds.Height, Color.White, 1f, false, -1f);
			Vector2 val = Game1.smallFont.MeasureString(text);
			Vector2 val2 = new Vector2((float)(_sendButtonBounds.X + num) + ((float)_sendButtonBounds.Width - val.X) / 2f, (float)(_sendButtonBounds.Y + num) + (float)(_sendButtonBounds.Height - Game1.smallFont.LineSpacing) / 2f);
			Color val3 = (_sendButtonHovered ? Game1.textColor : (Game1.textColor * 0.85f));
			Utility.drawTextWithShadow(b, text, Game1.smallFont, val2, val3, 1f, -1f, -1, -1, 1f, 3);
		}
		DrawGestureTray(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
		string text3 = ResolveGestureTooltip();
		if (!string.IsNullOrWhiteSpace(text3))
		{
			IClickableMenu.drawHoverText(b, text3, Game1.smallFont, 0, 0, -1, (string)null, -1, (string[])null, (Item)null, 0, (string)null, -1, -1, -1, 1f, (CraftingRecipe)null, (IList<Item>)null, (Texture2D)null, (Nullable)null, (Nullable)null, (Nullable)null, 1f, -1, -1);
		}
	}

	private string? ResolveGestureTooltip()
	{
		if (_gestureTrayOpen && _hoveredGestureTraySlot >= 0)
		{
			return (_hoveredGestureTraySlot < ChatGestureCatalog.All.Length) ? ChatGestureCatalog.All[_hoveredGestureTraySlot].Label : I18n.Get("npc_chat.action.something_else", "Something else...");
		}
		if (!_gestureTrayOpen && _gestureButtonHovered)
		{
			if ((object)_pendingGesture != null)
			{
				return _pendingGesture.Label;
			}
			return _doMode ? I18n.Get("npc_chat.action.something_else", "Something else...") : I18n.Get("npc_chat.action.button", "Gestures");
		}
		return null;
	}

	private void DrawGestureButton(SpriteBatch b)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		Rectangle value = (_doMode ? DoModeIconSource : EmoteMenu.GetEmoteNonBubbleSpriteRect(_pendingGesture?.EmoteMenuIconIndex ?? 17));
		bool flag = _doMode || (object)_pendingGesture != null;
		float num = ((flag || _gestureButtonHovered || _gestureTrayOpen) ? 1f : 0.7f);
		int num2 = ((_gestureButtonHovered && !_gestureTrayOpen) ? (-2) : 0);
		b.Draw(_emoteMenuTexture, new Rectangle(_gestureButtonBounds.X, _gestureButtonBounds.Y + num2, 48, 48), (Nullable)value, Color.White * num);
		if (flag)
		{
			DrawOutline(b, _gestureButtonBounds, new Color(221, 148, 25), 2);
		}
	}

	private void DrawGestureTray(SpriteBatch b)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		if (!_gestureTrayOpen)
		{
			return;
		}
		IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), _gestureTrayBounds.X, _gestureTrayBounds.Y, _gestureTrayBounds.Width, _gestureTrayBounds.Height, Color.White, 1f, true, -1f);
		int num = 4;
		for (int i = 0; i < _gestureTraySlots.Length; i++)
		{
			Rectangle val = _gestureTraySlots[i];
			bool flag = i == ChatGestureCatalog.All.Length;
			bool flag2 = (flag ? _doMode : (_pendingGesture == ChatGestureCatalog.All[i]));
			Rectangle value = (flag ? DoModeIconSource : EmoteMenu.GetEmoteNonBubbleSpriteRect(ChatGestureCatalog.All[i].EmoteMenuIconIndex));
			int num2 = ((i == _hoveredGestureTraySlot) ? (-3) : 0);
			b.Draw(_emoteMenuTexture, new Rectangle(val.X + num, val.Y + num + num2, 48, 48), (Nullable)value, Color.White);
			if (flag2)
			{
				DrawOutline(b, new Rectangle(val.X + num - 2, val.Y + num - 2, 52, 52), new Color(221, 148, 25), 2);
			}
		}
	}

	private static void DrawOutline(SpriteBatch b, Rectangle bounds, Color color, int thickness)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
		b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
		b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
		b.Draw(Game1.staminaRect, new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
	}

	private void DrawNpcReactionEmote(SpriteBatch b)
	{
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		if (_npcReactionEmote >= 0)
		{
			TimeSpan timeSpan = DateTime.UtcNow - _npcReactionEmoteStartUtc;
			if (!(timeSpan >= ReactionEmoteDuration))
			{
				int num = (int)timeSpan.TotalMilliseconds;
				int num2 = (int)ReactionEmoteDuration.TotalMilliseconds - 240;
				int num3;
				if (num < 240)
				{
					num3 = num / 60;
				}
				else
				{
					num3 = ((num < num2) ? (_npcReactionEmote + (num - 240) / 250 % 4) : Math.Max(0, 3 - (num - num2) / 60));
				}
				Texture2D emoteSpriteSheet = Game1.emoteSpriteSheet;
				Rectangle value = new Rectangle(num3 * 16 % emoteSpriteSheet.Width, num3 * 16 / emoteSpriteSheet.Width * 16, 16, 16);
				b.Draw(emoteSpriteSheet, new Rectangle(_portraitRegion.Right - 72, _portraitRegion.Y + 8, 64, 64), (Nullable)value, Color.White);
			}
		}
	}

	private void DrawNpcHeader(SpriteBatch b)
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		string text = (string.IsNullOrWhiteSpace(_npcDisplayName) ? I18n.Get("npc_chat.npc.fallback_name", "Villager") : _npcDisplayName);
		float num = Math.Max((float)_parchmentRegion.Y + 10f, (float)(_portraitRegion.Y - Game1.smallFont.LineSpacing) - 12f);
		if (_skin != null)
		{
			float num2 = _skin.MeasureText(text, FontKind.Name19);
			float num3 = (float)_portraitRegion.X + ((float)_portraitRegion.Width - num2) / 2f;
			_skin.DrawText(b, text, (int)num3, (int)num, FontKind.Name19, _skin.TitleInk);
		}
		else
		{
			Vector2 val = Game1.smallFont.MeasureString(text);
			float num4 = (float)_portraitRegion.X + ((float)_portraitRegion.Width - val.X) / 2f;
			Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2(num4, num), new Color(72, 46, 24), 1f, -1f, -1, -1, 1f, 3);
		}
	}

	private void DrawHeartRow(SpriteBatch b)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Clamp(_heartLevel, 0, 10);
		int num2 = EmptyHeartSource.Width * 3;
		int num3 = EmptyHeartSource.Height * 3;
		int num4 = num2 * 10 + 27;
		int num5 = _heartRowRegion.X + (_heartRowRegion.Width - num4) / 2;
		int num6 = _heartRowRegion.Y + (_heartRowRegion.Height - num3) / 2;
		for (int i = 0; i < 10; i++)
		{
			Rectangle value = ((i < num) ? FilledHeartSource : EmptyHeartSource);
			b.Draw(Game1.mouseCursors, new Rectangle(num5 + (num2 + 3) * i, num6, num2, num3), (Nullable)value, Color.White);
		}
	}

	private void DrawParchment(SpriteBatch b)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		b.Draw(Game1.staminaRect, _parchmentRegion, new Color(250, 227, 180));
		int num = 2;
		Color val = new Color(104, 46, 41);
		b.Draw(Game1.staminaRect, new Rectangle(_parchmentRegion.X, _parchmentRegion.Y, _parchmentRegion.Width, num), val);
		b.Draw(Game1.staminaRect, new Rectangle(_parchmentRegion.X, _parchmentRegion.Bottom - num, _parchmentRegion.Width, num), val);
		b.Draw(Game1.staminaRect, new Rectangle(_parchmentRegion.X, _parchmentRegion.Y, num, _parchmentRegion.Height), val);
		b.Draw(Game1.staminaRect, new Rectangle(_parchmentRegion.Right - num, _parchmentRegion.Y, num, _parchmentRegion.Height), val);
	}

	private void DrawPortrait(SpriteBatch b)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		b.Draw(Game1.staminaRect, _portraitRegion, new Color(133, 89, 56));
		Texture2D val = _activePortraitTexture ?? _fallbackPortraitTexture;
		if (val != null)
		{
			b.Draw(val, _portraitRegion, (Nullable)_portraitSource, Color.White);
		}
		else if (!TryDrawNpcSpriteFallback(b))
		{
			Vector2 val2 = Game1.dialogueFont.MeasureString("?");
			Vector2 val3 = new Vector2((float)_portraitRegion.Center.X - val2.X / 2f, (float)_portraitRegion.Center.Y - val2.Y / 2f);
			b.DrawString(Game1.dialogueFont, "?", val3, new Color(240, 220, 180) * 0.8f);
		}
		int num = 4;
		b.Draw(Game1.staminaRect, new Rectangle(_portraitRegion.X - num, _portraitRegion.Y - num, _portraitRegion.Width + num * 2, num), new Color(104, 46, 41));
		b.Draw(Game1.staminaRect, new Rectangle(_portraitRegion.X - num, _portraitRegion.Bottom, _portraitRegion.Width + num * 2, num), new Color(104, 46, 41));
		b.Draw(Game1.staminaRect, new Rectangle(_portraitRegion.X - num, _portraitRegion.Y - num, num, _portraitRegion.Height + num * 2), new Color(104, 46, 41));
		b.Draw(Game1.staminaRect, new Rectangle(_portraitRegion.Right, _portraitRegion.Y - num, num, _portraitRegion.Height + num * 2), new Color(104, 46, 41));
		DrawNpcReactionEmote(b);
	}

	private bool TryDrawNpcSpriteFallback(SpriteBatch b)
	{
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		NPC activeLiveNpc = _activeLiveNpc;
		if (((activeLiveNpc != null) ? ((Character)activeLiveNpc).Sprite : null) == null)
		{
			return false;
		}
		Texture2D val = null;
		try
		{
			AnimatedSprite sprite = ((Character)activeLiveNpc).Sprite;
			Type type = ((object)sprite).GetType();
			object? obj = type.GetProperty("Texture", NpcPortraitIndexBindingFlags)?.GetValue(sprite);
			Texture2D val2 = (Texture2D)((obj is Texture2D) ? obj : null);
			if (val2 != null)
			{
				val = val2;
			}
			else
			{
				object? obj2 = type.GetField("Texture", NpcPortraitIndexBindingFlags)?.GetValue(sprite);
				Texture2D val3 = (Texture2D)((obj2 is Texture2D) ? obj2 : null);
				if (val3 != null)
				{
					val = val3;
				}
			}
		}
		catch
		{
			return false;
		}
		if (val == null)
		{
			return false;
		}
		Rectangle val4 = ResolveNpcSpriteFallbackSourceRect(activeLiveNpc, val);
		if (val4.Width <= 0 || val4.Height <= 0)
		{
			return false;
		}
		if (val4.Right > val.Width || val4.Bottom > val.Height)
		{
			return false;
		}
		b.Draw(val, _portraitRegion, (Nullable)val4, Color.White);
		return true;
	}

	private static Rectangle ResolveNpcSpriteFallbackSourceRect(NPC npc, Texture2D spriteTexture)
	{
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (((object)((Character)npc).Sprite).GetType().GetProperty("SourceRect", NpcPortraitIndexBindingFlags)?.GetValue(((Character)npc).Sprite) is Rectangle val && val.Width > 0 && val.Height > 0 && val.Right <= spriteTexture.Width && val.Bottom <= spriteTexture.Height)
			{
				return val;
			}
		}
		catch
		{
		}
		int num = Math.Max(1, Math.Min(spriteTexture.Width, ((Character)npc).Sprite.SpriteWidth));
		int num2 = Math.Max(1, Math.Min(spriteTexture.Height, ((Character)npc).Sprite.SpriteHeight));
		return new Rectangle(0, 0, num, num2);
	}

	private void DrawConversationText(SpriteBatch b)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Expected Obj, but got Unknown
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		float num = _chatRegion.X;
		float num2 = _chatRegion.Y;
		float num3 = _chatRegion.Width;
		Color val = new Color(60, 40, 20);
		Color val2 = new Color(110, 110, 110);
		(string[]? playerActionLines, string[]? playerLines, string[]? npcActionLines, string[]? npcLines) wrappedLines = GetWrappedLines(num3, out var separatorSpace);
		string[] item = wrappedLines.playerActionLines;
		string[] item2 = wrappedLines.playerLines;
		string[] item3 = wrappedLines.npcActionLines;
		string[] item4 = wrappedLines.npcLines;
		_chatContentHeight = CalculateContentHeight(item, item2, item3, item4, separatorSpace);
		UpdateScrollThumbRegion();
		num2 -= (float)_chatScrollOffset;
		Rectangle scissorRectangle = Game1.graphics.GraphicsDevice.ScissorRectangle;
		RasterizerState val3 = new RasterizerState
		{
			ScissorTestEnable = true
		};
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, val3, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = _chatRegion;
		bool flag = item != null || item2 != null;
		if (item != null)
		{
			string[] array = item;
			foreach (string text in array)
			{
				b.DrawString(Game1.smallFont, text, new Vector2(num, num2), ActionInk * 0.85f);
				num2 += (float)Game1.smallFont.LineSpacing;
			}
		}
		if (item2 != null)
		{
			string text2 = I18n.Get("npc_chat.label.you", "You: ");
			Vector2 val4 = Game1.smallFont.MeasureString(text2);
			b.DrawString(Game1.smallFont, text2, new Vector2(num, num2), val2);
			for (int j = 0; j < item2.Length; j++)
			{
				float num4 = ((j == 0) ? (num + val4.X) : num);
				b.DrawString(Game1.smallFont, item2[j], new Vector2(num4, num2), val2);
				num2 += (float)Game1.smallFont.LineSpacing;
			}
		}
		if (flag)
		{
			num2 += (float)separatorSpace;
		}
		if (flag && (item3 != null || item4 != null || IsThinking()))
		{
			b.Draw(Game1.staminaRect, new Rectangle((int)num, (int)num2 - 8, (int)num3, 1), Color.BurlyWood * 0.8f);
		}
		if (item3 != null)
		{
			string[] array2 = item3;
			foreach (string text3 in array2)
			{
				b.DrawString(Game1.smallFont, text3, new Vector2(num, num2), ActionInk);
				num2 += (float)(Game1.smallFont.LineSpacing + 4);
			}
		}
		if (item4 != null)
		{
			string[] array3 = item4;
			foreach (string text4 in array3)
			{
				b.DrawString(Game1.smallFont, text4, new Vector2(num, num2), _lastNpcMessageIsNotice ? NoticeInk : val);
				num2 += (float)(Game1.smallFont.LineSpacing + 4);
			}
		}
		else if (item3 == null && IsThinking())
		{
			int count = _thinkFrame / 20 % 4;
			string text5 = I18n.Get("npc_chat.label.thinking", "Thinking") + new string('.', count);
			b.DrawString(Game1.smallFont, text5, new Vector2(num, num2), val * 0.6f);
		}
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, (RasterizerState)null, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = scissorRectangle;
	}

	private (string[]? playerActionLines, string[]? playerLines, string[]? npcActionLines, string[]? npcLines) GetWrappedLines(float width, out int separatorSpace)
	{
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		separatorSpace = 16;
		string[] item = null;
		string[] item2 = null;
		string[] item3 = null;
		string[] item4 = null;
		if (_lastPlayerMessage != null)
		{
			string text = _lastPlayerMessage;
			if (PlayerChatAction.TrySplitLeading(_lastPlayerMessage, out string action, out string rest))
			{
				item = TextWrapHelper.WrapText(Game1.smallFont, action, width);
				text = rest;
			}
			text = WithoutActionMarks(text);
			if (!string.IsNullOrWhiteSpace(text))
			{
				string text2 = I18n.Get("npc_chat.label.you", "You: ");
				Vector2 val = Game1.smallFont.MeasureString(text2);
				item2 = TextWrapHelper.WrapText(Game1.smallFont, text, width - val.X);
			}
		}
		if (_lastNpcMessage != null)
		{
			string text3 = _lastNpcMessage;
			if (PlayerChatAction.TrySplitLeading(_lastNpcMessage, out string action2, out string rest2))
			{
				item3 = TextWrapHelper.WrapText(Game1.smallFont, action2, width);
				text3 = rest2;
			}
			text3 = WithoutActionMarks(text3);
			if (!string.IsNullOrWhiteSpace(text3))
			{
				item4 = TextWrapHelper.WrapText(Game1.smallFont, text3, width);
			}
		}
		return (playerActionLines: item, playerLines: item2, npcActionLines: item3, npcLines: item4);
	}

	private static string WithoutActionMarks(string text)
	{
		return Regex.Replace(text.Replace("*", string.Empty, StringComparison.Ordinal), "\\s{2,}", " ", RegexOptions.CultureInvariant).Trim();
	}

	private int CalculateContentHeight(string[]? playerActionLines, string[]? playerLines, string[]? npcActionLines, string[]? npcLines, int separatorSpace)
	{
		int num = 0;
		if (playerActionLines != null)
		{
			num += playerActionLines.Length * Game1.smallFont.LineSpacing;
		}
		if (playerLines != null)
		{
			num += playerLines.Length * Game1.smallFont.LineSpacing;
		}
		if (playerActionLines != null || playerLines != null)
		{
			num += separatorSpace;
		}
		if (npcActionLines != null)
		{
			num += npcActionLines.Length * (Game1.smallFont.LineSpacing + 4);
		}
		if (npcLines != null)
		{
			num += npcLines.Length * (Game1.smallFont.LineSpacing + 4);
		}
		else if (npcActionLines == null && IsThinking())
		{
			num += Game1.smallFont.LineSpacing;
		}
		return num;
	}

	private void UpdateScrollThumbRegion()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		if (_chatContentHeight <= _chatRegion.Height)
		{
			_scrollThumbRegion = Rectangle.Empty;
			return;
		}
		int num = _chatContentHeight - _chatRegion.Height;
		float num2 = (float)_chatRegion.Height / (float)_chatContentHeight;
		int num3 = Math.Max(20, (int)((float)_scrollTrackRegion.Height * num2));
		float num4 = ((num > 0) ? ((float)_chatScrollOffset / (float)num) : 0f);
		int num5 = _scrollTrackRegion.Y + (int)((float)(_scrollTrackRegion.Height - num3) * num4);
		_scrollThumbRegion = new Rectangle(_scrollTrackRegion.X + 4, num5, _scrollTrackRegion.Width - 8, num3);
	}

	private void DrawScrollbar(SpriteBatch b)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		if (CanScroll())
		{
			b.Draw(Game1.staminaRect, _scrollTrackRegion, new Color(139, 90, 43) * 0.3f);
			Color val = (_scrollThumbHeld ? new Color(221, 148, 25) : new Color(191, 118, 15));
			b.Draw(Game1.staminaRect, _scrollThumbRegion, val);
		}
	}

	private bool IsThinking()
	{
		return _isThinking != null && _isThinking();
	}

	private void DrawInputBox(SpriteBatch b)
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		if (_skin != null)
		{
			_skin.DrawPart(b, "input_plate", _inputRegion.X - 4, _inputRegion.Y - 4);
		}
		else
		{
			IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), _inputRegion.X, _inputRegion.Y, _inputRegion.Width, _inputRegion.Height, Color.White, 1f, false, -1f);
		}
		string text = _input.Text ?? "";
		int num = 70;
		float maxWidth = _inputRegion.Width - num - 16;
		string[] array = TextWrapHelper.WrapText(Game1.smallFont, text, maxWidth);
		int num2 = 1;
		int num3 = Math.Max(0, array.Length - num2);
		float num4 = _inputRegion.X + num;
		float num5 = _inputRegion.Y + 14;
		if (array.Length == 0 && _doMode)
		{
			b.DrawString(Game1.smallFont, I18n.Get("npc_chat.action.placeholder", "What do you do?"), new Vector2(num4, num5), ActionInk * 0.6f);
		}
		Color val = (_doMode ? ActionInk : Color.Black);
		for (int i = num3; i < array.Length; i++)
		{
			b.DrawString(Game1.smallFont, array[i], new Vector2(num4, num5), val);
			num5 += (float)Game1.smallFont.LineSpacing;
		}
		if (_inputHasFocus && _thinkFrame / 30 % 2 == 0)
		{
			string text2 = ((array.Length != 0) ? array[^1] : "");
			float num6 = num4 + Game1.smallFont.MeasureString(text2).X + 2f;
			float num7 = num5 - (float)Game1.smallFont.LineSpacing + 2f;
			if (array.Length == 0)
			{
				num7 = _inputRegion.Y + 12;
			}
			b.Draw(Game1.staminaRect, new Rectangle((int)num6, (int)num7, 2, Game1.smallFont.LineSpacing - 2), Color.Black);
		}
	}

	private void Submit()
	{
		string text = _input.Text?.Trim() ?? string.Empty;
		string text2 = (_doMode ? PlayerChatAction.Compose(text, null) : PlayerChatAction.Compose(_pendingGesture?.ActionText, text));
		if (string.IsNullOrWhiteSpace(text2))
		{
			Game1.playSound("cancel", (int?)null);
			return;
		}
		_lastTurnHadAction = PlayerChatAction.TrySplitLeading(text2, out string _, out string _);
		_lastSentGesture = (_doMode ? null : _pendingGesture);
		_awaitingActionReply = _lastTurnHadAction;
		_npcReactionEmote = -1;
		_pendingGesture = null;
		_doMode = false;
		_gestureTrayOpen = false;
		_lastPlayerMessage = text2;
		_lastNpcMessage = null;
		_lastNpcMessageForScroll = null;
		_chatScrollOffset = 0;
		_onSend(text2);
		_input.Text = string.Empty;
		Game1.playSound("smallSelect", (int?)null);
	}

	private void PlayAfterChatEmoteBeat()
	{
		if (!_lastTurnHadAction)
		{
			return;
		}
		_lastTurnHadAction = false;
		string farmerEmote = _lastSentGesture?.FarmerEmote;
		if (farmerEmote != null)
		{
			DelayedAction.functionAfterDelay((Action)(() =>
			{
				Farmer player = Game1.player;
				if (player != null)
				{
					player.performPlayerEmote(farmerEmote);
				}
			}), 150);
		}
		NPC npc = _activeLiveNpc ?? _resolveLiveNpc?.Invoke();
		int reactionEmote = _npcReactionEmote;
		if (npc != null && reactionEmote >= 0 && ((Character)npc).currentLocation == Game1.currentLocation)
		{
			DelayedAction.functionAfterDelay((Action)(() =>
			{
				((Character)npc).doEmote(reactionEmote, true);
			}), 750);
		}
	}

	private void CloseMenu()
	{
		if ((object)Game1.keyboardDispatcher.Subscriber == _input)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
		((IClickableMenu)this).exitThisMenuNoSound();
	}

	protected override void cleanupBeforeExit()
	{
		ReleaseKeyboardFocus();
		PlayAfterChatEmoteBeat();
		((IClickableMenu)this).cleanupBeforeExit();
	}

	public void Dispose()
	{
		ReleaseKeyboardFocus();
	}

	private void ReleaseKeyboardFocus()
	{
		_inputHasFocus = false;
		_input.Selected = false;
		if ((object)Game1.keyboardDispatcher.Subscriber == _input)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
	}

	private void SetInputFocus(bool focused)
	{
		_inputHasFocus = focused;
		_input.Selected = focused;
		if (focused)
		{
			_input.SelectMe();
			if ((object)Game1.keyboardDispatcher.Subscriber != _input)
			{
				Game1.keyboardDispatcher.Subscriber = (IKeyboardSubscriber)(object)_input;
			}
		}
		else if ((object)Game1.keyboardDispatcher.Subscriber == _input)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
	}

	static NpcChatInputMenu()
	{
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0341: Unknown result type (might be due to invalid IL or missing references)
		//IL_0352: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
	}
}
