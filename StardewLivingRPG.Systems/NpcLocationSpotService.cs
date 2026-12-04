using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewLivingRPG.State;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcLocationSpotService
{
	private readonly Dictionary<string, NpcMapLayoutBrief> _briefsByLocationId = new Dictionary<string, NpcMapLayoutBrief>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, List<NpcLocationSpot>> _spotsByLocationId = new Dictionary<string, List<NpcLocationSpot>>(StringComparer.OrdinalIgnoreCase);

	public NpcLocationSpotService()
	{
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0419: Unknown result type (might be due to invalid IL or missing references)
		//IL_044d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0482: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0535: Unknown result type (might be due to invalid IL or missing references)
		//IL_0581: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Unknown result type (might be due to invalid IL or missing references)
		//IL_061d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0629: Unknown result type (might be due to invalid IL or missing references)
		//IL_062e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0651: Unknown result type (might be due to invalid IL or missing references)
		//IL_0656: Unknown result type (might be due to invalid IL or missing references)
		//IL_0675: Unknown result type (might be due to invalid IL or missing references)
		//IL_067a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0688: Unknown result type (might be due to invalid IL or missing references)
		//IL_068d: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0716: Unknown result type (might be due to invalid IL or missing references)
		//IL_073e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0766: Unknown result type (might be due to invalid IL or missing references)
		//IL_07fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0801: Unknown result type (might be due to invalid IL or missing references)
		//IL_080e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0813: Unknown result type (might be due to invalid IL or missing references)
		//IL_0837: Unknown result type (might be due to invalid IL or missing references)
		//IL_083c: Unknown result type (might be due to invalid IL or missing references)
		//IL_085a: Unknown result type (might be due to invalid IL or missing references)
		//IL_085f: Unknown result type (might be due to invalid IL or missing references)
		//IL_088b: Unknown result type (might be due to invalid IL or missing references)
		//IL_08bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_090d: Unknown result type (might be due to invalid IL or missing references)
		//IL_099b: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_09fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a27: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a83: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b3a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b3f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b60: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b65: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b86: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b8b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bb1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bdd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c05: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c2d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c7d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ca5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d28: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d48: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d4d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d79: Unknown result type (might be due to invalid IL or missing references)
		//IL_0da1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dc9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0df1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e6f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e74: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e93: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e98: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ec4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f14: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f3c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fbf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fe0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fe5: Unknown result type (might be due to invalid IL or missing references)
		//IL_1006: Unknown result type (might be due to invalid IL or missing references)
		//IL_100b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1037: Unknown result type (might be due to invalid IL or missing references)
		//IL_105f: Unknown result type (might be due to invalid IL or missing references)
		//IL_1087: Unknown result type (might be due to invalid IL or missing references)
		//IL_10f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_10f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_1123: Unknown result type (might be due to invalid IL or missing references)
		//IL_114b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1196: Unknown result type (might be due to invalid IL or missing references)
		//IL_11a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_11ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_11de: Unknown result type (might be due to invalid IL or missing references)
		//IL_11e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_11f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_121b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1224: Unknown result type (might be due to invalid IL or missing references)
		//IL_122d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1257: Unknown result type (might be due to invalid IL or missing references)
		//IL_1262: Unknown result type (might be due to invalid IL or missing references)
		//IL_126b: Unknown result type (might be due to invalid IL or missing references)
		//IL_12a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_12b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_12ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_12ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_12f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_12fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_1337: Unknown result type (might be due to invalid IL or missing references)
		//IL_1342: Unknown result type (might be due to invalid IL or missing references)
		//IL_134c: Unknown result type (might be due to invalid IL or missing references)
		//IL_1374: Unknown result type (might be due to invalid IL or missing references)
		//IL_137d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1386: Unknown result type (might be due to invalid IL or missing references)
		//IL_13b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_13ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_13c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_13ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_13f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_1404: Unknown result type (might be due to invalid IL or missing references)
		AddLayout("SeedShop", "Shared family home and general store. Front entrance is bottom center. Public shop floor is the lower half. Pierre's counter/work lane stays clear. Caroline and Abigail belong on the family side and upstairs/home side, not in the entrance lane.", new string[5] { "front counter", "display furniture", "walls", "front entrance choke point", "warp arrival tiles" }, new string[3] { "entrance_buffer", "counter_clear", "warp_clear" }, new string[3] { "Workers stay at the counter.", "Residents can idle deeper in the home side.", "Visitors browse the floor and do not linger in the doorway." }, new Rectangle[2]
		{
			Rect(7, 16, 7, 4),
			Rect(2, 14, 5, 3)
		}, new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["counter"] = new Rectangle[1] { Rect(2, 13, 5, 4) },
			["family_side"] = new Rectangle[2]
			{
				Rect(10, 4, 8, 8),
				Rect(11, 8, 6, 4)
			},
			["shop_floor"] = new Rectangle[1] { Rect(5, 9, 9, 7) }
		}, new NpcLocationSpot[8]
		{
			Spot("seedshop_pierre_post", "SeedShop", "counter", "worker_post", new Point(4, 15), new string[1] { "Pierre" }, 100),
			Spot("seedshop_caroline_home", "SeedShop", "family_side", "home_idle", new Point(13, 6), new string[1] { "Caroline" }, 95),
			Spot("seedshop_abigail_home", "SeedShop", "family_side", "home_room", new Point(16, 6), new string[1] { "Abigail" }, 95),
			Spot("seedshop_family_shared", "SeedShop", "family_side", "home_idle", new Point(14, 9), new string[3] { "Caroline", "Abigail", "Pierre" }, 70),
			Spot("seedshop_browse_a", "SeedShop", "shop_floor", "shop_browse", new Point(8, 12), null, 60),
			Spot("seedshop_browse_b", "SeedShop", "shop_floor", "visitor_idle", new Point(11, 12), null, 55),
			Spot("seedshop_chat_a", "SeedShop", "shop_floor", "chat_node", new Point(8, 10), null, 50),
			Spot("seedshop_chat_b", "SeedShop", "family_side", "chat_node", new Point(13, 10), null, 45)
		});
		AddLayout("ScienceHouse", "Shared carpenter shop and family home. Robin's work lane stays clear. Family members belong deeper in the home side or their own corners, not clustered in the shop entrance.", new string[5] { "counter", "furniture", "walls", "shop entry lane", "warp arrival tiles" }, new string[3] { "entrance_buffer", "counter_clear", "warp_clear" }, new string[3] { "Robin works at the counter.", "Family members use home-side spots.", "Visitors do not idle in the entry lane." }, new Rectangle[2]
		{
			Rect(6, 15, 6, 4),
			Rect(4, 13, 5, 3)
		}, new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["counter"] = new Rectangle[1] { Rect(4, 13, 5, 4) },
			["family_side"] = new Rectangle[2]
			{
				Rect(3, 4, 11, 8),
				Rect(9, 7, 6, 5)
			},
			["shop_floor"] = new Rectangle[1] { Rect(6, 10, 7, 5) }
		}, new NpcLocationSpot[7]
		{
			Spot("science_robin_post", "ScienceHouse", "counter", "worker_post", new Point(6, 14), new string[1] { "Robin" }, 100),
			Spot("science_demetrius_home", "ScienceHouse", "family_side", "home_idle", new Point(13, 6), new string[1] { "Demetrius" }, 90),
			Spot("science_maru_home", "ScienceHouse", "family_side", "home_room", new Point(11, 10), new string[1] { "Maru" }, 90),
			Spot("science_sebastian_home", "ScienceHouse", "family_side", "home_room", new Point(4, 7), new string[1] { "Sebastian" }, 90),
			Spot("science_family_shared", "ScienceHouse", "family_side", "home_idle", new Point(9, 7), new string[4] { "Robin", "Demetrius", "Maru", "Sebastian" }, 60),
			Spot("science_family_chat", "ScienceHouse", "family_side", "chat_node", new Point(10, 8), new string[4] { "Robin", "Demetrius", "Maru", "Sebastian" }, 58),
			Spot("science_visitor", "ScienceHouse", "shop_floor", "visitor_idle", new Point(8, 12), null, 40)
		});
		AddLayout("Saloon", "Public social interior with a service bar. Gus works behind the bar. Tables and walk lanes should stay open. Patrons should spread across the room, not stack in the doorway.", new string[5] { "bar counter", "tables", "chairs", "walls", "warp arrival tiles" }, new string[3] { "entrance_buffer", "bar_clear", "warp_clear" }, new string[3] { "Gus stays at the bar.", "Patrons occupy table-side or standing social spots.", "Doorway stays clear." }, new Rectangle[2]
		{
			Rect(14, 18, 5, 3),
			Rect(8, 17, 5, 3)
		}, new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["bar"] = new Rectangle[1] { Rect(8, 17, 5, 3) },
			["floor"] = new Rectangle[2]
			{
				Rect(13, 11, 8, 8),
				Rect(10, 13, 10, 6)
			}
		}, new NpcLocationSpot[5]
		{
			Spot("saloon_gus_post", "Saloon", "bar", "worker_post", new Point(10, 18), new string[1] { "Gus" }, 100),
			Spot("saloon_table_a", "Saloon", "floor", "visitor_idle", new Point(15, 13), null, 60),
			Spot("saloon_table_b", "Saloon", "floor", "visitor_idle", new Point(18, 15), null, 55),
			Spot("saloon_chat_a", "Saloon", "floor", "chat_node", new Point(14, 17), null, 50),
			Spot("saloon_chat_b", "Saloon", "floor", "chat_node", new Point(19, 18), null, 45)
		});
		AddLayout("Hospital", "Clinic interior with Harvey's front desk and exam space. Counter lane and doorway stay clear. Patients and visitors should wait to the side, not on the entrance.", new string[5] { "front desk", "beds", "walls", "medical furniture", "warp arrival tiles" }, new string[3] { "entrance_buffer", "counter_clear", "warp_clear" }, new string[3] { "Harvey stays at the clinic post.", "Visitors wait off to the side.", "Doorway stays clear." }, new Rectangle[2]
		{
			Rect(5, 14, 5, 4),
			Rect(10, 12, 4, 3)
		}, new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["counter"] = new Rectangle[1] { Rect(10, 12, 4, 3) },
			["waiting"] = new Rectangle[1] { Rect(5, 9, 5, 5) }
		}, new NpcLocationSpot[4]
		{
			Spot("hospital_harvey_post", "Hospital", "counter", "worker_post", new Point(12, 13), new string[1] { "Harvey" }, 100),
			Spot("hospital_wait_a", "Hospital", "waiting", "visitor_idle", new Point(6, 12), null, 60),
			Spot("hospital_wait_b", "Hospital", "waiting", "visitor_idle", new Point(8, 12), null, 55),
			Spot("hospital_chat", "Hospital", "waiting", "chat_node", new Point(7, 10), null, 45)
		});
		AddLayout("Blacksmith", "Workshop with Clint's counter and forge area. Work lane and entrance stay clear. Visitors wait near the shop floor, not on the doorway.", new string[5] { "counter", "forge area", "walls", "furniture", "warp arrival tiles" }, new string[3] { "entrance_buffer", "counter_clear", "warp_clear" }, new string[2] { "Clint stays at the work counter.", "Visitors browse or wait away from the entrance." }, new Rectangle[2]
		{
			Rect(7, 15, 5, 4),
			Rect(2, 13, 4, 3)
		}, new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["counter"] = new Rectangle[1] { Rect(2, 13, 4, 3) },
			["floor"] = new Rectangle[1] { Rect(7, 9, 6, 6) }
		}, new NpcLocationSpot[4]
		{
			Spot("blacksmith_clint_post", "Blacksmith", "counter", "worker_post", new Point(3, 14), new string[1] { "Clint" }, 100),
			Spot("blacksmith_wait_a", "Blacksmith", "floor", "visitor_idle", new Point(8, 13), null, 60),
			Spot("blacksmith_wait_b", "Blacksmith", "floor", "shop_browse", new Point(10, 12), null, 55),
			Spot("blacksmith_chat", "Blacksmith", "floor", "chat_node", new Point(9, 10), null, 45)
		});
		AddLayout("Town", "Central town square with paths, fountain, and surrounding buildings. Open public area with plenty of walking space.", new string[4] { "buildings", "fences", "water", "trees" }, new string[1] { "building_entrances" }, new string[2] { "NPCs spread out across the square.", "Don't cluster at building doors." }, Array.Empty<Rectangle>(), new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["square"] = new Rectangle[1] { Rect(20, 50, 20, 15) },
			["north_path"] = new Rectangle[1] { Rect(20, 15, 20, 10) },
			["south_path"] = new Rectangle[1] { Rect(20, 80, 20, 15) },
			["east_side"] = new Rectangle[1] { Rect(55, 50, 15, 20) }
		}, new NpcLocationSpot[6]
		{
			Spot("town_square_a", "Town", "square", "visitor_idle", new Point(28, 56), null, 60),
			Spot("town_square_b", "Town", "square", "visitor_idle", new Point(32, 58), null, 55),
			Spot("town_square_chat", "Town", "square", "chat_node", new Point(30, 55), null, 50),
			Spot("town_north_idle", "Town", "north_path", "visitor_idle", new Point(25, 20), null, 40),
			Spot("town_south_idle", "Town", "south_path", "visitor_idle", new Point(28, 85), null, 40),
			Spot("town_east_idle", "Town", "east_side", "visitor_idle", new Point(60, 55), null, 35)
		});
		AddLayout("Beach", "Sandy beach with pier, water, and shore. Elliott's cabin is to the east. Open public space.", new string[3] { "water", "rocks", "pier edges" }, Array.Empty<string>(), new string[2] { "NPCs wander the shore or sit near the water.", "Pier is a popular gathering spot." }, Array.Empty<Rectangle>(), new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["shore"] = new Rectangle[1] { Rect(10, 10, 30, 15) },
			["pier"] = new Rectangle[1] { Rect(40, 15, 15, 5) }
		}, new NpcLocationSpot[4]
		{
			Spot("beach_shore_a", "Beach", "shore", "visitor_idle", new Point(20, 15), null, 55),
			Spot("beach_shore_b", "Beach", "shore", "visitor_idle", new Point(15, 12), null, 50),
			Spot("beach_pier_a", "Beach", "pier", "visitor_idle", new Point(45, 17), null, 50),
			Spot("beach_chat", "Beach", "shore", "chat_node", new Point(25, 14), null, 45)
		});
		AddLayout("Mountain", "Mountain area with lake, mine entrance, Robin's shop entrance, and paths. Linus's tent is to the north.", new string[3] { "water", "cliffs", "mine entrance" }, Array.Empty<string>(), new string[2] { "NPCs walk along the paths.", "Lake area is scenic and popular." }, Array.Empty<Rectangle>(), new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["lake"] = new Rectangle[1] { Rect(15, 15, 20, 10) },
			["path"] = new Rectangle[1] { Rect(10, 8, 30, 5) }
		}, new NpcLocationSpot[4]
		{
			Spot("mountain_lake_a", "Mountain", "lake", "visitor_idle", new Point(20, 18), null, 55),
			Spot("mountain_lake_b", "Mountain", "lake", "visitor_idle", new Point(25, 20), null, 50),
			Spot("mountain_path_a", "Mountain", "path", "visitor_idle", new Point(18, 10), null, 45),
			Spot("mountain_chat", "Mountain", "lake", "chat_node", new Point(22, 17), null, 45)
		});
		AddLayout("Forest", "Cindersap Forest south of the farm, with Marnie's ranch, Leah's cottage, and the wizard's tower nearby.", new string[3] { "trees", "water", "cliffs" }, Array.Empty<string>(), new string[2] { "NPCs wander the paths.", "Ranch area is Marnie's domain." }, Array.Empty<Rectangle>(), new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["ranch_area"] = new Rectangle[1] { Rect(30, 60, 15, 10) },
			["north_clearing"] = new Rectangle[1] { Rect(30, 15, 15, 10) },
			["south_path"] = new Rectangle[1] { Rect(20, 85, 20, 10) }
		}, new NpcLocationSpot[3]
		{
			Spot("forest_ranch", "Forest", "ranch_area", "visitor_idle", new Point(35, 65), null, 50),
			Spot("forest_clearing", "Forest", "north_clearing", "visitor_idle", new Point(35, 18), null, 50),
			Spot("forest_chat", "Forest", "north_clearing", "chat_node", new Point(33, 20), null, 45)
		});
		AddLayout("BusStop", "Bus stop transit area between farm and town. Small open space with a bus shelter.", new string[2] { "bus", "road edges" }, Array.Empty<string>(), new string[1] { "NPCs passing through or waiting for the bus." }, Array.Empty<Rectangle>(), new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase) { ["shelter"] = new Rectangle[1] { Rect(12, 8, 8, 5) } }, new NpcLocationSpot[2]
		{
			Spot("busstop_shelter", "BusStop", "shelter", "visitor_idle", new Point(15, 10), null, 50),
			Spot("busstop_waiting", "BusStop", "shelter", "visitor_idle", new Point(17, 10), null, 45)
		});
		AddGenericHome("SamHouse", "Sam's family house. Sam, Jodi, Vincent, and Kent live here.", new string[4] { "Sam", "Jodi", "Vincent", "Kent" }, Rect(3, 14, 10, 8), Rect(14, 14, 10, 8), Rect(3, 5, 12, 8));
		AddGenericHome("HaleyHouse", "Haley and Emily's house.", new string[2] { "Haley", "Emily" }, Rect(3, 14, 10, 8), Rect(14, 14, 6, 6), Rect(3, 5, 12, 8));
		AddGenericHome("ElliottHouse", "Elliott's small seaside cabin on the beach.", new string[1] { "Elliott" }, Rect(2, 4, 8, 6), Rect(2, 4, 4, 3), Rect(6, 4, 4, 3));
		AddGenericHome("ManorHouse", "Mayor Lewis's house.", new string[1] { "Lewis" }, Rect(3, 10, 10, 8), Rect(13, 10, 6, 6), Rect(3, 4, 8, 5));
		AddGenericHome("JoshHouse", "Alex and Evelyn and George's house.", new string[3] { "Alex", "Evelyn", "George" }, Rect(3, 14, 12, 8), Rect(14, 14, 6, 6), Rect(3, 5, 10, 8));
		AddGenericHome("Trailer", "Penny and Pam's trailer home. Small interior.", new string[2] { "Penny", "Pam" }, Rect(3, 5, 6, 5), Rect(9, 5, 4, 4), Rect(3, 3, 4, 3));
		AddGenericHome("AnimalShop", "Marnie's ranch home and shop. Marnie, Shane, and Jas live here.", new string[3] { "Marnie", "Shane", "Jas" }, Rect(3, 10, 10, 8), Rect(14, 10, 6, 6), Rect(3, 4, 10, 5));
		AddGenericHome("LeahHouse", "Leah's cottage in the forest.", new string[1] { "Leah" }, Rect(3, 8, 8, 6), Rect(3, 5, 4, 3), Rect(7, 5, 4, 3));
		AddGenericHome("WizardHouse", "The Wizard's tower.", new string[1] { "Wizard" }, Rect(3, 10, 10, 8), Rect(3, 10, 5, 4), Rect(7, 5, 6, 4));
		AddGenericHome("JojaMart", "JojaMart store. Morris works here.", new string[1] { "Morris" }, Rect(5, 15, 20, 10), Rect(5, 15, 10, 5), Rect(15, 15, 8, 5));
	}

	public bool SupportsLocation(string locationId)
	{
		return !string.IsNullOrWhiteSpace(locationId) && _briefsByLocationId.ContainsKey(locationId);
	}

	public bool TryGetLayoutBrief(string locationId, out NpcMapLayoutBrief brief)
	{
		return _briefsByLocationId.TryGetValue(locationId, out brief);
	}

	public bool IsLongLivedTileAllowed(GameLocation location, Point tile, string zoneId, string spotRole)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		if (location == null || string.IsNullOrWhiteSpace(location.Name))
		{
			return false;
		}
		if (!_briefsByLocationId.TryGetValue(location.Name, out NpcMapLayoutBrief value))
		{
			return true;
		}
		if (IsKeepClearTile(value, tile))
		{
			return false;
		}
		if (!(spotRole == "worker_post") && IsNearWarpTile(location, tile, 1))
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(zoneId) && value.ZoneAreas.TryGetValue(zoneId, out Rectangle[] value2) && value2.Length != 0 && !value2.Any((Rectangle zone) =>
		{
			//IL_0003: Unknown result type (might be due to invalid IL or missing references)
			return zone.Contains(tile);
		}))
		{
			return false;
		}
		return true;
	}

	public ProceduralSpatialTarget BuildProceduralTarget(NPC npc, AutonomyPlanBlock block, bool isResident, bool isWorker)
	{
		if ((block.Type == AutonomyPlanBlockType.RequiredDuty) | isWorker)
		{
			return new ProceduralSpatialTarget
			{
				TargetZoneId = "counter",
				TargetSpotRole = "worker_post",
				Reason = "hold the required worker post"
			};
		}
		AutonomyPlanBlockType type = block.Type;
		if ((type == AutonomyPlanBlockType.Rest || type == AutonomyPlanBlockType.ReturnHome) ? true : false)
		{
			return new ProceduralSpatialTarget
			{
				TargetZoneId = (isResident ? "family_side" : "waiting"),
				TargetSpotRole = (isResident ? "home_idle" : "visitor_idle"),
				Reason = (isResident ? "settle into the home side" : "wait off the main lane")
			};
		}
		if (block.Type == AutonomyPlanBlockType.VisitNpc)
		{
			return new ProceduralSpatialTarget
			{
				TargetZoneId = (isResident ? "family_side" : "shop_floor"),
				TargetSpotRole = "chat_node",
				Reason = "stand somewhere fit for a face to face visit"
			};
		}
		return new ProceduralSpatialTarget
		{
			TargetZoneId = (isResident ? "family_side" : "shop_floor"),
			TargetSpotRole = (isResident ? "home_idle" : "visitor_idle"),
			Reason = (isResident ? "idle deeper in the shared home side" : "idle away from the entrance")
		};
	}

	public bool TryResolveConcreteSpot(GameLocation location, NPC npc, AutonomyPlanBlock block, ProceduralSpatialTarget suggestion, NpcTileReservationService reservations, NpcWalkabilityService walkabilityService, out NpcLocationSpot spot, out Point tile)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0292: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0338: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_040f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0411: Unknown result type (might be due to invalid IL or missing references)
		spot = new NpcLocationSpot();
		tile = Point.Zero;
		if (location == null || string.IsNullOrWhiteSpace(location.Name))
		{
			return false;
		}
		if (!_spotsByLocationId.TryGetValue(location.Name, out List<NpcLocationSpot> value) || value.Count == 0)
		{
			return false;
		}
		string preferredRole = (string.IsNullOrWhiteSpace(suggestion.TargetSpotRole) ? InferRoleFromBlock(block) : suggestion.TargetSpotRole.Trim().ToLowerInvariant());
		string preferredZone = (string.IsNullOrWhiteSpace(suggestion.TargetZoneId) ? string.Empty : suggestion.TargetZoneId.Trim().ToLowerInvariant());
		string npcId = ((Character)npc).Name ?? string.Empty;
		ReservationKind kind = ResolveReservationKind(preferredRole, block);
		List<NpcLocationSpot> list = (from candidate in value
			where candidate.AllowedNpcIds.Length == 0 || candidate.AllowedNpcIds.Contains(npcId, StringComparer.OrdinalIgnoreCase)
			orderby candidate.AllowedNpcIds.Contains(npcId, StringComparer.OrdinalIgnoreCase) descending, string.Equals(candidate.SpotRole, preferredRole, StringComparison.OrdinalIgnoreCase) descending, string.Equals(candidate.ZoneId, preferredZone, StringComparison.OrdinalIgnoreCase) descending, candidate.Priority descending
			select candidate).ToList();
		if (suggestion.TargetTileX.HasValue && suggestion.TargetTileY.HasValue)
		{
			Point val = new Point(suggestion.TargetTileX.Value, suggestion.TargetTileY.Value);
			NpcLocationSpot npcLocationSpot = ResolveSpotForExactTile(list, val, preferredZone, preferredRole) ?? new NpcLocationSpot
			{
				SpotId = $"local_exact:{location.Name}:{preferredZone}:{preferredRole}:{val.X}:{val.Y}",
				LocationId = location.Name,
				ZoneId = preferredZone,
				SpotRole = preferredRole,
				PreferredTile = val,
				AllowedNpcIds = Array.Empty<string>(),
				Priority = 1
			};
			if (npcLocationSpot != null && walkabilityService.IsTileWalkable(location, val, (Character?)(object)npc) && IsLongLivedTileAllowed(location, val, npcLocationSpot.ZoneId, npcLocationSpot.SpotRole) && !reservations.IsReservedByOther(location.Name, val, npcId, kind, ResolveMinimumSpacing(npcLocationSpot.SpotRole)) && reservations.TryReserve(npcId, location.Name, val, npcLocationSpot.SpotId, kind, ResolveMinimumSpacing(npcLocationSpot.SpotRole)))
			{
				spot = npcLocationSpot;
				tile = val;
				return true;
			}
			return false;
		}
		foreach (NpcLocationSpot item in list)
		{
			if (!walkabilityService.TryFindNearestWalkableTile(location, item.PreferredTile, 2, (Character?)(object)npc, out var safeTile) || !IsLongLivedTileAllowed(location, safeTile, item.ZoneId, item.SpotRole) || reservations.IsReservedByOther(location.Name, safeTile, npcId, kind, ResolveMinimumSpacing(item.SpotRole)) || !reservations.TryReserve(npcId, location.Name, safeTile, item.SpotId, kind, ResolveMinimumSpacing(item.SpotRole)))
			{
				continue;
			}
			spot = item;
			tile = safeTile;
			return true;
		}
		return false;
	}

	private static NpcLocationSpot? ResolveSpotForExactTile(List<NpcLocationSpot> compatibleSpots, Point exactTile, string preferredZone, string preferredRole)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		NpcLocationSpot npcLocationSpot = compatibleSpots.Where((NpcLocationSpot candidate) =>
		{
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			return (string.IsNullOrWhiteSpace(preferredZone) || string.Equals(candidate.ZoneId, preferredZone, StringComparison.OrdinalIgnoreCase)) && (string.IsNullOrWhiteSpace(preferredRole) || string.Equals(candidate.SpotRole, preferredRole, StringComparison.OrdinalIgnoreCase)) && TileDistance(candidate.PreferredTile, exactTile) <= 4;
		}).OrderBy((NpcLocationSpot candidate) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return TileDistance(candidate.PreferredTile, exactTile);
		}).ThenByDescending((NpcLocationSpot candidate) => candidate.Priority)
			.FirstOrDefault();
		if (npcLocationSpot != null)
		{
			return npcLocationSpot;
		}
		return compatibleSpots.Where((NpcLocationSpot candidate) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return TileDistance(candidate.PreferredTile, exactTile) <= 4;
		}).OrderBy((NpcLocationSpot candidate) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return TileDistance(candidate.PreferredTile, exactTile);
		}).ThenByDescending((NpcLocationSpot candidate) => candidate.Priority)
			.FirstOrDefault();
	}

	private static int TileDistance(Point a, Point b)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
	}

	private static bool IsNearWarpTile(GameLocation location, Point tile, int radius)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return ((IEnumerable<Warp>)location.warps).Any((Warp warp) => Math.Abs(warp.X - tile.X) <= radius && Math.Abs(warp.Y - tile.Y) <= radius);
	}

	private static bool IsKeepClearTile(NpcMapLayoutBrief brief, Point tile)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return brief.KeepClearAreas.Any((Rectangle area) =>
		{
			//IL_0003: Unknown result type (might be due to invalid IL or missing references)
			return area.Contains(tile);
		});
	}

	private static int ResolveMinimumSpacing(string spotRole)
	{
		if (1 == 0)
		{
		}
		int result = ((spotRole == "chat_node") ? 2 : ((spotRole == "worker_post") ? 1 : 2));
		if (1 == 0)
		{
		}
		return result;
	}

	private static ReservationKind ResolveReservationKind(string spotRole, AutonomyPlanBlock block)
	{
		if (block.Type == AutonomyPlanBlockType.RequiredDuty || string.Equals(spotRole, "worker_post", StringComparison.OrdinalIgnoreCase))
		{
			return ReservationKind.Duty;
		}
		if (string.Equals(spotRole, "chat_node", StringComparison.OrdinalIgnoreCase))
		{
			return ReservationKind.Chat;
		}
		if (block.Type == AutonomyPlanBlockType.Travel)
		{
			return ReservationKind.Transit;
		}
		return ReservationKind.Idle;
	}

	private void AddLayout(string locationId, string summary, string[] blockers, string[] keepClear, string[] norms, Rectangle[] keepClearAreas, Dictionary<string, Rectangle[]> zoneAreas, IEnumerable<NpcLocationSpot> spots)
	{
		_briefsByLocationId[locationId] = new NpcMapLayoutBrief
		{
			LocationId = locationId,
			Summary = summary,
			Blockers = blockers,
			KeepClearZones = keepClear,
			SocialNorms = norms,
			KeepClearAreas = keepClearAreas,
			ZoneAreas = zoneAreas
		};
		_spotsByLocationId[locationId] = spots.OrderByDescending((NpcLocationSpot spot) => spot.Priority).ToList();
	}

	private void AddGenericHome(string locationId, string summary, string[] residentNpcIds, Rectangle livingRoom, Rectangle kitchen, Rectangle bedroom)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		List<NpcLocationSpot> list = new List<NpcLocationSpot>();
		int num = 80;
		foreach (string text in residentNpcIds)
		{
			list.Add(Spot(locationId.ToLowerInvariant() + "_" + text.ToLowerInvariant() + "_home", locationId, "living_room", "home_idle", new Point(livingRoom.X + livingRoom.Width / 2, livingRoom.Y + livingRoom.Height / 2), new string[1] { text }, num));
			num -= 5;
		}
		list.Add(Spot(locationId.ToLowerInvariant() + "_family_shared", locationId, "living_room", "home_idle", new Point(livingRoom.X + 2, livingRoom.Y + 2), residentNpcIds, 60));
		list.Add(Spot(locationId.ToLowerInvariant() + "_kitchen_idle", locationId, "kitchen", "home_idle", new Point(kitchen.X + kitchen.Width / 2, kitchen.Y + kitchen.Height / 2), residentNpcIds, 55));
		list.Add(Spot(locationId.ToLowerInvariant() + "_visitor_a", locationId, "living_room", "visitor_idle", new Point(livingRoom.X + 3, livingRoom.Y + livingRoom.Height / 2), null, 45));
		list.Add(Spot(locationId.ToLowerInvariant() + "_visitor_chat", locationId, "living_room", "chat_node", new Point(livingRoom.X + livingRoom.Width / 2, livingRoom.Y + livingRoom.Height / 2 + 1), null, 40));
		AddLayout(locationId, summary, new string[2] { "furniture", "walls" }, new string[1] { "entrance_buffer" }, new string[2] { "Residents use their own rooms.", "Visitors stay in shared spaces." }, Array.Empty<Rectangle>(), new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase)
		{
			["living_room"] = new Rectangle[1] { livingRoom },
			["kitchen"] = new Rectangle[1] { kitchen },
			["bedroom"] = new Rectangle[1] { bedroom }
		}, list);
	}

	private static NpcLocationSpot Spot(string spotId, string locationId, string zoneId, string spotRole, Point preferredTile, string[]? allowedNpcIds = null, int priority = 0)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		return new NpcLocationSpot
		{
			SpotId = spotId,
			LocationId = locationId,
			ZoneId = zoneId,
			SpotRole = spotRole,
			PreferredTile = preferredTile,
			AllowedNpcIds = (allowedNpcIds ?? Array.Empty<string>()),
			Priority = priority
		};
	}

	private static Rectangle Rect(int x, int y, int width, int height)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(x, y, width, height);
	}

	private static string InferRoleFromBlock(AutonomyPlanBlock block)
	{
		AutonomyPlanBlockType type = block.Type;
		if (1 == 0)
		{
		}
		string result = type switch
		{
			AutonomyPlanBlockType.RequiredDuty => "worker_post", 
			AutonomyPlanBlockType.ReturnHome => "home_idle", 
			AutonomyPlanBlockType.Rest => "home_idle", 
			AutonomyPlanBlockType.VisitNpc => "chat_node", 
			AutonomyPlanBlockType.Socialize => "visitor_idle", 
			_ => "visitor_idle", 
		};
		if (1 == 0)
		{
		}
		return result;
	}
}
