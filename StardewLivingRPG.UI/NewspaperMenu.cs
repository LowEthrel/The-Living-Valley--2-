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

public sealed class NewspaperMenu : IClickableMenu
{
	private readonly NewspaperIssue? _issue;

	private readonly BoothSkin? _skin;

	private readonly ClickableTextureComponent _closeButton;

	private Rectangle _paperRect;

	private Rectangle _contentViewport;

	private Rectangle _scrollTrackRegion;

	private Rectangle _scrollThumbRegion;

	private int _contentScrollOffset;

	private int _contentHeight;

	private bool _scrollThumbHeld;

	private int _scrollThumbDragOffset;

	private const int MenuWidth = 640;

	private const int MenuHeight = 822;

	private const int MastheadHeight = 124;

	private const int PaperInsetX = 32;

	private const int PaperInsetTop = 44;

	private const int PaperInsetBottom = 32;

	private const int ContentHorizontalPadding = 30;

	private const int ContentBottomPadding = 20;

	private const int ContentTopSpacingBelowMasthead = 20;

	private const int ScrollBarWidth = 24;

	private const int ScrollBarGap = 8;

	private const int MinScrollBottomCompensationPixels = 2;

	private const int ArticleTitleLineAdvancePixels = 30;

	private const int ArticleBodyLineAdvancePixels = 26;

	private const int DefaultPortraitFrameSize = 64;

	public NewspaperMenu(NewspaperIssue? issue, BoothSkin? skin = null)
		: base(Game1.uiViewport.Width / 2 - 320, Game1.uiViewport.Height / 2 - 411, 640, 822, true)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected Obj, but got Unknown
		_issue = issue;
		_skin = skin;
		_closeButton = new ClickableTextureComponent(Rectangle.Empty, Game1.mouseCursors, new Rectangle(337, 494, 12, 12), 4f, false);
		RecalculateLayout(recenter: true);
	}

	public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		((IClickableMenu)this).gameWindowSizeChanged(oldBounds, newBounds);
		RecalculateLayout(recenter: false);
	}

	private void RecalculateLayout(bool recenter)
	{
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		if (recenter)
		{
			base.xPositionOnScreen = Game1.uiViewport.Width / 2 - 320;
			base.yPositionOnScreen = Game1.uiViewport.Height / 2 - 411;
		}
		base.width = 640;
		base.height = 822;
		_paperRect = new Rectangle(base.xPositionOnScreen + 32, base.yPositionOnScreen + 44, base.width - 64, base.height - 76);
		int num = _paperRect.Y + 124 + 20;
		_contentViewport = new Rectangle(_paperRect.X + 30, num, _paperRect.Width - 60 - 8 - 24, _paperRect.Bottom - num - 20);
		_scrollTrackRegion = new Rectangle(_contentViewport.Right + 8, _contentViewport.Y, 24, _contentViewport.Height);
		((ClickableComponent)_closeButton).bounds = new Rectangle(base.xPositionOnScreen + base.width - 56, base.yPositionOnScreen + 28, 32, 32);
		ClampScrollOffset();
		UpdateScrollThumbRegion();
	}

	public override void performHoverAction(int x, int y)
	{
		((IClickableMenu)this).performHoverAction(x, y);
		_closeButton.tryHover(x, y, 0.1f);
	}

	public override void receiveLeftClick(int x, int y, bool playSound = true)
	{
		((IClickableMenu)this).receiveLeftClick(x, y, playSound);
		if (_scrollThumbRegion.Contains(x, y) && CanScroll())
		{
			_scrollThumbHeld = true;
			_scrollThumbDragOffset = y - _scrollThumbRegion.Y;
		}
		else if (_scrollTrackRegion.Contains(x, y) && CanScroll())
		{
			if (y < _scrollThumbRegion.Y)
			{
				ScrollBy(-_contentViewport.Height / 2);
			}
			else if (y > _scrollThumbRegion.Bottom)
			{
				ScrollBy(_contentViewport.Height / 2);
			}
		}
		else if (((ClickableComponent)_closeButton).containsPoint(x, y))
		{
			((IClickableMenu)this).exitThisMenu(playSound);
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
			int maxScrollOffset = GetMaxScrollOffset();
			_contentScrollOffset = (int)(num3 * (float)maxScrollOffset);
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
		if (_contentViewport.Contains(Game1.getMouseX(), Game1.getMouseY()) || _scrollTrackRegion.Contains(Game1.getMouseX(), Game1.getMouseY()))
		{
			ScrollBy(-direction * Game1.smallFont.LineSpacing * 2);
		}
	}

	public override void draw(SpriteBatch b)
	{
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		if (_skin == null)
		{
			DrawLegacy(b);
			return;
		}
		_skin.DrawPart(b, "frame_shadow", base.xPositionOnScreen + 6, base.yPositionOnScreen + 7);
		_skin.DrawPart(b, "frame", base.xPositionOnScreen, base.yPositionOnScreen);
		_skin.DrawPart(b, "paper_face", _paperRect.X - 4, _paperRect.Y - 4);
		if (_issue == null)
		{
			DrawErrorSkinned(b, _paperRect);
			_skin.DrawPart(b, "close_x", ((ClickableComponent)_closeButton).bounds.X - 4, ((ClickableComponent)_closeButton).bounds.Y - 4);
			((IClickableMenu)this).drawMouse(b, false, -1);
			return;
		}
		DrawMastheadSkinned(b, _paperRect);
		int y = _contentViewport.Y;
		int num = DrawContentSkinned(null, _paperRect, _contentViewport.X, _contentViewport.Width, y, draw: false);
		_contentHeight = Math.Max(0, num - y);
		ClampScrollOffset();
		UpdateScrollThumbRegion();
		DrawContentClippedSkinned(b);
		DrawScrollbarSkinned(b);
		_skin.DrawPart(b, "close_x", ((ClickableComponent)_closeButton).bounds.X - 4, ((ClickableComponent)_closeButton).bounds.Y - 4);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private void DrawLegacy(SpriteBatch b)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		Game1.drawDialogueBox(base.xPositionOnScreen, base.yPositionOnScreen, base.width, base.height, false, true, (string)null, false, true, -1, -1, -1);
		b.Draw(Game1.staminaRect, _paperRect, new Color(250, 228, 187));
		if (_issue == null)
		{
			DrawError(b, _paperRect);
			_closeButton.draw(b);
			((IClickableMenu)this).drawMouse(b, false, -1);
			return;
		}
		DrawMasthead(b, _paperRect);
		int y = _contentViewport.Y;
		int num = DrawContent(null, _paperRect, _contentViewport.X, _contentViewport.Width, y, draw: false);
		_contentHeight = Math.Max(0, num - y);
		ClampScrollOffset();
		UpdateScrollThumbRegion();
		DrawContentClipped(b);
		DrawScrollbar(b);
		_closeButton.draw(b);
		((IClickableMenu)this).drawMouse(b, false, -1);
	}

	private bool CanScroll()
	{
		return _contentHeight > _contentViewport.Height;
	}

	private void ScrollBy(int delta)
	{
		int maxScrollOffset = GetMaxScrollOffset();
		_contentScrollOffset = Math.Clamp(_contentScrollOffset + delta, 0, maxScrollOffset);
		UpdateScrollThumbRegion();
	}

	private void ClampScrollOffset()
	{
		int maxScrollOffset = GetMaxScrollOffset();
		_contentScrollOffset = Math.Clamp(_contentScrollOffset, 0, maxScrollOffset);
	}

	private int GetMaxScrollOffset()
	{
		int num = _contentHeight - _contentViewport.Height;
		if (num <= 0)
		{
			return 0;
		}
		return num + GetScrollBottomCompensationPixels();
	}

	private int GetScrollBottomCompensationPixels()
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		if (_skin != null)
		{
			(float, float) tuple = _skin.InkBox("ygp", FontKind.Name19, 1f);
			int num = (int)Math.Ceiling(tuple.Item2 - tuple.Item1);
			int num2 = Math.Max(0, num - 26);
			return Math.Max(2, num2 + 1);
		}
		int num3 = (int)Math.Ceiling(Game1.smallFont.MeasureString("ygp").Y);
		int num4 = Math.Max(0, num3 - 26);
		return Math.Max(2, num4 + 1);
	}

	private void UpdateScrollThumbRegion()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		if (!CanScroll())
		{
			_scrollThumbRegion = Rectangle.Empty;
			return;
		}
		int maxScrollOffset = GetMaxScrollOffset();
		float num = (float)_contentViewport.Height / (float)_contentHeight;
		int num2 = Math.Max(20, (int)((float)_scrollTrackRegion.Height * num));
		float num3 = ((maxScrollOffset > 0) ? ((float)_contentScrollOffset / (float)maxScrollOffset) : 0f);
		int num4 = _scrollTrackRegion.Y + (int)((float)(_scrollTrackRegion.Height - num2) * num3);
		_scrollThumbRegion = new Rectangle(_scrollTrackRegion.X + 4, num4, _scrollTrackRegion.Width - 8, num2);
	}

	private void DrawContentClipped(SpriteBatch b)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		Rectangle scissorRectangle = Game1.graphics.GraphicsDevice.ScissorRectangle;
		RasterizerState val = new RasterizerState
		{
			ScissorTestEnable = true
		};
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, val, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = _contentViewport;
		DrawContent(b, _paperRect, _contentViewport.X, _contentViewport.Width, _contentViewport.Y - _contentScrollOffset, draw: true);
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, (RasterizerState)null, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = scissorRectangle;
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

	private void DrawContentClippedSkinned(SpriteBatch b)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		Rectangle scissorRectangle = Game1.graphics.GraphicsDevice.ScissorRectangle;
		RasterizerState val = new RasterizerState
		{
			ScissorTestEnable = true
		};
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, val, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = _contentViewport;
		DrawContentSkinned(b, _paperRect, _contentViewport.X, _contentViewport.Width, _contentViewport.Y - _contentScrollOffset, draw: true);
		b.End();
		b.Begin((SpriteSortMode)0, BlendState.AlphaBlend, SamplerState.PointClamp, (DepthStencilState)null, (RasterizerState)null, (Effect)null, (Nullable)null);
		Game1.graphics.GraphicsDevice.ScissorRectangle = scissorRectangle;
	}

	private void DrawScrollbarSkinned(SpriteBatch b)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		if (CanScroll())
		{
			BoothSkin skin = _skin;
			b.Draw(Game1.staminaRect, new Rectangle(_scrollTrackRegion.Center.X - 2, _scrollTrackRegion.Y + 2, 4, _scrollTrackRegion.Height - 4), skin.NewsBodyInk * 0.2f);
			b.Draw(Game1.staminaRect, new Rectangle(_scrollThumbRegion.Center.X - 3, _scrollThumbRegion.Y, 6, _scrollThumbRegion.Height), _scrollThumbHeld ? skin.TitleInk : skin.NewsDatelineInk);
		}
	}

	private int DrawArticlesSkinned(SpriteBatch? b, Rectangle paperRect, int contentX, int contentWidth, int startY, bool draw)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		if (_issue?.Articles == null || _issue.Articles.Count == 0)
		{
			return startY;
		}
		BoothSkin skin = _skin;
		int num = startY;
		num += 10;
		if (draw && b != null)
		{
			skin.DrawPartStretched(b, "rule_hair", new Rectangle(paperRect.X + 20, num, paperRect.Width - 40, 1));
		}
		num += 15;
		if (draw && b != null)
		{
			skin.DrawText(b, I18n.Get("newspaper.section.community_news", "Community News"), contentX, num, FontKind.Name19, skin.DeepBlue);
		}
		num += 40;
		int y = num;
		for (int i = 0; i < _issue.Articles.Count; i++)
		{
			NewspaperArticle article = _issue.Articles[i];
			DrawArticleSkinned(b, article, contentX, ref y, contentWidth, draw);
			if (i < _issue.Articles.Count - 1)
			{
				y += 16;
			}
		}
		return y;
	}

	private void DrawArticleSkinned(SpriteBatch? b, NewspaperArticle article, int x, ref int y, int maxWidth, bool draw)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Unknown result type (might be due to invalid IL or missing references)
		BoothSkin skin = _skin;
		int num = 40;
		int num2 = y + 4;
		if (draw && b != null && article.IsOpinion)
		{
			b.Draw(Game1.staminaRect, new Rectangle(x, num2, num, num), skin.NewsPortraitPlate);
			PixelIcons.Quill.Draw(b, x + (num - PixelIcons.Quill.Size * 2) / 2, num2 + (num - PixelIcons.Quill.Size * 2) / 2, 2);
		}
		else if (draw && b != null && !string.IsNullOrEmpty(article.SourceNpc) && article.SourceNpc != "Debug")
		{
			try
			{
				GameLocation currentLocation = Game1.currentLocation;
				TownProfile townProfile = TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
				string text = ResolveBylinePortraitNpc(article.SourceNpc, townProfile);
				NPC characterFromName = Game1.getCharacterFromName(text, true, false);
				if (((characterFromName != null) ? characterFromName.Portrait : null) != null)
				{
					Rectangle value = ResolveNewspaperPortraitSourceRect(characterFromName);
					b.Draw(Game1.staminaRect, new Rectangle(x, num2, num, num), skin.NewsPortraitPlate);
					b.Draw(characterFromName.Portrait, new Rectangle(x, num2, num, num), (Nullable)value, Color.White);
				}
			}
			catch
			{
			}
		}
		int x2 = x + num + 8;
		if (draw && b != null && !string.IsNullOrEmpty(article.SourceNpc))
		{
			GameLocation currentLocation2 = Game1.currentLocation;
			TownProfile townProfile2 = TownProfileResolver.ResolveForLocation((currentLocation2 != null) ? currentLocation2.Name : null);
			string sourceNpc = article.SourceNpc;
			if (1 == 0)
			{
			}
			string text2;
			if (sourceNpc == "Debug")
			{
				text2 = I18n.Get("newspaper.byline.anonymous", "Anonymous");
			}
			else if (article.IsOpinion)
			{
				text2 = I18n.Get("newspaper.byline.opinion", "Editor's Corner, opinion");
			}
			else if (IsEditorByline(article.SourceNpc, townProfile2))
			{
				text2 = I18n.Get("newspaper.byline.editor", "Elliott Thoreau");
			}
			else
			{
				text2 = ((!article.IsNpcPublished) ? article.SourceNpc : I18n.Get("newspaper.byline.villager_talk", "Town talk from {{name}}, not confirmed", new
				{
					name = article.SourceNpc
				}));
			}
			if (1 == 0)
			{
			}
			string text3 = text2;
			skin.DrawText(b, text3, x2, y + 12, FontKind.Body13, skin.Ink);
		}
		y += 52;
		string[] array = WrapSkin(article.Title, FontKind.Name26, maxWidth);
		string[] array2 = array;
		foreach (string text4 in array2)
		{
			if (draw && b != null)
			{
				skin.DrawText(b, text4, x, y, FontKind.Name26, skin.Ink);
			}
			y += skin.LineAdvance(30, text4, FontKind.Name26, 1f);
		}
		y += 8;
		string[] array3 = WrapSkin(article.Content, FontKind.Name19, maxWidth);
		string[] array4 = array3;
		foreach (string text5 in array4)
		{
			if (draw && b != null)
			{
				skin.DrawText(b, text5, x, y, FontKind.Name19, skin.NewsBodyInk);
			}
			y += skin.LineAdvance(26, text5, FontKind.Name19, 1f);
		}
	}

	private void DrawMastheadSkinned(SpriteBatch b, Rectangle paperRect)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		BoothSkin skin = _skin;
		int x = paperRect.Center.X;
		int num = paperRect.Y + 18;
		GameLocation currentLocation = Game1.currentLocation;
		TownProfile townProfile = TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
		string text = I18n.Get("newspaper.title", townProfile.NewspaperTitle);
		float num2 = (skin.HasCjkRun(text, FontKind.Title) ? 0.9375f : 1f);
		float scale = 0.6875f;
		float[] array = new float[4] { num2, 0.875f, 0.75f, 0.6875f };
		foreach (float num3 in array)
		{
			if (skin.MeasureText(text, FontKind.Title, num3) <= paperRect.Width - 128)
			{
				scale = num3;
				break;
			}
		}
		skin.DrawText(b, text, x, num, FontKind.Title, skin.TitleInk, shadow: false, 1, scale);
		int absoluteDay = _issue?.Day ?? 1;
		string text2 = CalendarDisplayHelper.FormatSeasonDayYearShort(absoluteDay);
		string text3 = I18n.Get("newspaper.subtitle", "Vol. 1 - " + text2 + " - Price: Free", new
		{
			date = text2
		});
		int num4 = paperRect.Width - 56;
		string[] array2 = ((skin.MeasureText(text3, FontKind.Body13) > num4) ? WrapSkin(text3, FontKind.Body13, num4) : new string[1] { text3 });
		int num5 = num + 45;
		string[] array3 = array2;
		foreach (string text4 in array3)
		{
			skin.DrawText(b, text4, x, num5, FontKind.Body13, skin.NewsDatelineInk, shadow: false, 1);
			num5 += skin.LineAdvance(Game1.smallFont.LineSpacing + 1, text4, FontKind.Body13, 1f);
		}
		int num6 = num5 + 6;
		skin.DrawPartStretched(b, "rule_double", new Rectangle(paperRect.X + 20, num6, paperRect.Width - 40, 5));
	}

	private int DrawContentSkinned(SpriteBatch? b, Rectangle paperRect, int contentX, int contentMaxWidth, int startY, bool draw)
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		if (_issue == null)
		{
			return startY;
		}
		BoothSkin skin = _skin;
		int num = startY;
		string text = _issue.Headline ?? I18n.Get("newspaper.headline.fallback", "Breaking News");
		float scale = (skin.HasCjkRun(text, FontKind.Title) ? 1.6666666f : 1f);
		string[] array = WrapSkin(text, FontKind.Title, contentMaxWidth, scale);
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			if (draw && b != null)
			{
				skin.DrawText(b, text2, contentX, num, FontKind.Title, skin.TitleInk, shadow: false, 0, scale);
			}
			num += skin.LineAdvance(40, text2, FontKind.Title, scale);
		}
		num += 10;
		List<string> list = BuildRenderedSections();
		if (list.Count > 0)
		{
			for (int j = 0; j < list.Count; j++)
			{
				string text3 = list[j];
				string[] array3 = WrapSkin(text3, FontKind.Name19, contentMaxWidth);
				string[] array4 = array3;
				foreach (string text4 in array4)
				{
					if (draw && b != null)
					{
						skin.DrawText(b, text4, contentX, num, FontKind.Name19, skin.NewsBodyInk);
					}
					num += skin.LineAdvance(26, text4, FontKind.Name19, 1f);
				}
				if (j < list.Count - 1)
				{
					num += 16;
				}
			}
		}
		num += 10;
		if (draw && b != null)
		{
			skin.DrawPartStretched(b, "rule_hair", new Rectangle(paperRect.X + 20, num, paperRect.Width - 40, 1));
		}
		num += 20;
		List<string> list2 = BuildRenderedPredictiveHints();
		if (list2.Count > 0)
		{
			if (draw && b != null)
			{
				skin.DrawText(b, I18n.Get("newspaper.section.market_outlook", "Market Outlook"), contentX, num, FontKind.Name19, skin.Firebrick);
			}
			num += 30;
			for (int l = 0; l < list2.Count; l++)
			{
				string text5 = list2[l];
				int num2 = skin.MeasureText("- ", FontKind.Name19);
				string[] array5 = WrapSkin(text5, FontKind.Name19, Math.Max(1, contentMaxWidth - num2 - 10));
				for (int m = 0; m < array5.Length; m++)
				{
					if (draw && b != null)
					{
						string text6 = ((m == 0) ? ("- " + array5[m]) : array5[m]);
						int x = ((m == 0) ? (contentX + 10) : (contentX + 10 + num2));
						skin.DrawText(b, text6, x, num, FontKind.Name19, skin.NewsBodyInk);
					}
					num += skin.LineAdvance(26, array5[m], FontKind.Name19, 1f);
				}
				if (l < list2.Count - 1)
				{
					num += 4;
				}
			}
		}
		return DrawArticlesSkinned(b, paperRect, contentX, contentMaxWidth, num, draw);
	}

	private void DrawErrorSkinned(SpriteBatch b, Rectangle paperRect)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		BoothSkin skin = _skin;
		string text = I18n.Get("newspaper.empty.no_issue", "No issue available today.");
		skin.DrawText(b, text, paperRect.Center.X, skin.OpticalCapTop(paperRect.Y, paperRect.Height, text, FontKind.Odds26, 1f), FontKind.Odds26, skin.Ink, shadow: false, 1);
	}

	private string[] WrapSkin(string text, FontKind kind, int maxWidth, float scale = 1f)
	{
		return _skin.Wrap(text, kind, maxWidth, scale);
	}

	private int DrawArticles(SpriteBatch? b, Rectangle paperRect, int contentX, int contentWidth, int startY, bool draw)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		if (_issue?.Articles == null || _issue.Articles.Count == 0)
		{
			return startY;
		}
		int num = startY;
		num += 10;
		if (draw && b != null)
		{
			b.Draw(Game1.staminaRect, new Rectangle(paperRect.X + 20, num, paperRect.Width - 40, 1), Color.Black * 0.3f);
		}
		num += 15;
		if (draw && b != null)
		{
			b.DrawString(Game1.smallFont, I18n.Get("newspaper.section.community_news", "Community News"), new Vector2((float)contentX, (float)num), new Color(63, 78, 111));
		}
		num += 40;
		int y = num;
		for (int i = 0; i < _issue.Articles.Count; i++)
		{
			NewspaperArticle article = _issue.Articles[i];
			DrawArticle(b, article, contentX, ref y, contentWidth, draw);
			if (i < _issue.Articles.Count - 1)
			{
				y += 16;
			}
		}
		return y;
	}

	private void DrawArticle(SpriteBatch? b, NewspaperArticle article, int x, ref int y, int maxWidth, bool draw)
	{
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0303: Unknown result type (might be due to invalid IL or missing references)
		int num = 40;
		int num2 = y + 4;
		if (draw && b != null && article.IsOpinion)
		{
			PixelIcons.Quill.Draw(b, x + (num - PixelIcons.Quill.Size * 2) / 2, num2 + (num - PixelIcons.Quill.Size * 2) / 2, 2);
		}
		else if (draw && b != null && !string.IsNullOrEmpty(article.SourceNpc) && article.SourceNpc != "Debug")
		{
			try
			{
				GameLocation currentLocation = Game1.currentLocation;
				TownProfile townProfile = TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
				string text = ResolveBylinePortraitNpc(article.SourceNpc, townProfile);
				NPC characterFromName = Game1.getCharacterFromName(text, true, false);
				if (((characterFromName != null) ? characterFromName.Portrait : null) != null)
				{
					Rectangle value = ResolveNewspaperPortraitSourceRect(characterFromName);
					b.Draw(characterFromName.Portrait, new Rectangle(x, num2, num, num), (Nullable)value, Color.White * 0.9f);
				}
			}
			catch
			{
			}
		}
		int num3 = x + num + 8;
		if (draw && b != null && !string.IsNullOrEmpty(article.SourceNpc))
		{
			GameLocation currentLocation2 = Game1.currentLocation;
			TownProfile townProfile2 = TownProfileResolver.ResolveForLocation((currentLocation2 != null) ? currentLocation2.Name : null);
			string sourceNpc = article.SourceNpc;
			if (1 == 0)
			{
			}
			string text2;
			if (sourceNpc == "Debug")
			{
				text2 = I18n.Get("newspaper.byline.anonymous", "Anonymous");
			}
			else if (article.IsOpinion)
			{
				text2 = I18n.Get("newspaper.byline.opinion", "Editor's Corner, opinion");
			}
			else if (IsEditorByline(article.SourceNpc, townProfile2))
			{
				text2 = I18n.Get("newspaper.byline.editor", "Elliott Thoreau");
			}
			else
			{
				text2 = ((!article.IsNpcPublished) ? article.SourceNpc : I18n.Get("newspaper.byline.villager_talk", "Town talk from {{name}}, not confirmed", new
				{
					name = article.SourceNpc
				}));
			}
			if (1 == 0)
			{
			}
			string text3 = text2;
			b.DrawString(Game1.smallFont, text3, new Vector2((float)num3, (float)(y + 12)), new Color(40, 20, 10));
		}
		y += 46;
		string[] array = TextWrapHelper.WrapText(Game1.smallFont, article.Title, maxWidth);
		string[] array2 = array;
		foreach (string text4 in array2)
		{
			if (draw && b != null)
			{
				b.DrawString(Game1.smallFont, text4, new Vector2((float)x, (float)y), new Color(40, 20, 10));
			}
			y += 30;
		}
		y += 8;
		string[] array3 = TextWrapHelper.WrapText(Game1.smallFont, article.Content, maxWidth);
		string[] array4 = array3;
		foreach (string text5 in array4)
		{
			if (draw && b != null)
			{
				b.DrawString(Game1.smallFont, text5, new Vector2((float)x, (float)y), new Color(60, 50, 40));
			}
			y += 26;
		}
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
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		int x = paperRect.Center.X;
		int num = paperRect.Y + 18;
		GameLocation currentLocation = Game1.currentLocation;
		TownProfile townProfile = TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
		string text = I18n.Get("newspaper.title", townProfile.NewspaperTitle);
		Vector2 val = Game1.dialogueFont.MeasureString(text);
		Vector2 val2 = new Vector2((float)x - val.X / 2f, (float)num);
		b.DrawString(Game1.dialogueFont, text, val2 + new Vector2(2f, 2f), new Color(100, 80, 60, 100));
		b.DrawString(Game1.dialogueFont, text, val2, new Color(60, 40, 20));
		int absoluteDay = _issue?.Day ?? 1;
		string text2 = CalendarDisplayHelper.FormatSeasonDayYearShort(absoluteDay);
		string text3 = I18n.Get("newspaper.subtitle", "Vol. 1 - " + text2 + " - Price: Free", new
		{
			date = text2
		});
		int num2 = paperRect.Width - 56;
		string[] array = ((!(Game1.smallFont.MeasureString(text3).X <= (float)num2)) ? TextWrapHelper.WrapText(Game1.smallFont, text3, num2) : new string[1] { text3 });
		int num3 = num + 45;
		string[] array2 = array;
		foreach (string text4 in array2)
		{
			Vector2 val3 = Game1.smallFont.MeasureString(text4);
			b.DrawString(Game1.smallFont, text4, new Vector2((float)x - val3.X / 2f, (float)num3), new Color(80, 60, 40));
			num3 += Game1.smallFont.LineSpacing + 1;
		}
		int num4 = num3 + 6;
		b.Draw(Game1.staminaRect, new Rectangle(paperRect.X + 20, num4, paperRect.Width - 40, 2), Color.Black * 0.6f);
		b.Draw(Game1.staminaRect, new Rectangle(paperRect.X + 20, num4 + 4, paperRect.Width - 40, 1), Color.Black * 0.4f);
	}

	private static string ResolveBylinePortraitNpc(string sourceNpc, TownProfile townProfile)
	{
		if (string.IsNullOrWhiteSpace(sourceNpc))
		{
			return sourceNpc;
		}
		if (sourceNpc.Equals(townProfile.NewspaperTitle, StringComparison.OrdinalIgnoreCase) || sourceNpc.Equals(TownProfileResolver.ResolveForLocation("Town").NewspaperTitle, StringComparison.OrdinalIgnoreCase) || sourceNpc.Equals(TownProfileResolver.ResolveForLocation("Custom_Ridgeside_RidgesideVillage").NewspaperTitle, StringComparison.OrdinalIgnoreCase))
		{
			return "Lewis";
		}
		if (townProfile.IsEditorSource(sourceNpc) || TownProfileResolver.ResolveForLocation("Town").IsEditorSource(sourceNpc) || TownProfileResolver.ResolveForLocation("Custom_Ridgeside_RidgesideVillage").IsEditorSource(sourceNpc))
		{
			return "Elliott";
		}
		return sourceNpc;
	}

	private static Rectangle ResolveNewspaperPortraitSourceRect(NPC npc)
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		Texture2D portrait = npc.Portrait;
		if (portrait == null)
		{
			return new Rectangle(0, 0, 64, 64);
		}
		int val = ResolvePortraitFrameSize(portrait, npc);
		int num = Math.Min(val, portrait.Width);
		int num2 = Math.Min(val, portrait.Height);
		return new Rectangle(0, 0, num, num2);
	}

	private static int ResolvePortraitFrameSize(Texture2D portraitTexture, NPC npc)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Rectangle mugShotSourceRect = npc.getMugShotSourceRect();
			if (mugShotSourceRect.Width > 0 && mugShotSourceRect.Height > 0 && mugShotSourceRect.Width == mugShotSourceRect.Height && mugShotSourceRect.Width <= portraitTexture.Width && mugShotSourceRect.Height <= portraitTexture.Height)
			{
				return mugShotSourceRect.Width;
			}
		}
		catch
		{
		}
		int num = portraitTexture.Width / 2;
		if (num >= 64 && portraitTexture.Width != portraitTexture.Height && portraitTexture.Width % 2 == 0 && portraitTexture.Height % num == 0)
		{
			return num;
		}
		if (portraitTexture.Width == portraitTexture.Height)
		{
			return portraitTexture.Width;
		}
		if (portraitTexture.Width >= 64 && portraitTexture.Height >= 64)
		{
			return 64;
		}
		return Math.Max(1, Math.Min(portraitTexture.Width, portraitTexture.Height));
	}

	private static bool IsEditorByline(string sourceNpc, TownProfile townProfile)
	{
		if (string.IsNullOrWhiteSpace(sourceNpc))
		{
			return false;
		}
		return townProfile.IsEditorSource(sourceNpc) || TownProfileResolver.ResolveForLocation("Town").IsEditorSource(sourceNpc) || TownProfileResolver.ResolveForLocation("Custom_Ridgeside_RidgesideVillage").IsEditorSource(sourceNpc);
	}

	private int DrawContent(SpriteBatch? b, Rectangle paperRect, int contentX, int contentMaxWidth, int startY, bool draw)
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0331: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		if (_issue == null)
		{
			return startY;
		}
		int num = startY;
		string text = _issue.Headline ?? I18n.Get("newspaper.headline.fallback", "Breaking News");
		string[] array = TextWrapHelper.WrapText(Game1.dialogueFont, text, contentMaxWidth);
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			if (draw && b != null)
			{
				b.DrawString(Game1.dialogueFont, text2, new Vector2((float)contentX, (float)num), new Color(40, 20, 10));
			}
			num += 48;
		}
		num += 10;
		List<string> list = BuildRenderedSections();
		if (list.Count > 0)
		{
			for (int j = 0; j < list.Count; j++)
			{
				string text3 = list[j];
				string[] array3 = TextWrapHelper.WrapText(Game1.smallFont, text3, contentMaxWidth);
				string[] array4 = array3;
				foreach (string text4 in array4)
				{
					if (draw && b != null)
					{
						b.DrawString(Game1.smallFont, text4, new Vector2((float)contentX, (float)num), new Color(60, 50, 40));
					}
					num += 28;
				}
				if (j < list.Count - 1)
				{
					num += 16;
				}
			}
		}
		num += 10;
		if (draw && b != null)
		{
			b.Draw(Game1.staminaRect, new Rectangle(paperRect.X + 20, num, paperRect.Width - 40, 1), Color.Black * 0.3f);
		}
		num += 20;
		List<string> list2 = BuildRenderedPredictiveHints();
		if (list2.Count > 0)
		{
			if (draw && b != null)
			{
				b.DrawString(Game1.smallFont, I18n.Get("newspaper.section.market_outlook", "Market Outlook"), new Vector2((float)contentX, (float)num), new Color(200, 74, 67));
			}
			num += 30;
			for (int l = 0; l < list2.Count; l++)
			{
				string text5 = list2[l];
				float x = Game1.smallFont.MeasureString("- ").X;
				string[] array5 = TextWrapHelper.WrapText(Game1.smallFont, text5, Math.Max(1f, (float)contentMaxWidth - x - 10f));
				for (int m = 0; m < array5.Length; m++)
				{
					if (draw && b != null)
					{
						string text6 = ((m == 0) ? ("- " + array5[m]) : array5[m]);
						float num2 = ((m == 0) ? ((float)(contentX + 10)) : ((float)(contentX + 10) + x));
						b.DrawString(Game1.smallFont, text6, new Vector2(num2, (float)num), new Color(70, 60, 50));
					}
					num += 24;
				}
				if (l < list2.Count - 1)
				{
					num += 4;
				}
			}
		}
		return DrawArticles(b, paperRect, contentX, contentMaxWidth, num, draw);
	}

	private void DrawError(SpriteBatch b, Rectangle paperRect)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		string text = I18n.Get("newspaper.empty.no_issue", "No issue available today.");
		Vector2 val = Game1.dialogueFont.MeasureString(text);
		Vector2 val2 = new Vector2((float)paperRect.Center.X - val.X / 2f, (float)paperRect.Center.Y - val.Y / 2f);
		b.DrawString(Game1.dialogueFont, text, val2, Color.Black);
	}

	private List<string> BuildRenderedSections()
	{
		List<string> list = new List<string>();
		if (_issue == null)
		{
			return list;
		}
		List<NewspaperMarketLine> marketSections = _issue.MarketSections;
		if (marketSections != null && marketSections.Count > 0)
		{
			list.AddRange(_issue.MarketSections.Select(RenderMarketLine));
		}
		List<string> sections = _issue.Sections;
		if (sections != null && sections.Count > 0)
		{
			list.AddRange(_issue.Sections.Where((string section) => !string.IsNullOrWhiteSpace(section)));
		}
		return list;
	}

	private List<string> BuildRenderedPredictiveHints()
	{
		List<string> list = new List<string>();
		if (_issue == null)
		{
			return list;
		}
		List<NewspaperMarketLine> marketHintFallbacks = _issue.MarketHintFallbacks;
		if (marketHintFallbacks != null && marketHintFallbacks.Count > 0)
		{
			list.AddRange(_issue.MarketHintFallbacks.Select(RenderMarketLine));
		}
		List<string> predictiveHints = _issue.PredictiveHints;
		if (predictiveHints != null && predictiveHints.Count > 0)
		{
			list.AddRange(_issue.PredictiveHints.Where((string hint) => !string.IsNullOrWhiteSpace(hint)));
		}
		return list;
	}

	private static string RenderMarketLine(NewspaperMarketLine line)
	{
		string localizedObjectDisplayName = QuestTextHelper.GetLocalizedObjectDisplayName(line.CropKey);
		string pct = $"{Math.Abs(line.DeltaPct) * 100f:0.#}%";
		string pct2 = $"{line.DeltaPct * 100f:+0.#;-0.#;0}%";
		string text = (line.TemplateId ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result = text switch
		{
			"market_down" => I18n.Get("newspaper.market_outlook.line.market_down", "Market: {{item}} softened {{pct}} to {{price}}g.", new
			{
				item = localizedObjectDisplayName,
				pct = pct,
				price = line.PriceToday
			}), 
			"market_up" => I18n.Get("newspaper.market_outlook.line.market_up", "Opportunity: {{item}} rose {{pct}} to {{price}}g.", new
			{
				item = localizedObjectDisplayName,
				pct = pct,
				price = line.PriceToday
			}), 
			"press_time" => I18n.Get("newspaper.market_outlook.line.press_time", "By press time, {{item}} traded at {{price}}g ({{pct}}).", new
			{
				item = localizedObjectDisplayName,
				pct = pct2,
				price = line.PriceToday
			}), 
			"press_time_steady" => I18n.Get("newspaper.market_outlook.line.press_time_steady", "By press time, market prices held steady across town stalls."), 
			_ => string.Empty, 
		};
		if (1 == 0)
		{
		}
		return result;
	}
}
