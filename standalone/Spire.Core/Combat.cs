namespace Spire.Core;

public sealed partial class GameSession
{
    private CardInstance? _activeCard;
    private bool _normalHandDraw;
    public int GetCardCost(CardInstance card)
    {
        var def = Catalog.GetCard(card.Id);
        if (def.Cost == 99 || Catalog.Keywords(card).HasFlag(CardKeyword.Unplayable)) return 99;
        if (Power("void_form") > 0 && (State.Battle?.Character?.ManualPlaysThisTurn ?? 0) < Power("void_form")) return 0;
        if (def.Kind == CardKind.Skill && Power("free_skill") > 0) return 0;
        if (def.Kind == CardKind.Power && Power("free_power") > 0) return 0;
        if (Power("free_ethereal") > 0 && Catalog.Keywords(card).HasFlag(CardKeyword.Ethereal)) return 0;
        if (card.Id == "flatten" && (State.Battle?.Character?.OstyAttacksThisTurn ?? 0) > 0) return 0;
        if (def.Cost < 0) return State.Battle?.Energy ?? 0;
        if (def.Kind == CardKind.Skill && Power("corruption") > 0) return 0;
        int cost = (card.TurnCost ?? card.CombatCost ?? Catalog.PrintedCost(card)) + card.UntilPlayedCostDelta;
        if (card.Id == "pinpoint") cost -= State.Battle?.Character?.SkillsThisTurn ?? 0;
        if (card.Id == "banshees_cry") cost -= 2 * (State.Battle?.Character?.EtherealPlayed ?? 0);
        return Math.Max(0, cost + Power("borrowed_time"));
    }
    public int GetStarCost(CardInstance card)
    {
        if (Power("void_form") > 0 && (State.Battle?.Character?.ManualPlaysThisTurn ?? 0) < Power("void_form")) return 0;
        int cost = card.TurnStarCost ?? Catalog.StarCost(card);
        return cost < 0 ? State.Battle?.Character?.Stars ?? 0 : cost;
    }

    public CardTarget GetCardTarget(CardInstance card) => card.Id switch
    {
        "shiv" when Power("fan_of_knives") > 0 => CardTarget.AllEnemies,
        "sovereign_blade" when Power("seeking_edge") > 0 => CardTarget.AllEnemies,
        _ => Catalog.GetCard(card.Id).Target
    };

    // The UI asks the engine for availability so cost modifiers and character
    // prerequisites have one owner. Target selection is a separate step.
    public string CardPlayProblem(CardInstance card)
    {
        if (State.Screen != GameScreen.Combat || State.Battle is not { } b) return "You are not in combat.";
        if (b.Choice is not null) return "Finish the current card choice first.";
        if (Catalog.Keywords(card).HasFlag(CardKeyword.Unplayable) || Catalog.GetCard(card.Id).Cost == 99) return "That status card cannot be played.";
        if (Catalog.Keywords(card).HasFlag(CardKeyword.MultiplayerOnly)) return "This card requires multiplayer allies.";
        if (card.Id == "grand_finale" && b.DrawPile.Count > 0) return "Grand Finale requires an empty draw pile.";
        if (card.Id == "high_five" && (b.Character?.OstyHp ?? 0) <= 0) return "High Five requires a living Osty.";
        if (card.Id == "whirlwind" && GetCardCost(card) == 0) return "Whirlwind needs at least 1 Energy.";
        if (b.Energy < GetCardCost(card)) return $"You need {GetCardCost(card)} Energy for {Catalog.CardName(card)}.";
        if ((b.Character?.Stars ?? 0) < GetStarCost(card)) return $"You need {GetStarCost(card)} Stars for {Catalog.CardName(card)}.";
        return "";
    }

    private int Power(string id) => State.Battle is { } b && b.Powers.TryGetValue(id, out int value) ? value : 0;
    private void AddPower(string id, int amount)
    {
        var b = State.Battle!;
        b.Powers[id] = Power(id) + amount;
    }
    private List<EnemyState> Living() => State.Battle?.Enemies.Where(e => e.Hp > 0).ToList() ?? [];
    private void GainBlock(int amount)
    {
        if (State.Battle is not { } battle) return;
        if (_activeCard is not null && Power("no_card_block") > 0) return;
        int value = Math.Max(0, amount + battle.Dexterity);
        if (_activeCard is null || _activeCard.Id == "defend" || _activeCard.Id.EndsWith("_defend") || _activeCard.Id == "colorless_ultimate_defend") value += Power("fasten");
        if (_activeCard?.Id is "minion_strike" or "minion_sacrifice" or "minion_dive_bomb" && HasRelic("vitruvian_minion")) value *= 2;
        if (battle.Frail > 0) value = value * 3 / 4;
        if (Power("shadowmeld") > 0) value *= 1 << Math.Min(20, Power("shadowmeld"));
        battle.Block += value;
    }
    private int PlayerAttackDamage(int damage, EnemyState target, int strengthMultiplier = 1)
    {
        var b = State.Battle!;
        int strength = b.Strength + (HasRelic("red_skull") && State.Hp <= State.MaxHp / 2 ? 3 : 0);
        int bonus = Power("vigor");
        if (_activeCard?.Id == "shiv") bonus += Power("accuracy") + ((b.Character?.ShivsPlayedThisTurn ?? 0) == 0 ? Power("phantom_blades") : 0);
        decimal value = Math.Max(0, damage + strength * strengthMultiplier + bonus);
        if (b.Weak > 0) value *= 0.75m;
        if (target.Vulnerable > 0) value *= EnemyPower(target, "debilitate") > 0 ? 2m : 1.5m;
        if (target.Weak > 0 && Power("tracking") > 0) value *= 1 + Power("tracking") / 100m;
        if (Power("double_damage") > 0) value *= 2;
        if (_activeCard?.Id == "sovereign_blade" && EnemyPower(target, "conqueror") > 0) value *= 2;
        if ((b.Character?.AttacksThisTurn ?? 0) == 0 && Power("lethality") > 0) value *= 1 + Power("lethality") / 100m;
        if (_activeCard?.Id is "minion_strike" or "minion_sacrifice" or "minion_dive_bomb" && HasRelic("vitruvian_minion")) value *= 2;
        return (int)Math.Floor(value);
    }
    private int HurtEnemy(EnemyState target, int amount, bool ignoreBlock = false)
    {
        int incoming = Math.Max(0, amount);
        int blocked = ignoreBlock ? 0 : Math.Min(target.Block, incoming);
        target.Block -= blocked;
        int before = target.Hp;
        target.Hp = Math.Max(0, target.Hp - (incoming - blocked));
        if (before > 0 && target.Hp == 0) CreatureDied();
        return before - target.Hp;
    }
    private int Attack(EnemyState target, int baseDamage, int times = 1, int strengthMultiplier = 1)
    {
        int total = 0;
        for (int i = 0; i < times && target.Hp > 0; i++)
        {
            if (State.Battle?.Character is { } history)
            {
                int index = State.Battle.Enemies.IndexOf(target);
                history.HitsToEnemyThisTurn[index] = history.HitsToEnemyThisTurn.GetValueOrDefault(index) + 1;
            }
            int block = target.Block;
            int hpLost = HurtEnemy(target, PlayerAttackDamage(baseDamage, target, strengthMultiplier));
            int recorded = hpLost + block - target.Block; total += recorded;
            if (recorded > 0 && Power("reaper_form") > 0) ApplyDoom(target, recorded);
            if (hpLost > 0 && Power("envenom") > 0) ApplyPoison(target, Power("envenom"));
            if (Power("monarchs_gaze") > 0)
            {
                TemporaryEnemyStrength(target, -Power("monarchs_gaze"));
            }
        }
        return total;
    }
    private void AttackAll(int amount, int times = 1)
    {
        foreach (var enemy in Living()) Attack(enemy, amount, times);
    }
    private void LoseHp(int amount, bool fromCard)
    {
        if (Power("intangible") > 0) amount = Math.Min(1, amount);
        if (amount > 0 && Power("buffer") > 0) { AddPower("buffer", -1); return; }
        int before = State.Hp;
        State.Hp = Math.Max(0, State.Hp - Math.Max(0, amount));
        if (State.Hp < before && State.Battle?.Character is { } resources) resources.DamagedSinceLastTurnStart = true;
        if (fromCard && State.Hp < before && Power("rupture") > 0) State.Battle!.Strength += Power("rupture");
    }
    private void HurtPlayer(int amount, EnemyState? attacker = null)
    {
        var b = State.Battle!;
        if (Power("intangible") > 0) amount = Math.Min(1, amount);
        int blocked = Math.Min(b.Block, Math.Max(0, amount));
        b.Block -= blocked;
        if (attacker is not null && blocked > 0 && Power("reflect") > 0) HurtEnemy(attacker, blocked);
        int remaining = Math.Max(0, amount - blocked);
        if (attacker is not null && b.Character is { OstyHp: > 0 } resources)
        {
            int absorbed = Math.Min(resources.OstyHp, remaining);
            LoseOstyHp(absorbed); remaining -= absorbed;
        }
        LoseHp(remaining, false);
        if (remaining > 0 && attacker is not null && Power("the_gambit") > 0) State.Hp = 0;
    }

    private void Draw(int count)
    {
        if (State.Battle is not { } battle || Power("no_draw") > 0) return;
        for (int i = 0; i < count && battle.Hand.Count < 10; i++)
        {
            if (battle.DrawPile.Count == 0)
            {
                if (battle.Discard.Count == 0) break;
                battle.DrawPile.AddRange(battle.Discard); battle.Discard.Clear(); ShuffleDrawPile();
                WriteLog("Shuffled the discard pile into the draw pile.");
            }
            if (battle.DrawPile.Count == 0) break;
            var card = battle.DrawPile[^1]; battle.DrawPile.RemoveAt(battle.DrawPile.Count - 1);
            battle.Hand.Add(card);
            if (card.Id == "kingly_kick") card.CombatCost = Math.Max(0, (card.CombatCost ?? Catalog.PrintedCost(card)) - 1);
            if (card.Id == "kingly_punch") card.PersistentBonus += card.Upgraded ? 6 : 4;
            if (card.Id == "void") battle.Energy = Math.Max(0, battle.Energy - 1);
            if (battle.Character is { } resources)
            {
                resources.CardsDrawn++; resources.CardsDrawnThisTurn++;
                if (!_normalHandDraw) resources.ExtraDrawsThisTurn++;
                if (!_normalHandDraw && Power("speedster") > 0)
                    foreach (var enemy in Living()) HurtEnemy(enemy, Power("speedster"));
                if (Power("corrosive_wave") > 0)
                    foreach (var enemy in Living()) ApplyPoison(enemy, Power("corrosive_wave"));
                if (IsStatus(card) && ++resources.StatusesDrawnThisTurn == 1 && Power("iteration") > 0)
                {
                    bool normal = _normalHandDraw; _normalHandDraw = false;
                    try { Draw(Power("iteration")); } finally { _normalHandDraw = normal; }
                }
                if (Catalog.Keywords(card).HasFlag(CardKeyword.Ethereal) && Power("pagestorm") > 0)
                {
                    bool normal = _normalHandDraw; _normalHandDraw = false;
                    try { Draw(Power("pagestorm")); } finally { _normalHandDraw = normal; }
                }
                if (Power("automation") > 0 && ++resources.AutomationDrawCounter >= 10)
                { resources.AutomationDrawCounter -= 10; battle.Energy += Power("automation"); }
            }
        }
    }
    private void ExhaustLeftmost()
    {
        var b = State.Battle!;
        if (b.Hand.Count == 0) return;
        var card = b.Hand[0]; b.Hand.RemoveAt(0); b.Exhaust.Add(card);
        WriteLog($"Exhausted {Catalog.CardName(card)}.");
    }
    private bool CheckBattleEnd()
    {
        if (State.Hp <= 0)
        {
            State.Hp = 0; State.Screen = GameScreen.Defeat;
            WriteLog("The climb ends here. Every expedition teaches something.");
            return true;
        }
        if (State.Screen == GameScreen.Combat && State.Battle is { } b && b.Enemies.All(e => e.Hp <= 0))
        {
            WinCombat(); return true;
        }
        return false;
    }

    private ActionResult PlayCardCore(int handIndex, int targetIndex = -1)
    {
        if (State.Screen != GameScreen.Combat || State.Battle is not { } b) return ActionResult.Fail("You are not in combat.");
        if (b.Choice is not null) return ActionResult.Fail("Finish the current card choice first.");
        if (handIndex < 0 || handIndex >= b.Hand.Count) return ActionResult.Fail("Choose a card in your hand.");
        var card = b.Hand[handIndex]; var def = Catalog.GetCard(card.Id);
        string problem = CardPlayProblem(card);
        if (problem.Length > 0) return ActionResult.Fail(problem);
        int cost = GetCardCost(card);
        int stars = GetStarCost(card);
        if ((b.Character?.Stars ?? 0) < stars) return ActionResult.Fail($"You need {stars} Stars for {Catalog.CardName(card)}.");
        EnemyState? target = null;
        if (GetCardTarget(card) == CardTarget.Enemy)
        {
            if (targetIndex < 0 || targetIndex >= b.Enemies.Count || b.Enemies[targetIndex].Hp <= 0)
                return ActionResult.Fail("Choose a living enemy to target.");
            target = b.Enemies[targetIndex];
        }
        b.Energy -= cost; b.Hand.RemoveAt(handIndex);
        if (b.Character is { } resources) { resources.Stars -= stars; resources.EnergySpentThisTurn += cost; }
        if (stars > 0 && Power("child_of_the_stars") > 0) b.Block += stars * Power("child_of_the_stars");
        RelicsOnStarsSpent(stars);
        if (cost > 0 && Power("orbit") > 0)
        {
            Resources.OrbitEnergyRemainder += cost;
            while (Resources.OrbitEnergyRemainder >= 4) { Resources.OrbitEnergyRemainder -= 4; b.Energy += Power("orbit"); }
        }
        if (def.Kind == CardKind.Skill && Power("free_skill") > 0) AddPower("free_skill", -1);
        if (def.Kind == CardKind.Power && Power("free_power") > 0) AddPower("free_power", -1);
        if (Catalog.Keywords(card).HasFlag(CardKeyword.Ethereal) && Power("free_ethereal") > 0) AddPower("free_ethereal", -1);
        if (b.Character is { } manual) manual.ManualPlaysThisTurn++;
        ResolvePlayedCard(card, target, cost, starsSpent: stars, energyValue: cost, starValue: stars);
        if (!CheckBattleEnd()) RefreshIntents();
        if (State.Screen == GameScreen.Combat && b.Choice is null && b.Character is { EndTurnAfterResolution: true } ending && ending.InFlight.Count == 0)
        { ending.EndTurnAfterResolution = false; return EndTurn(); }
        return Done();
    }

    private void ResolvePlayedCard(CardInstance card, EnemyState? target, int spent, bool duplicate = false,
        int starsSpent = 0, int? energyValue = null, int? starValue = null)
    {
        var b = State.Battle!; var def = Catalog.GetCard(card.Id);
        b.CardsPlayed++;
        bool exhaust = card.Id is "disarm" or "offering" or "impervious" or "shockwave" or "feed" or "sentry_stance" ||
            card.Id == "limit_break" && !card.Upgraded || def.Kind == CardKind.Skill && Power("corruption") > 0 || Catalog.Keywords(card).HasFlag(CardKeyword.Exhaust);
        if (def.Kind == CardKind.Attack)
        {
            AddPower("attacks_played", 1);
            if (Power("rage") > 0) GainBlock(Power("rage"));
            if (HasRelic("fan") && Power("attacks_played") % 3 == 0) GainBlock(4);
        }
        WriteLog($"Played {Catalog.CardName(card)}{(target is null ? "" : " on " + target.Name)}.");
        var resolution = new CardPlayResolution { Card = card, TargetIndex = target is null ? -1 : b.Enemies.IndexOf(target), EnergySpent = spent,
            EnergyValue = energyValue ?? GetCardCost(card), StarsSpent = starsSpent, StarValue = starValue ?? GetStarCost(card), Exhaust = exhaust,
            AfterimageBlock = Power("afterimage"), SerpentDamage = Power("serpent_form"), Duplicate = duplicate,
            StormChannels = def.Kind == CardKind.Power ? Power("storm") : 0,
            SubroutineEnergy = def.Kind == CardKind.Power ? Power("subroutine") : 0,
            MonologueStrength = Power("monologue"),
            PanacheDamage = Power("panache"),
            Oblivion = b.Enemies.Select((enemy, index) => (enemy, index)).Where(e => e.enemy.Hp > 0 && EnemyPower(e.enemy, "oblivion") > 0)
                .ToDictionary(e => e.index, e => EnemyPower(e.enemy, "oblivion")),
            Strangle = b.Enemies.Select((enemy, index) => (enemy, index)).Where(e => EnemyPower(e.enemy, "strangle") > 0)
                .ToDictionary(e => e.index, e => EnemyPower(e.enemy, "strangle")) };
        if (!duplicate && def.Kind == CardKind.Skill && Power("burst") > 0) { resolution.ExtraPlays = 1; AddPower("burst", -1); }
        if (!duplicate && def.Kind == CardKind.Power && Power("signal_boost") > 0) { resolution.ExtraPlays++; AddPower("signal_boost", -1); }
        if (!duplicate) resolution.ExtraPlays += card.BonusReplays + (card.Id == "sovereign_blade" ? Power("sword_sage") : 0);
        if (b.Character is { } character && !duplicate)
        {
            if (character.LogicalCardsPlayedThisTurn < Power("echo_form")) resolution.ExtraPlays++;
            character.LogicalCardsPlayedThisTurn++;
        }
        // Existing Ironclad cards without choices keep their old checkpoint shape.
        bool extended = def.CharacterId != "ironclad" || b.Character is not null;
        if (extended) Resources.InFlight.Add(resolution);
        if (Power("the_sealed_throne") > 0) GainStars(Power("the_sealed_throne"));
        if (resolution.EnergyValue >= 2) b.Block += Power("danse_macabre");
        if (Catalog.Keywords(card).HasFlag(CardKeyword.Ethereal)) b.Block += Power("spirit_of_ash");
        CardInstance? previous = _activeCard; _activeCard = card;
        try { ExecuteCard(card, target, resolution.EnergyValue); }
        finally { _activeCard = previous; }
        if (b.Choice is not null) return;
        if (extended)
        {
            var inFlight = Resources.InFlight;
            if (inFlight.Count > 0 && ReferenceEquals(inFlight[^1], resolution)) inFlight.RemoveAt(inFlight.Count - 1);
        }
        FinishPlayedCard(resolution);
    }

    private void CompletePendingPlays()
    {
        var b = State.Battle!; var r = Resources;
        while (b.Choice is null && r.InFlight.Count > 0)
        {
            ResolveDeferredPlays(r.InFlight.Count);
            if (b.Choice is not null) break;
            var resolution = r.InFlight[^1]; r.InFlight.RemoveAt(r.InFlight.Count - 1);
            FinishPlayedCard(resolution);
        }
    }

    private void FinishPlayedCard(CardPlayResolution resolution)
    {
        var b = State.Battle!; var card = resolution.Card; var def = Catalog.GetCard(card.Id);
        if (def.Kind != CardKind.Power && !resolution.Duplicate)
        {
            bool feral = def.Kind == CardKind.Attack && def.Cost >= 0 && resolution.EnergySpent == 0 &&
                (b.Character?.ZeroCostAttacksThisTurn ?? 0) < Power("feral");
            if (card.Id == "shining_strike") b.DrawPile.Add(card);
            else if (!resolution.Exhaust && def.Kind is CardKind.Attack or CardKind.Skill && Power("nostalgia") > 0 && !Resources.NostalgiaUsed)
            { b.DrawPile.Add(card); Resources.NostalgiaUsed = true; }
            else if ((feral || card.Id == "particle_wall") && b.Hand.Count < 10) b.Hand.Add(card);
            else if (resolution.Exhaust) b.Exhaust.Add(card); else b.Discard.Add(card);
        }
        if (b.Character is { } resources)
        {
            switch (def.Kind)
            {
                case CardKind.Attack: resources.AttacksThisTurn++; break;
                case CardKind.Skill: resources.SkillsThisTurn++; break;
                case CardKind.Power: resources.PowersThisTurn++; break;
            }
            if (card.Id == "shiv") resources.ShivsPlayedThisTurn++;
            resources.CardsFinishedThisCombat++;
            if (Catalog.Keywords(card).HasFlag(CardKeyword.Ethereal)) resources.EtherealPlayed++;
            if (def.Kind == CardKind.Attack && def.Cost >= 0 && resolution.EnergySpent == 0 && !resolution.Duplicate) resources.ZeroCostAttacksThisTurn++;
        }
        card.PlayedThisTurn = true;
        card.UntilPlayedCostDelta = 0;
        if (card.ClearTurnCostOnPlay) { card.TurnCost = null; card.ClearTurnCostOnPlay = false; }
        if (resolution.EnergyValue >= 3 && HasRelic("ivory_tile")) b.Energy++;
        if (card.Id == "soul")
        {
            if (Power("devour_life") > 0) SummonOsty(Power("devour_life"));
            if (Power("haunt") > 0) { var alive = Living(); if (alive.Count > 0) HurtEnemy(alive[Next(alive.Count)], Power("haunt"), true); }
        }
        if (resolution.EnergyValue >= 2)
            foreach (var returning in b.Discard.Where(c => c.Id == "right_hand_hand").ToArray())
                if (b.Hand.Count < 10) { b.Discard.Remove(returning); b.Hand.Add(returning); }
        if (def.Kind == CardKind.Skill && Power("master_planner") > 0) card.ExtraKeywords |= CardKeyword.Sly;
        if (card.Id == "shiv" && HasRelic("helical_dart")) { b.Dexterity++; AddPower("temporary_dexterity", 1); }
        if (def.Kind == CardKind.Attack) b.Powers.Remove("vigor");
        if (resolution.MonologueStrength > 0) { b.Strength += resolution.MonologueStrength; AddPower("temporary_strength", resolution.MonologueStrength); }
        if (resolution.PanacheDamage > 0 && ++Resources.PanacheCounter >= 5)
        { Resources.PanacheCounter -= 5; foreach (var enemy in Living()) HurtEnemy(enemy, resolution.PanacheDamage); }
        b.Block += resolution.AfterimageBlock;
        if (resolution.StormChannels > 0) ChannelOrb(OrbKind.Lightning, resolution.StormChannels);
        b.Energy += resolution.SubroutineEnergy;
        if (resolution.StarsSpent > 0 && Power("black_hole") > 0)
            foreach (var enemy in Living()) HurtEnemy(enemy, Power("black_hole"));
        if (b.Character is { } progress)
        {
            if (!progress.PaleBlueDotTriggered && Power("pale_blue_dot") > 0 && FinishedCardsThisTurn() >= 5)
            { AddPower("draw_next_turn", Power("pale_blue_dot")); progress.PaleBlueDotTriggered = true; }
            if (def.Kind == CardKind.Skill && progress.SkillsThisTurn % 3 == 0)
                foreach (var returning in AllCombatCards().Where(c => c.Id == "make_it_so" && !b.Hand.Contains(c)).ToArray())
                    if (b.Hand.Count < 10) { b.DrawPile.Remove(returning); b.Discard.Remove(returning); b.Exhaust.Remove(returning); b.Hand.Add(returning); }
        }
        if (def.Kind == CardKind.Attack && Power("calamity") > 0)
        {
            var attacks = Catalog.RewardCards(Character.Id).Where(c => c.Kind == CardKind.Attack && Catalog.CanGenerateInCombat(c)).ToArray();
            if (attacks.Length > 0) for (int i = 0; i < Power("calamity"); i++) GenerateCards(attacks[Next(attacks.Length)].Id, 1);
        }
        if (resolution.SerpentDamage > 0) RandomUnpoweredDamage(resolution.SerpentDamage);
        foreach (var (index, amount) in resolution.Oblivion)
            if (index < b.Enemies.Count && b.Enemies[index].Hp > 0) ApplyDoom(b.Enemies[index], amount);
        foreach (var (index, amount) in resolution.Strangle)
            if (index < b.Enemies.Count && b.Enemies[index].Hp > 0) HurtEnemy(b.Enemies[index], amount, true);
        for (int i = 0; i < resolution.ExtraPlays && Living().Count > 0; i++)
        {
            EnemyState? target = resolution.TargetIndex >= 0 && resolution.TargetIndex < b.Enemies.Count ? b.Enemies[resolution.TargetIndex] : null;
            ResolvePlayedCard(card, target, resolution.EnergySpent, duplicate: true,
                starsSpent: resolution.StarsSpent, energyValue: resolution.EnergyValue, starValue: resolution.StarValue);
        }
    }

    private void ExecuteCard(CardInstance card, EnemyState? target, int spent)
    {
        if (ExecuteCharacterCard(card, target, spent)) return;
        var b = State.Battle!; bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        switch (card.Id)
        {
            case "strike": Attack(target!, V(6, 9)); break;
            case "defend": GainBlock(V(5, 8)); break;
            case "bash": Attack(target!, V(8, 10)); ApplyVulnerable(target!, V(2, 3)); break;
            case "cleave": AttackAll(V(8, 11)); break;
            case "pommel": Attack(target!, V(9, 10)); Draw(V(1, 2)); break;
            case "shrug": GainBlock(V(8, 11)); Draw(1); break;
            case "iron_wave": GainBlock(V(5, 7)); Attack(target!, V(5, 7)); break;
            case "twin_strike": Attack(target!, V(5, 7), 2); break;
            case "anger": Attack(target!, V(6, 8)); b.Discard.Add(card.Copy()); break;
            case "boomerang":
                for (int i = 0; i < V(3, 4); i++) { var alive = Living(); if (alive.Count == 0) break; Attack(alive[Next(alive.Count)], 3); }
                break;
            case "thunderclap":
                AttackAll(V(4, 7)); foreach (var e in Living()) ApplyVulnerable(e, 1); break;
            case "heavy_blade": Attack(target!, 14, 1, V(3, 5)); break;
            case "clothesline": Attack(target!, V(12, 14)); ApplyWeak(target!, V(2, 3)); break;
            case "headbutt":
                Attack(target!, V(9, 12));
                if (b.Discard.Count > 0) { var last = b.Discard[^1]; b.Discard.RemoveAt(b.Discard.Count - 1); b.DrawPile.Add(last); }
                break;
            case "body_slam": Attack(target!, b.Block); break;
            case "true_grit": GainBlock(V(7, 10)); ExhaustLeftmost(); break;
            case "armaments":
                GainBlock(5);
                foreach (var other in b.Hand.Where(c => !c.Upgraded && Catalog.GetCard(c.Id).Cost != 99).Take(up ? int.MaxValue : 1)) other.Upgraded = true;
                break;
            case "flex": b.Strength += V(2, 4); AddPower("temporary_strength", V(2, 4)); break;
            case "wild_strike": Attack(target!, V(12, 17)); var wound = new CardInstance("wound"); b.DrawPile.Add(wound); GeneratedCard(wound); ShuffleDrawPile(); break;
            case "disarm": ApplyEnemyStrength(target!, -V(2, 3)); break;
            case "battle_trance": Draw(V(3, 4)); AddPower("no_draw", 1); break;
            case "inflame": b.Strength += V(2, 3); break;
            case "metallicize": AddPower("metallicize", V(3, 4)); break;
            case "rage": AddPower("rage", V(3, 5)); break;
            case "rupture": AddPower("rupture", V(1, 2)); break;
            case "combust": AddPower("combust", V(5, 7)); AddPower("combust_hp", 1); break;
            case "hemokinesis": LoseHp(2, true); if (State.Hp > 0) Attack(target!, V(15, 20)); break;
            case "whirlwind": AttackAll(V(5, 8), spent); break;
            case "burning_pact": ExhaustLeftmost(); Draw(V(2, 3)); break;
            case "flame_barrier": GainBlock(V(12, 16)); AddPower("flame_barrier", V(4, 6)); break;
            case "sentry_stance": GainBlock(V(10, 13)); b.Dexterity += V(1, 2); break;
            case "offering": LoseHp(3, true); b.Energy += 2; if (State.Hp > 0) Draw(V(3, 5)); break;
            case "impervious": GainBlock(V(30, 40)); break;
            case "shockwave": foreach (var e in Living()) { ApplyWeak(e, V(3, 5)); ApplyVulnerable(e, V(3, 5)); } break;
            case "bludgeon": Attack(target!, V(32, 42)); break;
            case "immolate": AttackAll(V(21, 28)); var burn = new CardInstance("burn"); b.Discard.Add(burn); GeneratedCard(burn); break;
            case "corruption": AddPower("corruption", 1); break;
            case "demon_form": AddPower("demon_form", V(2, 3)); break;
            case "barricade": AddPower("barricade", 1); break;
            case "limit_break": b.Strength *= 2; break;
            case "feed":
                Attack(target!, V(10, 12));
                if (target!.Hp == 0) { int gain = V(3, 4); State.MaxHp += gain; Heal(gain); WriteLog($"Feed granted {gain} Max HP."); }
                break;
            default: throw new InvalidOperationException("No independent rules handler is registered for " + card.Id + ".");
        }
    }

    private void BeginPlayerTurn(bool initial)
    {
        var b = State.Battle!;
        bool activateEmotionChip = b.Character?.DamagedSinceLastTurnStart == true && HasRelic("emotion_chip");
        if (!initial)
        {
            if (Power("barricade") == 0 && Power("blur") == 0)
            {
                b.Block = Power("block_next_turn") + Power("prolong");
                b.Powers.Remove("block_next_turn"); b.Powers.Remove("prolong");
            }
            if (Power("blur") > 0) AddPower("blur", -1);
            b.Powers.Remove("rage"); b.Powers.Remove("flame_barrier"); b.Powers.Remove("no_draw");
            if (Power("demon_form") > 0) b.Strength += Power("demon_form");
        }
        b.Energy = 3 + Power("max_energy") + (HasRelic("cinder_core") ? 1 : 0) + (initial && HasRelic("lantern") ? 1 : 0) +
            (HasRelic("happy_flower") && b.Turn % 3 == 0 ? 1 : 0);
        b.CardsPlayed = 0;
        if (b.Character is { } resources)
        {
            resources.CardsDiscardedThisTurn = 0; resources.CardsDrawnThisTurn = 0;
            resources.AttacksThisTurn = resources.SkillsThisTurn = resources.PowersThisTurn = resources.EnergySpentThisTurn = resources.ShivsPlayedThisTurn = 0;
            resources.StatusesDrawnThisTurn = resources.ZeroCostAttacksThisTurn = resources.LogicalCardsPlayedThisTurn = 0;
            resources.StarsGainedThisTurn = resources.ManualPlaysThisTurn = 0; resources.PaleBlueDotTriggered = false; resources.HitsToEnemyThisTurn.Clear();
            resources.MiniRegentTriggered = resources.RegaliteTriggered = resources.NostalgiaUsed = false;
            resources.OstyAttacksThisTurn = resources.ExtraDrawsThisTurn = 0; resources.AppliedDoomThisTurn = false;
            foreach (var returning in AllCombatCards().Where(c => c.PlayedThisTurn && c.Id is "colorless_bolas" or "colorless_thrumming_hatchet" && !b.Hand.Contains(c)).ToArray())
                if (b.Hand.Count < 10) { b.DrawPile.Remove(returning); b.Discard.Remove(returning); b.Exhaust.Remove(returning); b.Hand.Add(returning); }
            foreach (var card in AllCombatCards()) card.PlayedThisTurn = false;
            resources.PanacheCounter = 0;
            if (Power("prep_time") > 0) AddPower("vigor", Power("prep_time"));
            if (Power("rolling_boulder") > 0) { foreach (var enemy in Living()) HurtEnemy(enemy, Power("rolling_boulder")); AddPower("rolling_boulder", 5); }
            if (!initial && Power("neurosurge") > 0) { resources.PlayerDoom += Power("neurosurge"); resources.AppliedDoomThisTurn = true; b.Block += Power("shroud"); }
            if (Power("summon_next_turn") > 0) { SummonOsty(Power("summon_next_turn")); b.Powers.Remove("summon_next_turn"); }
            if (Power("countdown") > 0) { var alive = Living(); if (alive.Count > 0) ApplyDoom(alive[Next(alive.Count)], Power("countdown")); }
            b.Powers.Remove("reflect");
            if (!initial && Power("plating") > 0) AddPower("plating", -1);
            if (Power("genesis") > 0) GainStars(Power("genesis"));
            if (Power("stars_next_turn") > 0) { int gain = Power("stars_next_turn"); b.Powers.Remove("stars_next_turn"); GainStars(gain); }
            if (Power("furnace") > 0) ForgeBlade(Power("furnace"));
            if (!initial && HasRelic("bound_phylactery")) SummonOsty(1);
            if (Power("lightning_rod") > 0) { ChannelOrb(OrbKind.Lightning); AddPower("lightning_rod", -1); }
            if (Power("spinner") > 0) ChannelOrb(OrbKind.Glass, Power("spinner"));
            foreach (var orb in resources.Orbs.ToArray().Where(o => o.Kind == OrbKind.Plasma))
            {
                OrbPassive(orb);
                if (HasRelic("gold_plated_cables") && ReferenceEquals(resources.Orbs.FirstOrDefault(), orb)) OrbPassive(orb);
            }
            if (!initial) resources.Focus -= Power("biased_cognition");
            if (initial && HasRelic("runic_capacitor")) ChangeOrbSlots(3);
            if (initial && HasRelic("symbiotic_virus")) ChannelOrb(OrbKind.Dark);
            if (initial && HasRelic("infused_core")) ChannelOrb(OrbKind.Lightning, 3);
            resources.DamagedSinceLastTurnStart = false;
            if (Power("coolant") > 0) b.Block += Power("coolant") * resources.Orbs.Select(o => o.Kind).Distinct().Count();
            if (!initial && Power("wraith_form") > 0) b.Dexterity -= Power("wraith_form");
            if (!initial && Power("double_damage_next_turn") > 0) { AddPower("double_damage", Power("double_damage_next_turn")); b.Powers.Remove("double_damage_next_turn"); }
            if (Power("noxious_fumes") > 0) foreach (var enemy in Living()) ApplyPoison(enemy, Power("noxious_fumes"));
            if (initial && HasRelic("twisted_funnel")) foreach (var enemy in Living()) ApplyPoison(enemy, 4);
            if (Power("energy_next_turn") > 0) { b.Energy += Power("energy_next_turn"); b.Powers.Remove("energy_next_turn"); }
            foreach (var scheduled in resources.CardsNextTurn)
            { scheduled.PlayedThisTurn = false; scheduled.TurnCost = null; scheduled.TurnKeywords = CardKeyword.None; if (b.Hand.Count < 10) b.Hand.Add(scheduled); else b.Discard.Add(scheduled); }
            resources.CardsNextTurn.Clear();
            if (Power("infinite_blades") > 0) GenerateCards("shiv", Power("infinite_blades"));
            if (initial && HasRelic("ninja_scroll")) GenerateCards("shiv", 3);
            if (initial && HasRelic("power_cell"))
                foreach (var card in b.DrawPile.Where(c => Catalog.GetCard(c.Id).Cost >= 0 && GetCardCost(c) == 0).OrderBy(_ => Next(int.MaxValue)).Take(2).ToArray())
                { b.DrawPile.Remove(card); if (b.Hand.Count < 10) b.Hand.Add(card); else b.Discard.Add(card); }
            for (int i = 0; i < Power("creative_ai"); i++) GenerateRandomPower();
            if (Power("spectrum_shift") > 0) GenerateColorless(Power("spectrum_shift"));
            if (Power("sentry_mode") > 0) GenerateCards("sweeping_gaze", Power("sentry_mode"));
            for (int i = 0; i < Power("call_of_the_void"); i++)
            {
                var pool = Catalog.RewardCards(Character.Id).Where(Catalog.CanGenerateInCombat).ToArray();
                if (pool.Length > 0) { GenerateCards(pool[Next(pool.Length)].Id, 1); var generated = b.Hand.LastOrDefault(); if (generated is not null) generated.ExtraKeywords |= CardKeyword.Ethereal; }
            }
            if (initial) RelicsBeforeFirstDraw();
            if (Power("foregone_conclusion") > 0)
            {
                if (b.DrawPile.Count == 0 && b.Discard.Count > 0) { b.DrawPile.AddRange(b.Discard); b.Discard.Clear(); ShuffleDrawPile(); }
                SelectCards(new("foregone_conclusion"), CardChoiceZone.Draw, CardChoiceAction.ReturnToHand, Power("foregone_conclusion"));
                b.Powers.Remove("foregone_conclusion");
            }
        }
        _normalHandDraw = true;
        try { Draw(5 + (initial && HasRelic("bag") ? 2 : 0) + (initial && HasRelic("ring_of_the_snake") ? 2 : 0) + Power("tools_of_the_trade") + Power("draw_next_turn") + Power("machine_learning") + Power("tyranny") + Power("demesne")); }
        finally { _normalHandDraw = false; }
        b.Powers.Remove("draw_next_turn");
        if (Power("tools_of_the_trade") > 0) SelectCards(new("tools_of_the_trade"), CardChoiceZone.Hand, CardChoiceAction.Discard, Power("tools_of_the_trade"));
        if (Power("tyranny") > 0) SelectCards(new("tyranny"), CardChoiceZone.Hand, CardChoiceAction.Exhaust, Power("tyranny"));
        if (Power("entropy") > 0) SelectCards(new("colorless_entropy"), CardChoiceZone.Hand, CardChoiceAction.Transform, Power("entropy"), continuation: "random");
        if (b.Character is { } afterDraw)
        {
            for (int i = 0; i < Power("loop") && afterDraw.Orbs.Count > 0; i++) OrbPassive(afterDraw.Orbs[0]);
            if (activateEmotionChip)
                foreach (var orb in afterDraw.Orbs.ToArray())
                {
                    OrbPassive(orb);
                    if (HasRelic("gold_plated_cables") && ReferenceEquals(afterDraw.Orbs.FirstOrDefault(), orb)) OrbPassive(orb);
                }
            foreach (var bombardment in b.Exhaust.Where(c => c.Id == "bombardment").ToArray()) QueueAutoPlay(bombardment);
            for (int i = 0; i < Power("mayhem") && b.DrawPile.Count > 0; i++) QueueAutoPlay(b.DrawPile[^1]);
        }
        if (CheckBattleEnd()) return;
        RefreshIntents();
    }

    private ActionResult EndTurnCore()
    {
        if (State.Screen != GameScreen.Combat || State.Battle is not { } b) return ActionResult.Fail("You are not in combat.");
        if (b.Choice is not null) return ActionResult.Fail("Finish the current card choice first.");
        var postPlayed = new HashSet<CardInstance>();
        while (b.DrawPile.LastOrDefault() is { Id: "i_am_invincible" } invincible && postPlayed.Add(invincible)) QueueAutoPlay(invincible);
        if (CheckBattleEnd()) return Done();
        bool vulnerableWasActive = b.Vulnerable > 0;
        if (Power("hailstorm") > 0 && b.Character?.Orbs.Any(o => o.Kind == OrbKind.Frost) == true)
            foreach (var enemy in Living()) HurtEnemy(enemy, Power("hailstorm"));
        if (CheckBattleEnd()) return Done();
        if (b.Character is { } resources)
            foreach (var orb in resources.Orbs.ToArray().Where(o => o.Kind != OrbKind.Plasma))
            {
                OrbPassive(orb);
                if (HasRelic("gold_plated_cables") && ReferenceEquals(resources.Orbs.FirstOrDefault(), orb)) OrbPassive(orb);
                if (Living().Count == 0) break;
            }
        if (CheckBattleEnd()) return Done();
        if (Power("combust") > 0)
        {
            LoseHp(Power("combust_hp"), true);
            foreach (var enemy in Living()) HurtEnemy(enemy, Power("combust"));
        }
        foreach (var card in b.Hand.ToArray())
        {
            if (card.Id == "burn") HurtPlayer(2);
            bool ethereal = card.Id == "dazed" || Catalog.Keywords(card).HasFlag(CardKeyword.Ethereal);
            if (ethereal) { b.Hand.Remove(card); b.Exhaust.Add(card); }
            else if (Power("well_laid_plans") == 0 && Power("retain_hand_once") == 0 && !Catalog.Keywords(card).HasFlag(CardKeyword.Retain)) { b.Hand.Remove(card); b.Discard.Add(card); }
        }
        RelicsAfterHandFlush();
        foreach (var card in AllCombatCards()) { card.TurnCost = null; card.TurnStarCost = null; card.ClearTurnCostOnPlay = false; card.TurnKeywords = CardKeyword.None; }
        if (HasRelic("lunar_pastry")) GainStars(1);
        if (b.Character is { } bombs)
            foreach (var bomb in bombs.Bombs.ToArray())
                if (--bomb.TurnsLeft == 0) { foreach (var enemy in Living()) HurtEnemy(enemy, bomb.Damage); bombs.Bombs.Remove(bomb); }
        for (int i = 0; i < Power("consuming_shadow") && b.Character?.Orbs.Count > 0; i++) EvokeOrb(b.Character.Orbs.Count - 1);
        if (Power("temporary_focus") != 0) { Resources.Focus -= Power("temporary_focus"); b.Powers.Remove("temporary_focus"); }
        if (Power("temporary_dexterity") != 0) { b.Dexterity -= Power("temporary_dexterity"); b.Powers.Remove("temporary_dexterity"); }
        foreach (string temporary in new[] { "corrosive_wave", "shadowmeld", "burst", "double_damage", "free_skill", "monologue", "retain_hand_once", "borrowed_time" }) b.Powers.Remove(temporary);
        foreach (var enemy in b.Enemies) enemy.Powers?.Remove("oblivion");
        b.Block += Power("plating");
        if (Power("metallicize") > 0) GainBlock(Power("metallicize"));
        if (Power("temporary_strength") != 0) { b.Strength -= Power("temporary_strength"); b.Powers.Remove("temporary_strength"); }
        b.Weak = Math.Max(0, b.Weak - 1); b.Frail = Math.Max(0, b.Frail - 1);
        if (CheckBattleEnd()) return Done();
        if (b.Character is { PlayerDoom: > 0 } doomed && doomed.PlayerDoom >= State.Hp) { State.Hp = 0; CheckBattleEnd(); return Done(); }
        RefreshIntents();
        foreach (var enemy in Living().ToArray()) TriggerPoison(enemy);
        foreach (var enemy in Living().ToArray())
        {
            if (enemy.Hp <= 0) continue;
            enemy.Block = 0;
            ResolveEnemyMove(enemy);
            enemy.Weak = Math.Max(0, enemy.Weak - 1); enemy.Vulnerable = Math.Max(0, enemy.Vulnerable - 1);
            enemy.Move++;
            if (State.Hp <= 0) break;
        }
        foreach (var enemy in b.Enemies)
        {
            if (EnemyPower(enemy, "restore_strength") != 0) { enemy.Strength += EnemyPower(enemy, "restore_strength"); enemy.Powers!.Remove("restore_strength"); }
            enemy.Powers?.Remove("strangle");
            if (EnemyPower(enemy, "conqueror") > 0 && --enemy.Powers!["conqueror"] == 0) enemy.Powers.Remove("conqueror");
            enemy.Powers?.Remove("sic_em");
            if (EnemyPower(enemy, "debilitate") > 0) enemy.Powers!["debilitate"]--;
        }
        ExecuteDoom();
        if (Power("intangible") > 0) AddPower("intangible", -1);
        if (Power("no_card_block") > 0) AddPower("no_card_block", -1);
        // The displayed attack forecast remains true throughout this enemy
        // phase. Newly inflicted Vulnerable keeps its complete duration.
        if (vulnerableWasActive) b.Vulnerable = Math.Max(0, b.Vulnerable - 1);
        if (CheckBattleEnd()) return Done();
        b.Turn++; BeginPlayerTurn(false);
        return Done($"Turn {b.Turn}. Drew a new hand and restored Energy.");
    }

    private void ResolveEnemyMove(EnemyState enemy)
    {
        var b = State.Battle!;
        switch (enemy.IntentKind)
        {
            case "attack":
                WriteLog($"{enemy.Name} attacks for {enemy.IntentDamage}{(enemy.IntentHits > 1 ? " x " + enemy.IntentHits : "")}.");
                for (int i = 0; i < enemy.IntentHits && State.Hp > 0 && enemy.Hp > 0; i++)
                {
                    if (Power("thorns") > 0) HurtEnemy(enemy, Power("thorns"));
                    HurtPlayer(enemy.IntentDamage, enemy);
                    if (Power("flame_barrier") > 0) HurtEnemy(enemy, Power("flame_barrier"));
                }
                enemy.Block += enemy.IntentBlock;
                break;
            case "defend": enemy.Block += enemy.IntentBlock; enemy.Strength += 1; WriteLog($"{enemy.Name} fortifies its stance."); break;
            case "buff": enemy.Strength += enemy.Id is "clockwork_king" or "iron_warden" ? 3 : 2; enemy.Block += enemy.IntentBlock; WriteLog($"{enemy.Name} grows stronger."); break;
            case "debuff":
                if (enemy.Id is "spore" or "moth") b.Weak += 2; else b.Vulnerable += 2;
                if (enemy.Id is "revenant" or "prism") b.Discard.Add(new CardInstance("dazed"));
                enemy.Block += enemy.IntentBlock;
                WriteLog($"{enemy.Name} inflicts a weakening hex.");
                break;
            case "summon":
                if (Living().Count < 3) { var add = MakeEnemy(EncounterCatalog.Enemies.TryGetValue(enemy.Id, out var definition) ? definition.SummonId ?? "ember" : "ember"); b.Enemies.Add(add); }
                else enemy.Strength += 2;
                WriteLog($"{enemy.Name} calls for reinforcements.");
                break;
        }
    }
}
