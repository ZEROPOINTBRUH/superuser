/// <summary>
/// How much damage a player takes after the damage settings: the amount times the overall scale, the scale of its
/// source (another player, an NPC, a fall; 1 for anything else) and, for a headshot, the headshot scale (on top of
/// the game's own headshot bonus). Never negative, never NaN, capped at <see cref="MaximumDamage"/>.
/// </summary>
public static class SuperuserGameplayDamage
{
	public const float MaximumScale = 100f;
	public const float MaximumDamage = 1000000f;

	public static float Scaled( float amount, float overall, float source, bool headshot, float head )
	{
		var scale = Clean( overall ) * Clean( source ) * (headshot ? Clean( head ) : 1f);
		var damage = float.IsNaN( amount ) || amount <= 0f ? 0f : amount * scale;
		return float.IsNaN( damage ) ? 0f : Math.Min( damage, MaximumDamage );
	}

	static float Clean( float scale ) => float.IsNaN( scale ) || scale < 0f ? 1f : Math.Min( scale, MaximumScale );
}
