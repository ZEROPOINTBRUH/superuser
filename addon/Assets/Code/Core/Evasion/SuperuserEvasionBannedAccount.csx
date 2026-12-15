/// <summary>A banned account for ban-evasion checks: its ban (reason, time) and what was seen of it (its identity).</summary>
public sealed class SuperuserEvasionBannedAccount
{
	public string SteamId => Identity.SteamId;
	public string Reason { get; private set; }

	/// <summary>When the ban was made (UTC seconds).</summary>
	public long BannedAt { get; private set; }

	public SuperuserEvasionIdentity Identity { get; private set; }

	/// <summary>A ban on an account with the identity stored for it (<see cref="SuperuserEvasionIdentities"/>).</summary>
	public SuperuserEvasionBannedAccount( SuperuserEvasionIdentity identity, string reason, long bannedAt )
	{
		if ( identity is null ) throw new Exception( "The banned account's identity is missing." );
		Identity = identity;
		Reason = reason ?? "";
		BannedAt = bannedAt;
	}
}
