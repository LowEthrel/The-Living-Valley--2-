using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class NpcRoutePlannerService
{
	private readonly WorldTopologyService _topologyService;

	private readonly DestinationRegistryService _destinationRegistryService;

	public NpcRoutePlannerService(WorldTopologyService topologyService, DestinationRegistryService destinationRegistryService)
	{
		_topologyService = topologyService;
		_destinationRegistryService = destinationRegistryService;
	}

	public CompiledRoute? PlanRoute(WorldGraph graph, string npcId, string fromLocationId, string toLocationId, int maxTravelMinutes)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		TopologyNode value;
		if (string.Equals(fromLocationId, toLocationId, StringComparison.OrdinalIgnoreCase))
		{
			return new CompiledRoute
			{
				SourceLocationId = fromLocationId,
				DestinationLocationId = toLocationId,
				TotalEstimatedMinutes = 0,
				FinalArrivalTile = (graph.Nodes.TryGetValue(toLocationId, out value) ? value.DefaultTile : Point.Zero)
			};
		}
		List<TopologyEdge> list = _topologyService.FindRoute(graph, fromLocationId, toLocationId);
		if (list == null || list.Count == 0)
		{
			return null;
		}
		int num = _topologyService.EstimateTotalMinutes(list);
		if (num > maxTravelMinutes)
		{
			return null;
		}
		List<RouteSegment> list2 = new List<RouteSegment>();
		foreach (TopologyEdge item in list)
		{
			list2.Add(new RouteSegment
			{
				FromLocationId = item.FromLocationId,
				ToLocationId = item.ToLocationId,
				DepartureTile = item.WarpFromTile,
				ArrivalTile = item.WarpToTile,
				EstimatedMinutes = item.EstimatedTravelMinutes,
				IsWarp = item.IsWarp,
				IsDoor = item.IsDoor
			});
		}
		Point finalArrivalTile = (graph.Nodes.TryGetValue(toLocationId, out TopologyNode value2) ? value2.DefaultTile : Point.Zero);
		if (list2.Count > 0)
		{
			finalArrivalTile = list2[list2.Count - 1].ArrivalTile;
		}
		return new CompiledRoute
		{
			SourceLocationId = fromLocationId,
			DestinationLocationId = toLocationId,
			Segments = list2,
			TotalEstimatedMinutes = num,
			FinalArrivalTile = finalArrivalTile
		};
	}

	public void CompileRoutesForPlan(WorldGraph graph, string npcId, NpcDailyPlan plan, string startLocation, int maxTravelMinutes)
	{
		string text = startLocation;
		foreach (AutonomyPlanBlock block in plan.Blocks)
		{
			if (!string.IsNullOrWhiteSpace(block.TargetLocation) && !string.Equals(block.TargetLocation, text, StringComparison.OrdinalIgnoreCase))
			{
				CompiledRoute compiledRoute = PlanRoute(graph, npcId, text, block.TargetLocation, maxTravelMinutes);
				if (compiledRoute != null)
				{
					block.Route = compiledRoute;
					block.EstimatedArrivalTime = AddMinutes(block.StartTime, compiledRoute.TotalEstimatedMinutes);
					text = block.TargetLocation;
				}
				else
				{
					block.FailureReason = "path_failed";
				}
			}
		}
	}

	public CompiledRoute? PlanFallbackRoute(WorldGraph graph, string npcId, string currentLocationId)
	{
		foreach (TopologyNode value in graph.Nodes.Values)
		{
			if (string.Equals(value.Category, "public", StringComparison.OrdinalIgnoreCase) && !string.Equals(value.LocationId, currentLocationId, StringComparison.OrdinalIgnoreCase))
			{
				CompiledRoute compiledRoute = PlanRoute(graph, npcId, currentLocationId, value.LocationId, 30);
				if (compiledRoute != null)
				{
					return compiledRoute;
				}
			}
		}
		return null;
	}

	private static int AddMinutes(int timeOfDay, int minutes)
	{
		int num = timeOfDay / 100;
		int num2 = timeOfDay % 100;
		num2 += minutes;
		num += num2 / 60;
		num2 %= 60;
		return num * 100 + num2;
	}
}
