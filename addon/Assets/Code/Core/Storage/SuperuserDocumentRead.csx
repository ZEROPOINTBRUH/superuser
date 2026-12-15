/// <summary>
/// What reading one copy gave: a document, or why not (missing, damaged, or from a newer Superuser). A copy whose
/// envelope reads but whose data its kind's reader refuses must be marked with <see cref="Damaged"/> before
/// <see cref="SuperuserDocumentCopies.Choose"/>, so the other copy is used instead.
/// </summary>
public sealed class SuperuserDocumentRead
{
	public SuperuserDocument Document { get; private set; }

	/// <summary>Why there is no document, in plain words; null when there is one or the file doesn't exist.</summary>
	public string Error { get; private set; }

	public bool IsMissing { get; private set; }

	/// <summary>Written by a newer Superuser (unknown schema): it must be neither loaded nor overwritten.</summary>
	public bool IsNewer { get; private set; }

	public SuperuserDocumentRead( SuperuserDocument document, string error, bool isMissing, bool isNewer )
	{
		Document = document;
		Error = error;
		IsMissing = isMissing;
		IsNewer = isNewer;
	}

	/// <summary>The same copy counted as damaged, because its data failed its kind's reader with <c>error</c>.</summary>
	public SuperuserDocumentRead Damaged( string error ) => new SuperuserDocumentRead( null, error, false, false );
}
