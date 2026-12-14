namespace Spire.App;

internal static class CombatTerms
{
    internal static readonly (string Key, string Short, string Help, Color Light, Color Dark)[] All =
    [
        ("Vulnerable", "VULN", "Vulnerable: take 50% more attack damage. Lasts for the shown number of turns.", Color.FromArgb(249, 170, 226), Color.FromArgb(122, 34, 92)),
        ("Weak", "WEAK", "Weak: deal 25% less attack damage. Lasts for the shown number of turns.", Color.FromArgb(237, 190, 111), Color.FromArgb(118, 72, 16)),
        ("Strength", "STR", "Strength: adds to each hit of attack damage.", Color.FromArgb(252, 157, 126), Color.FromArgb(153, 44, 29)),
        ("Dexterity", "DEX", "Dexterity: adds to Block gained from cards.", Color.FromArgb(143, 226, 181), Color.FromArgb(22, 98, 60)),
        ("Block", "BLOCK", "Block: absorbs damage before HP; normally clears at the start of your turn.", Color.FromArgb(139, 210, 244), Color.FromArgb(26, 87, 126)),
        ("Exhaust", "EXH", "Exhaust: removed from this combat after use, rather than discarded.", Color.FromArgb(204, 184, 250), Color.FromArgb(89, 53, 142)),
        ("Energy", "ENERGY", "Energy: spent to play cards; refills at the start of your turn.", Color.FromArgb(246, 217, 130), Color.FromArgb(111, 73, 10)),
        ("Poison", "POISON", "Poison: deals damage before the enemy acts, then decreases by one.", Color.FromArgb(175, 220, 113), Color.FromArgb(63, 101, 23)),
        ("Stars", "STARS", "Stars: a second card resource. Unspent Stars persist between turns, but reset after combat.", Color.FromArgb(247, 211, 132), Color.FromArgb(112, 65, 20)),
        ("Doom", "DOOM", "Doom: at the end of the afflicted side's turn, dies if Doom is at least its remaining HP.", Color.FromArgb(177, 230, 213), Color.FromArgb(25, 98, 84)),
        ("Sly", "SLY", "Sly: plays for free when actively discarded. The ordinary end-turn discard does not trigger it.", Color.FromArgb(178, 231, 142), Color.FromArgb(54, 92, 23)),
        ("Retain", "RETAIN", "Retain: stays in your hand when the turn ends.", Color.FromArgb(243, 216, 145), Color.FromArgb(111, 75, 23)),
        ("Ethereal", "ETH", "Ethereal: Exhausts if still in your hand when the turn ends.", Color.FromArgb(192, 194, 246), Color.FromArgb(73, 60, 131)),
        ("Focus", "FOCUS", "Focus: changes Lightning, Frost, Dark and Glass Orb values. Does not affect Plasma.", Color.FromArgb(139, 210, 244), Color.FromArgb(26, 87, 126)),
        ("Forge", "FORGE", "Forge: increases Sovereign Blade damage. Creates a Blade if none is available outside Exhaust.", Color.FromArgb(244, 183, 139), Color.FromArgb(124, 66, 23)),
        ("Summon", "SUMMON", "Summon: increases Osty's maximum HP and restores that much HP, reviving it if needed.", Color.FromArgb(153, 230, 210), Color.FromArgb(21, 97, 81)),
        ("Intangible", "INTANG", "Intangible: reduces each instance of damage and HP loss to at most 1.", Color.FromArgb(204, 184, 250), Color.FromArgb(89, 53, 142))
    ];
}
