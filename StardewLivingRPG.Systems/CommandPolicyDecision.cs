namespace StardewLivingRPG.Systems;

public readonly record struct CommandPolicyDecision(bool Allowed, string ContextTag, string Command, string ReasonCode);
