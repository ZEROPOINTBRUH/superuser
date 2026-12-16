public sealed class CommunityStore : SuperuserStore
{
	const string Root = "community-a/";
	SuperuserDataStore _disk = new SuperuserDataStore();

	public override string Read( string path ) => _disk.Read( Root + path );
	public override string Write( string path, string text ) => _disk.Write( Root + path, text );
	public override bool Delete( string path ) => _disk.Delete( Root + path );
	public override List<string> Files( string folder ) => _disk.Files( Root + folder );
	public override List<string> Folders( string folder ) => _disk.Folders( Root + folder );
	public override bool DeleteFolder( string folder ) => _disk.DeleteFolder( Root + folder );
	public override long Size( string path ) => _disk.Size( Root + path );
}
