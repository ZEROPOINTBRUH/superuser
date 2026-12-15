/// <summary>
/// One reason to suspect a joining player is a banned player on another account. The first six link the player to a
/// specific banned account; the last five only add weight when such a link exists.
/// </summary>
public enum SuperuserEvasionSignal
{
	/// <summary>Their game is family-shared from a banned account.</summary>
	FamilyShareOwner,
	/// <summary>Same client token (a value the game keeps on the machine) as a banned account.</summary>
	ClientToken,
	/// <summary>Same IP address hash as a banned account.</summary>
	IpAddress,
	/// <summary>Same network (subnet) hash as a banned account.</summary>
	Subnet,
	/// <summary>Staff or an earlier match linked the two accounts.</summary>
	LinkedAlt,
	/// <summary>A current or past name looks like the banned account's.</summary>
	NameSimilar,
	/// <summary>Friends with, or in a party with, the banned account.</summary>
	FriendOrParty,
	/// <summary>Joined soon after the banned account's ban.</summary>
	JoinedSoonAfterBan,
	/// <summary>The Steam account is only days old.</summary>
	FreshAccount,
	/// <summary>The Steam profile is private.</summary>
	PrivateProfile,
	/// <summary>The Steam level is very low.</summary>
	LowLevel,
}
