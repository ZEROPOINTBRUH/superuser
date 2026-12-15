/// <summary>#77 (57f5517): static engine members the script access list refuses; the editor's LoadFiles reported both.</summary>
public static class SuCalGameManager
{
	public static void Respawn()
	{
		var manager = GameManager.Current; // expect SCR_BIND
	}
}
