/// <summary>A permission entry on a group or player. Unset means no entry: it never shadows an inherited one.</summary>
public enum SuperuserPermissionEffect
{
	Unset,
	Deny,
	Allow,
}
