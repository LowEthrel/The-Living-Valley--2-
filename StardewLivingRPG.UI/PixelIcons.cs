using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.UI;

public static class PixelIcons
{
	public static readonly PixelIcon Brain = new PixelIcon(new string[16]
	{
		"................", "................", "...OOOO..OOOO...", "..OphhpOOphhpO..", ".OphpddpOpddppO.", ".OpdpppdOppdppO.", "OppdpdppOpdpdppO", "OpppdppdOdppdppO", "OpdppdppOppdpdpO", "OppdpppdOpdpppdO",
		"OpppdppdOppdpppO", ".OpdppppOppppdO.", ".OppddppOpddppO.", "..OOppppOppppOO.", "....OOOO.OOOO...", "................"
	}, new Dictionary<char, Color>
	{
		['O'] = new Color(92, 38, 58),
		['p'] = new Color(236, 150, 172),
		['h'] = new Color(255, 214, 224),
		['d'] = new Color(196, 96, 126)
	});

	public static readonly PixelIcon Coins = new PixelIcon(new string[16]
	{
		"................", ".....OOOOOO.....", "...OOYYYYYYOO...", "..OYYyyyyyyYYO..", "..OYYYYYYYYYYO..", "..OOYYYYYYYYOO..", "..OyOOOOOOOOyO..", "..OYYyyyyyyYYO..", "..OYYYYYYYYYYO..", "..OOYYYYYYYYOO..",
		"..OyOOOOOOOOyO..", "..OYYyyyyyyYYO..", "..OYYYYYYYYYYO..", "...OOYYYYYYOO...", ".....OOOOOO.....", "................"
	}, new Dictionary<char, Color>
	{
		['O'] = new Color(92, 58, 24),
		['Y'] = new Color(232, 178, 52),
		['y'] = new Color(255, 228, 128)
	});

	public static readonly PixelIcon Newspaper = new PixelIcon(new string[16]
	{
		"................", "................", ".OOOOOOOOOOOOO..", ".OwwwwwwwwwwwOO.", ".OwKKKKKKKKKwOwO", ".OwwwwwwwwwwwOwO", ".OwgggwKKKKwwOwO", ".OwgggwwwwwwwOwO", ".OwgggwKKKKwwOwO", ".OwwwwwwwwwwwOwO",
		".OwKKKKwKKKKwOwO", ".OwwwwwwwwwwwOwO", ".OwKKKKwKKKKwOwO", ".OwwwwwwwwwwwOOO", ".OOOOOOOOOOOOOO.", "................"
	}, new Dictionary<char, Color>
	{
		['O'] = new Color(70, 52, 40),
		['w'] = new Color(246, 238, 218),
		['K'] = new Color(118, 104, 92),
		['g'] = new Color(140, 176, 200)
	});

	public static readonly PixelIcon Quill = new PixelIcon(new string[16]
	{
		"...........FFFF.", "..........FffffF", ".........FfffffF", "........FffffFF.", ".......FffffF...", "......FffffF....", ".....FfffFF.....", "....FffFF.......", "...FfFF.........", "...FF...........",
		"..N.............", ".OOOO...........", "OIIIIO..........", "OIIIIO..........", "OIIIIO..........", ".OOOO..........."
	}, new Dictionary<char, Color>
	{
		['F'] = new Color(90, 62, 44),
		['f'] = new Color(244, 236, 216),
		['N'] = new Color(40, 32, 28),
		['O'] = new Color(40, 32, 28),
		['I'] = new Color(62, 78, 120)
	});

	public static readonly PixelIcon Corkboard = new PixelIcon(new string[16]
	{
		"OOOOOOOOOOOOOOOO", "OWWWWWWWWWWWWWWO", "OWccccccCcccccWO", "OWccrRccccbBccWO", "OWcpRRpccpBBpcWO", "OWcppppccppppcWO", "OWcpkkpccpkkpcWO", "OWcppppCcppppcWO", "OWcpkkpccpkkpcWO", "OWcppppccppppcWO",
		"OWcccccccpkkpcWO", "OWcCcccccppppcWO", "OWccccccccccccWO", "OWWWWWWWWWWWWWWO", "OOOOOOOOOOOOOOOO", "..OWO......OWO.."
	}, new Dictionary<char, Color>
	{
		['O'] = new Color(60, 38, 20),
		['W'] = new Color(150, 96, 52),
		['c'] = new Color(196, 148, 92),
		['C'] = new Color(170, 122, 70),
		['p'] = new Color(252, 240, 204),
		['k'] = new Color(140, 120, 100),
		['R'] = new Color(196, 52, 52),
		['r'] = new Color(244, 120, 110),
		['B'] = new Color(60, 96, 176),
		['b'] = new Color(130, 170, 230)
	});

	private static readonly IReadOnlyDictionary<char, Color> GlyphPalette = new Dictionary<char, Color> { ['#'] = Color.White };

	public static readonly PixelIcon CheckGlyph = new PixelIcon(new string[7] { ".......##", "......###", "#....###.", "##..###..", "######...", ".####....", "..##....." }, GlyphPalette);

	public static readonly PixelIcon ArrowLeftGlyph = new PixelIcon(new string[9] { "....#", "...##", "..###", ".####", "#####", ".####", "..###", "...##", "....#" }, GlyphPalette);

	public static readonly PixelIcon ArrowRightGlyph = new PixelIcon(new string[9] { "#....", "##...", "###..", "####.", "#####", "####.", "###..", "##...", "#...." }, GlyphPalette);

	public static readonly PixelIcon NewsDot = new PixelIcon(new string[8] { "..OOOO..", ".ORRRRO.", "ORhRRRRO", "ORRRRRRO", "ORRRRRRO", "ORRRRRRO", ".ORRRRO.", "..OOOO.." }, new Dictionary<char, Color>
	{
		['O'] = new Color(58, 36, 16),
		['R'] = new Color(214, 62, 52),
		['h'] = new Color(255, 170, 160)
	});

	public static readonly PixelIcon StrawHat = new PixelIcon(new string[16]
	{
		"................", "................", "................", ".....OOOOOO.....", "....OhhhhhhO....", "....OhHHHHhO....", "....OhhhhhhO....", "....ObbbbbbO....", ".OOOObbbbbbOOOO.", "OhhhhhhhhhhhhhhO",
		"OHhhhhhhhhhhhhHO", ".OOhhhhhhhhhhOO.", "...OOOOOOOOOO...", "................", "................", "................"
	}, new Dictionary<char, Color>
	{
		['O'] = new Color(96, 64, 28),
		['h'] = new Color(234, 196, 108),
		['H'] = new Color(196, 150, 70),
		['b'] = new Color(176, 68, 58)
	});

	public static readonly PixelIcon Gear = new PixelIcon(new string[16]
	{
		"................", ".......OO.......", "....O.OggO.O....", "...OgOggggOgO...", "....OggggggO....", "..OOggOOOOggOO..", ".OgggO....OgggO.", "..OggO....OggO..", "..OggO....OggO..", ".OgggO....OgggO.",
		"..OOggOOOOggOO..", "....OggggggO....", "...OgOggggOgO...", "....O.OggO.O....", ".......OO.......", "................"
	}, new Dictionary<char, Color>
	{
		['O'] = new Color(60, 62, 72),
		['g'] = new Color(168, 172, 184)
	});

	static PixelIcons()
	{
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03de: Unknown result type (might be due to invalid IL or missing references)
		//IL_048f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_050b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0522: Unknown result type (might be due to invalid IL or missing references)
		//IL_0539: Unknown result type (might be due to invalid IL or missing references)
		//IL_0550: Unknown result type (might be due to invalid IL or missing references)
		//IL_056d: Unknown result type (might be due to invalid IL or missing references)
		//IL_058a: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_070e: Unknown result type (might be due to invalid IL or missing references)
		//IL_072b: Unknown result type (might be due to invalid IL or missing references)
		//IL_07dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0810: Unknown result type (might be due to invalid IL or missing references)
		//IL_0827: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f5: Unknown result type (might be due to invalid IL or missing references)
	}
}
