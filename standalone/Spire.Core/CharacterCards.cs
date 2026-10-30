namespace Spire.Core;

// Newly authored definitions of researched rules. Research files and source
// artifacts are never read by the game at runtime.
internal static class CharacterCards
{
    internal static IReadOnlyList<CardDefinition> Definitions { get; } = Build();
    private static IReadOnlyList<CardDefinition> Build()
    {
        var cards = new List<CardDefinition>();
        foreach (string character in new[] { "silent", "regent", "necrobinder", "defect" })
        {
            cards.Add(new(character + "_strike", "Strike", 1, CardKind.Attack, CardRarity.Basic, CardTarget.Enemy, "Deal 6 damage.", "Deal 9 damage.", character));
            cards.Add(new(character + "_defend", "Defend", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Gain 5 Block.", "Gain 8 Block.", character));
        }
        cards.AddRange(new[]
        {
            new CardDefinition("neutralize", "Neutralize", 0, CardKind.Attack, CardRarity.Basic, CardTarget.Enemy, "Deal 3 damage. Apply 1 Weak.", "Deal 4 damage. Apply 2 Weak.", "silent"),
            new CardDefinition("survivor", "Survivor", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Gain 8 Block. Discard 1 card.", "Gain 11 Block. Discard 1 card.", "silent"),
            new CardDefinition("falling_star", "Falling Star", 0, CardKind.Attack, CardRarity.Basic, CardTarget.Enemy, "Costs 2 Stars. Deal 8 damage. Apply 1 Weak and 1 Vulnerable.", "Costs 2 Stars. Deal 12 damage. Apply 1 Weak and 1 Vulnerable.", "regent", StarCost: 2),
            new CardDefinition("venerate", "Venerate", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Gain 2 Stars.", "Gain 3 Stars.", "regent"),
            new CardDefinition("bodyguard", "Bodyguard", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Summon 5.", "Summon 7.", "necrobinder"),
            new CardDefinition("unleash", "Unleash", 1, CardKind.Attack, CardRarity.Basic, CardTarget.Enemy, "Osty deals 6 damage plus its current HP.", "Osty deals 9 damage plus its current HP.", "necrobinder"),
            new CardDefinition("zap", "Zap", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Channel 1 Lightning Orb.", "Costs 0. Channel 1 Lightning Orb.", "defect", UpgradedCost: 0),
            new CardDefinition("dualcast", "Dualcast", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Evoke your front Orb twice.", "Costs 0. Evoke your front Orb twice.", "defect", UpgradedCost: 0),
            new CardDefinition("shiv", "Shiv", 0, CardKind.Attack, CardRarity.Token, CardTarget.Enemy, "Deal 4 damage. Exhaust.", "Deal 6 damage. Exhaust.", "silent", Keywords: CardKeyword.Exhaust)
        });
        return cards.Concat(CharacterCardData.Load()).GroupBy(c => c.Id, StringComparer.Ordinal).Select(group => group.Last()).ToArray();
    }
}
