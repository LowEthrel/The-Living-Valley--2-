using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;

namespace StardewLivingRPG.Systems;

public static class FarmhandAnimations
{
	private const int WalkFrameCount = 16;

	private const int FramesPerAction = 16;

	private const int FramesPerFacing = 4;

	private const int FrameMilliseconds = 120;

	private static readonly Dictionary<string, FarmhandTaskType[]> ActionBlocks = new Dictionary<string, FarmhandTaskType[]>(StringComparer.OrdinalIgnoreCase)
	{
		["Rowan"] = new FarmhandTaskType[2]
		{
			FarmhandTaskType.WaterCrop,
			FarmhandTaskType.HarvestCrop
		},
		["Thora"] = new FarmhandTaskType[2]
		{
			FarmhandTaskType.FeedAnimal,
			FarmhandTaskType.PetAnimal
		},
		["Piper"] = new FarmhandTaskType[3]
		{
			FarmhandTaskType.WaterCrop,
			FarmhandTaskType.HarvestCrop,
			FarmhandTaskType.FeedAnimal
		}
	};

	public static void Play(NPC npc, FarmhandTask? task)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		if (task == null || !ActionBlocks.TryGetValue(((Character)npc).Name, out FarmhandTaskType[] value))
		{
			return;
		}
		int num = Array.IndexOf(value, task.Type);
		if (num >= 0)
		{
			int num2 = ResolveFacing(npc, task.Tile);
			((Character)npc).faceDirection(num2);
			if (1 == 0)
			{
			}
			int num3 = num2 switch
			{
				2 => 0, 
				1 => 1, 
				0 => 2, 
				_ => 3, 
			};
			if (1 == 0)
			{
			}
			int num4 = num3;
			int num5 = 16 + num * 16 + num4 * 4;
			List<AnimationFrame> list = new List<AnimationFrame>();
			for (int i = 0; i < 4; i++)
			{
				list.Add(new AnimationFrame(num5 + i, 120));
			}
			((Character)npc).Sprite.setCurrentAnimation(list);
		}
	}

	public static void Stop(NPC npc)
	{
		((Character)npc).Sprite.StopAnimation();
	}

	private static int ResolveFacing(NPC npc, Vector2 target)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)target.X - ((Character)npc).TilePoint.X;
		int num2 = (int)target.Y - ((Character)npc).TilePoint.Y;
		if (num == 0 && num2 == 0)
		{
			return ((Character)npc).FacingDirection;
		}
		if (Math.Abs(num) > Math.Abs(num2))
		{
			return (num > 0) ? 1 : 3;
		}
		return (num2 > 0) ? 2 : 0;
	}
}
