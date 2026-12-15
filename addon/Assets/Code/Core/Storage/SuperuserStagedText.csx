/// <summary>
/// A large file's text put together from pieces, so no single frame serializes the whole file: the envelope written
/// with <see cref="Marker"/> as the value of the data's last field, and that field's array items serialized a few at
/// a time elsewhere. <see cref="Join"/> gives the same JSON the whole document would serialize to.
/// </summary>
public sealed class SuperuserStagedText
{
	/// <summary>Stands in for the array in the envelope; it must be the data's last field.</summary>
	public const string Marker = "superuser.staged.items";

	string _head;

	/// <summary><c>envelope</c>: the document's text with <see cref="Marker"/> as its data's last field. Throws when it isn't.</summary>
	public SuperuserStagedText( string envelope )
	{
		// The envelope ends with the marker as the data's last value, then data's and the envelope's closing braces
		var suffix = "\"" + Marker + "\"}}";
		if ( envelope is null || envelope.Length < suffix.Length || envelope.Substring( envelope.Length - suffix.Length ) != suffix )
			throw new Exception( "The file's outline doesn't end with the place for its items." );
		_head = envelope.Substring( 0, envelope.Length - suffix.Length );
	}

	/// <summary>The whole text with <c>items</c> (each a JSON value) as the array. Throws when it is larger than a file may be.</summary>
	public string Join( List<string> items )
	{
		var text = _head + "[" + string.Join( ",", items ) + "]}}";
		if ( text.Length > SuperuserJson.MaximumLength )
			throw new Exception( $"The file would be {text.Length} characters, more than the {SuperuserJson.MaximumLength} it may hold." );
		return text;
	}
}
