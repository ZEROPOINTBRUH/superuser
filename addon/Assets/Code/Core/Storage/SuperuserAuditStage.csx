/// <summary>An audit entry is written before a command runs (its intent) and after (its outcome), under one id.</summary>
public enum SuperuserAuditStage
{
	Intent,
	Outcome,
}
