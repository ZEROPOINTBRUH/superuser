/// <summary>A module found in the loaded scripts, as its type describes itself, and where it stands.</summary>
public sealed class SuperuserModuleEntry
{
	public const int MaximumTextLength = 256;

	/// <summary>The script type's name (for TypeLibrary), unique.</summary>
	public string TypeName { get; private set; }

	public string Id { get; private set; }
	public string Title { get; private set; }
	public string Version { get; private set; }
	public string Author { get; private set; }
	public int ApiVersion { get; private set; }

	/// <summary>Ids of the modules it needs, started before it.</summary>
	public List<string> Requires { get; private set; }

	/// <summary>running, stopped, disabled, skipped or failed.</summary>
	public string State { get; private set; }

	/// <summary>Why it isn't running, in plain words; "" when it is.</summary>
	public string Reason { get; private set; }

	public SuperuserModuleEntry( string typeName, string id, string title, string version, string author, int apiVersion, string requires )
	{
		TypeName = typeName ?? "";
		Id = id ?? "";
		Title = Clip( title );
		Version = Clip( version );
		Author = Clip( author );
		ApiVersion = apiVersion;
		Requires = new List<string>();
		foreach ( var part in (requires ?? "").Split( ',' ) )
		{
			var trimmed = part.Trim();
			if ( trimmed != "" && !Requires.Contains( trimmed ) ) Requires.Add( trimmed );
		}

		State = "stopped";
		Reason = "";
	}

	public void Mark( string state, string reason )
	{
		State = state;
		Reason = reason ?? "";
	}

	public bool IsRunning => State == "running";

	static string Clip( string text )
	{
		var value = text ?? "";
		return value.Length > MaximumTextLength ? value.Substring( 0, MaximumTextLength ) : value;
	}
}
