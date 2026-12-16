/// <summary>The server's punishment rules: templates with their ladders, rank limits and the warning-points policy.</summary>
public sealed class SuperuserPunishmentSettings
{
	public const int MaximumTemplates = 64;
	public const int DefaultWarningExpireDays = 30;

	List<SuperuserPunishmentTemplate> _templates = new List<SuperuserPunishmentTemplate>();

	public SuperuserRankLimits Limits { get; private set; }
	public SuperuserWarningPolicy Warnings { get; private set; }

	public SuperuserPunishmentSettings( SuperuserRankLimits limits, SuperuserWarningPolicy warnings )
	{
		if ( limits is null || warnings is null ) throw new Exception( "Punishment settings need limits and a warning policy." );
		Limits = limits;
		Warnings = warnings;
	}

	public bool RemoveTemplate( string id )
	{
		var existing = Template( id );
		if ( existing is null ) return false;
		_templates.Remove( existing );
		return true;
	}

	public void AddTemplate( SuperuserPunishmentTemplate template )
	{
		if ( template is null || template.StepCount == 0 ) throw new Exception( "A template needs at least one step." );
		if ( Template( template.Id ) is not null ) throw new Exception( $"Template '{template.Id}' already exists." );
		if ( _templates.Count >= MaximumTemplates ) throw new Exception( $"At most {MaximumTemplates} templates." );
		_templates.Add( template );
	}

	/// <summary>A template by id, or null.</summary>
	public SuperuserPunishmentTemplate Template( string id ) => _templates.FirstOrDefault( template => template.Id == id );

	/// <summary>The templates in the order added (a copy).</summary>
	public List<SuperuserPunishmentTemplate> Templates() => _templates.ToList();
}
