/// <summary>Local presentation only. Repaint shadows when the fill, transition step or settings change.</summary>
public sealed class SuperuserBetterHudEffects
{
	const string TextShade = "0px 2px 5px rgba(0,0,0,0.85)";
	const string TextGlow = "0px 0px 10px rgba(255,255,255,0.28), 0px 2px 5px rgba(0,0,0,0.85)";
	const string Light = "0px 0px 6px rgba(255,255,255,0.54), 0px 1px 3px rgba(0,0,0,0.75)";
	const int Steps = SuperuserBetterHudStyle.Segments;
	Sandbox.UI.Panel _panel;
	Sandbox.UI.Panel[] _marks;
	Sandbox.UI.Label _number;
	Sandbox.UI.Label _extra;
	Sandbox.UI.Label _secondary;
	int _step = Steps;
	int _split = -1;
	int _lit;
	bool _bloom;

	public SuperuserBetterHudEffects( Sandbox.UI.Panel panel, Sandbox.UI.Panel[] marks, Sandbox.UI.Label number, Sandbox.UI.Label extra, Sandbox.UI.Label secondary )
	{
		_panel = panel;
		_marks = marks;
		_number = number;
		_extra = extra;
		_secondary = secondary;
	}

	public void Invalidate() => _lit = -1;

	public void Draw( int filled, bool bloom, int step, int split, float[] flashes )
	{
		var lit = Math.Min( step, filled );
		if ( _split != split || bloom != _bloom )
		{
			var shadow = bloom ? TextGlow : TextShade;
			if ( split == 3 ) shadow = "-4px 0px 0px rgba(255,25,55,0.95), 4px 0px 0px rgba(0,215,255,0.95), " + shadow;
			else if ( split == 2 ) shadow = "-3px 0px 0px rgba(255,25,55,0.7), 3px 0px 0px rgba(0,215,255,0.7), " + shadow;
			else if ( split == 1 ) shadow = "-2px 0px 0px rgba(255,25,55,0.4), 2px 0px 0px rgba(0,215,255,0.4), " + shadow;
			_number.Style.Set( "text-shadow", shadow );
			_extra.Style.Set( "text-shadow", shadow );
			if ( _secondary is not null ) _secondary.Style.Set( "text-shadow", shadow );
			_split = split;
		}

		if ( step != _step )
		{
			var remaining = Steps - step;
			var offset = 28 * remaining * remaining / (Steps * Steps);
			_panel.Style.Set( "transform", offset == 0 ? "none" : "translateY(" + offset + "px)" );
		}
		if ( lit == _lit && step == _step && bloom == _bloom ) return;
		var reset = _lit < 0 || bloom != _bloom || step < _step;
		var first = reset ? 0 : Math.Min( _lit, lit );
		var end = reset ? Steps : Math.Max( _lit, lit );
		_bloom = bloom;
		_lit = lit;
		_step = step;
		for ( int i = first; i < end; i++ )
		{
			// The HP/AP damage trail and healing glow own their marks until they settle.
			if ( flashes is not null && flashes[i] > 0f ) continue;
			Restore( i );
		}
	}

	public void Restore( int index )
	{
		var on = index < _lit;
		_marks[index].Style.Opacity = on ? 1f : SuperuserBetterHudStyle.Empty;
		_marks[index].Style.Set( "box-shadow", on && _bloom ? Light : SuperuserBetterHudStyle.Shadow );
	}
}
