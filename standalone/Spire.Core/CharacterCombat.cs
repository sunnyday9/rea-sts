namespace Spire.Core;

public sealed partial class GameSession
{
    private CharacterCombatState Resources => State.Battle!.Character ??= new() { OrbSlots = Character.Id == "defect" ? 3 : 0 };

    private bool ExecuteCharacterCard(CardInstance card, EnemyState? target, int spent)
    {
        if (ExecuteSilentCard(card, target, spent)) return true;
        if (ExecuteDefectCard(card, target, spent)) return true;
        if (ExecuteRegentCard(card, target, spent)) return true;
        if (ExecuteNecrobinderCard(card, target, spent)) return true;
        if (ExecuteColorlessCard(card, target, spent)) return true;
        var b = State.Battle!; bool up = card.Upgraded;
        if (card.Id is "silent_strike" or "regent_strike" or "necrobinder_strike" or "defect_strike") { Attack(target!, up ? 9 : 6); return true; }
        if (card.Id is "silent_defend" or "regent_defend" or "necrobinder_defend" or "defect_defend") { GainBlock(up ? 8 : 5); return true; }
        switch (card.Id)
        {
            case "neutralize": Attack(target!, up ? 4 : 3); ApplyWeak(target!, up ? 2 : 1); return true;
            case "survivor": GainBlock(up ? 11 : 8); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Discard, 1); return true;
            case "falling_star": Attack(target!, up ? 12 : 8); ApplyWeak(target!, 1); ApplyVulnerable(target!, 1); return true;
            case "venerate": GainStars(up ? 3 : 2); return true;
            case "bodyguard": SummonOsty(up ? 7 : 5); return true;
            case "unleash": if (Resources.OstyHp > 0) OstyAttack(target!, (up ? 9 : 6) + Resources.OstyHp); return true;
            case "zap": ChannelOrb(OrbKind.Lightning); return true;
            case "dualcast": EvokeOrb(0, 2); return true;
            case "shiv":
                if (Power("fan_of_knives") > 0) AttackAll(up ? 6 : 4); else Attack(target!, up ? 6 : 4);
                if (card.Inky) { if (Power("fan_of_knives") > 0) foreach (var e in Living()) ApplyWeak(e, 1); else ApplyWeak(target!, 1); }
                return true;
            default: return false;
        }
    }

    private void StartCharacterCombat()
    {
        if (Character.Id != "ironclad") _ = Resources;
        if (HasRelic("divine_right")) Resources.Stars += 3;
        if (HasRelic("bound_phylactery")) SummonOsty(1);
        if (HasRelic("data_disk")) Resources.Focus++;
        if (HasRelic("cracked_core")) ChannelOrb(OrbKind.Lightning);
    }

    private void SummonOsty(int amount)
    {
        if (amount <= 0) return;
        var r = Resources;
        r.OstyMaxHp = r.OstyHp <= 0 ? amount : r.OstyMaxHp + amount;
        r.OstyHp = Math.Min(r.OstyMaxHp, r.OstyHp + amount);
    }

    private void OstyAttack(EnemyState target, int amount, int hits = 1)
    {
        var r = Resources;
        if (r.OstyHp <= 0) return;
        for (int i = 0; i < hits && target.Hp > 0; i++)
        {
            decimal damage = Math.Max(0, amount + r.OstyStrength + Power("calcify"));
            if (target.Vulnerable > 0) damage *= EnemyPower(target, "debilitate") > 0 ? 2m : 1.5m;
            if (target.Weak > 0 && Power("tracking") > 0) damage *= 1 + Power("tracking") / 100m;
            int block = target.Block; int hp = HurtEnemy(target, (int)Math.Floor(damage));
            int recorded = hp + block - target.Block;
            if (recorded > 0 && Power("reaper_form") > 0) ApplyDoom(target, recorded);
            if (recorded > 0 && EnemyPower(target, "sic_em") > 0) SummonOsty(EnemyPower(target, "sic_em"));
        }
        r.OstyAttacksThisTurn++;
        if (HasRelic("bone_flute")) State.Battle!.Block += 2;
    }

    private void ChannelOrb(OrbKind kind, int count = 1)
    {
        var r = Resources;
        if (r.OrbSlots == 0 && Character.Id != "defect") r.OrbSlots = 1;
        for (int i = 0; i < count && r.OrbSlots > 0; i++)
        {
            if (r.Orbs.Count >= r.OrbSlots) EvokeOrb(0);
            if (Living().Count == 0) break;
            r.Orbs.Add(new OrbState { Kind = kind, Charge = kind == OrbKind.Dark ? 6 : kind == OrbKind.Glass ? 4 : 0 });
            r.OrbChannels++;
            if (kind == OrbKind.Lightning) r.LightningChannels++;
            if (r.OrbChannels == 7 && HasRelic("metronome")) foreach (var enemy in Living()) HurtEnemy(enemy, 30);
        }
    }

    private void ChangeOrbSlots(int delta)
    {
        var r = Resources;
        r.OrbSlots = Math.Clamp(r.OrbSlots + delta, 0, 10);
        if (r.Orbs.Count > r.OrbSlots) r.Orbs.RemoveRange(r.OrbSlots, r.Orbs.Count - r.OrbSlots);
    }

    private void OrbPassive(OrbState orb, EnemyState? directTarget = null)
    {
        var b = State.Battle!; var r = Resources;
        void HitRandom(int amount)
        {
            var living = Living();
            if (living.Count > 0) HurtEnemy(directTarget is { Hp: > 0 } ? directTarget : living[Next(living.Count)], amount);
        }
        switch (orb.Kind)
        {
            case OrbKind.Lightning: HitRandom(Math.Max(0, 3 + r.Focus + (HasRelic("infused_core") ? 1 : 0))); break;
            case OrbKind.Frost: b.Block += Math.Max(0, 2 + r.Focus); break;
            case OrbKind.Dark: orb.Charge += Math.Max(0, 6 + r.Focus); break;
            case OrbKind.Plasma: b.Energy++; break;
            case OrbKind.Glass:
                int value = Math.Max(0, orb.Charge + r.Focus);
                foreach (var enemy in Living()) HurtEnemy(enemy, value);
                if (value > 0) orb.Charge = Math.Max(0, orb.Charge - 1);
                break;
        }
    }

    private void EvokeOrb(int index, int repeats = 1)
    {
        var b = State.Battle!; var r = Resources;
        if (index < 0 || index >= r.Orbs.Count || repeats <= 0) return;
        OrbState orb = r.Orbs[index];
        for (int i = 0; i < repeats; i++)
        {
            if (i == repeats - 1) r.Orbs.Remove(orb);
            var living = Living();
            switch (orb.Kind)
            {
                case OrbKind.Lightning:
                    if (living.Count > 0)
                    {
                        var target = living[Next(living.Count)];
                        HurtEnemy(target, Math.Max(0, 8 + r.Focus + (HasRelic("infused_core") ? 1 : 0)));
                        if (target.Hp > 0 && Power("thunder") > 0) HurtEnemy(target, Power("thunder"));
                    }
                    break;
                case OrbKind.Frost: b.Block += Math.Max(0, 5 + r.Focus); break;
                case OrbKind.Dark:
                    if (living.Count > 0) HurtEnemy(living.OrderBy(e => e.Hp).First(), orb.Charge);
                    break;
                case OrbKind.Plasma: b.Energy += 2; break;
                case OrbKind.Glass:
                    foreach (var enemy in living) HurtEnemy(enemy, Math.Max(0, orb.Charge + r.Focus) * 2);
                    break;
            }
        }
    }

    private List<CardInstance> ChoicePile(CardChoice choice) => choice.Zone switch
    {
        CardChoiceZone.Draw => State.Battle!.DrawPile,
        CardChoiceZone.Discard => State.Battle!.Discard,
        CardChoiceZone.Exhaust => State.Battle!.Exhaust,
        CardChoiceZone.Offered => choice.Offered,
        _ => State.Battle!.Hand
    };

    private void SelectCards(CardInstance source, CardChoiceZone zone, CardChoiceAction action, int count,
        bool optional = false, string continuation = "", Func<CardInstance, bool>? filter = null, int sample = int.MaxValue)
    {
        var b = State.Battle!;
        var choice = new CardChoice { SourceId = source.Id, Upgraded = source.Upgraded, Zone = zone, Action = action, Continuation = continuation };
        var pile = ChoicePile(choice);
        choice.AllowedIndices = Enumerable.Range(0, pile.Count).Where(i => filter is null || filter(pile[i])).ToList();
        if (sample < choice.AllowedIndices.Count) { Shuffle(choice.AllowedIndices); choice.AllowedIndices = choice.AllowedIndices.Take(sample).ToList(); }
        choice.Maximum = Math.Min(count, choice.AllowedIndices.Count);
        choice.Minimum = optional ? 0 : choice.Maximum;
        if (choice.Maximum > 0) PublishChoice(choice);
        else AfterCardChoice(choice, []);
    }

    private ActionResult ChooseCardsCore(IReadOnlyList<int> indices, bool synchronous = false)
    {
        if (State.Screen != GameScreen.Combat || State.Battle is not { Choice: { } choice } b)
            return ActionResult.Fail("There is no card choice to finish.");
        if (indices is null || indices.Count < choice.Minimum || indices.Count > choice.Maximum || indices.Distinct().Count() != indices.Count ||
            indices.Any(i => !choice.AllowedIndices.Contains(i))) return ActionResult.Fail("Choose the required number of highlighted cards.");
        var pile = ChoicePile(choice);
        if (indices.Any(i => i < 0 || i >= pile.Count)) return ActionResult.Fail("That card choice is no longer available.");
        var selected = indices.Select(i => pile[i]).ToArray();
        b.Choice = null;
        foreach (CardInstance card in selected)
        {
            switch (choice.Action)
            {
                case CardChoiceAction.Discard: break; // Batch hooks and Sly run after all chosen cards move.
                case CardChoiceAction.Exhaust: pile.Remove(card); b.Exhaust.Add(card); break;
                case CardChoiceAction.ReturnToHand: pile.Remove(card); if (b.Hand.Count < 10) b.Hand.Add(card); else b.Discard.Add(card); break;
                case CardChoiceAction.PutOnTop: pile.Remove(card); b.DrawPile.Add(card); break;
                case CardChoiceAction.Upgrade: card.Upgraded = true; break;
                case CardChoiceAction.Duplicate: if (b.Hand.Count < 10) b.Hand.Add(card.Copy()); break;
                case CardChoiceAction.Retain:
                    if (choice.Continuation == "permanent") card.ExtraKeywords |= CardKeyword.Retain; else card.TurnKeywords |= CardKeyword.Retain;
                    break;
                case CardChoiceAction.GiveEthereal: card.ExtraKeywords |= CardKeyword.Ethereal; break;
                case CardChoiceAction.Transfigure:
                    if (Catalog.GetCard(card.Id).Cost >= 0) card.CombatCost = (card.CombatCost ?? Catalog.PrintedCost(card)) + 1;
                    card.BonusReplays++; break;
                case CardChoiceAction.GiveSly: card.TurnKeywords |= CardKeyword.Sly; break;
                case CardChoiceAction.Transform:
                    int position = pile.IndexOf(card);
                    string nextId = choice.Continuation;
                    if (nextId == "random")
                    {
                        var pool = Catalog.RewardCards(Character.Id).Where(c => c.Id != card.Id).ToArray();
                        nextId = pool[Next(pool.Length)].Id;
                    }
                    pile[position] = new(nextId, choice.SourceId == "seance" ? false : choice.Upgraded || card.Upgraded); break;
                case CardChoiceAction.AutoPlay:
                    int repeats = choice.Continuation == "triple" ? 3 : 1;
                    for (int i = 0; i < repeats; i++) Resources.DeferredPlays.Add(new() { Card = card, ParentDepth = Resources.InFlight.Count });
                    break;
                case CardChoiceAction.Nightmare:
                    for (int i = 0; i < 3; i++) Resources.CardsNextTurn.Add(card.Copy());
                    break;
            }
        }
        if (choice.Zone == CardChoiceZone.Offered) foreach (var card in selected) GeneratedCard(card);
        if (choice.Action == CardChoiceAction.Discard) ActiveDiscard(selected, flushDeferred: false);
        AfterCardChoice(choice, selected);
        if (synchronous) ResolveDeferredPlays(Resources.InFlight.Count);
        else
        {
            CompletePendingPlays();
            if (Resources.InFlight.Count == 0) ResolveDeferredPlays();
            if (!CheckBattleEnd()) RefreshIntents();
        }
        return Done();
    }

    private void AfterCardChoice(CardChoice choice, IReadOnlyList<CardInstance> selected)
    {
    }

    private void GenerateCards(string id, int count, bool upgraded = false, bool inky = false)
    {
        var b = State.Battle!;
        for (int i = 0; i < count; i++)
        {
            var card = new CardInstance(id, upgraded) { Inky = inky };
            if (id == "shiv" && Power("phantom_blades") > 0) card.ExtraKeywords |= CardKeyword.Retain;
            if (b.Hand.Count < 10) b.Hand.Add(card); else b.Discard.Add(card);
            GeneratedCard(card);
        }
    }

    private void ActiveDiscard(IEnumerable<CardInstance> cards, int draw = 0, bool flushDeferred = true)
    {
        var b = State.Battle!; var r = Resources;
        foreach (var card in cards.ToArray())
        {
            if (!b.Hand.Remove(card)) continue;
            b.Discard.Add(card); r.CardsDiscarded++; r.CardsDiscardedThisTurn++;
            if (HasRelic("tough_bandages")) b.Block += 3;
            if (HasRelic("tingsha")) RandomUnpoweredDamage(3);
            if (Catalog.Keywords(card).HasFlag(CardKeyword.Sly)) r.DeferredPlays.Add(new() { Card = card, ParentDepth = r.InFlight.Count });
        }
        if (draw > 0) Draw(draw);
        if (flushDeferred) ResolveDeferredPlays();
    }

    private void RandomUnpoweredDamage(int amount)
    {
        var living = Living();
        if (living.Count > 0) HurtEnemy(living[Next(living.Count)], amount);
    }

    private void GeneratedCard(CardInstance card)
    {
        var b = State.Battle!; var r = Resources;
        r.GeneratedCards++;
        if (IsStatus(card))
        {
            foreach (var rocket in AllCombatCards().Where(c => c.Id == "rocket_punch")) rocket.UntilPlayedCostDelta--;
            if (Power("smokestack") > 0) foreach (var enemy in Living()) HurtEnemy(enemy, Power("smokestack"));
            for (int j = 0; j < Power("trash_to_treasure"); j++) ChannelOrb((OrbKind)Next(5));
        }
        if (Power("arsenal") > 0) b.Strength += Power("arsenal");
        if (Power("pillar_of_creation") > 0) b.Block += Power("pillar_of_creation");
        if (HasRelic("regalite") && !r.RegaliteTriggered) { b.Block += 4; r.RegaliteTriggered = true; }
    }

    private void ResolveDeferredPlays(int minimumDepth = 0)
    {
        var b = State.Battle!; var r = Resources;
        int resolved = 0;
        while (b.Choice is null && r.DeferredPlays.FindIndex(p => p.ParentDepth >= minimumDepth) >= 0 && State.Screen == GameScreen.Combat && Living().Count > 0)
        {
            if (++resolved > 1000) throw new InvalidOperationException("Card auto-play chain exceeded its bounded resolution limit.");
            int at = r.DeferredPlays.FindIndex(p => p.ParentDepth >= minimumDepth);
            var card = r.DeferredPlays[at].Card; r.DeferredPlays.RemoveAt(at);
            b.Hand.Remove(card); b.Discard.Remove(card); b.DrawPile.Remove(card); b.Exhaust.Remove(card);
            if (Catalog.Keywords(card).HasFlag(CardKeyword.Unplayable) || Catalog.Keywords(card).HasFlag(CardKeyword.MultiplayerOnly))
            {
                if (Catalog.GetCard(card.Id).Kind != CardKind.Power)
                { if (Catalog.Keywords(card).HasFlag(CardKeyword.Exhaust)) b.Exhaust.Add(card); else b.Discard.Add(card); }
                continue;
            }
            var living = Living();
            EnemyState? target = GetCardTarget(card) == CardTarget.Enemy ? living[Next(living.Count)] : null;
            ResolvePlayedCard(card, target, 0);
        }
    }

    private void QueueAutoPlay(CardInstance card)
    {
        Resources.DeferredPlays.Add(new() { Card = card, ParentDepth = Resources.InFlight.Count });
        ResolveDeferredPlays(Resources.InFlight.Count);
    }

    private void ShuffleDrawPile()
    {
        Shuffle(State.Battle!.DrawPile);
        if (Power("stratagem") > 0) SelectCards(new("colorless_stratagem"), CardChoiceZone.Draw, CardChoiceAction.ReturnToHand, Power("stratagem"));
    }
}
