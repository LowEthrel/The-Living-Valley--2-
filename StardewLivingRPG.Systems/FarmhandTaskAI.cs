using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Netcode;
using StardewLivingRPG.State;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Network;
using StardewValley.TerrainFeatures;

namespace StardewLivingRPG.Systems;

public sealed class FarmhandTaskAI
{
	private readonly FarmhandWorkerState _worker;

	private static readonly string[] CropSpecialistOrder = new string[2] { "water", "harvest" };

	private static readonly string[] AnimalSpecialistOrder = new string[4] { "feed", "pet", "water", "harvest" };

	private static readonly string[] GeneralistOrder = new string[4] { "water", "harvest", "feed", "pet" };

	public FarmhandTaskAI(FarmhandWorkerState worker)
	{
		_worker = worker;
	}

	public List<FarmhandTask> BuildTaskQueue(GameLocation farm)
	{
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		List<FarmhandTask> list = new List<FarmhandTask>();
		List<Vector2> list2 = FindDryCrops(farm);
		List<Vector2> list3 = FindReadyCrops(farm);
		List<FarmhandAnimalTaskTarget> list4 = FindHungryAnimals(farm);
		List<FarmhandAnimalTaskTarget> list5 = FindUnpetAnimals(farm);
		string text = DetermineSpecialty();
		if (1 == 0)
		{
		}
		string[] array;
		if (text == "crop")
		{
			array = CropSpecialistOrder;
		}
		else
		{
			array = ((!(text == "animal")) ? GeneralistOrder : AnimalSpecialistOrder);
		}
		if (1 == 0)
		{
		}
		string[] array2 = array;
		string[] array3 = array2;
		for (int i = 0; i < array3.Length; i++)
		{
			switch (array3[i])
			{
			case "water":
				if (_worker.FarmingSkill <= 0)
				{
					break;
				}
				foreach (Vector2 item in list2)
				{
					list.Add(new FarmhandTask
					{
						Type = FarmhandTaskType.WaterCrop,
						Tile = item,
						Priority = list.Count
					});
				}
				break;
			case "harvest":
				if (_worker.FarmingSkill <= 0)
				{
					break;
				}
				foreach (Vector2 item2 in list3)
				{
					list.Add(new FarmhandTask
					{
						Type = FarmhandTaskType.HarvestCrop,
						Tile = item2,
						Priority = list.Count
					});
				}
				break;
			case "feed":
				if (_worker.RanchingSkill <= 0)
				{
					break;
				}
				foreach (FarmhandAnimalTaskTarget item3 in list4)
				{
					list.Add(new FarmhandTask
					{
						Type = FarmhandTaskType.FeedAnimal,
						Tile = item3.Tile,
						TargetId = item3.TargetId,
						TargetLocationName = item3.TargetLocationName,
						RequiresInteriorVisit = item3.RequiresInteriorVisit,
						Priority = list.Count
					});
				}
				break;
			case "pet":
				if (_worker.RanchingSkill <= 0)
				{
					break;
				}
				foreach (FarmhandAnimalTaskTarget item4 in list5)
				{
					list.Add(new FarmhandTask
					{
						Type = FarmhandTaskType.PetAnimal,
						Tile = item4.Tile,
						TargetId = item4.TargetId,
						TargetLocationName = item4.TargetLocationName,
						RequiresInteriorVisit = item4.RequiresInteriorVisit,
						Priority = list.Count
					});
				}
				break;
			}
		}
		return list;
	}

	private string DetermineSpecialty()
	{
		if (_worker.RanchingSkill >= 7)
		{
			return "animal";
		}
		if (_worker.FarmingSkill >= 7)
		{
			return "crop";
		}
		return "general";
	}

	private static List<Vector2> FindDryCrops(GameLocation farm)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		List<Vector2> list = new List<Vector2>();
		Enumerator<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>> enumerator = ((NetDictionary<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>>)(object)farm.terrainFeatures).Pairs.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				KeyValuePair<Vector2, TerrainFeature> current = enumerator.Current;
				TerrainFeature value = current.Value;
				HoeDirt val = (HoeDirt)(object)((value is HoeDirt) ? value : null);
				if (val != null && val.crop != null && !((NetFieldBase<bool, NetBool>)(object)val.crop.dead).Value && ((NetFieldBase<int, NetInt>)(object)val.state).Value == 0)
				{
					list.Add(current.Key);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return list;
	}

	private static List<Vector2> FindReadyCrops(GameLocation farm)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		List<Vector2> list = new List<Vector2>();
		Enumerator<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>> enumerator = ((NetDictionary<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>>)(object)farm.terrainFeatures).Pairs.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				KeyValuePair<Vector2, TerrainFeature> current = enumerator.Current;
				TerrainFeature value = current.Value;
				HoeDirt val = (HoeDirt)(object)((value is HoeDirt) ? value : null);
				if (val != null && val.crop != null)
				{
					Crop crop = val.crop;
					if (IsCropReadyToHarvest(crop))
					{
						list.Add(current.Key);
					}
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return list;
	}

	private static List<FarmhandAnimalTaskTarget> FindHungryAnimals(GameLocation farm)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		List<FarmhandAnimalTaskTarget> list = new List<FarmhandAnimalTaskTarget>();
		Farm val = (Farm)(object)((farm is Farm) ? farm : null);
		if (val == null)
		{
			return list;
		}
		HashSet<long> hashSet = new HashSet<long>();
		Enumerator<long, FarmAnimal, NetRef<FarmAnimal>, SerializableDictionary<long, FarmAnimal>, NetLongDictionary<FarmAnimal, NetRef<FarmAnimal>>> enumerator = ((NetDictionary<long, FarmAnimal, NetRef<FarmAnimal>, SerializableDictionary<long, FarmAnimal>, NetLongDictionary<FarmAnimal, NetRef<FarmAnimal>>>)(object)((GameLocation)val).animals).Values.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				FarmAnimal current = enumerator.Current;
				if (NeedsFeed(current) && hashSet.Add(((NetFieldBase<long, NetLong>)(object)current.myID).Value) && TryResolveAnimalTaskTile(val, current, out var taskTile))
				{
					list.Add(new FarmhandAnimalTaskTarget
					{
						Tile = taskTile,
						TargetId = ((NetFieldBase<long, NetLong>)(object)current.myID).Value.ToString(),
						TargetLocationName = ((GameLocation)val).Name,
						RequiresInteriorVisit = false
					});
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		foreach (var (val2, val3) in ReadIndoorAnimals(val))
		{
			if (NeedsFeed(val2) && hashSet.Add(((NetFieldBase<long, NetLong>)(object)val2.myID).Value) && TryResolveIndoorAnimalTaskTile(val2, out var taskTile2))
			{
				list.Add(new FarmhandAnimalTaskTarget
				{
					Tile = taskTile2,
					TargetId = ((NetFieldBase<long, NetLong>)(object)val2.myID).Value.ToString(),
					TargetLocationName = val3.NameOrUniqueName,
					RequiresInteriorVisit = true
				});
			}
		}
		return list;
	}

	private static List<FarmhandAnimalTaskTarget> FindUnpetAnimals(GameLocation farm)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		List<FarmhandAnimalTaskTarget> list = new List<FarmhandAnimalTaskTarget>();
		Farm val = (Farm)(object)((farm is Farm) ? farm : null);
		if (val == null)
		{
			return list;
		}
		HashSet<long> hashSet = new HashSet<long>();
		Enumerator<long, FarmAnimal, NetRef<FarmAnimal>, SerializableDictionary<long, FarmAnimal>, NetLongDictionary<FarmAnimal, NetRef<FarmAnimal>>> enumerator = ((NetDictionary<long, FarmAnimal, NetRef<FarmAnimal>, SerializableDictionary<long, FarmAnimal>, NetLongDictionary<FarmAnimal, NetRef<FarmAnimal>>>)(object)((GameLocation)val).animals).Values.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				FarmAnimal current = enumerator.Current;
				if (!((NetFieldBase<bool, NetBool>)(object)current.wasPet).Value && hashSet.Add(((NetFieldBase<long, NetLong>)(object)current.myID).Value) && TryResolveAnimalTaskTile(val, current, out var taskTile))
				{
					list.Add(new FarmhandAnimalTaskTarget
					{
						Tile = taskTile,
						TargetId = ((NetFieldBase<long, NetLong>)(object)current.myID).Value.ToString(),
						TargetLocationName = ((GameLocation)val).Name,
						RequiresInteriorVisit = false
					});
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		foreach (var (val2, val3) in ReadIndoorAnimals(val))
		{
			if (!((NetFieldBase<bool, NetBool>)(object)val2.wasPet).Value && hashSet.Add(((NetFieldBase<long, NetLong>)(object)val2.myID).Value) && TryResolveIndoorAnimalTaskTile(val2, out var taskTile2))
			{
				list.Add(new FarmhandAnimalTaskTarget
				{
					Tile = taskTile2,
					TargetId = ((NetFieldBase<long, NetLong>)(object)val2.myID).Value.ToString(),
					TargetLocationName = val3.NameOrUniqueName,
					RequiresInteriorVisit = true
				});
			}
		}
		return list;
	}

	private static bool NeedsFeed(FarmAnimal animal)
	{
		if (!TryReadNetIntLikeValue(animal, "fullness", out var value))
		{
			return false;
		}
		return value <= 0;
	}

	private static bool IsCropReadyToHarvest(Crop crop)
	{
		if (((NetFieldBase<bool, NetBool>)(object)crop.dead).Value)
		{
			return false;
		}
		if (((NetFieldBase<int, NetInt>)(object)crop.currentPhase).Value < ((NetList<int, NetInt>)(object)crop.phaseDays).Count - 1)
		{
			return false;
		}
		if (!((NetFieldBase<bool, NetBool>)(object)crop.fullyGrown).Value)
		{
			return true;
		}
		return ((NetFieldBase<int, NetInt>)(object)crop.dayOfCurrentPhase).Value <= 0;
	}

	private static bool TryResolveAnimalTaskTile(Farm farm, FarmAnimal animal, out Vector2 taskTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		taskTile = ((Character)animal).Tile;
		GameLocation currentLocation = ((Character)animal).currentLocation;
		if (string.Equals((currentLocation != null) ? currentLocation.Name : null, ((GameLocation)farm).Name, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (TryResolveHomeBuildingTile(animal, out var tile))
		{
			taskTile = new Vector2((float)tile.X, (float)tile.Y);
			return true;
		}
		return false;
	}

	private static bool TryResolveIndoorAnimalTaskTile(FarmAnimal animal, out Vector2 taskTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		taskTile = ((Character)animal).Tile;
		return taskTile != Vector2.Zero;
	}

	private static IEnumerable<(FarmAnimal Animal, GameLocation InteriorLocation)> ReadIndoorAnimals(Farm farm)
	{
		foreach (Building building in ((GameLocation)farm).buildings)
		{
			GameLocation indoors = ((NetFieldBase<GameLocation, NetRef<GameLocation>>)(object)building.indoors).Value;
			if (indoors == null)
			{
				continue;
			}
			object obj = ((object)indoors).GetType().GetProperty("animals", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(indoors);
			if (!(obj is IDictionary dictionary))
			{
				continue;
			}
			foreach (DictionaryEntry item in dictionary)
			{
				obj = item.Value;
				FarmAnimal animal = (FarmAnimal)((obj is FarmAnimal) ? obj : null);
				if (animal != null)
				{
					yield return (Animal: animal, InteriorLocation: indoors);
				}
			}
		}
	}

	private static bool TryResolveHomeBuildingTile(FarmAnimal animal, out Point tile)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		tile = Point.Zero;
		object obj = null;
		PropertyInfo property = ((object)animal).GetType().GetProperty("home", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			obj = property.GetValue(animal);
		}
		else
		{
			FieldInfo field = ((object)animal).GetType().GetField("home", BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if ((object)field != null)
			{
				obj = field.GetValue(animal);
			}
		}
		if (obj == null)
		{
			return false;
		}
		if (!TryReadNetIntLikeValue(obj, "tileX", out var value) || !TryReadNetIntLikeValue(obj, "tileY", out var value2))
		{
			return false;
		}
		tile = new Point(value, value2 + 1);
		return true;
	}

	private static bool TryReadNetIntLikeValue(object instance, string memberName, out int value)
	{
		value = 0;
		PropertyInfo property = instance.GetType().GetProperty(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null)
		{
			return TryReadValue(property.GetValue(instance), out value);
		}
		FieldInfo field = instance.GetType().GetField(memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null)
		{
			return TryReadValue(field.GetValue(instance), out value);
		}
		return false;
	}

	private static bool TryReadValue(object? raw, out int value)
	{
		value = 0;
		if (raw == null)
		{
			return false;
		}
		if (raw is int num)
		{
			value = num;
			return true;
		}
		PropertyInfo property = raw.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property?.GetValue(raw) is int num2)
		{
			value = num2;
			return true;
		}
		if (property?.GetValue(raw) is byte b)
		{
			value = b;
			return true;
		}
		return false;
	}
}
