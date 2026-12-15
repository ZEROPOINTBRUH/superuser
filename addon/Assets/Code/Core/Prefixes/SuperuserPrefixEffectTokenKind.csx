/// <summary>What a piece of effect-script text is, for parsing and for colouring it in the editor.</summary>
public enum SuperuserPrefixEffectTokenKind
{
	Number,
	Text,
	Color,
	Identifier,
	Keyword,
	Placeholder,
	Operator,
	Comment,
	Invalid,
	End
}
