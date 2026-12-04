using System;

namespace StardewLivingRPG.Integrations;

public sealed class DeviceAuthTokenPollResult
{
	public string Status { get; set; } = "pending";

	public string? P2Key { get; set; }

	public string? ErrorMessage { get; set; }

	public bool IsAuthorized => string.Equals(Status, "authorized", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(P2Key);

	public bool IsTerminalFailure => string.Equals(Status, "expired", StringComparison.OrdinalIgnoreCase) || string.Equals(Status, "denied", StringComparison.OrdinalIgnoreCase) || string.Equals(Status, "invalid", StringComparison.OrdinalIgnoreCase) || string.Equals(Status, "error", StringComparison.OrdinalIgnoreCase) || string.Equals(Status, "unauthorized_client", StringComparison.OrdinalIgnoreCase) || string.Equals(Status, "access_denied", StringComparison.OrdinalIgnoreCase) || string.Equals(Status, "expired_token", StringComparison.OrdinalIgnoreCase);
}
