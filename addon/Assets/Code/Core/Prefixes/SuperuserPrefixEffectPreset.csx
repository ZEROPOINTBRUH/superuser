/// <summary>A ready-made effect script. Presets are read-only; templates are starting points for new scripts.</summary>
public sealed class SuperuserPrefixEffectPreset
{
	public string Id { get; private set; }
	public string Title { get; private set; }
	public string Description { get; private set; }
	public string Source { get; private set; }

	/// <summary>The WaW clan tag it was made for, or null.</summary>
	public string SuggestedTag { get; private set; }

	public SuperuserPrefixEffectPreset( string id, string title, string description, string source, string suggestedTag )
	{
		Id = id;
		Title = title;
		Description = description;
		Source = source;
		SuggestedTag = suggestedTag;
	}
}
