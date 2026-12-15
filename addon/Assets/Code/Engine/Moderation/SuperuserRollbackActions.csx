/// <summary>
/// /rollback &lt;staff&gt; &lt;period&gt; [confirm] on the host (owners: admin.staff.rollback): without "confirm" it shows
/// what undoing the staff member's moderation over the period would do and keeps that plan for five minutes; with it,
/// that plan is journaled and applied in one change (lifts, put-backs and changes back), players a put-back ban keeps
/// out are kicked and gags are synced. The caller must be able to act on the staff member by rank (so an owner's
/// actions are rolled back only from the console); their own actions they may always roll back.
/// </summary>
public static class SuperuserRollbackActions
{
	public static SuperuserCommandResult Run( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var staff = arguments.Player( "staff" );
		var period = arguments.Duration( "period" );
		if ( period.IsPermanent ) return SuperuserCommandResult.Refused( "invalid", "Give a period like 2h or 7d: actions from that long ago until now are undone." );
		var decision = staff == actor ? null : state.Resolver.MayAct( actor, SuperuserPermissions.Rollback, staff );
		if ( decision is not null && !decision.IsAllowed ) return SuperuserCommandResult.Refused( "denied", $"You can't roll back {state.WhoFor( staff, actor )}: {decision.Reason}" );
		var now = SuperuserHostState.Now();
		var since = Math.Max( 1, now - Math.Min( period.Seconds, now ) );
		if ( !arguments.Has( "confirm" ) ) return Preview( state, actor, staff, period.Seconds, since, now );

		var preview = state.Rollbacks.Take( actor, staff, period.Seconds, now );
		if ( preview is null )
			return SuperuserCommandResult.Refused( "invalid", $"Preview it first with /rollback {staff} {period.Text()} (a preview can be confirmed for {SuperuserRollbackPreviews.KeptSeconds / 60} minutes)." );
		var newer = SuperuserRollbackPlan.Make( state.Data.Ledger, Guid.NewGuid().ToString(), staff, actor, preview.Since, now ).NewerThan( preview );
		var change = preview.Change();
		var unsaved = state.Commit( SuperuserJournalChange.Moderation( change ) );
		if ( unsaved is not null ) return unsaved;

		var landed = SuperuserModerationChanges.Landed( change, state.Data.Ledger );
		state.GagsChanged( host );
		var kicked = SuperuserPunishmentEditActions.KickBanned( state, host );
		var lines = new List<string>
		{
			$"Rolled back {state.WhoFor( staff, actor )}'s moderation since {SuperuserUtc.Text( preview.Since )}: {landed} of {preview.Count} steps done ({preview.Summary()}).",
		};
		if ( landed < preview.Count ) lines.Add( $"{preview.Count - landed} step(s) no longer fitted (changed since the preview) and were left out." );
		if ( newer > 0 ) lines.Add( $"{newer} action(s) made after the preview weren't included; preview again to undo them." );
		if ( kicked > 0 ) lines.Add( $"{kicked} player(s) online were kicked by a ban put back." );
		lines.Add( "Rank, setting and ban-evasion changes aren't rolled back; see the audit log for those." );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	static SuperuserCommandResult Preview( SuperuserHostState state, string actor, string staff, long period, long since, long now )
	{
		var plan = SuperuserRollbackPlan.Make( state.Data.Ledger, Guid.NewGuid().ToString(), staff, actor, since, now );
		var head = $"Rollback of {state.WhoFor( staff, actor )}'s moderation since {SuperuserUtc.Text( since )}: {plan.Summary()}.";
		if ( plan.Count == 0 ) return SuperuserCommandResult.Refused( "nochange", head );
		state.Rollbacks.Keep( actor, plan, period, now );
		var lines = new List<string> { head };
		lines.AddRange( plan.Lines() );
		if ( plan.Count > SuperuserRollbackPlan.MaximumLines ) lines.Add( $"…and {plan.Count - SuperuserRollbackPlan.MaximumLines} more." );
		lines.Add( $"Nothing changed yet. To apply it, type /rollback {staff} {SuperuserDuration.OfSeconds( period ).Text()} confirm within {SuperuserRollbackPreviews.KeptSeconds / 60} minutes." );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}
}
