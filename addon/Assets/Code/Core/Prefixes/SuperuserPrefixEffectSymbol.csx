/// <summary>A built-in name scripts can use, with the help the editor and the reference page show for it.</summary>
public sealed class SuperuserPrefixEffectSymbol
{
	/// <summary>"input", "output", "placeholder" or "function".</summary>
	public string Kind { get; private set; }
	public string Name { get; private set; }
	public string Help { get; private set; }
	public string Example { get; private set; }

	public SuperuserPrefixEffectSymbol( string kind, string name, string help, string example )
	{
		Kind = kind;
		Name = name;
		Help = help;
		Example = example;
	}
}
