/// <summary>Layout units are the native HUD canvas's units, not physical screen pixels.</summary>
public static class SuperuserBetterHudStyle
{
	public const int Segments = 20;
	public const float Empty = 0.25f;
	public const string Shadow = "0px 1px 3px rgba(0,0,0,0.75)";

	public static Sandbox.UI.Label Digits( Sandbox.UI.Panel parent, int size, int weight, Color color )
	{
		var label = parent.AddChild<Sandbox.UI.Label>();
		label.Style.FontFamily = "Gothic A1";
		label.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		label.Style.LineHeight = Sandbox.UI.Length.Pixels( size );
		label.Style.FontWeight = weight;
		label.Style.FontColor = color;
		label.Style.Set( "text-shadow", "0px 2px 5px rgba(0,0,0,0.85)" );
		return label;
	}

	public static Sandbox.UI.Panel Rail( Sandbox.UI.Panel parent, Sandbox.UI.Panel[] marks )
	{
		var bar = parent.AddChild<Sandbox.UI.Panel>();
		// Scale the whole rail once instead of accumulating a rounded gap per mark.
		bar.Style.Width = Sandbox.UI.Length.Pixels( 136f );
		bar.Style.Set( "justify-content", "space-between" );
		for ( int i = 0; i < Segments; i++ )
		{
			var mark = bar.AddChild<Sandbox.UI.Panel>();
			mark.Style.Width = Sandbox.UI.Length.Pixels( 3f );
			mark.Style.Height = Sandbox.UI.Length.Pixels( 9f );
			mark.Style.BackgroundColor = Color.White;
			mark.Style.Set( "box-shadow", Shadow );
			mark.Style.Opacity = Empty;
			marks[i] = mark;
		}
		return bar;
	}

	public static int Filled( int value, int maximum )
	{
		if ( value <= 0 ) return 0;
		if ( value >= maximum ) return Segments;
		return (int)Math.Ceiling( (double)value / maximum * Segments );
	}

	public static float Opacity( float elapsed, float delay, float duration, float idle )
	{
		if ( elapsed <= delay || idle >= 1f ) return 1f;
		if ( elapsed >= delay + duration ) return idle;
		var progress = (elapsed - delay) / duration;
		return 1f - (1f - idle) * progress * progress * (3f - 2f * progress);
	}
}
