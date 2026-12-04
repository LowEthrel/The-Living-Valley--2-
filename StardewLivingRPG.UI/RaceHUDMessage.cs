using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.UI;

internal sealed class RaceHUDMessage : HUDMessage
{
	private const int BlockHeight = 112;

	private const int PlateChromeWidth = 118;

	private const int ScreenEdgeMargin = 16;

	private static readonly float[] FitScales = new float[4] { 1f, 0.875f, 0.75f, 0.6875f };

	private static readonly HashSet<string> FitShrinkLogged = new HashSet<string>(StringComparer.Ordinal);

	private readonly Texture2D _iconTexture;

	private readonly int _spriteRow;

	private readonly bool _animate;

	private readonly double _startMs;

	private readonly IMonitor? _monitor;

	public RaceHUDMessage(string message, Texture2D iconTexture, int spriteRow, bool animate, float timeLeft = 3500f, IMonitor? monitor = null)
		: base(message, timeLeft, false)
	{
		_iconTexture = iconTexture;
		_spriteRow = spriteRow;
		_animate = animate;
		GameTime currentGameTime = Game1.currentGameTime;
		_startMs = ((currentGameTime != null) ? currentGameTime.TotalGameTime.TotalMilliseconds : 0.0);
		_monitor = monitor;
	}

	public override void draw(SpriteBatch b, int i, ref int heightUsed)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_0288: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_0399: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0452: Unknown result type (might be due to invalid IL or missing references)
		//IL_045e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_04aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b7: Unknown result type (might be due to invalid IL or missing references)
		Viewport viewport = Game1.graphics.GraphicsDevice.Viewport;
		Rectangle titleSafeArea = viewport.TitleSafeArea;
		int num = Math.Max(200, titleSafeArea.Width - 118 - 32);
		float num2 = 1f;
		float num3 = Game1.smallFont.MeasureString(base.message ?? "").X;
		float[] fitScales = FitScales;
		foreach (float num4 in fitScales)
		{
			num2 = num4;
			num3 = Game1.smallFont.MeasureString(base.message ?? "").X * num4;
			if (num3 <= (float)num)
			{
				break;
			}
			if (FitShrinkLogged.Add($"hud|{num4:0.###}|{base.message}"))
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log($"RaceHUDMessage: commentary '{base.message}' stepped down to scale {num4:0.###} to fit its {num}px budget.", (LogLevel)0);
				}
			}
		}
		Vector2 val = new Vector2((float)(titleSafeArea.Left + 16), (float)(titleSafeArea.Bottom - 112 - heightUsed - 64));
		heightUsed += 112;
		if (Game1.isOutdoorMapSmallerThanViewport())
		{
			val.X = Math.Max(titleSafeArea.Left + 16, -Game1.uiViewport.X + 16);
		}
		if (Game1.uiViewport.Width < 1400)
		{
			val.Y -= 48f;
		}
		b.Draw(Game1.mouseCursors, val, (Nullable)new Rectangle(293, 360, 26, 24), Color.White * base.transparency, 0f, Vector2.Zero, 4f, (SpriteEffects)0, 1f);
		float num5 = num3;
		b.Draw(Game1.mouseCursors, new Vector2(val.X + 104f, val.Y), (Nullable)new Rectangle(319, 360, 1, 24), Color.White * base.transparency, 0f, Vector2.Zero, new Vector2(num5, 4f), (SpriteEffects)0, 1f);
		b.Draw(Game1.mouseCursors, new Vector2(val.X + 104f + num5, val.Y), (Nullable)new Rectangle(323, 360, 6, 24), Color.White * base.transparency, 0f, Vector2.Zero, 4f, (SpriteEffects)0, 1f);
		val.X += 16f;
		val.Y += 16f;
		Rectangle value = (_animate ? new Rectangle((int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds - _startMs) / 120.0) % 4 * 16, _spriteRow * 16, 16, 16) : new Rectangle(0, 0, 16, 16));
		b.Draw(_iconTexture, val + new Vector2(8f, 8f) * 4f, (Nullable)value, Color.White * base.transparency, 0f, new Vector2(8f, 8f), 4f + Math.Max(0f, (base.timeLeft - 3000f) / 900f), (SpriteEffects)0, 1f);
		val.X += 51f;
		val.Y += 51f;
		if (base.number > 1)
		{
			Utility.drawTinyDigits(base.number, b, val, 3f, 1f, Color.White * base.transparency);
		}
		val.X += 32f;
		val.Y -= 33f;
		Utility.drawTextWithShadow(b, base.message ?? "", Game1.smallFont, val, Game1.textColor * base.transparency, num2, 1f, -1, -1, base.transparency, 3);
	}
}
