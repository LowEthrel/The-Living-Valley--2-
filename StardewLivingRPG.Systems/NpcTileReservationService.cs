using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.Systems;

public sealed class NpcTileReservationService
{
	private sealed class Reservation
	{
		public string NpcId { get; init; } = string.Empty;

		public string LocationId { get; init; } = string.Empty;

		public Point Tile
		{
			[CompilerGenerated]
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return field;
			}
			[CompilerGenerated]
			init
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				field = value;
			}
		}

		public string SpotId { get; init; } = string.Empty;

		public ReservationKind Kind { get; init; } = ReservationKind.Idle;

		public int Spacing { get; init; }
	}

	private readonly Dictionary<string, Reservation> _reservationByNpcId = new Dictionary<string, Reservation>(StringComparer.OrdinalIgnoreCase);

	public void Clear()
	{
		_reservationByNpcId.Clear();
	}

	public void Release(string npcId)
	{
		if (!string.IsNullOrWhiteSpace(npcId))
		{
			_reservationByNpcId.Remove(npcId);
		}
	}

	public bool IsReservedByOther(string locationId, Point tile, string npcId, ReservationKind kind = ReservationKind.Idle, int spacing = 0)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		return _reservationByNpcId.Values.Any((Reservation reservation) =>
		{
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			return !string.Equals(reservation.NpcId, npcId, StringComparison.OrdinalIgnoreCase) && string.Equals(reservation.LocationId, locationId, StringComparison.OrdinalIgnoreCase) && IsConflicting(reservation, tile, kind, spacing);
		});
	}

	public bool TryReserve(string npcId, string locationId, Point tile, string spotId, ReservationKind kind = ReservationKind.Idle, int spacing = 0)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrWhiteSpace(npcId) || string.IsNullOrWhiteSpace(locationId) || tile == Point.Zero)
		{
			return false;
		}
		if (IsReservedByOther(locationId, tile, npcId, kind, spacing))
		{
			return false;
		}
		_reservationByNpcId[npcId] = new Reservation
		{
			NpcId = npcId,
			LocationId = locationId,
			Tile = tile,
			SpotId = spotId,
			Kind = kind,
			Spacing = spacing
		};
		return true;
	}

	public string GetSummary(string locationId)
	{
		return string.Join(", ", _reservationByNpcId.Values.Where((Reservation reservation) => string.Equals(reservation.LocationId, locationId, StringComparison.OrdinalIgnoreCase)).OrderBy((Reservation reservation) => reservation.NpcId, StringComparer.OrdinalIgnoreCase).Select((Reservation reservation) =>
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			return $"{reservation.NpcId}@{reservation.SpotId}[{reservation.Tile.X},{reservation.Tile.Y}]/{reservation.Kind}";
		}));
	}

	private static bool IsConflicting(Reservation reservation, Point tile, ReservationKind requestedKind, int requestedSpacing)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		if (reservation.Tile == tile)
		{
			return true;
		}
		if (reservation.Kind == ReservationKind.Transit && requestedKind == ReservationKind.Transit)
		{
			return false;
		}
		int num = Math.Max(Math.Max(reservation.Spacing, requestedSpacing), ResolveDefaultSpacing(reservation.Kind, requestedKind));
		if (num <= 0)
		{
			return false;
		}
		int num2 = Math.Abs(reservation.Tile.X - tile.X) + Math.Abs(reservation.Tile.Y - tile.Y);
		return num2 <= num;
	}

	private static int ResolveDefaultSpacing(ReservationKind existing, ReservationKind requested)
	{
		if (existing == ReservationKind.Transit || requested == ReservationKind.Transit)
		{
			return 0;
		}
		if (existing == ReservationKind.Duty && requested == ReservationKind.Duty)
		{
			return 1;
		}
		if (existing == ReservationKind.Chat || requested == ReservationKind.Chat)
		{
			return 2;
		}
		return 2;
	}
}
