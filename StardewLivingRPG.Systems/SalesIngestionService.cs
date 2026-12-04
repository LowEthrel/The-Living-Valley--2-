using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class SalesIngestionService
{
	private readonly Dictionary<string, int> _pendingSales = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public void AddSale(string cropId, int count)
	{
		if (!string.IsNullOrWhiteSpace(cropId) && count > 0)
		{
			_pendingSales.TryGetValue(cropId, out var value);
			_pendingSales[cropId] = value + count;
		}
	}

	public Dictionary<string, int> DrainPendingSales()
	{
		Dictionary<string, int> result = new Dictionary<string, int>(_pendingSales, StringComparer.OrdinalIgnoreCase);
		_pendingSales.Clear();
		return result;
	}
}
