/// <summary>Only the original host selects storage, before any ranks, owners or journal entries are read.</summary>
public static class SuperuserStorage
{
	public const string Config = "superuser-storage.json";

	public static SuperuserStore Open()
	{
		var disk = new SuperuserDataStore();
		var config = disk.Read( Config );
		if ( config is not null ) return Select( config );
		var marker = disk.Read( SuperuserBufferedStore.Marker );
		if ( marker is null )
		{
			if ( HasLegacyData( disk ) ) return disk;
			return SuperuserStorageMigration.CreateFresh( disk );
		}
		if ( marker != SuperuserBufferedStore.Version ) throw new Exception( "Invalid or unsupported superuser/storage.json. Restore the storage marker before restarting." );
		var buffered = new SuperuserBufferedStore( disk );
		buffered.Load();
		return buffered;
	}

	// Client preferences and a first-start owners import are not server saves. Never infer a new
	// server from the absence of one particular file: a settings-only server is legacy too.
	static bool HasLegacyData( SuperuserDataStore disk )
	{
		if ( disk.Read( SuperuserStorageMigration.Pending ) is not null ) return true;
		return InspectDestination( disk );
	}

	// Both first boot and conversion may reuse empty folders. Never write into an unmarked
	// destination that already contains files or shard subfolders.
	public static bool InspectDestination( SuperuserDataStore disk )
	{
		var legacy = false;
		foreach ( var name in disk.ListRequired( SuperuserStoragePaths.Root, false ) )
		{
			if ( name.StartsWith( "index_" ) || name == "config.json" || name == "config.json.bak" )
				throw new Exception( "Sharded files exist without superuser/storage.json. Restore the storage marker before starting." );
			if ( name == "records" || name == "players" || name == "logs" )
				throw new Exception( $"A file blocks the storage folder superuser/{name}/. Back it up and move it first." );
			if ( name.EndsWith( ".a.json" ) || name.EndsWith( ".b.json" ) || name.EndsWith( ".corrupt" ) ) legacy = true;
		}
		foreach ( var folder in disk.ListRequired( SuperuserStoragePaths.Root, true ) )
		{
			if ( folder == "players" || folder == "logs" || folder == "records" )
			{
				var path = SuperuserStoragePaths.Root + "/" + folder;
				if ( disk.ListRequired( path, false ).Count > 0 || disk.ListRequired( path, true ).Count > 0 )
					throw new Exception( $"Data exists in {path}/ without superuser/storage.json. Restore the storage marker before starting." );
			}
			if ( folder == "modules" || folder == "journal" || folder == "audit" || folder == "ranks" || folder == "moderation"
				|| folder == "evasion-identities" || folder == "backups" || folder == "damaged" ) legacy = true;
		}
		return legacy;
	}

	public static SuperuserStore Select( string config )
	{
		var json = SuperuserJson.Parse( config );
		SuperuserJson.Fields( json, "adapter", Config );
		var name = SuperuserJson.Text( json, "adapter", 128, Config );
		foreach ( var type in TypeLibrary.GetTypes<SuperuserStore>() )
		{
			if ( type.ToString() != name || name.StartsWith( "Superuser" ) ) continue;
			var store = TypeLibrary.Create<SuperuserStore>( name );
			if ( store is null ) break;
			return store;
		}
		throw new Exception( $"No custom SuperuserStore named '{name}'. Check the host's installed addons and {Config}." );
	}
}
