/// <summary>
/// One stored file: what it holds (<see cref="Kind"/>), the schema version of its data, and its generation (each save
/// of a kind counts up, so of its A and B copies the newer one wins).
/// </summary>
public sealed class SuperuserDocument
{
	public string Kind { get; private set; }
	public int Schema { get; private set; }
	public long Generation { get; private set; }
	public JsonObject Data { get; private set; }

	public SuperuserDocument( string kind, int schema, long generation, JsonObject data )
	{
		if ( !SuperuserKey.IsValid( kind ) ) throw new Exception( $"Document kind '{kind}' must be a lowercase key." );
		if ( schema < 1 || generation < 0 || data is null ) throw new Exception( "A document needs a schema from 1, a generation from 0 and data." );
		Kind = kind;
		Schema = schema;
		Generation = generation;
		Data = data;
	}
}
