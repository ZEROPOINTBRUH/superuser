/// <summary>
/// Whether one player may physgun, carry, tool or hurt another, by rank (immunity): never a player above them, never an
/// owner (owners can't act on each other either), and one of equal rank only when the equal-rank setting allows it.
/// Players with no staff rank (immunity 0) aren't protected from each other: that is ordinary play.
/// </summary>
public static class SuperuserGameplayImmunity
{
	/// <summary>True when the actor (immunity <c>actor</c>) is refused against a target with immunity <c>target</c>.</summary>
	public static bool Refuses( int actor, int target, bool equalRankMayAct )
	{
		if ( target <= 0 ) return false;
		if ( target >= SuperuserOwners.OwnerImmunity ) return true;
		if ( target > actor ) return true;
		return target == actor && !equalRankMayAct;
	}
}
