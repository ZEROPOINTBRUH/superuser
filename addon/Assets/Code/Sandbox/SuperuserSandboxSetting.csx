/// <summary>
/// One of Sandbox's own server settings as Superuser knows it from Sandbox's source: its kind, range, step, choices,
/// default and where Sandbox's settings page puts it. See <see cref="SuperuserSandboxSettingTable"/>.
/// </summary>
public sealed class SuperuserSandboxSetting
{
	public SuperuserSandboxSetting( string key, string kind, double minimum, double maximum, double step, string choices, string defaultValue, string group )
	{
		Key = key;
		Kind = kind;
		Minimum = minimum;
		Maximum = maximum;
		Step = step;
		Choices = choices;
		Default = defaultValue;
		Group = group;
	}

	/// <summary>The ConVar's name, e.g. "sandbox.allow.pvp".</summary>
	public string Key { get; private set; }

	/// <summary>bool, integer, number or choice.</summary>
	public string Kind { get; private set; }

	/// <summary>The ConVar's [Range], for integers and numbers.</summary>
	public double Minimum { get; private set; }

	public double Maximum { get; private set; }

	/// <summary>The ConVar's [Step] for numbers, 0 when it declares none.</summary>
	public double Step { get; private set; }

	/// <summary>A choice's names, comma separated, as the ConVar takes them; "" for other kinds.</summary>
	public string Choices { get; private set; }

	/// <summary>The property's initial value in Sandbox's source, as Superuser writes values.</summary>
	public string Default { get; private set; }

	/// <summary>"Sandbox: &lt;group&gt;" or "Sandbox: &lt;group&gt; · &lt;section&gt;", in the words of Sandbox's own page.</summary>
	public string Group { get; private set; }

	/// <summary>Validate saved and externally changed values by the same rules as the Settings menu.</summary>
	public SuperuserSettingDefinition Definition() =>
		new SuperuserSettingDefinition( "sandbox", Key, Kind, Default, Minimum, Maximum, Choices, Group, "settings", Key, "", false );
}
