/// <summary>
/// The longest ban or gag each rank may give (e.g. moderators ban at most 1d). A limit belongs to one group and
/// isn't inherited. The caller's limit comes only from their groups that grant the ban or gag permission: the
/// strictest among those at the highest immunity (a limit beats no limit, so a tied group can't lift it, and a higher
/// group that doesn't grant the permission doesn't count). When none of the caller's groups grants it (it was allowed
/// to them directly, or not at all), the strictest limit any group has applies. No limit set means no limit. Owners, the
/// console and holders of <see cref="SuperuserPermissions.LimitsBypass"/> have none.
/// </summary>
public sealed class SuperuserRankLimits
{
	public const int MaximumLimits = 768;

	Dictionary<string, SuperuserDuration> _limits = new Dictionary<string, SuperuserDuration>();

	public void Set( string group, SuperuserModerationKind kind, SuperuserDuration longest )
	{
		if ( !SuperuserKey.IsValid( group ) || !SuperuserModerationRecord.IsRestrictionKind( kind ) || longest is null )
			throw new Exception( "A limit needs a group, a ban or gag, and a length." );
		var key = Key( group, kind );
		if ( !_limits.ContainsKey( key ) && _limits.Count >= MaximumLimits ) throw new Exception( $"At most {MaximumLimits} rank limits." );
		_limits[key] = longest;
	}

	public void Clear( string group, SuperuserModerationKind kind ) => _limits.Remove( Key( group, kind ) );

	/// <summary>The group's limit for this kind, or null when it has none.</summary>
	public SuperuserDuration Limit( string group, SuperuserModerationKind kind )
	{
		var key = Key( group, kind );
		return _limits.ContainsKey( key ) ? _limits[key] : null;
	}

	/// <summary>Every group with a limit for this kind (for saving and the settings page).</summary>
	public List<string> Groups( SuperuserModerationKind kind )
	{
		var groups = new List<string>();
		var suffix = "|" + SuperuserPunishmentStep.Noun( kind );
		foreach ( var key in _limits.Keys )
			if ( key.EndsWith( suffix ) ) groups.Add( key.Substring( 0, key.Length - suffix.Length ) );
		groups.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return groups;
	}

	/// <summary>May the actor give this punishment? Warnings and kicks have no limits.</summary>
	public SuperuserPunishmentDecision Check( SuperuserRankResolver resolver, string actor, SuperuserPunishmentStep step )
	{
		if ( step is null ) return new SuperuserPunishmentDecision( false, "No punishment was given.", null, 0 );
		if ( !SuperuserModerationRecord.IsRestrictionKind( step.Kind ) ) return Allowed( step, "Warnings and kicks have no length limit." );

		var rank = resolver.RankGroup( actor );
		if ( rank == SuperuserRankResolver.Console || rank == SuperuserGroup.OwnerId ) return Allowed( step, "Owners and the console have no length limits." );
		if ( resolver.Explain( actor, SuperuserPermissions.LimitsBypass ).IsAllowed ) return Allowed( step, "Your rank may exceed length limits." );

		var noun = SuperuserPunishmentStep.Noun( step.Kind );
		var permission = step.Kind == SuperuserModerationKind.Ban ? SuperuserPermissions.Ban : SuperuserPermissions.Gag;
		var direct = !resolver.GrantedByGroups( actor, permission );
		var limited = Strictest( direct ? Groups( step.Kind ) : resolver.GrantingGroups( actor, permission ), step.Kind );
		if ( limited is null ) return Allowed( step, $"Rank '{rank}' has no {noun} limit." );

		var limit = Limit( limited, step.Kind );
		var source = direct ? $"A {noun} allowed to you directly keeps the strictest rank limit ('{limited}')" : $"Rank '{limited}'";
		if ( step.Duration.IsWithin( limit ) ) return Allowed( step, $"Within {source}: {limit.Text()}." );
		var most = limit.IsPermanent ? "permanently" : "for at most " + limit.Text();
		var says = direct ? $"{source}: {noun} {most}" : $"{source} can {noun} {most}";
		return new SuperuserPunishmentDecision( false, $"{says}; ask a higher rank.", null, 0 );
	}

	// The group with the shortest limit for this kind among these, or null when none has one
	string Strictest( List<string> groups, SuperuserModerationKind kind )
	{
		string strictest = null;
		foreach ( var group in groups )
		{
			var limit = Limit( group, kind );
			if ( limit is null ) continue;
			if ( strictest is null || !Limit( strictest, kind ).IsWithin( limit ) ) strictest = group;
		}

		return strictest;
	}

	static SuperuserPunishmentDecision Allowed( SuperuserPunishmentStep step, string reason ) => new SuperuserPunishmentDecision( true, reason, step, 0 );

	static string Key( string group, SuperuserModerationKind kind ) => group + "|" + SuperuserPunishmentStep.Noun( kind );
}
