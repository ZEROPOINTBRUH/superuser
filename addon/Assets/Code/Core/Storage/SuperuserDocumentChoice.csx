/// <summary>
/// Which of a kind's A/B copies to load, and where the next save goes: always over the copy not loaded, with the next
/// generation, so a save cut short leaves the loaded copy whole.
/// </summary>
public sealed class SuperuserDocumentChoice
{
	/// <summary>The document to load; null when there is none yet (fresh server) or on error.</summary>
	public SuperuserDocument Document { get; private set; }

	/// <summary>Why nothing can be loaded or saved, in plain words; null when all is well.</summary>
	public string Error { get; private set; }

	/// <summary>A copy was damaged and skipped: what happened, for a staff notice; null when not.</summary>
	public string Warning { get; private set; }

	/// <summary>False on error: a damaged or newer file must not be overwritten.</summary>
	public bool CanWrite { get; private set; }

	/// <summary>"a" or "b": the copy the next save writes.</summary>
	public string WriteCopy { get; private set; }

	public long NextGeneration { get; private set; }

	public SuperuserDocumentChoice( SuperuserDocument document, string error, string warning, bool canWrite, string writeCopy, long nextGeneration )
	{
		Document = document;
		Error = error;
		Warning = warning;
		CanWrite = canWrite;
		WriteCopy = writeCopy;
		NextGeneration = nextGeneration;
	}

	/// <summary>
	/// Where the save after a successful one goes: the other copy, one generation on. After a failed save keep this
	/// choice: the same copy is written again, and the copy that holds the last good data stays untouched.
	/// </summary>
	public SuperuserDocumentChoice AfterWrite()
	{
		if ( !CanWrite ) return this;
		var other = WriteCopy == SuperuserDocumentCopies.CopyA ? SuperuserDocumentCopies.CopyB : SuperuserDocumentCopies.CopyA;
		return new SuperuserDocumentChoice( Document, null, null, true, other, NextGeneration + 1 );
	}
}
