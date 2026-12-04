using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley.Menus;

namespace StardewLivingRPG.UI;

public static class MenuNavigation
{
	public static void LinkByPosition(IList<ClickableComponent> components)
	{
		foreach (ClickableComponent component in components)
		{
			component.leftNeighborID = FindNeighbor(component, components, -1, 0);
			component.rightNeighborID = FindNeighbor(component, components, 1, 0);
			component.upNeighborID = FindNeighbor(component, components, 0, -1);
			component.downNeighborID = FindNeighbor(component, components, 0, 1);
		}
	}

	private static int FindNeighbor(ClickableComponent from, IList<ClickableComponent> components, int dx, int dy)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		Point center = from.bounds.Center;
		ClickableComponent val = null;
		int num = int.MaxValue;
		foreach (ClickableComponent component in components)
		{
			if (component == from)
			{
				continue;
			}
			Point val2 = new Point(component.bounds.Center.X - center.X, component.bounds.Center.Y - center.Y);
			int num2 = ((dx != 0) ? (val2.X * dx) : (val2.Y * dy));
			if (num2 > 0)
			{
				int num3 = Math.Abs((dx != 0) ? val2.Y : val2.X);
				int num4 = num2 + num3 * 2;
				if (num4 < num)
				{
					num = num4;
					val = component;
				}
			}
		}
		return val?.myID ?? (-1);
	}
}
