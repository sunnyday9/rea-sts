namespace Spire.Core;

public sealed partial class GameSession
{
    private void StartBattle(NodeKind kind)
    {
        State.Screen = GameScreen.Combat;
        var battle = new BattleState { IsElite = kind == NodeKind.Elite, IsBoss = kind == NodeKind.Boss };
        State.Battle = battle;
        var pool = EncounterCatalog.Encounters(State.Act, kind);
        // Preserve pool order and the original number of RNG calls, including
        // the fixed Act 1 opening encounter and deterministic bosses.
        var ids = kind == NodeKind.Boss || kind == NodeKind.Combat && State.CurrentRow == 0 && State.Act == 1
            ? pool[0] : pool[Next(pool.Count)];
        foreach (var id in ids) battle.Enemies.Add(MakeEnemy(id));
        battle.EncounterName = string.Join(" & ", battle.Enemies.Select(e => e.Name));
        battle.DrawPile.AddRange(State.Deck.Select((card, index) =>
        {
            var copy = card.Copy();
            if (Character.Id != "ironclad") copy.DeckIndex = index;
            return copy;
        }));
        Shuffle(battle.DrawPile);
        if (Character.Id != "ironclad")
        {
            var innate = battle.DrawPile.Where(c => Catalog.Keywords(c).HasFlag(CardKeyword.Innate)).ToArray();
            foreach (var card in innate) { battle.DrawPile.Remove(card); battle.DrawPile.Add(card); }
        }
        battle.Strength = HasRelic("vajra") ? 1 : 0;
        battle.Dexterity = HasRelic("smooth_stone") ? 1 : 0;
        battle.Block = HasRelic("anchor") ? 10 : 0;
        if (HasRelic("blood_vial")) Heal(2);
        if (HasRelic("marbles")) foreach (var enemy in battle.Enemies) enemy.Vulnerable = 1;
        StartCharacterCombat();
        BeginPlayerTurn(true);
        WriteLog($"Encounter: {battle.EncounterName}. Target an enemy after selecting an Attack.");
    }

    private EnemyState MakeEnemy(string id) => EncounterCatalog.CreateEnemy(id, State.Act);

    public static EnemyState PreviewEnemy(string id, int act, int move = 0)
    {
        var preview = new GameSession(new GameState { Act = act, Battle = new BattleState() });
        EnemyState enemy = EncounterCatalog.CreateEnemy(id, act);
        enemy.Move = move;
        preview.PlanEnemy(enemy);
        return enemy;
    }
    private void RefreshIntents()
    {
        if (State.Battle is not { } battle) return;
        foreach (var enemy in battle.Enemies.Where(e => e.Hp > 0)) PlanEnemy(enemy);
    }

    private void PlanEnemy(EnemyState e)
    {
        int actBonus = (State.Act - 1) * 2;
        string kind = "attack"; string text = "Attack"; int damage = 0, hits = 1, block = 0;
        switch (e.Id)
        {
            case "mossjaw":
                switch (e.Move % 3)
                {
                    case 0: damage = 12; text = "Chomp"; break;
                    case 1: damage = 6; block = 5; text = "Bash & guard"; break;
                    default: kind = "buff"; text = "+2 Strength"; break;
                }
                break;
            case "sprout": damage = 6; text = "Briar lash"; if (e.Move % 3 == 2) { kind = "buff"; block = 4; text = "Overgrow"; } break;
            case "crawler": damage = 4; hits = 2; text = "Twin mandibles"; break;
            case "brigand":
                if (e.Move % 3 == 0) { kind = "defend"; block = 9; text = "Guard & sharpen"; }
                else { damage = e.Move % 3 == 1 ? 11 : 7; text = "Cutlass"; }
                break;
            case "spore": if (e.Move % 3 == 0) { kind = "debuff"; text = "Apply 2 Weak"; } else { damage = 7; text = "Spore burst"; } break;
            case "slime": damage = 7; text = "Splat"; if (e.Move % 3 == 2) { kind = "defend"; block = 8; text = "Coalesce"; } break;
            case "cultist": if (e.Move % 3 == 0) { kind = "buff"; text = "+2 Strength"; } else { damage = 7; text = "Dark feather"; } break;
            case "sentinel": if (e.Move % 2 == 0) { damage = 8; text = "Arc pulse"; } else { kind = "debuff"; text = "Apply 2 Vulnerable"; block = 5; } break;
            case "ember": damage = 5; text = "Scorch"; if (e.Move % 3 == 2) { kind = "buff"; text = "Flare up"; } break;
            case "moth": if (e.Move % 3 == 0) { kind = "debuff"; text = "Apply 2 Weak"; } else { damage = 5; hits = 2; text = "Wing blades"; } break;
            case "revenant":
                if (e.Move % 3 == 0) { kind = "debuff"; block = 9; text = "Vulnerable + Dazed"; }
                else { damage = 13; text = "Grave strike"; }
                break;
            case "lancer": damage = e.Move % 3 == 2 ? 20 : 9; text = e.Move % 3 == 2 ? "Charged thrust" : "Spear thrust"; if (e.Move % 3 == 1) { kind = "defend"; block = 12; text = "Brace & sharpen"; } break;
            case "leech": damage = 8; text = "Golden bite"; if (e.Move % 3 == 2) { kind = "buff"; block = 6; text = "Harden"; } break;
            case "prism": if (e.Move % 3 == 0) { kind = "debuff"; text = "Vulnerable + Dazed"; } else { damage = 5; hits = 2; block = 5; text = "Split beam"; } break;
            case "stoneguard":
                if (e.Move % 3 == 0) { damage = 15; text = "Stone hammer"; }
                else if (e.Move % 3 == 1) { kind = "defend"; block = 18; text = "Granite stance"; }
                else { damage = 7; hits = 2; text = "Crushing blows"; }
                break;
            case "iron_warden":
                switch (e.Move % 4)
                {
                    case 0: damage = 14; text = "Greatsword"; break;
                    case 1: kind = "defend"; block = 20; text = "Iron bastion"; break;
                    case 2: damage = 5; hits = 3; text = "Threefold judgment"; break;
                    default: kind = "buff"; block = 8; text = "+3 Strength"; break;
                }
                break;
            case "root_heart":
                switch (e.Move % 5)
                {
                    case 0: damage = 10; hits = 2; text = "Root lashes"; break;
                    case 1: kind = "summon"; text = "Summon Thorn Sprout"; break;
                    case 2: kind = "defend"; block = 15; text = "Ancient bark"; break;
                    case 3: damage = 20; text = "Forest's wrath"; break;
                    default: kind = "debuff"; text = "Apply 2 Vulnerable"; break;
                }
                break;
            case "clockwork_king":
                switch (e.Move % 6)
                {
                    case 0: damage = 7; hits = 3; text = "Clockwork barrage"; break;
                    case 1: kind = "buff"; block = 12; text = "Wind up: +3 Strength"; break;
                    case 2: damage = 24; text = "Royal execution"; break;
                    case 3: kind = "debuff"; text = "Apply 2 Vulnerable"; break;
                    case 4: kind = "defend"; block = 18; text = "Gilded armor"; break;
                    default: damage = 8; hits = 3; text = "Pendulum blades"; break;
                }
                break;
            default:
                // Caller-supplied encounter states retain their declared intent.
                return;
        }
        decimal effective = Math.Max(0, damage + e.Strength + (kind == "attack" && e.Id is not ("iron_warden" or "root_heart" or "clockwork_king") ? actBonus : 0));
        if (e.Weak > 0)
        {
            decimal reduction = HasRelic("paper_krane") ? .4m : .25m;
            if (EnemyPower(e, "debilitate") > 0) reduction *= 2;
            effective *= 1 - reduction;
        }
        if (State.Battle!.Vulnerable > 0) effective *= 1.5m;
        if (HasRelic("undying_sigil") && e.Hp <= e.Doom) effective *= .5m;
        if (Power("intangible") > 0) effective = Math.Min(1, effective);
        e.IntentKind = kind; e.IntentText = text; e.IntentDamage = kind == "attack" ? (int)Math.Floor(effective) : 0;
        e.IntentHits = hits; e.IntentBlock = block;
    }
}
