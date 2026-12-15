/// <summary>
/// One player's body tag, in Picasso's callout look: a small ring on their chest, a thin leader line up and out to a
/// label with an optional Steam avatar on the left and a monospace type line (the prefix's name, or PLAYER) over their
/// prefixed name, with a buddy mark to its right when this player made them their Prop Protection buddy (a setting).
/// Shown only within the distance and only when a trace from the camera reaches the chest (never through walls, run by
/// <see cref="SuperuserPrefixesBodyTags"/>); it fades out towards the edge of the distance. Built and
/// styled in code once; each frame it moves one holder, and changes the opacity and the text, only when they changed.
/// </summary>
public sealed class SuperuserPrefixesBodyTag : Sandbox.UI.Panel
{
	const float FadeSpeed = 6f;
	// A wall check is reused while neither the camera nor the chest moved (squared units), for at most this many turns
	const float StillSquared = 1f;
	const int MostReuses = 10;

	Sandbox.UI.Panel _at;
	Sandbox.UI.Panel _avatar;
	Sandbox.UI.Label _role;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _buddy;
	string _buddyId = "-";
	string _buddyPairs = "-";
	SuperuserPropProtectionNet _protection;
	float _protectionAt = -100f;
	int _serial = -2;
	int _stamp = -1;
	string _plainName = "";
	string _avatarId = "";
	bool _avatarShown = true;
	bool _roleShown = true;
	float _alpha;
	float _shownAlpha = -1f;
	float _x = -10000f;
	float _y = -10000f;
	bool _clear;
	bool _traced;
	bool _displayed = true;
	Guid _who;
	SuperuserPrefixesEntry _entry;
	int _version = -1;
	Vector3 _from;
	Vector3 _chest;
	int _reuses;
	bool _late;

	public SuperuserPrefixesBodyTag()
	{
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.Left = Sandbox.UI.Length.Pixels( 0f );
		Style.Top = Sandbox.UI.Length.Pixels( 0f );
		Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		_at = AddChild<Sandbox.UI.Panel>();
		_at.Style.Position = Sandbox.UI.PositionMode.Absolute;
		Build( _at );
		SetShown( false );
	}

	void Build( Sandbox.UI.Panel at )
	{
		var reticle = Part( at, -5f, -5f, 10f, 10f );
		reticle.Style.BorderWidth = Sandbox.UI.Length.Pixels( 1.5f );
		reticle.Style.BorderColor = new Color( 0.925f, 0.925f, 0.933f, 1f );
		reticle.Style.BorderTopLeftRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BorderTopRightRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BorderBottomLeftRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BorderBottomRightRadius = Sandbox.UI.Length.Pixels( 5f );
		reticle.Style.BackgroundColor = new Color( 0.071f, 0.075f, 0.086f, 0.85f );
		// The leg: from just outside the ring, 45 degrees up and out; then a short flat tail to the label
		var leg = Part( at, 5f, -5.5f, 34f, 1f );
		leg.Style.BackgroundColor = new Color( 1f, 1f, 1f, 0.7f );
		leg.Style.Set( "transform-origin", "0% 50%" );
		leg.Style.Set( "transform", "rotate( -45deg )" );
		var tail = Part( at, 29f, -30f, 16f, 1f );
		tail.Style.BackgroundColor = new Color( 1f, 1f, 1f, 0.7f );
		var tag = at.AddChild<Sandbox.UI.Panel>();
		tag.Style.Position = Sandbox.UI.PositionMode.Absolute;
		tag.Style.Left = Sandbox.UI.Length.Pixels( 49f );
		tag.Style.Top = Sandbox.UI.Length.Pixels( -50f );
		tag.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		tag.Style.AlignItems = Sandbox.UI.Align.Center;
		tag.Style.Set( "gap", "10px" );
		tag.Style.PaddingLeft = Sandbox.UI.Length.Pixels( 6f );
		tag.Style.PaddingRight = Sandbox.UI.Length.Pixels( 8f );
		_avatar = BuildAvatar( tag );
		var words = tag.AddChild<Sandbox.UI.Panel>();
		words.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		_role = words.AddChild<Sandbox.UI.Label>();
		Font( _role, "Roboto Mono", 14f, 500, new Color( 0.74f, 0.75f, 0.78f, 1f ), 18f );
		_role.Style.Set( "letter-spacing", "0.08em" );
		var line = words.AddChild<Sandbox.UI.Panel>();
		line.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		line.Style.AlignItems = Sandbox.UI.Align.Center;
		line.Style.Set( "gap", "8px" );
		_name = line.AddChild<Sandbox.UI.Label>();
		Font( _name, "Gothic A1", 22f, 600, new Color( 0.925f, 0.925f, 0.933f, 1f ), 28f );
		_buddy = line.AddChild( new Sandbox.UI.Label( SuperuserIcons.Glyph( "person" ) ) );
		// The icon font by name: the tags are styled in code, no stylesheet gives it
		Font( _buddy, "Superuser Icons", 20f, 400, new Color( 0.56f, 0.73f, 0.24f, 1f ), 28f );
		_buddy.Style.Display = Sandbox.UI.DisplayMode.None;
	}

	static Sandbox.UI.Panel BuildAvatar( Sandbox.UI.Panel parent )
	{
		var box = parent.AddChild<Sandbox.UI.Panel>();
		box.Style.FlexShrink = 0;
		box.Style.Width = Sandbox.UI.Length.Pixels( 36f );
		box.Style.Height = Sandbox.UI.Length.Pixels( 36f );
		box.Style.BackgroundColor = new Color( 0.11f, 0.114f, 0.129f, 0.9f );
		box.Style.BorderWidth = Sandbox.UI.Length.Pixels( 1f );
		box.Style.BorderColor = new Color( 1f, 1f, 1f, 0.2f );
		box.Style.Set( "background-size", "cover" );
		box.Style.Set( "background-position", "center" );
		box.Style.Set( "box-shadow", "0px 2px 6px rgba( 0, 0, 0, 0.7 )" );
		return box;
	}

	static Sandbox.UI.Panel Part( Sandbox.UI.Panel parent, float left, float top, float width, float height )
	{
		var box = parent.AddChild<Sandbox.UI.Panel>();
		box.Style.Position = Sandbox.UI.PositionMode.Absolute;
		box.Style.Left = Sandbox.UI.Length.Pixels( left );
		box.Style.Top = Sandbox.UI.Length.Pixels( top );
		box.Style.Width = Sandbox.UI.Length.Pixels( width );
		box.Style.Height = Sandbox.UI.Length.Pixels( height );
		return box;
	}

	static void Font( Sandbox.UI.Label label, string font, float size, int weight, Color color, float line )
	{
		label.Style.FontFamily = font;
		label.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		label.Style.FontWeight = weight;
		label.Style.FontColor = color;
		label.Style.LineHeight = Sandbox.UI.Length.Pixels( line );
		label.Style.WhiteSpace = Sandbox.UI.WhiteSpace.NoWrap;
		label.Style.Set( "text-shadow", "0px 1px 3px rgba( 0, 0, 0, 0.9 )" );
	}

	/// <summary>
	/// Whether this tag runs the wall check this frame for <paramref name="player"/>, whose chest is
	/// <paramref name="far"/> away (<paramref name="ahead"/>: in front of the camera); <paramref name="turn"/>: its turn
	/// in the spread; <paramref name="room"/>: the frame has traces left (else a due check goes first next frame). Out
	/// of reach, and for a new player, the last answer is forgotten and the tag stays hidden until a check says clear;
	/// while neither the camera nor the chest moved the last answer stands for up to <see cref="MostReuses"/> turns (a
	/// trace costs Breen about 1.2 KB).
	/// </summary>
	public bool Wants( Player player, Vector3 from, Vector3 chest, float far, bool ahead, float distance, bool turn, bool room )
	{
		if ( player.GameObject.Id != _who )
		{
			// Another player in this slot: nothing of the last one carries over (their wall check above all)
			_who = player.GameObject.Id;
			Forget();
			_alpha = 0f;
			_serial = -2;
			_version = -1;
		}

		if ( far > distance || !ahead )
		{
			Forget();
			return false;
		}

		if ( _traced && !turn && !_late ) return false;
		var still = (from - _from).LengthSquared < StillSquared && (chest - _chest).LengthSquared < StillSquared;
		if ( _traced && still && _reuses < MostReuses )
		{
			_reuses++;
			_late = false;
			return false;
		}

		_late = !room;
		if ( !room ) return false;
		_from = from;
		_chest = chest;
		_reuses = 0;
		return true;
	}

	void Forget()
	{
		_traced = false;
		_clear = false;
		_late = false;
	}

	/// <summary>
	/// Places the tag on <paramref name="player"/>'s chest (<paramref name="point"/> on screen, in panel pixels) for this
	/// frame; <paramref name="sight"/>: the wall check run for it this frame (0 clear, 1 blocked) or -1 when none ran.
	/// </summary>
	public void Follow( SuperuserPrefixesView view, Player player, Vector2 point, float far, bool ahead, float distance, int sight )
	{
		if ( sight >= 0 )
		{
			_traced = true;
			_clear = sight == 0;
		}

		var target = far > distance || !ahead || !_clear ? 0f : Math.Clamp( (distance - far) / (distance * 0.25f), 0f, 1f );
		// Behind a wall: gone at once, never seen through it
		if ( !_clear ) _alpha = 0f;
		var step = FadeSpeed * Time.Delta;
		_alpha = _alpha < target ? MathF.Min( target, _alpha + step ) : MathF.Max( target, _alpha - step );
		if ( _alpha < 0.01f )
		{
			SetShown( false );
			return;
		}

		SetShown( true );
		Move( point );
		if ( MathF.Abs( _alpha - _shownAlpha ) > 0.02f || (_alpha >= 1f && _shownAlpha < 1f) )
		{
			_shownAlpha = _alpha;
			Style.Opacity = _alpha;
		}

		Avatar( view, player );
		Words( view, player );
		Buddy( view, player );
	}

	// The buddy mark, from Prop Protection's published "owner>buddy" pairs (found again once a second); worked out
	// again only when the player in this slot or the pairs changed
	void Buddy( SuperuserPrefixesView view, Player player )
	{
		var owner = player.Network.Owner;
		var local = Connection.Local;
		var pairs = "";
		if ( view.Settings.BodyTagBuddy && owner is not null && local is not null )
		{
			if ( RealTime.Now - _protectionAt > 1f )
			{
				_protectionAt = RealTime.Now;
				_protection = SuperuserPropProtectionNet.Find( Game.ActiveScene );
			}

			pairs = _protection is null || !_protection.IsValid() ? "" : _protection.Buddies ?? "";
		}

		var steamId = owner is null ? "" : owner.SteamId.ToString();
		if ( steamId == _buddyId && pairs == _buddyPairs ) return;
		_buddyId = steamId;
		_buddyPairs = pairs;
		var buddy = pairs != "" && SuperuserPropProtectionRules.Holds( pairs, local.SteamId.ToString(), steamId );
		_buddy.Style.Display = buddy ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
	}

	void Avatar( SuperuserPrefixesView view, Player player )
	{
		var owner = player.Network.Owner;
		var steamId = owner is null ? "" : owner.SteamId.ToString();
		if ( !SuperuserSteamId.IsValid( steamId ) ) steamId = "";
		var show = view.Settings.BodyTagAvatar && steamId != "";
		if ( show != _avatarShown )
		{
			_avatarShown = show;
			_avatar.Style.Display = show ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		}
		if ( show && steamId != _avatarId )
		{
			_avatarId = steamId;
			_avatar.Style.SetBackgroundImage( "avatar:" + steamId );
		}
	}

	// The holder moves only when the point moved half a pixel or more
	void Move( Vector2 point )
	{
		if ( MathF.Abs( point.x - _x ) < 0.5f && MathF.Abs( point.y - _y ) < 0.5f ) return;
		_x = point.x;
		_y = point.y;
		_at.Style.Left = Sandbox.UI.Length.Pixels( _x );
		_at.Style.Top = Sandbox.UI.Length.Pixels( _y );
	}

	// The rank line and the name: the prefixed line when they wear one (and the setting shows it), else their name in plain words
	void Words( SuperuserPrefixesView view, Player player )
	{
		var owner = player.Network.Owner;
		if ( _version != view.Version )
		{
			// Looked up again only when the view made new entries
			_version = view.Version;
			_entry = owner is null ? null : view.Entry( owner.Id );
		}

		ShowRole( view.Settings.BodyTagRole );
		var entry = _entry;
		var wearing = entry is not null && entry.Stamp > 0;
		if ( wearing && view.Settings.BodyTagPrefix )
		{
			if ( entry.Serial == _serial && entry.Stamp == _stamp ) return;
			if ( entry.Serial != _serial ) _role.Text = entry.Role;
			_serial = entry.Serial;
			_stamp = entry.Stamp;
			_name.IsRich = true;
			_name.Text = entry.Markup;
			return;
		}

		var name = owner is null ? "" : owner.DisplayName ?? "";
		var role = wearing ? entry.Role : "PLAYER";
		if ( _serial == -1 && name == _plainName && _role.Text == role ) return;
		_serial = -1;
		_plainName = name;
		_role.Text = role;
		_name.IsRich = false;
		_name.Text = name;
	}

	void ShowRole( bool show )
	{
		if ( show == _roleShown ) return;
		_roleShown = show;
		if ( show ) _role.Style.Display = null;
		else _role.Style.Display = Sandbox.UI.DisplayMode.None;
	}

	public void Conceal()
	{
		_alpha = 0f;
		_buddyId = "-";
		_buddyPairs = "-";
		Forget();
		SetShown( false );
	}

	void SetShown( bool on )
	{
		if ( on == _displayed ) return;
		_displayed = on;
		Style.Display = on ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
	}
}
