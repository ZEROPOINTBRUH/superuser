/// <summary>Box and polygon containment.</summary>
public static class SuperuserAreasShapeTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		if ( !SuperuserAreasShape.Box( 1, 1, 1, 0, 0, 0, 2, 2, 2 ) ) failures.Add( "inside box" );
		if ( SuperuserAreasShape.Box( 3, 1, 1, 0, 0, 0, 2, 2, 2 ) ) failures.Add( "outside box" );
		var xs = new List<float> { 0, 4, 4, 0 };
		var ys = new List<float> { 0, 0, 4, 4 };
		if ( !SuperuserAreasShape.Polygon( 2, 2, 1, 0, 2, xs, ys ) ) failures.Add( "inside polygon" );
		if ( SuperuserAreasShape.Polygon( 8, 2, 1, 0, 2, xs, ys ) ) failures.Add( "outside polygon" );
		return failures;
	}
}
