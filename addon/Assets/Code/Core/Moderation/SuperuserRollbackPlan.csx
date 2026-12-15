/// <summary>
/// What undoing one staff member's moderation since a time takes, worked out from the ledger without changing it:
/// their bans, gags, warnings and notes are lifted; what they lifted is put back as a new record (a ban or gag only
/// while its end is still ahead and the player has none of that kind in force); their edits are changed back where
/// the value is still theirs. Kicks can't be undone and are only counted. Newest actions first, at most
/// <see cref="SuperuserModerationChanges.MaximumSteps"/> steps (<see cref="Truncated"/> says more are left). Each step
/// has a key, so a preview can be compared with the plan made again at confirmation.
/// </summary>
public sealed class SuperuserRollbackPlan
{
	/// <summary>Step lines a preview shows; the rest are counted.</summary>
	public const int MaximumLines = 10;

	public string Id { get; private set; }
	public string Staff { get; private set; }
	public string Actor { get; private set; }
	public long Since { get; private set; }
	public int Lifts { get; private set; }
	public int Reinstates { get; private set; }
	public int Reverts { get; private set; }
	public int Kicks { get; private set; }
	public int Skipped { get; private set; }
	public bool Truncated { get; private set; }

	List<JsonObject> _steps = new List<JsonObject>();
	HashSet<string> _keys = new HashSet<string>();
	List<string> _lines = new List<string>();
	HashSet<string> _lifting = new HashSet<string>();
	HashSet<string> _restored = new HashSet<string>();
	Dictionary<string, string> _values = new Dictionary<string, string>();
	string _reason;
	long _now;

	SuperuserRollbackPlan( string id, string staff, string actor, long since, long now )
	{
		Id = id;
		Staff = staff;
		Actor = actor;
		Since = since;
		_now = now;
		var reason = $"Rolled back: actions of {staff} since {SuperuserUtc.Text( since )}";
		_reason = reason.Length > SuperuserModerationRecord.MaximumReasonLength ? reason.Substring( 0, SuperuserModerationRecord.MaximumReasonLength ) : reason;
	}

	/// <summary>The plan for undoing what <c>staff</c> did from <c>since</c> to <c>now</c>, by <c>actor</c>; <c>id</c> names it (a request id).</summary>
	public static SuperuserRollbackPlan Make( SuperuserModerationLedger ledger, string id, string staff, string actor, long since, long now )
	{
		var plan = new SuperuserRollbackPlan( id, staff, actor, since, now );
		var records = ledger.All();
		for ( var i = records.Count - 1; i >= 0; i-- ) plan.Made( records[i] );
		for ( var i = records.Count - 1; i >= 0; i-- ) plan.Lifted( ledger, records[i] );
		plan.Edited( records, ledger );
		return plan;
	}

	public int Count => _steps.Count;

	/// <summary>The journal change that makes it (<see cref="SuperuserModerationChanges.Rollback"/>).</summary>
	public JsonObject Change() => SuperuserModerationChanges.Rollback( Id, Staff, Actor, Since, _steps );

	/// <summary>The first <see cref="MaximumLines"/> steps in words (a copy).</summary>
	public List<string> Lines() => _lines.ToList();

	/// <summary>Steps in this plan that <c>preview</c> didn't have: actions made after the preview.</summary>
	public int NewerThan( SuperuserRollbackPlan preview )
	{
		var newer = 0;
		foreach ( var key in _keys )
			if ( !preview.HasStep( key ) ) newer++;
		return newer;
	}

	/// <summary>Whether the plan has the step with this key.</summary>
	public bool HasStep( string key ) => _keys.Contains( key );

	/// <summary>"lift 3, put back 1, change back 2; 1 kick can't be undone; 1 skipped".</summary>
	public string Summary()
	{
		var parts = new List<string>();
		if ( Lifts > 0 ) parts.Add( $"lift {Lifts}" );
		if ( Reinstates > 0 ) parts.Add( $"put back {Reinstates}" );
		if ( Reverts > 0 ) parts.Add( $"change back {Reverts}" );
		var text = parts.Count == 0 ? "nothing to undo" : string.Join( ", ", parts );
		if ( Kicks > 0 ) text += $"; {Kicks} kick(s) can't be undone";
		if ( Skipped > 0 ) text += $"; {Skipped} skipped (changed since, ended, or in force again)";
		if ( Truncated ) text += $"; more than {SuperuserModerationChanges.MaximumSteps} steps: run it again afterwards for the rest";
		return text;
	}

	// A record the staff member made in the period: lifted, unless it is a kick or lifted already
	void Made( SuperuserModerationRecord record )
	{
		if ( record.Actor != Staff || record.Created < Since ) return;
		if ( !record.IsRevocable )
		{
			Kicks++;
			return;
		}

		if ( record.IsRevoked ) return;
		if ( !Add( "revoke:" + record.Id, SuperuserModerationChanges.Revoke( record.Id, Actor, _reason, _now ),
			$"Lift {Noun( record )} {record.ShortId} on {record.Target}: {record.Reason}" ) ) return;
		_lifting.Add( record.Id );
		Lifts++;
	}

	// A record the staff member lifted in the period (and didn't make in it): put back as a new record
	void Lifted( SuperuserModerationLedger ledger, SuperuserModerationRecord record )
	{
		if ( record.RevokedBy != Staff || record.Revoked < Since || (record.Actor == Staff && record.Created >= Since) ) return;
		var slot = record.Target + "|" + SuperuserModerationFormat.KindName( record.Kind );
		var active = record.IsRestriction ? ledger.Active( record.Target, record.Kind, _now ) : null;
		var enforced = active is not null && !_lifting.Contains( active.Id );
		if ( record.IsRestriction && ((record.Expires != 0 && record.Expires <= _now) || enforced || _restored.Contains( slot )) )
		{
			Skipped++;
			return;
		}

		var copy = new SuperuserModerationRecord( Guid.NewGuid().ToString(), record.Kind, record.Target, Actor, record.Reason, _now, record.Expires );
		copy.Classify( record.Template, record.Points );
		// The address part reaches as far as the original did, not as far as the owner confirming the rollback
		if ( record.Ip != "" ) copy.BanAddress( record.Ip, record.IpRank );
		if ( record.Policy ) copy.MarkPolicy();
		if ( copy.Problem() is not null || !Add( "reinstate:" + record.Id, SuperuserModerationChanges.Reinstate( copy ),
			$"Put back {Noun( record )} {record.ShortId} on {record.Target} as {copy.ShortId}: {record.Reason}" ) ) return;
		if ( record.IsRestriction ) _restored.Add( slot );
		Reinstates++;
	}

	// The staff member's edits in the period on records that stay, each record's newest first (so each changes back to
	// the value the one before it left): changed back while the value is still theirs. A lifted record's reason is
	// changed back too; its end no longer matters
	void Edited( List<SuperuserModerationRecord> records, SuperuserModerationLedger ledger )
	{
		var index = 0;
		for ( var i = records.Count - 1; i >= 0; i-- )
		{
			var record = records[i];
			if ( _lifting.Contains( record.Id ) || record.EditCount == 0 ) continue;
			var edits = record.Edits();
			for ( var j = edits.Count - 1; j >= 0; j-- )
			{
				if ( edits[j].Actor != Staff || edits[j].Time < Since || (edits[j].IsExpires && record.IsRevoked) ) continue;
				Revert( ledger, record, edits[j], index );
				index++;
			}
		}
	}

	void Revert( SuperuserModerationLedger ledger, SuperuserModerationRecord record, SuperuserModerationEdit edit, int index )
	{
		var key = record.Id + "|" + edit.Field;
		var now = _values.ContainsKey( key ) ? _values[key] : (edit.IsExpires ? record.Expires.ToString() : record.Reason);
		// An older end that would put a restriction back in force is only restored on the one enforced (none newer exists)
		var reopens = edit.IsExpires && !record.IsActive( _now ) && (edit.FromTime == 0 || edit.FromTime > _now) && !ledger.IsLatest( record );
		if ( now != edit.To || reopens )
		{
			Skipped++;
			return;
		}

		var undo = new SuperuserModerationEdit( Id + "-" + index.ToString( "x" ), _now, Actor, edit.Field, now, edit.From );
		if ( undo.Problem() is not null || !Add( "revert:" + edit.Id, SuperuserModerationChanges.Amend( record.Id, undo ),
			$"Change {record.ShortId}'s {Field( edit )} back: {Shown( edit, false )} → {Shown( edit, true )}" ) ) return;
		_values[key] = edit.From;
		Reverts++;
	}

	bool Add( string key, JsonObject step, string line )
	{
		if ( _steps.Count >= SuperuserModerationChanges.MaximumSteps )
		{
			Truncated = true;
			return false;
		}

		_steps.Add( step );
		_keys.Add( key );
		if ( _lines.Count < MaximumLines ) _lines.Add( line );
		return true;
	}

	static string Field( SuperuserModerationEdit edit ) => edit.IsExpires ? "end" : "reason";

	// The value before (from) or after the edit, in words
	static string Shown( SuperuserModerationEdit edit, bool from )
	{
		if ( !edit.IsExpires ) return from ? edit.From : edit.To;
		var time = from ? edit.FromTime : edit.ToTime;
		return time == 0 ? "permanent" : SuperuserUtc.Text( time );
	}

	static string Noun( SuperuserModerationRecord record )
	{
		if ( record.Kind == SuperuserModerationKind.VoiceGag ) return "gag";
		return SuperuserModerationFormat.KindName( record.Kind );
	}
}
