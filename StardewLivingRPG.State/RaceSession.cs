using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewLivingRPG.State;

public sealed class RaceSession
{
	public List<ChickenRacer> Racers { get; set; } = new List<ChickenRacer>();

	public int PlayerBetIndex { get; set; } = -1;

	public int BetAmount { get; set; }

	public float[] Positions { get; set; } = Array.Empty<float>();

	public bool RaceInProgress { get; set; }

	public bool RaceFinished { get; set; }

	public int WinnerIndex { get; set; } = -1;

	public int RaceSeed { get; set; }

	public int RaceNumber { get; set; }

	public List<RaceEvent>? EventTimeline { get; set; }

	public bool IsPhotoFinish { get; set; }

	public string? PhotoFinishNote { get; set; }

	public List<int> FinishTicks { get; set; } = new List<int>();

	public ChickenRaceState? OwnerState { get; set; }

	public int RaceTick { get; set; }

	public Dictionary<string, int> StumbleUntilTick { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);

	public Dictionary<string, int> DistractedUntilTick { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);

	public HashSet<string> ExhaustedChickenIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);

	public void InitializePositions()
	{
		Positions = new float[Racers.Count];
		Array.Clear(Positions, 0, Positions.Length);
		FinishTicks = Enumerable.Repeat(-1, Racers.Count).ToList();
		RaceTick = 0;
		StumbleUntilTick.Clear();
		DistractedUntilTick.Clear();
		ExhaustedChickenIds.Clear();
	}
}
