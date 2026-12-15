/// <summary>#108 (ae86e25): a static helper named like Panel's Box property. Breen compiled Box( … ) as this.Box.Invoke( … ),
/// which published clean and failed when it ran ("Call 'Invoke' is unavailable on Box ... resolved as an instance of
/// 'Sandbox.UI.Box'").</summary>
public sealed class SuCalBodyTag : Sandbox.UI.Panel
{
	// A const named like Panel.Class is fine: Breen looks consts up before engine members
	public const string Class = "su-cal-tag";
	public string Caption { get; set; } = "";

	public void Build()
	{
		var reticle = Box( this, -5f, -5f, 10f, 10f );
		var leg = Part( this, 5f, -5.5f, 34f, 1f );
		AddClass( Class );
		reticle.AddClass( "reticle" );
		leg.AddClass( "leg" );
	}

	public override void Tick()
	{
		base.Tick();
	}

	static Sandbox.UI.Panel Box( Sandbox.UI.Panel parent, float left, float top, float width, float height ) // expect SU_ENGINE_NAME
	{
		return Part( parent, left, top, width, height );
	}

	static Sandbox.UI.Panel Part( Sandbox.UI.Panel parent, float left, float top, float width, float height )
	{
		var part = parent.AddChild<Sandbox.UI.Panel>( "part" );
		part.Style.Left = Sandbox.UI.Length.Pixels( left );
		part.Style.Top = Sandbox.UI.Length.Pixels( top );
		part.Style.Width = Sandbox.UI.Length.Pixels( width );
		part.Style.Height = Sandbox.UI.Length.Pixels( height );
		return part;
	}
}
