/// <summary>What the Ranks section's panels share: the menu's data and the ranks it has (the "ranks" list's page, summaries).</summary>
public sealed class SuperuserRanksContext
{
	public SuperuserMenuData Data { get; set; } = new SuperuserMenuData();

	/// <summary>The ranks shown in the list now, highest immunity first.</summary>
	public List<SuperuserMenuRank> Ranks { get; set; } = new List<SuperuserMenuRank>();

	public SuperuserMenuRank Find( string id ) => SuperuserRanksRules.Find( Ranks, id );

	public string Title( string id ) => SuperuserRanksRules.TitleOf( Ranks, id );
}
