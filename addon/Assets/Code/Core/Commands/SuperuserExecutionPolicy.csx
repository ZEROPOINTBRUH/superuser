/// <summary>Whether running a command changes shared state; it grants no permission.</summary>
public enum SuperuserExecutionPolicy
{
	/// <summary>Only looks at state (lists, help, history).</summary>
	ReadOnly,
	/// <summary>Changes state: runs one at a time on the host, with an audit entry before and after.</summary>
	ChangesState,
}
