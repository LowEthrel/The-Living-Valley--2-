using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

internal sealed class TownSquareMagicianInputMenu : IClickableMenu
{
	private readonly Func<string, bool> _onSubmit;

	private readonly Action<bool> _onClose;

	private readonly DeferredTextBoxActionGate _textActionGate = new DeferredTextBoxActionGate();

	private readonly TextBox _input;

	private bool _inputHasFocus;

	private bool _sessionEnded;

	private bool _closeHandled;

	private bool _playSoundOnClose;

	internal string Text
	{
		get
		{
			return _input.Text ?? string.Empty;
		}
		set
		{
			_input.Text = value ?? string.Empty;
		}
	}

	internal bool HasFocus => _inputHasFocus;

	internal bool SessionEnded => _sessionEnded;

	public TownSquareMagicianInputMenu(Func<string, bool> onSubmit, Action<bool> onClose)
		: base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height, false)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected Obj, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		_onSubmit = onSubmit;
		_onClose = onClose;
		_input = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), (Texture2D)null, Game1.smallFont, Color.Black)
		{
			Selected = true
		};
		_input.limitWidth = false;
		SetInputBounds(new Rectangle(-10000, -10000, 1, 1));
		SetInputFocus(focused: true);
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		base.width = newBounds.Width;
		base.height = newBounds.Height;
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
	}

	public override void performHoverAction(int x, int y)
	{
	}

	public override void receiveKeyPress(Keys key)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Invalid comparison between Unknown and I4
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Invalid comparison between Unknown and I4
		if ((int)key == 13 && !_sessionEnded)
		{
			_textActionGate.ArmSubmit(_input.Text);
		}
		else if ((int)key == 27)
		{
			_textActionGate.ArmClose(_input.Text);
		}
	}

	public override void update(GameTime time)
	{
		((IClickableMenu)this).update(time);
		_input.Update();
		if (_input.Selected != _inputHasFocus)
		{
			_input.Selected = _inputHasFocus;
		}
		if (_inputHasFocus)
		{
			if ((object)Game1.keyboardDispatcher.Subscriber != _input)
			{
				Game1.keyboardDispatcher.Subscriber = (IKeyboardSubscriber)(object)_input;
			}
		}
		else if ((object)Game1.keyboardDispatcher.Subscriber == _input)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
		switch (_textActionGate.Update(_input.Text))
		{
		case DeferredTextAction.Submit:
			Submit();
			break;
		case DeferredTextAction.Close:
			CloseMenu(playSound: true);
			break;
		}
	}

	protected override void cleanupBeforeExit()
	{
		if ((object)Game1.keyboardDispatcher.Subscriber == _input)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
		((IClickableMenu)this).cleanupBeforeExit();
		if (!_closeHandled)
		{
			_closeHandled = true;
			_textActionGate.Clear();
			_onClose(_playSoundOnClose);
		}
	}

	public override void draw(SpriteBatch b)
	{
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	internal void SetInputBounds(Rectangle bounds)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		_input.X = bounds.X;
		_input.Y = bounds.Y;
		_input.Width = bounds.Width;
		_input.Height = bounds.Height;
	}

	internal void SubmitFromHud()
	{
		Submit();
	}

	internal void SetHudFocus(bool focused)
	{
		SetInputFocus(focused);
	}

	private void Submit()
	{
		_textActionGate.Clear();
		string text = _input.Text ?? string.Empty;
		if (string.IsNullOrWhiteSpace(text.Trim()))
		{
			Game1.playSound("cancel", (int?)null);
			return;
		}
		_sessionEnded = _onSubmit(text);
		_input.Text = string.Empty;
		SetInputFocus(!_sessionEnded);
		if (_sessionEnded)
		{
			CloseMenu(playSound: false);
		}
	}

	private void CloseMenu(bool playSound)
	{
		_textActionGate.Clear();
		_playSoundOnClose = playSound;
		if ((object)Game1.keyboardDispatcher.Subscriber == _input)
		{
			Game1.keyboardDispatcher.Subscriber = null;
		}
		((IClickableMenu)this).exitThisMenuNoSound();
	}

	private void SetInputFocus(bool focused)
	{
		if (_sessionEnded)
		{
			focused = false;
		}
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
}
