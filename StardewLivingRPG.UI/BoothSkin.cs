using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.UI;

public sealed class BoothSkin
{
	private sealed class BandMetrics
	{
		public FontKind Kind;

		public int Index;

		public int Size;

		public int CapTop;

		public int CapHeight;

		public int InkHeight;
	}

	private sealed class FallbackFontMetrics
	{
		public float InkTopRatio;

		public float InkBottomRatio;

		public char? CjkSampleChar;
	}

	private enum RunSource
	{
		Skin,
		Fallback
	}

	public sealed class ThemeColors
	{
		public Dictionary<string, int[]>? Core { get; set; }

		public Dictionary<string, int[]>? Fine { get; set; }
	}

	public sealed class FontManifest
	{
		public FontCanvas? Canvas { get; set; }

		public List<FontBand>? Bands { get; set; }

		public List<FontGlyph>? Glyphs { get; set; }
	}

	public sealed class FontCanvas
	{
		public int W { get; set; }

		public int H { get; set; }
	}

	public sealed class FontBand
	{
		public int Index { get; set; }

		public string Family { get; set; } = string.Empty;

		public int Weight { get; set; }

		public int Size { get; set; }

		public int CellW { get; set; }

		public int CellH { get; set; }

		public int Y { get; set; }

		public int GlyphCount { get; set; }
	}

	public sealed class FontGlyph
	{
		public int Band { get; set; }

		public string Char { get; set; } = string.Empty;

		public int X { get; set; }

		public int Y { get; set; }

		public int W { get; set; }

		public int H { get; set; }

		public int Adv { get; set; }

		public int Ox { get; set; }

		public int Oy { get; set; }
	}

	public const string BoothPartsPrefix = "Booth";

	public const string FarmhandPartsPrefix = "Farmhand";

	public const string AuthPartsPrefix = "Auth";

	public const string RequestPartsPrefix = "Request";

	public const string NewsPartsPrefix = "News";

	public const string MarketPartsPrefix = "Market";

	public const string ChatPartsPrefix = "Chat";

	private static readonly (FontKind Kind, string Family, int Weight, int Size)[] FontKindSpecs = new (FontKind, string, int, int)[9]
	{
		(FontKind.Display30, "Baloo 2", 800, 30),
		(FontKind.Odds26, "Baloo 2", 800, 26),
		(FontKind.Name19, "Nunito", 800, 19),
		(FontKind.Name26, "Nunito", 800, 26),
		(FontKind.Body14, "Nunito", 800, 14),
		(FontKind.Body13, "Nunito", 700, 13),
		(FontKind.Tag12, "Nunito", 700, 12),
		(FontKind.Title, "Silkscreen", 700, 32),
		(FontKind.ButtonLabel, "Nunito", 800, 14)
	};

	private static readonly float[] FitScales = new float[4] { 1f, 0.875f, 0.75f, 0.6875f };

	public const float MinFitScale = 0.6875f;

	public const float BodyFitFloor = 0.8125f;

	public const int RowGapFloor = 3;

	private static readonly Dictionary<FontKind, float> FallbackInkTargets = new Dictionary<FontKind, float>
	{
		[FontKind.Tag12] = 19f,
		[FontKind.Body13] = 21f,
		[FontKind.Body14] = 22f,
		[FontKind.ButtonLabel] = 32f,
		[FontKind.Title] = 36f
	};

	public const float TitleInkTarget = 36f;

	private static readonly Dictionary<FontKind, float> CjkGlyphInkTargets = new Dictionary<FontKind, float>
	{
		[FontKind.Tag12] = 15f,
		[FontKind.Body13] = 17f,
		[FontKind.Body14] = 18f,
		[FontKind.Name19] = 21f,
		[FontKind.Name26] = 26f
	};

	public static readonly float[] DeepFitScales = new float[7] { 1f, 0.875f, 0.75f, 0.6875f, 0.625f, 0.5625f, 0.5f };

	private static readonly HashSet<string> FitShrinkLogged = new HashSet<string>(StringComparer.Ordinal);

	private static readonly Color ShadowColor = Color.Black * 0.35f;

	private static readonly Dictionary<string, FallbackFontMetrics> FallbackFonts = new Dictionary<string, FallbackFontMetrics>(StringComparer.OrdinalIgnoreCase)
	{
		["en"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["de"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["es"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["fr"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["hu"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["it"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["pt"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["tr"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["ja"] = new FallbackFontMetrics
		{
			InkTopRatio = 1f / 24f,
			InkBottomRatio = 1.1666666f,
			CjkSampleChar = '語'
		},
		["ko"] = new FallbackFontMetrics
		{
			InkTopRatio = 7f / 44f,
			InkBottomRatio = 1.2954545f,
			CjkSampleChar = '한'
		},
		["ru"] = new FallbackFontMetrics
		{
			InkTopRatio = 4f / 33f,
			InkBottomRatio = 1.1515151f
		},
		["zh"] = new FallbackFontMetrics
		{
			InkTopRatio = 5f / 28f,
			InkBottomRatio = 1.25f,
			CjkSampleChar = '中'
		}
	};

	private static FallbackFontMetrics _fallback = FallbackFonts["en"];

	private static SpriteFont? _fallbackInkFont;

	private static readonly Dictionary<char, (float Top, float Bottom)> FallbackGlyphInk = new Dictionary<char, (float, float)>();

	private static readonly Dictionary<char, (float Top, float Bottom)> FallbackGlyphInkDrawn = new Dictionary<char, (float, float)>();

	private Color[]? _partPixels;

	private static readonly HashSet<string> WarnedMissingSemantics = new HashSet<string>(StringComparer.Ordinal);

	private static Texture2D? _sharedFont;

	private static Dictionary<(int Band, char Ch), FontGlyph>? _sharedGlyphs;

	private static Dictionary<FontKind, BandMetrics>? _sharedBands;

	private static readonly Dictionary<string, Dictionary<string, Color>> SharedCoreColors = new Dictionary<string, Dictionary<string, Color>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, Dictionary<string, Color>> SharedFineColors = new Dictionary<string, Dictionary<string, Color>>(StringComparer.Ordinal);

	private readonly Texture2D _parts;

	private readonly Dictionary<string, int[]> _partRects;

	private readonly Texture2D _font;

	private readonly Dictionary<(int Band, char Ch), FontGlyph> _glyphs;

	private readonly Dictionary<FontKind, BandMetrics> _bands;

	private readonly Dictionary<string, Color> _coreColors;

	private readonly Dictionary<string, Color> _themeColors;

	private readonly IMonitor? _monitor;

	private const string NoLineStartPunctuation = "！？。、，．：；）」』】〕〉》｝・ー…々ぁぃぅぇぉっゃゅょァィゥェォッャュョ";

	private const string ClosingPunctuation = ".,!?;:)]}\"'’”…%";

	private const string OpeningPunctuation = "([{\"'‘“";

	public Color Ink
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("Ink");
		}
	}

	public Color TitleInk
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("TitleInk");
		}
	}

	public Color MutedBrown
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("MutedBrown");
		}
	}

	public Color Cream
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("Cream");
		}
	}

	public Color Amber
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("Amber");
		}
	}

	public Color PillCream
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PillCream");
		}
	}

	public Color TagLightText
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("TagLightText");
		}
	}

	public Color TagDarkText
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("TagDarkText");
		}
	}

	public Color PlaceOnLabel
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PlaceOnLabel");
		}
	}

	public Color PlaceOffLabel
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PlaceOffLabel");
		}
	}

	public Color StartArmedLabel
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("StartArmedLabel");
		}
	}

	public Color PickHelpBrown
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PickHelpBrown");
		}
	}

	public Color FooterCream
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("FooterCream");
		}
	}

	public Color FooterSep
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("FooterSep");
		}
	}

	public Color SignCream
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("SignCream");
		}
	}

	public Color BetTint
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("BetTint");
		}
	}

	public Color SelectedTint
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("SelectedTint");
		}
	}

	public Color HoverTint
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("HoverTint");
		}
	}

	public Color NewsDatelineInk
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("NewsDatelineInk");
		}
	}

	public Color NewsBodyInk
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("NewsBodyInk");
		}
	}

	public Color PriceUp
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PriceUp");
		}
	}

	public Color PriceDown
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PriceDown");
		}
	}

	public Color PriceFlat
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PriceFlat");
		}
	}

	public Color PlaqueText
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("PlaqueText");
		}
	}

	public Color NewsPortraitPlate
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Theme("NewsPortraitPlate");
		}
	}

	public Color Candlelight
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CoreColor("Candlelight");
		}
	}

	public Color RoyalBrown
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CoreColor("RoyalBrown");
		}
	}

	public Color Topaz
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CoreColor("Topaz");
		}
	}

	public Color Firebrick
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CoreColor("Firebrick");
		}
	}

	public Color DeepBlue
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CoreColor("DeepBlue");
		}
	}

	private static void EnsureFallbackGlyphInk()
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		if (_fallbackInkFont == Game1.smallFont)
		{
			return;
		}
		_fallbackInkFont = Game1.smallFont;
		FallbackGlyphInk.Clear();
		FallbackGlyphInkDrawn.Clear();
		foreach (var (key, val2) in Game1.smallFont.GetGlyphs())
		{
			if (val2.Cropping.Height > 0)
			{
				FallbackGlyphInk[key] = (val2.Cropping.Y, val2.Cropping.Y + val2.Cropping.Height);
			}
			if (val2.BoundsInTexture.Height > 0)
			{
				FallbackGlyphInkDrawn[key] = (val2.Cropping.Y, val2.Cropping.Y + val2.BoundsInTexture.Height);
			}
		}
	}

	private static bool TryFallbackGlyphInk(char ch, out float top, out float bottom)
	{
		return TryFallbackGlyphBox(FallbackGlyphInk, ch, out top, out bottom);
	}

	private static bool TryDrawnFallbackGlyphInk(char ch, out float top, out float bottom)
	{
		return TryFallbackGlyphBox(FallbackGlyphInkDrawn, ch, out top, out bottom);
	}

	private static bool TryAbsentCharInk(bool drawn, out float top, out float bottom)
	{
		top = (bottom = 0f);
		char? defaultCharacter = Game1.smallFont.DefaultCharacter;
		return defaultCharacter.HasValue && TryFallbackGlyphBox(drawn ? FallbackGlyphInkDrawn : FallbackGlyphInk, defaultCharacter.Value, out top, out bottom);
	}

	private static bool TryFallbackGlyphBox(Dictionary<char, (float Top, float Bottom)> boxes, char ch, out float top, out float bottom)
	{
		EnsureFallbackGlyphInk();
		if (!boxes.TryGetValue(ch, out (float, float) value))
		{
			top = (bottom = 0f);
			return false;
		}
		(top, bottom) = value;
		return true;
	}

	private BoothSkin(Texture2D parts, Dictionary<string, int[]> partRects, Texture2D font, Dictionary<(int Band, char Ch), FontGlyph> glyphs, Dictionary<FontKind, BandMetrics> bands, Dictionary<string, Color> coreColors, Dictionary<string, Color> fineColors, IMonitor? monitor)
	{
		_parts = parts;
		_partRects = partRects;
		_font = font;
		_glyphs = glyphs;
		_bands = bands;
		_coreColors = coreColors;
		_themeColors = fineColors;
		_monitor = monitor;
	}

	public static BoothSkin LoadTheme(IModContentHelper content, IDataHelper data, string theme, string partsPrefix = "Booth", IMonitor? monitor = null)
	{
		Texture2D parts = content.Load<Texture2D>($"assets/UI/{partsPrefix}Parts-{theme}.png");
		Dictionary<string, int[]> partRects = data.ReadJsonFile<Dictionary<string, int[]>>($"assets/UI/{partsPrefix}Parts-{theme}.json") ?? new Dictionary<string, int[]>();
		EnsureSharedFont(content, data);
		EnsureFallbackMetrics();
		EnsureSharedColors(data, theme);
		BoothSkin boothSkin = new BoothSkin(parts, partRects, _sharedFont, _sharedGlyphs, _sharedBands, SharedCoreColors[theme], SharedFineColors[theme], monitor);
		boothSkin.PrimePixelCache();
		return boothSkin;
	}

	private void PrimePixelCache()
	{
		_partPixels = new Color[_parts.Width * _parts.Height];
		_parts.GetData<Color>(_partPixels);
	}

	public Color PixelAt(int x, int y)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		return (_partPixels != null && x >= 0 && y >= 0 && x < _parts.Width && y < _parts.Height) ? _partPixels[y * _parts.Width + x] : Color.White;
	}

	private static void EnsureSharedFont(IModContentHelper content, IDataHelper data)
	{
		if (_sharedFont != null)
		{
			return;
		}
		FontManifest fontManifest = data.ReadJsonFile<FontManifest>("assets/UI/BoothFont.json") ?? new FontManifest();
		Dictionary<(int, char), FontGlyph> dictionary = new Dictionary<(int, char), FontGlyph>();
		foreach (FontGlyph item5 in fontManifest.Glyphs ?? new List<FontGlyph>())
		{
			string text = item5.Char;
			if (text != null && text.Length == 1)
			{
				dictionary[(item5.Band, item5.Char[0])] = item5;
			}
		}
		Dictionary<FontKind, BandMetrics> dictionary2 = new Dictionary<FontKind, BandMetrics>();
		(FontKind, string, int, int)[] fontKindSpecs = FontKindSpecs;
		for (int i = 0; i < fontKindSpecs.Length; i++)
		{
			(FontKind, string, int, int) tuple = fontKindSpecs[i];
			FontKind item = tuple.Item1;
			string item2 = tuple.Item2;
			int item3 = tuple.Item3;
			int item4 = tuple.Item4;
			FontBand band = null;
			foreach (FontBand item6 in fontManifest.Bands ?? new List<FontBand>())
			{
				if (string.Equals(item6.Family, item2, StringComparison.OrdinalIgnoreCase) && item6.Weight == item3 && item6.Size == item4)
				{
					band = item6;
					break;
				}
			}
			if (band == null)
			{
				throw new InvalidOperationException($"BoothFont.json has no band for {item} ({item2} {item3} {item4}px).");
			}
			BandMetrics bandMetrics = new BandMetrics
			{
				Kind = item,
				Index = band.Index,
				Size = band.Size
			};
			if (dictionary.TryGetValue((band.Index, 'A'), out var value))
			{
				bandMetrics.CapTop = value.Oy;
				bandMetrics.CapHeight = value.H;
			}
			List<FontGlyph> list = dictionary.Values.Where((FontGlyph g) => g.Band == band.Index && g.W > 0).ToList();
			if (list.Count > 0)
			{
				int num = list.Min((FontGlyph g) => g.Oy);
				int num2 = list.Max((FontGlyph g) => g.Oy + g.H);
				bandMetrics.InkHeight = num2 - num;
			}
			dictionary2[item] = bandMetrics;
		}
		_sharedFont = content.Load<Texture2D>("assets/UI/BoothFont.png");
		_sharedGlyphs = dictionary;
		_sharedBands = dictionary2;
	}

	private static void EnsureSharedColors(IDataHelper data, string theme)
	{
		if (!SharedFineColors.ContainsKey(theme))
		{
			ThemeColors themeColors = data.ReadJsonFile<ThemeColors>("assets/UI/BoothColors-" + theme + ".json");
			SharedCoreColors[theme] = ToColorMap(themeColors?.Core);
			SharedFineColors[theme] = ToColorMap(themeColors?.Fine);
		}
	}

	private static void EnsureFallbackMetrics()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		string key = ((object)LocalizedContentManager.CurrentLanguageCode/*cast due to constrained. prefix*/).ToString();
		_fallback = (FallbackFonts.TryGetValue(key, out FallbackFontMetrics value) ? value : FallbackFonts["en"]);
	}

	private static Dictionary<string, Color> ToColorMap(Dictionary<string, int[]>? raw)
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<string, Color> dictionary = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
		if (raw == null)
		{
			return dictionary;
		}
		foreach (var (key, array2) in raw)
		{
			if (array2 != null && array2.Length == 3)
			{
				dictionary[key] = new Color(array2[0], array2[1], array2[2]);
			}
		}
		return dictionary;
	}

	public Color Theme(string semantic)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		if (_themeColors.TryGetValue(semantic, out var value))
		{
			return value;
		}
		if (WarnedMissingSemantics.Add(semantic))
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log("BoothColors theme json has no '" + semantic + "' semantic; using white.", (LogLevel)0);
			}
		}
		return Color.White;
	}

	public Color CoreColor(string name)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		if (_coreColors.TryGetValue(name, out var value))
		{
			return value;
		}
		if (_themeColors.TryGetValue(name, out value))
		{
			return value;
		}
		if (WarnedMissingSemantics.Add("core:" + name))
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log("BoothColors theme json has no core '" + name + "' color; using white.", (LogLevel)0);
			}
		}
		return Color.White;
	}

	public Rectangle Part(string name)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		int[] value;
		return (Rectangle)((_partRects.TryGetValue(name, out value) && value.Length == 4) ? new Rectangle(value[0], value[1], value[2], value[3]) : Rectangle.Empty);
	}

	public void DrawPart(SpriteBatch b, string name, int x, int y, Nullable tint = null)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		Rectangle value = Part(name);
		if (!value.IsEmpty)
		{
			b.Draw(_parts, new Vector2((float)x, (float)y), (Nullable)value, tint ?? Color.White);
		}
	}

	public void DrawPartTaller(SpriteBatch b, string name, int x, int y, int extraHeight, int splitY)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = Part(name);
		if (!val.IsEmpty)
		{
			if (extraHeight <= 0)
			{
				b.Draw(_parts, new Vector2((float)x, (float)y), (Nullable)val, Color.White);
				return;
			}
			b.Draw(_parts, new Vector2((float)x, (float)y), (Nullable)new Rectangle(val.X, val.Y, val.Width, splitY), Color.White);
			b.Draw(_parts, new Rectangle(x, y + splitY, val.Width, extraHeight), (Nullable)new Rectangle(val.X, val.Y + splitY, val.Width, 1), Color.White);
			b.Draw(_parts, new Vector2((float)x, (float)(y + splitY + extraHeight)), (Nullable)new Rectangle(val.X, val.Y + splitY, val.Width, val.Height - splitY), Color.White);
		}
	}

	public void DrawPartStretched(SpriteBatch b, string name, Rectangle dest, Nullable tint = null)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		Rectangle value = Part(name);
		if (!value.IsEmpty)
		{
			b.Draw(_parts, dest, (Nullable)value, tint ?? Color.White);
		}
	}

	public void DrawPartRegion(SpriteBatch b, string partName, Rectangle regionInPart, int destX, int destY)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = Part(partName);
		if (!val.IsEmpty)
		{
			b.Draw(_parts, new Vector2((float)destX, (float)destY), (Nullable)new Rectangle(val.X + regionInPart.X, val.Y + regionInPart.Y, regionInPart.Width, regionInPart.Height), Color.White);
		}
	}

	public void DrawFaceStrip(SpriteBatch b, int sampleAtlasX, int sampleAtlasY, Rectangle dest)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < dest.Height; i++)
		{
			b.Draw(Game1.staminaRect, new Rectangle(dest.X, dest.Y + i, dest.Width, 1), PixelAt(sampleAtlasX, sampleAtlasY + i));
		}
	}

	public int CapHeight(FontKind kind)
	{
		return _bands[kind].CapHeight;
	}

	public float FitTitle(string text, int maxWidth)
	{
		return FitLabel(text, FontKind.Title, maxWidth, 0.6875f);
	}

	public float FitLabel(string text, FontKind kind, int maxWidth, float minScale = 0.8125f)
	{
		float num = Math.Max(minScale, 0.6875f);
		float[] fitScales = FitScales;
		foreach (float num2 in fitScales)
		{
			if (num2 < num)
			{
				break;
			}
			if (MeasureText(text, kind, num2) <= maxWidth)
			{
				LogFitShrink(text, kind, num2, maxWidth);
				return num2;
			}
		}
		LogFitShrink(text, kind, num, maxWidth);
		return num;
	}

	private void LogFitShrink(string text, FontKind kind, float scale, int maxWidth)
	{
		if (scale >= 1f)
		{
			return;
		}
		string item = $"{kind}|{maxWidth}|{scale:0.###}|{text}";
		if (FitShrinkLogged.Add(item))
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log($"BoothSkin fit: '{text}' ({kind}) stepped down to scale {scale:0.###} to fit its {maxWidth}px budget.", (LogLevel)0);
			}
		}
	}

	public string[] Wrap(string text, FontKind kind, int maxWidth, float scale = 1f)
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
			if (MeasureText(text4, kind, scale) <= maxWidth)
			{
				text2 = text4;
				continue;
			}
			if (!string.IsNullOrEmpty(text2))
			{
				list.Add(text2);
				text2 = string.Empty;
			}
			if (MeasureText(text3, kind, scale) <= maxWidth)
			{
				text2 = text3;
				continue;
			}
			string text5 = string.Empty;
			string text6 = text3;
			for (int j = 0; j < text6.Length; j++)
			{
				char ch = text6[j];
				string text7 = text5 + ch;
				if (MeasureText(text7, kind, scale) > maxWidth && text5.Length > 0)
				{
					if (text5.Length > 1)
					{
						string text8 = text5;
						if (text8[text8.Length - 1] >= '⺀' && CannotStartLine(ch))
						{
							string text9 = text5;
							list.Add(text9.Substring(0, text9.Length - 1));
							string text10 = text5;
							int length = text10.Length;
							int num = length - 1;
							text5 = text10.Substring(num, length - num) + ch;
							continue;
						}
					}
					list.Add(text5);
					text5 = ch.ToString();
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

	private static bool CannotStartLine(char ch)
	{
		return "！？。、，．：；）」』】〕〉》｝・ー…々ぁぃぅぇぉっゃゅょァィゥェォッャュョ".Contains(ch) || ".,!?;:)]}\"'’”…%".Contains(ch);
	}

	public int MeasureText(string text, FontKind kind, float scale = 1f)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		BandMetrics metrics = _bands[kind];
		float num = 0f;
		foreach (var item3 in SplitRuns(text, metrics))
		{
			RunSource item = item3.Source;
			string item2 = item3.Text;
			RunSource runSource = item;
			RunSource runSource2 = runSource;
			if (runSource2 == RunSource.Fallback)
			{
				num += Game1.smallFont.MeasureString(item2).X * FallbackRunScale(kind, scale, item2, text);
				continue;
			}
			string text2 = item2;
			foreach (char ch in text2)
			{
				num += (float)Advance(metrics, ch) * scale;
			}
		}
		return (int)Math.Round(num);
	}

	public bool HasFallbackRun(string text, FontKind kind)
	{
		BandMetrics metrics = _bands[kind];
		foreach (var item2 in SplitRuns(text, metrics))
		{
			RunSource item = item2.Source;
			if (item == RunSource.Fallback)
			{
				return true;
			}
		}
		return false;
	}

	public bool HasLocalizedRun(string text, FontKind kind)
	{
		BandMetrics metrics = _bands[kind];
		foreach (var item2 in SplitRuns(text, metrics))
		{
			RunSource item = item2.Source;
			if (item != RunSource.Skin)
			{
				return true;
			}
		}
		return false;
	}

	public FontKind ButtonFaceKind(string label)
	{
		foreach (var (runSource, runText) in SplitRuns(label, _bands[FontKind.Name19]))
		{
			if (runSource == RunSource.Fallback && HasCjkCodepoint(runText))
			{
				return FontKind.ButtonLabel;
			}
		}
		return FontKind.Name19;
	}

	public bool HasCjkRun(string text, FontKind kind)
	{
		BandMetrics metrics = _bands[kind];
		foreach (var (runSource, text2) in SplitRuns(text, metrics))
		{
			if (runSource != RunSource.Fallback)
			{
				continue;
			}
			string text3 = text2;
			foreach (char c in text3)
			{
				if (c >= 'Ͱ')
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool IsNonLatinRun(string runText)
	{
		foreach (char c in runText)
		{
			if (c >= 'Ͱ')
			{
				return true;
			}
		}
		return false;
	}

	private (float Top, float Bottom) RawInkBox(string text, FontKind kind, float scale)
	{
		BandMetrics bandMetrics = _bands[kind];
		float num = (float)bandMetrics.CapHeight * scale;
		float num2 = float.PositiveInfinity;
		float num3 = float.NegativeInfinity;
		foreach (var (runSource, text2) in SplitRuns(text, bandMetrics))
		{
			if (runSource == RunSource.Fallback)
			{
				float num4 = FallbackRunScale(kind, scale, text2, text);
				int lineSpacing = Game1.smallFont.LineSpacing;
				float num5 = _fallback.InkBottomRatio * (float)lineSpacing;
				bool flag = IsNonLatinRun(text2);
				float num6 = _fallback.InkTopRatio * (float)lineSpacing;
				float num7 = (flag ? float.PositiveInfinity : num6);
				float num8 = (flag ? float.NegativeInfinity : num5);
				bool flag2 = false;
				string text3 = text2;
				foreach (char c in text3)
				{
					if (c != ' ')
					{
						float top2;
						float bottom2;
						if (flag ? TryDrawnFallbackGlyphInk(c, out var top, out var bottom) : TryFallbackGlyphInk(c, out top, out bottom))
						{
							num7 = Math.Min(num7, top);
							num8 = Math.Max(num8, bottom);
						}
						else if (TryAbsentCharInk(flag, out top2, out bottom2))
						{
							num7 = Math.Min(num7, top2);
							num8 = Math.Max(num8, bottom2);
						}
						else
						{
							num7 = Math.Min(num7, num6);
							num8 = Math.Max(num8, num5);
						}
						flag2 = true;
					}
				}
				if (flag2)
				{
					float num9 = FallbackBaselineUnits(kind, text2);
					float val = num + (num7 - num9) * num4;
					float val2 = num + (num8 - num9) * num4;
					num2 = Math.Min(num2, val);
					num3 = Math.Max(num3, val2);
				}
				continue;
			}
			string text4 = text2;
			foreach (char c2 in text4)
			{
				if (c2 != ' ' && TryGetGlyph(bandMetrics, c2, out FontGlyph glyph))
				{
					float val3 = (float)(glyph.Oy - bandMetrics.CapTop) * scale;
					float val4 = (float)(glyph.Oy + glyph.H - bandMetrics.CapTop) * scale;
					num2 = Math.Min(num2, val3);
					num3 = Math.Max(num3, val4);
				}
			}
		}
		if (float.IsPositiveInfinity(num2))
		{
			return (Top: num, Bottom: num);
		}
		return (Top: num2, Bottom: num3);
	}

	private float InkCenterShift(string text, FontKind kind, float scale)
	{
		if (!HasLocalizedRun(text, kind))
		{
			return 0f;
		}
		(float Top, float Bottom) tuple = RawInkBox(text, kind, scale);
		float item = tuple.Top;
		float item2 = tuple.Bottom;
		int num = LineBoxHeight(text, kind, scale);
		float val = ((float)num - (item2 - item)) / 2f - item;
		return Math.Max(val, 0f - item);
	}

	public (float Top, float Bottom) InkBox(string text, FontKind kind, float scale)
	{
		var (num, num2) = RawInkBox(text, kind, scale);
		if (!HasLocalizedRun(text, kind))
		{
			return (Top: num, Bottom: num2);
		}
		if (kind == FontKind.Title || !HasCjkRun(text, kind))
		{
			float num3 = InkCenterShift(text, kind, scale);
			return (Top: num + num3, Bottom: num2 + num3);
		}
		return (Top: 0f, Bottom: num2 - num);
	}

	public int InkBottomOffset(string text, FontKind kind, float scale)
	{
		return (int)Math.Round(InkBox(text, kind, scale).Bottom);
	}

	public float FallbackRunScale(FontKind kind, float scale, string runText, string? lineText = null)
	{
		BandMetrics bandMetrics = _bands[kind];
		float num = (_fallback.InkBottomRatio - _fallback.InkTopRatio) * (float)Game1.smallFont.LineSpacing;
		if (kind == FontKind.Title)
		{
			if (IsNonLatinRun(runText) && FallbackInkTargets.TryGetValue(kind, out var value))
			{
				float num2 = DrawnFallbackInkUnits(lineText ?? runText, bandMetrics);
				if (num2 > 0f)
				{
					return SnapTitleScale(scale * value / num2);
				}
			}
		}
		else
		{
			if (UsesCjkGlyphTarget(kind, runText))
			{
				return scale * CjkGlyphInkTargets[kind] / CjkSampleInk();
			}
			if (IsNonLatinRun(runText) && FallbackInkTargets.TryGetValue(kind, out var value2) && num > 0f && (kind != FontKind.ButtonLabel || HasCjkCodepoint(runText)))
			{
				return scale * value2 / num;
			}
		}
		if (Math.Abs(num - (float)bandMetrics.CapHeight) > (float)bandMetrics.CapHeight * 0.2f && bandMetrics.InkHeight > 0)
		{
			return scale * (float)bandMetrics.InkHeight / num;
		}
		return scale;
	}

	private static bool UsesCjkGlyphTarget(FontKind kind, string runText)
	{
		return HasCjkCodepoint(runText) && CjkGlyphInkTargets.ContainsKey(kind) && CjkSampleInk() > 0f;
	}

	private static float FallbackBaselineUnits(FontKind kind, string runText)
	{
		float result;
		if (kind != FontKind.Title && HasCjkCodepoint(runText))
		{
			char? cjkSampleChar = _fallback.CjkSampleChar;
			if (cjkSampleChar.HasValue)
			{
				char valueOrDefault = cjkSampleChar.GetValueOrDefault();
				if (TryDrawnFallbackGlyphInk(valueOrDefault, out var _, out var bottom))
				{
					result = bottom;
					goto IL_004e;
				}
			}
		}
		result = _fallback.InkBottomRatio * (float)Game1.smallFont.LineSpacing;
		goto IL_004e;
		IL_004e:
		return result;
	}

	private static float CjkSampleInk()
	{
		char? cjkSampleChar = _fallback.CjkSampleChar;
		float result;
		if (cjkSampleChar.HasValue)
		{
			char valueOrDefault = cjkSampleChar.GetValueOrDefault();
			if (TryDrawnFallbackGlyphInk(valueOrDefault, out var top, out var bottom))
			{
				result = bottom - top;
				goto IL_0033;
			}
		}
		result = 0f;
		goto IL_0033;
		IL_0033:
		return result;
	}

	private static float SnapTitleScale(float value)
	{
		return MathF.Round(value * 16f) / 16f;
	}

	private float DrawnFallbackInkUnits(string lineText, BandMetrics metrics)
	{
		float num = float.PositiveInfinity;
		float num2 = float.NegativeInfinity;
		int lineSpacing = Game1.smallFont.LineSpacing;
		foreach (var (runSource, text) in SplitRuns(lineText, metrics))
		{
			if (runSource != RunSource.Fallback || !IsNonLatinRun(text))
			{
				continue;
			}
			string text2 = text;
			foreach (char c in text2)
			{
				if (c != ' ')
				{
					if (TryDrawnFallbackGlyphInk(c, out var top, out var bottom) || TryAbsentCharInk(drawn: true, out top, out bottom))
					{
						num = Math.Min(num, top);
						num2 = Math.Max(num2, bottom);
					}
					else
					{
						num = Math.Min(num, _fallback.InkTopRatio * (float)lineSpacing);
						num2 = Math.Max(num2, _fallback.InkBottomRatio * (float)lineSpacing);
					}
				}
			}
		}
		return float.IsPositiveInfinity(num) ? 0f : (num2 - num);
	}

	private static bool HasCjkCodepoint(string runText)
	{
		foreach (char c in runText)
		{
			if (c >= '⺀')
			{
				return true;
			}
		}
		return false;
	}

	public int LineBoxHeight(string text, FontKind kind, float scale)
	{
		BandMetrics bandMetrics = _bands[kind];
		bool flag = kind != FontKind.Title && HasFallbackRun(text, kind);
		int num = (int)Math.Ceiling((float)(flag ? bandMetrics.InkHeight : bandMetrics.CapHeight) * scale);
		if (!flag)
		{
			return num;
		}
		(float Top, float Bottom) tuple = RawInkBox(text, kind, scale);
		float item = tuple.Top;
		float item2 = tuple.Bottom;
		int val = (int)Math.Ceiling((float)Game1.smallFont.LineSpacing * FallbackRunScale(kind, scale, text));
		return Math.Max(Math.Max(num, (int)Math.Ceiling(item2 - item)), val);
	}

	public int LineAdvance(int designLineHeight, string text, FontKind kind, float scale)
	{
		if (!HasLocalizedRun(text, kind))
		{
			return Math.Max(designLineHeight, (int)Math.Ceiling((float)_bands[kind].CapHeight * scale));
		}
		(float, float) tuple = InkBox(text, kind, scale);
		return Math.Max(designLineHeight, Math.Max((int)Math.Ceiling(tuple.Item2 - tuple.Item1), LineBoxHeight(text, kind, scale)));
	}

	public int LineAdvanceWithGap(int designLineHeight, string prevText, FontKind prevKind, float prevScale, int nextInkTop)
	{
		int val = LineAdvance(designLineHeight, prevText, prevKind, prevScale);
		int num = (int)Math.Ceiling(InkBox(prevText, prevKind, prevScale).Bottom);
		return Math.Max(val, num + 3 - nextInkTop);
	}

	public int OpticalCapTop(int shapeY, int shapeH, string text, FontKind kind, float scale, int latinY)
	{
		if (!HasCjkRun(text, kind))
		{
			return latinY;
		}
		var (num, num2) = InkBox(text, kind, scale);
		return shapeY + (int)Math.Round(((float)shapeH - (num2 - num)) / 2f - num);
	}

	public int OpticalCapTop(int shapeY, int shapeH, string text, FontKind kind, float scale)
	{
		return OpticalCapTop(shapeY, shapeH, text, kind, scale, shapeY + (int)(((float)shapeH - (float)_bands[kind].CapHeight * scale) / 2f));
	}

	public int FaceHeight(string text, FontKind kind, float scale, int bakedFaceHeight)
	{
		return Math.Max(bakedFaceHeight, LineBoxHeight(text, kind, scale) + (HasCjkRun(text, kind) ? 8 : 4));
	}

	public void DrawText(SpriteBatch b, string text, int x, int y, FontKind kind, Color color, bool shadow = false, int align = 0, float scale = 1f)
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		if (!string.IsNullOrEmpty(text))
		{
			switch (align)
			{
			case 1:
				x -= (int)Math.Round((float)MeasureText(text, kind, scale) / 2f);
				break;
			case 2:
				x -= MeasureText(text, kind, scale);
				break;
			}
			if (shadow)
			{
				DrawRun(b, text, x + 2, y + 2, kind, ShadowColor, scale);
			}
			DrawRun(b, text, x, y, kind, color, scale);
		}
	}

	public void DrawSlice9(SpriteBatch b, string leftPart, string midPart, string rightPart, Rectangle dest, Color tint)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = Part(leftPart);
		Rectangle val2 = Part(midPart);
		Rectangle val3 = Part(rightPart);
		if (!val.IsEmpty && !val2.IsEmpty && !val3.IsEmpty && dest.Width > val.Width + val3.Width)
		{
			b.Draw(_parts, new Vector2((float)dest.X, (float)dest.Y), (Nullable)val, tint);
			b.Draw(_parts, new Rectangle(dest.X + val.Width, dest.Y, dest.Width - val.Width - val3.Width, val2.Height), (Nullable)val2, tint);
			b.Draw(_parts, new Vector2((float)(dest.X + dest.Width - val3.Width), (float)dest.Y), (Nullable)val3, tint);
		}
	}

	private void DrawRun(SpriteBatch b, string text, int x, int y, FontKind kind, Color color, float scale)
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		BandMetrics bandMetrics = _bands[kind];
		bool flag = kind != FontKind.Title && HasCjkRun(text, kind);
		float num = (flag ? (0f - RawInkBox(text, kind, scale).Top) : InkCenterShift(text, kind, scale));
		float num2 = (flag ? num : 0f);
		float num3 = (float)y + (float)bandMetrics.CapHeight * scale + num;
		float num4 = x;
		foreach (var (runSource, text2) in SplitRuns(text, bandMetrics))
		{
			if (runSource == RunSource.Fallback)
			{
				float num5 = FallbackRunScale(kind, scale, text2, text);
				Vector2 val = Game1.smallFont.MeasureString(text2) * num5;
				float num6 = num3 - FallbackBaselineUnits(kind, text2) * num5;
				b.DrawString(Game1.smallFont, text2, new Vector2(num4 + 1f, num6), color, 0f, Vector2.Zero, num5, (SpriteEffects)0, 0f);
				b.DrawString(Game1.smallFont, text2, new Vector2(num4, num6), color, 0f, Vector2.Zero, num5, (SpriteEffects)0, 0f);
				num4 += val.X;
				continue;
			}
			string text3 = text2;
			foreach (char c in text3)
			{
				if (c != ' ' && TryGetGlyph(bandMetrics, c, out FontGlyph glyph))
				{
					b.Draw(_font, new Vector2(num4 + (float)glyph.Ox * scale, (float)y + num2 + (float)(glyph.Oy - bandMetrics.CapTop) * scale), (Nullable)new Rectangle(glyph.X, glyph.Y, glyph.W, glyph.H), color, 0f, Vector2.Zero, scale, (SpriteEffects)0, 0f);
				}
				num4 += (float)Advance(bandMetrics, c) * scale;
			}
		}
	}

	private IEnumerable<(RunSource Source, string Text)> SplitRuns(string text, BandMetrics metrics)
	{
		StringBuilder run = new StringBuilder();
		RunSource runSource = RunSource.Skin;
		bool hasRun = false;
		for (int i = 0; i < text.Length; i++)
		{
			char ch = text[i];
			RunSource source = ((ch == ' ' && IsSpaceBetweenCjkFallback(text, i, metrics)) ? RunSource.Fallback : ((metrics.Kind == FontKind.Title && IsPunctuationTouchingCjk(text, i, metrics)) ? RunSource.Fallback : Classify(ch, metrics)));
			if (hasRun && source != runSource)
			{
				yield return (Source: runSource, Text: run.ToString());
				run.Clear();
			}
			runSource = source;
			hasRun = true;
			run.Append(ch);
		}
		if (hasRun)
		{
			yield return (Source: runSource, Text: run.ToString());
		}
	}

	private bool IsSpaceBetweenCjkFallback(string text, int index, BandMetrics metrics)
	{
		int num = index - 1;
		while (num >= 0 && text[num] == ' ')
		{
			num--;
		}
		while (num >= 0 && ".,!?;:)]}\"'’”…%".Contains(text[num]))
		{
			num--;
		}
		int i;
		for (i = index + 1; i < text.Length && text[i] == ' '; i++)
		{
		}
		for (; i < text.Length && "([{\"'‘“".Contains(text[i]); i++)
		{
		}
		return num >= 0 && i < text.Length && IsCjkFallbackChar(text[num], metrics) && IsCjkFallbackChar(text[i], metrics);
	}

	private bool IsPunctuationTouchingCjk(string text, int index, BandMetrics metrics)
	{
		char value = text[index];
		if (".,!?;:)]}\"'’”…%".Contains(value))
		{
			int num = index - 1;
			while (num >= 0 && ".,!?;:)]}\"'’”…%".Contains(text[num]))
			{
				num--;
			}
			if (num >= 0 && IsCjkFallbackChar(text[num], metrics))
			{
				return true;
			}
		}
		if ("([{\"'‘“".Contains(value))
		{
			int i;
			for (i = index + 1; i < text.Length && "([{\"'‘“".Contains(text[i]); i++)
			{
			}
			if (i < text.Length && IsCjkFallbackChar(text[i], metrics))
			{
				return true;
			}
		}
		return false;
	}

	private bool IsCjkFallbackChar(char ch, BandMetrics metrics)
	{
		return ch >= '⺀' && Classify(ch, metrics) == RunSource.Fallback;
	}

	private bool TryGetGlyph(BandMetrics metrics, char ch, out FontGlyph glyph)
	{
		if (_glyphs.TryGetValue((metrics.Index, ch), out glyph))
		{
			return true;
		}
		if (1 == 0)
		{
		}
		char c;
		switch (ch)
		{
		case '‘':
		case '’':
			c = '\'';
			break;
		case '“':
		case '”':
			c = '"';
			break;
		default:
			c = ch;
			break;
		}
		if (1 == 0)
		{
		}
		char c2 = c;
		return c2 != ch && _glyphs.TryGetValue((metrics.Index, c2), out glyph);
	}

	private RunSource Classify(char ch, BandMetrics metrics)
	{
		if (ch == ' ' || TryGetGlyph(metrics, ch, out FontGlyph _))
		{
			return RunSource.Skin;
		}
		return RunSource.Fallback;
	}

	private int Advance(BandMetrics metrics, char ch)
	{
		if (TryGetGlyph(metrics, ch, out FontGlyph glyph))
		{
			return glyph.Adv;
		}
		return Math.Max(1, (int)Math.Round((double)metrics.Size * 0.34));
	}

	static BoothSkin()
	{
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
	}
}
