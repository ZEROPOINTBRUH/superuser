/// <summary>
/// A pager: arrows either side of the page numbers (1, 2, a gap, 9), the current page on a lighter tone in full text,
/// skipped pages a gap of three 2px squares (drawn marks, never a dot character); the ends dim when there is no page
/// that way. Left and Right turn pages while it (or its list) has the keyboard: the owner passes keys to
/// <see cref="Key"/>. Pages count from 0. Hidden while there is one page.
/// </summary>
public sealed class SuperuserPager : Sandbox.UI.Panel
{
	int _shownPage = -1;
	int _shownCount = -1;
	SuperuserIconButton _previous;
	SuperuserIconButton _next;
	Sandbox.UI.Panel _numbers;

	public int Page { get; private set; }
	public int Count { get; private set; } = 1;

	/// <summary>Told the new page when you turn one.</summary>
	public System.Action<int> Changed { get; set; }

	public SuperuserPager()
	{
		AddClass( "superuser-pager" );
		// Hidden until it is told of a second page (a table whose host pages it never shows its own)
		AddClass( "single" );
		System.Action back = () => Turn( Page - 1 );
		System.Action forward = () => Turn( Page + 1 );
		_previous = AddChild( new SuperuserIconButton( "chevron-left", SuperuserLocale.Text( "Previous page" ), "Left", back ) );
		_numbers = AddChild<Sandbox.UI.Panel>( "numbers" );
		_next = AddChild( new SuperuserIconButton( "chevron-right", SuperuserLocale.Text( "Next page" ), "Right", forward ) );
	}

	/// <summary>Shows <paramref name="count"/> pages with <paramref name="page"/> current, without telling anyone.</summary>
	public void Set( int page, int count )
	{
		Count = Math.Max( 1, count );
		Page = Math.Clamp( page, 0, Count - 1 );
		if ( Page == _shownPage && Count == _shownCount ) return;

		_shownPage = Page;
		_shownCount = Count;
		SetClass( "single", Count <= 1 );
		_previous.SetEnabled( Page > 0, SuperuserLocale.Text( "This is the first page" ) );
		_next.SetEnabled( Page < Count - 1, SuperuserLocale.Text( "This is the last page" ) );

		_numbers.DeleteChildren( true );
		// The first, the last, and the current one with its neighbours; a gap is three drawn 2px squares, never in
		// place of a single page (that page shows instead)
		var last = -1;
		for ( int i = 0; i < Count; i++ )
		{
			var near = Listed( i, Page, Count ) || (Listed( i - 1, Page, Count ) && Listed( i + 1, Page, Count ));
			if ( !near ) continue;

			if ( last >= 0 && i - last > 1 )
			{
				var gap = _numbers.AddChild<Sandbox.UI.Panel>( "gap" );
				for ( int d = 0; d < 3; d++ ) gap.AddChild<Sandbox.UI.Panel>( "mark" );
			}
			// A panel holding the label, not a label: a label with a child (the current page's ::after underline) is
			// laid out as inline text again every frame, some 580 KB of garbage a frame
			var number = _numbers.AddChild<Sandbox.UI.Panel>( "number" );
			number.AddChild( new Sandbox.UI.Label( (i + 1).ToString() ) );
			number.SetClass( "current", i == Page );
			var target = i;
			System.Action go = () => Turn( target );
			number.AddEventListener( "onclick", go );
			last = i;
		}
	}

	// Whether page i is listed for its own sake: the first, the last, or beside the current one
	static bool Listed( int i, int page, int count ) => i == 0 || i == count - 1 || Math.Abs( i - page ) <= 1;

	/// <summary>Turns to a page and tells <see cref="Changed"/>.</summary>
	public void Turn( int page )
	{
		page = Math.Clamp( page, 0, Count - 1 );
		if ( page == Page ) return;

		Set( page, Count );
		var changed = Changed;
		if ( changed is not null ) changed( Page );
	}

	/// <summary>← and →; true when it used the key.</summary>
	public bool Key( string button )
	{
		if ( button == "left" && Page > 0 ) { Turn( Page - 1 ); return true; }
		if ( button == "right" && Page < Count - 1 ) { Turn( Page + 1 ); return true; }
		return false;
	}
}
