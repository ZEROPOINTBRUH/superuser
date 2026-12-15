/// <summary>Chooses between a kind's two copies (superuser/&lt;kind&gt;.a.json and .b.json).</summary>
public static class SuperuserDocumentCopies
{
	public const string CopyA = "a";
	public const string CopyB = "b";

	/// <summary>
	/// The newer valid copy wins (A on a tie) and the next save goes to the other. A copy from a newer Superuser
	/// refuses everything. A damaged copy (envelope or data, see <see cref="SuperuserDocumentRead.Damaged"/>) is skipped
	/// with a warning when the other is good; with no good copy and a damaged one, nothing is loaded or written until
	/// someone repairs or removes the file.
	/// </summary>
	public static SuperuserDocumentChoice Choose( string kind, SuperuserDocumentRead a, SuperuserDocumentRead b )
	{
		if ( a.IsNewer || b.IsNewer )
		{
			var newer = a.IsNewer ? Path( kind, CopyA ) + ": " + a.Error : Path( kind, CopyB ) + ": " + b.Error;
			return Refused( newer + " Refusing to load or overwrite it; update Superuser." );
		}

		var useA = a.Document is not null && (b.Document is null || a.Document.Generation >= b.Document.Generation);
		if ( useA ) return Loaded( kind, a, CopyA, b, CopyB );
		if ( b.Document is not null ) return Loaded( kind, b, CopyB, a, CopyA );
		if ( a.IsMissing && b.IsMissing ) return new SuperuserDocumentChoice( null, null, null, true, CopyA, 1 );

		var problems = new List<string>();
		if ( !a.IsMissing ) problems.Add( Path( kind, CopyA ) + ": " + a.Error );
		if ( !b.IsMissing ) problems.Add( Path( kind, CopyB ) + ": " + b.Error );
		return Refused( string.Join( " ", problems ) + " No good copy is left; repair or remove the file." );
	}

	/// <summary>The data path of one copy: superuser/ranks.a.json.</summary>
	public static string Path( string kind, string copy ) => $"{SuperuserStoragePaths.Root}/{kind}.{copy}.json";

	static SuperuserDocumentChoice Loaded( string kind, SuperuserDocumentRead used, string usedCopy, SuperuserDocumentRead other, string otherCopy )
	{
		string warning = null;
		if ( other.Document is null && !other.IsMissing )
			warning = $"{Path( kind, otherCopy )} is damaged ({other.Error}); loaded {Path( kind, usedCopy )} (generation {used.Document.Generation}) instead. The next save replaces it.";
		return new SuperuserDocumentChoice( used.Document, null, warning, true, otherCopy, used.Document.Generation + 1 );
	}

	static SuperuserDocumentChoice Refused( string error ) => new SuperuserDocumentChoice( null, error, null, false, "", 0 );
}
