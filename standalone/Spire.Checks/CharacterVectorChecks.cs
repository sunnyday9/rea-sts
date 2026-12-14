using System.Text.Json;
using System.Text.RegularExpressions;
using Spire.Core;

// Source-derived expectations are independent of the engine. Unhandled
// expectations are reported as uncovered, never counted as verified behavior.
internal static class CharacterVectorChecks
{
    internal static int Run(string[] args)
    {
        int inputAt = Array.IndexOf(args, "--character-vectors"), outputAt = Array.IndexOf(args, "--report");
        if (inputAt < 0 || inputAt + 1 >= args.Length || outputAt < 0 || outputAt + 1 >= args.Length) return 2;
        using var document = JsonDocument.Parse(File.ReadAllText(args[inputAt + 1]));
        var results = new List<object>(); int passed = 0, failed = 0, partial = 0;
        foreach (var vector in document.RootElement.EnumerateArray())
        {
            string name = Text(vector, "scenario", Text(vector, "caseId", Text(vector, "id")));
            var assertions = new List<string>(); var uncovered = new List<string>(); var errors = new List<string>();
            try
            {
                var setup = vector.GetProperty("setup"); var r = setup.GetProperty("resources"); var expected = vector.GetProperty("expected");
                string action = Text(vector, "action", "PlayCard");
                if (action is not ("PlayCard" or "SaveReloadThenPlayCard")) throw new NotSupportedException("Action needs a dedicated vector adapter: " + action);
                if (Bool(setup, "phaseOnly") && action != "SaveReloadThenPlayCard") throw new NotSupportedException("Isolated phase vector needs a phase adapter.");
                if (Text(r, "operation", "ManualPlay") != "ManualPlay") throw new NotSupportedException("Phase-specific vector needs a phase adapter.");
                string id = Text(vector, "id"); bool upgraded = Bool(vector, "upgraded");
                if (!Catalog.Cards.ContainsKey(id)) throw new NotSupportedException("Card is not implemented: " + id);
                var hand = Cards(setup, "handIds"); int selected = Number(r, "selectedHandIndex");
                if (selected < hand.Count) hand[selected].Upgraded = upgraded;
                if (r.TryGetProperty("handUpgradeFlags", out var upgradeFlags))
                    for (int i = 0; i < hand.Count && i < upgradeFlags.GetArrayLength(); i++) hand[i].Upgraded = upgradeFlags[i].GetBoolean();
                CardInstance playedCard = hand[selected];
                bool geneticState = id == "genetic_algorithm" && setup.TryGetProperty("cardState", out _);
                if (geneticState)
                {
                    var cardState = setup.GetProperty("cardState");
                    playedCard.PersistentBonus = Number(cardState, "IncreasedBlock");
                    if (Bool(cardState, "hasDeckVersion")) playedCard.DeckIndex = selected;
                    foreach (var property in cardState.EnumerateObject())
                        if (property.Name is not ("IncreasedBlock" or "CurrentBlock" or "hasDeckVersion")) uncovered.Add("setup:cardState:" + property.Name);
                    if (cardState.TryGetProperty("CurrentBlock", out var currentBlock) && currentBlock.GetInt32() != 1 + playedCard.PersistentBonus)
                        throw new InvalidOperationException("Genetic Algorithm fixture has inconsistent stored Block.");
                }
                var b = new BattleState { Energy = Number(setup, "energy", 8), Hand = hand,
                    DrawPile = Cards(setup, "drawIds").AsEnumerable().Reverse().ToList(), Discard = Cards(setup, "discardIds"), Exhaust = Cards(setup, "exhaustIds"),
                    Block = Number(r, "playerBlock", Number(setup, "playerBlock")), Strength = Number(r, "strength", Number(setup, "strength")), Dexterity = Number(r, "dexterity", Number(setup, "dexterity")),
                    Character = new CharacterCombatState { OrbSlots = Catalog.GetCard(id).CharacterId == "defect" ? 3 : 0,
                        AttacksThisTurn = Number(r, "attacksFinishedThisTurn"), SkillsThisTurn = Number(r, "skillsFinishedThisTurn"),
                        CardsDiscardedThisTurn = Number(r, "activeDiscardsThisTurn"), CardsDrawn = Number(r, "cardsDrawnThisCombat") },
                    Enemies = [new() { Id = "vector", Hp = Number(setup, "enemyHp", 1000), MaxHp = Number(setup, "enemyHp", 1000),
                        Block = Number(setup, "enemyBlock"), Poison = Number(setup, "enemyPoison"), Strength = Number(r, "enemyStrength"), IntentDamage = 0 }] };
                if (setup.TryGetProperty("powers", out var powers)) foreach (var power in powers.EnumerateObject()) SetPower(b!, power.Name, power.Value.GetInt32());
                b.Character!.Focus = Number(r, "focus"); b.Character.OrbSlots = Number(r, "orbSlots", b.Character.OrbSlots);
                if (r.TryGetProperty("orbs", out var orbs)) foreach (var orb in orbs.EnumerateArray())
                {
                    var kind = Enum.Parse<OrbKind>(Text(orb, "kind"));
                    b.Character.Orbs.Add(new() { Kind = kind, Charge = Number(orb, "charge", kind == OrbKind.Dark ? 6 : kind == OrbKind.Glass ? 4 : 0) });
                }
                if (setup.TryGetProperty("history", out var history))
                {
                    b.Character.EnergySpentThisTurn = Number(history, "ownEnergySpentThisTurn");
                    b.Character.LightningChannels = Number(history, "ownLightningChannelsThisCombat");
                    int finished = Number(history, "ownCardsFinishedThisTurn");
                    b.Character.PowersThisTurn += Math.Max(0, finished - b.Character.AttacksThisTurn - b.Character.SkillsThisTurn);
                }
                if (r.TryGetProperty("enemyPowers", out var enemyPowers))
                {
                    b.Enemies[0].Powers = [];
                    foreach (var p in enemyPowers.EnumerateObject()) b.Enemies[0].Powers![PowerKey(p.Name)] = p.Value.GetInt32();
                }
                b.Character.Stars = Number(r, "stars");
                b.Character.OstyHp = Number(r, "ostyHp"); b.Character.OstyMaxHp = Number(r, "ostyMaxHp", b.Character.OstyHp);
                b.Character.OstyStrength = Number(r, "ostyStrength");
                b.Character.PlayerDoom = Number(r, "playerDoom"); b.Enemies[0].Doom = Number(r, "enemyDoom", Number(setup, "enemyDoom"));
                if (r.TryGetProperty("otherEnemies", out var otherEnemies))
                    foreach (var enemy in otherEnemies.EnumerateArray()) b.Enemies.Add(new() { Id = "extra", Hp = Number(enemy, "hp", 1000), MaxHp = Number(enemy, "hp", 1000), Block = Number(enemy, "block"), Poison = Number(enemy, "poison") });
                while (b.Enemies.Count < Number(setup, "enemyCount", 1)) b.Enemies.Add(new() { Id = "extra", Hp = Number(setup, "enemyHp", 1000), MaxHp = Number(setup, "enemyHp", 1000) });
                foreach (string key in new[] { "cardState", "playedCardCurrentCost", "enemies", "enemyIntent", "enemyPowers" })
                    if (setup.TryGetProperty(key, out _) && !(key == "cardState" && geneticState)) uncovered.Add("setup:" + key);
                if (r.TryGetProperty("enemyPowerAppliers", out _)) uncovered.Add("setup:enemyPowerAppliers");
                var owner = Text(setup, "characterId", Characters.All.ContainsKey(Catalog.GetCard(id).CharacterId) ? Catalog.GetCard(id).CharacterId : "regent");
                var state = new GameState { CharacterId = owner, Seed = 777, RngState = 777, Screen = GameScreen.Combat,
                    Hp = Number(r, "playerHp", Number(setup, "playerHp", 80)), MaxHp = Number(r, "playerMaxHp", Number(setup, "playerMaxHp", 80)), Deck = hand.Select(c => c.Copy()).ToList(), Battle = b,
                    Relics = r.TryGetProperty("relicIds", out _) ? Strings(r, "relicIds") : Strings(setup, "relicIds") };
                var game = new GameSession(state);
                if (action == "SaveReloadThenPlayCard")
                {
                    string checkpoint = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[outputAt + 1]))!, "vector-checkpoint-" + Guid.NewGuid().ToString("N") + ".json");
                    Directory.CreateDirectory(Path.GetDirectoryName(checkpoint)!);
                    try { game.Save(checkpoint); game = GameSession.Load(checkpoint); }
                    finally { if (File.Exists(checkpoint)) File.Delete(checkpoint); }
                    state = game.State; b = state.Battle!; hand = b.Hand; playedCard = hand[selected];
                }
                string before = JsonSerializer.Serialize(state); int energyBefore = b.Energy, enemyBefore = b.Enemies[0].Hp;
                var originals = AllCards(b).Select(c => c.Copy()).ToArray();
                int hpBefore = state.Hp; int[] enemiesBefore = b.Enemies.Select(e => e.Hp).ToArray();
                string handBefore = JsonSerializer.Serialize(b.Hand), drawBefore = JsonSerializer.Serialize(b.DrawPile), discardBefore = JsonSerializer.Serialize(b.Discard), exhaustBefore = JsonSerializer.Serialize(b.Exhaust);
                int effectiveCost = game.GetCardCost(playedCard);
                var observedChoices = new List<CardChoice>();
                bool explicitPlays = vector.TryGetProperty("steps", out var explicitSteps) && explicitSteps.EnumerateArray().Any(s => Text(s, "operation") == "Play");
                var result = explicitPlays ? ActionResult.Ok() : game.PlayCard(selected, Number(r, "selectedEnemyIndex"));
                b = game.State.Battle ?? b;
                if (b.Choice is { } initialChoice) observedChoices.Add(initialChoice);
                if (setup.TryGetProperty("choiceIds", out _) && b.Choice is { } preparedChoice)
                {
                    var pile = preparedChoice.Zone == CardChoiceZone.Discard ? b.Discard : b.Hand;
                    var picks = new List<int>();
                    foreach (string chooseId in Strings(setup, "choiceIds")) picks.Add(preparedChoice.AllowedIndices.First(i => !picks.Contains(i) && pile[i].Id == chooseId));
                    var chosen = game.ChooseCards(picks);
                    if (!chosen.Success) throw new InvalidOperationException(chosen.Message);
                    b = game.State.Battle ?? b;
                    if (b.Choice is { } followingChoice) observedChoices.Add(followingChoice);
                }
                if (vector.TryGetProperty("steps", out var steps))
                foreach (var step in steps.EnumerateArray())
                {
                    if (Text(step, "operation") == "Play") { result = game.PlayCard(Number(step, "handIndex"), Number(step, "enemyIndex")); b = game.State.Battle ?? b; continue; }
                    if (Text(step, "operation") != "ResolveChoice") { uncovered.Add("step:" + Text(step, "operation")); continue; }
                    if (b.Choice is not { } choice) throw new InvalidOperationException("Expected a card choice.");
                    List<CardInstance> pile = choice.Zone switch { CardChoiceZone.Draw => b.DrawPile, CardChoiceZone.Discard => b.Discard, CardChoiceZone.Exhaust => b.Exhaust, CardChoiceZone.Offered => choice.Offered, _ => b.Hand };
                    var picks = new List<int>();
                    foreach (string pickId in Strings(step, "chooseIds"))
                    {
                        int index = choice.AllowedIndices.FirstOrDefault(i => !picks.Contains(i) && pile[i].Id == pickId, -1);
                        if (index < 0) throw new InvalidOperationException("Choice candidate missing: " + pickId);
                        picks.Add(index);
                    }
                    ActionResult choiceResult = game.ChooseCards(picks);
                    if (!choiceResult.Success) throw new InvalidOperationException(choiceResult.Message);
                    b = game.State.Battle ?? b;
                    if (b.Choice is { } followingChoice) observedChoices.Add(followingChoice);
                }
                void Assert(string field, object? wanted, object? actual)
                {
                    assertions.Add(field);
                    if (!Equals(wanted, actual)) errors.Add($"{field}: expected {wanted}, actual {actual}");
                }
                foreach (var e in expected.EnumerateObject())
                {
                    string field = e.Name; JsonElement value = e.Value;
                    switch (field)
                    {
                        case "success": Assert(field, value.GetBoolean(), result.Success); break;
                        case "enemyHpDelta": Assert(field, value.GetInt32(), b.Enemies[0].Hp - enemyBefore); break;
                        case "energyDelta": Assert(field, value.GetInt32(), b.Energy - energyBefore); break;
                        case "playerBlock": Assert(field, value.GetInt32(), b.Block); break;
                        case "playerDexterity": Assert(field, value.GetInt32(), b.Dexterity); break;
                        case "playerStrength": Assert(field, value.GetInt32(), b.Strength); break;
                        case "cardState": case "deckVersionState":
                            if (!geneticState) { uncovered.Add(field); break; }
                            CardInstance? stored = field == "cardState" ? AllCards(b).FirstOrDefault(c => c.Id == id) :
                                playedCard.DeckIndex is int deckIndex ? game.State.Deck[deckIndex] : null;
                            Assert(field + ":exists", true, stored is not null);
                            if (stored is null) break;
                            foreach (var property in value.EnumerateObject())
                                if (property.Name == "IncreasedBlock") Assert(field + ":IncreasedBlock", property.Value.GetInt32(), stored.PersistentBonus);
                                else if (property.Name == "CurrentBlock") Assert(field + ":CurrentBlock", property.Value.GetInt32(), 1 + stored.PersistentBonus);
                                else uncovered.Add(field + ":" + property.Name);
                            break;
                        case "forgedBladeDamage": Assert(field, value.GetInt32(), 10 + AllCards(b).First(c => c.Id == "sovereign_blade").PersistentBonus); break;
                        case "potionCount": Assert(field, value.GetInt32(), game.State.Potions.Count); break;
                        case "timedBombs": Assert(field, string.Join(',', value.EnumerateArray().Select(v => Number(v, "damage") + ":" + Number(v, "turnsLeft"))), string.Join(',', b.Character!.Bombs.Select(v => v.Damage + ":" + v.TurnsLeft))); break;
                        case "hiddenGemReplayBonus":
                            foreach (var bonus in value.EnumerateObject()) Assert(field + ":" + bonus.Name, bonus.Value.GetInt32(), AllCards(b).Single(c => c.Id == bonus.Name).BonusReplays); break;
                        case "drawTopId": Assert(field, value.GetString(), b.DrawPile.LastOrDefault()?.Id); break;
                        case "playerHpDelta": Assert(field, value.GetInt32(), game.State.Hp - hpBefore); break;
                        case "stars": Assert(field, value.GetInt32(), b.Character!.Stars); break;
                        case "ostyHp": Assert(field, value.GetInt32(), b.Character!.OstyHp); break;
                        case "ostyMaxHp": Assert(field, value.GetInt32(), b.Character!.OstyMaxHp); break;
                        case "enemyDoom": Assert(field, value.GetInt32(), b.Enemies[0].Doom); break;
                        case "energy": Assert(field, value.GetInt32(), b.Energy); break;
                        case "handCount": Assert(field, value.GetInt32(), b.Hand.Count); break;
                        case "drawPileCount": Assert(field, value.GetInt32(), b.DrawPile.Count); break;
                        case "exhaustCount": Assert(field, value.GetInt32(), b.Exhaust.Count); break;
                        case "orbCount": Assert(field, value.GetInt32(), b.Character!.Orbs.Count); break;
                        case "orbCharges":
                            if (value.ValueKind == JsonValueKind.Null) break;
                            if (value.ValueKind == JsonValueKind.Number) { Assert(field, true, b.Character!.Orbs.All(o => o.Charge == value.GetInt32())); break; }
                            Assert(field, string.Join(',', value.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Null ? "null" : v.GetInt32().ToString())), string.Join(',', b.Character!.Orbs.Select(o => o.Kind is OrbKind.Dark or OrbKind.Glass ? o.Charge.ToString() : "null"))); break;
                        case "handUnchanged": Assert(field, value.GetBoolean(), JsonSerializer.Serialize(b.Hand) == handBefore); break;
                        case "drawUnchanged": Assert(field, value.GetBoolean(), JsonSerializer.Serialize(b.DrawPile) == drawBefore); break;
                        case "discardUnchanged": Assert(field, value.GetBoolean(), JsonSerializer.Serialize(b.Discard) == discardBefore); break;
                        case "exhaustUnchanged": Assert(field, value.GetBoolean(), JsonSerializer.Serialize(b.Exhaust) == exhaustBefore); break;
                        case "handAfterIds": Assert(field, string.Join(',', StringValues(value)), string.Join(',', b.Hand.Select(c => c.Id))); break;
                        case "noChoiceOpened": Assert(field, value.GetBoolean(), observedChoices.Count == 0); break;
                        case "effectiveCost": case "playedOriginalCost": Assert(field, value.GetInt32(), effectiveCost); break;
                        case "capturedX": Assert(field, value.GetInt32(), energyBefore); break;
                        case "hits": case "attackHits": Assert(field, value.GetInt32(), b.Character!.HitsToEnemyThisTurn.Values.Sum()); break;
                        case "enemyHpDeltaByIndex": Assert(field, string.Join(',', value.EnumerateArray().Select(v => v.GetInt32())), string.Join(',', b.Enemies.Select((enemy, i) => enemy.Hp - enemiesBefore[i]))); break;
                        case "poisonByIndex": Assert(field, string.Join(',', value.EnumerateArray().Select(v => v.GetInt32())), string.Join(',', b.Enemies.Select(e => e.Poison))); break;
                        case "weakByIndex": Assert(field, string.Join(',', value.EnumerateArray().Select(v => v.GetInt32())), string.Join(',', b.Enemies.Select(e => e.Weak))); break;
                        case "returnedToHand": case "keptDrawnIds":
                            foreach (string cardId in StringValues(value)) Assert(field + ":" + cardId, true, b.Hand.Any(c => c.Id == cardId)); break;
                        case "discardedIds": uncovered.Add("discard-event-history"); break;
                        case "leftInDiscard": case "discardedDrawnIds":
                            foreach (string cardId in StringValues(value)) Assert(field + ":" + cardId, true, b.Discard.Any(c => c.Id == cardId)); break;
                        case "newlyExhaustedIds": case "existingExhaustPreserved": case "exhaustAfterIds":
                            foreach (string cardId in StringValues(value)) Assert(field + ":" + cardId, true, b.Exhaust.Any(c => c.Id == cardId)); break;
                        case "cardCostForCombat":
                            if (value.ValueKind == JsonValueKind.Number) { Assert(field, value.GetInt32(), game.GetCardCost(playedCard)); break; }
                            foreach (var cost in value.EnumerateObject()) Assert(field + ":" + cost.Name, cost.Value.GetInt32(), AllCards(b).First(c => c.Id == cost.Name).CombatCost ?? Catalog.PrintedCost(AllCards(b).First(c => c.Id == cost.Name))); break;
                        case "enemyPowerValues": case "enemyPowers":
                            foreach (var power in value.EnumerateObject()) Assert(field + ":" + power.Name, power.Value.GetInt32(), EnemyPowerValue(b.Enemies[0], power.Name)); break;
                        case "focus": Assert(field, value.GetInt32(), b.Character!.Focus); break;
                        case "orbSlots": Assert(field, value.GetInt32(), b.Character!.OrbSlots); break;
                        case "orbKinds": Assert(field, string.Join(',', StringValues(value)), string.Join(',', b.Character!.Orbs.Select(o => o.Kind.ToString()))); break;
                        case "enemyBlock": Assert(field, value.GetInt32(), b.Enemies[0].Block); break;
                        case "enemyPoison": Assert(field, value.GetInt32(), b.Enemies[0].Poison); break;
                        case "enemyWeak": Assert(field, value.GetInt32(), b.Enemies[0].Weak); break;
                        case "enemyVulnerable": Assert(field, value.GetInt32(), b.Enemies[0].Vulnerable); break;
                        case "enemyStrength": Assert(field, value.GetInt32(), b.Enemies[0].Strength); break;
                        case "drawn": Assert(field, value.GetInt32(), b.Character!.CardsDrawn - Number(r, "cardsDrawnThisCombat")); break;
                        case "activelyDiscarded": Assert(field, value.GetInt32(), b.Character!.CardsDiscardedThisTurn - Number(r, "activeDiscardsThisTurn")); break;
                        case "powerValues":
                            foreach (var p in value.EnumerateObject()) Assert(field + ":" + p.Name, p.Value.GetInt32(), PowerValue(b, p.Name));
                            break;
                        case "keywords":
                            foreach (var keyword in value.EnumerateArray()) Assert(field + ":" + keyword.GetString(), true, Catalog.Keywords(playedCard).HasFlag(Enum.Parse<CardKeyword>(keyword.GetString()!)));
                            break;
                        case "keywordSet":
                            if (value.ValueKind != JsonValueKind.Null)
                                foreach (string keyword in StringValues(value)) Assert(field + ":" + keyword, true, Catalog.Keywords(playedCard).HasFlag(Enum.Parse<CardKeyword>(keyword)));
                            break;
                        case "createdCards":
                            if (value.ValueKind == JsonValueKind.Null) break;
                            foreach (var generated in value.EnumerateArray())
                            {
                                string generatedId = Text(generated, "id");
                                bool Matches(CardInstance c) =>
                                    (generatedId.Length == 0 || c.Id == generatedId) && c.Upgraded == Bool(generated, "upgraded") &&
                                    (!generated.TryGetProperty("kind", out _) || Catalog.GetCard(c.Id).Kind.ToString() == Text(generated, "kind")) &&
                                    (!generated.TryGetProperty("characterId", out _) || Catalog.GetCard(c.Id).CharacterId == Text(generated, "characterId"));
                                Assert(field + ":" + generatedId, Number(generated, "count"), Math.Max(0, AllCards(b).Count(Matches) - originals.Count(Matches)));
                            }
                            break;
                        case "extraCardRewards": Assert(field, value.GetInt32(), b.Character!.ExtraCardRewards); break;
                        case "resultPile": case "playedCardDestination":
                            bool IsPlayed(CardInstance c) => c.Id == id && c.Upgraded == upgraded;
                            string destination = b.Exhaust.Any(IsPlayed) ? "Exhaust" : b.Discard.Any(IsPlayed) ? "Discard" : b.Hand.Any(IsPlayed) ? "Hand" : b.DrawPile.Any(IsPlayed) ? "Draw" : "None";
                            Assert(field, value.GetString(), destination); break;
                        case "restriction":
                            if (!result.Success) Assert("invalid-play-preserves-state", before, JsonSerializer.Serialize(game.State));
                            else uncovered.Add(field);
                            break;
                        case "choice":
                            if (value.ValueKind == JsonValueKind.Null) Assert(field, true, b.Choice is null);
                            else
                            {
                                CardChoice? observed = observedChoices.FirstOrDefault();
                                Assert("choice-opened", true, observed is not null);
                                if (observed is null) break;
                                foreach (var property in value.EnumerateObject())
                                {
                                    switch (property.Name)
                                    {
                                        case "zone": case "pile": Assert("choice-zone", property.Value.GetString(), observed.Zone.ToString()); break;
                                        case "minimum": Assert("choice-minimum", property.Value.GetInt32(), observed.Minimum); break;
                                        case "maximum": case "count": Assert("choice-maximum", property.Value.GetInt32(), observed.Maximum); break;
                                        case "purpose": Assert("choice-action", property.Value.GetString() switch { "GrantTemporarySly" => "GiveSly", "CloneNextTurn" => "Nightmare", var purpose => purpose }, observed.Action.ToString()); break;
                                        default: uncovered.Add("choice:" + property.Name); break;
                                    }
                                }
                            }
                            break;
                        default: uncovered.Add(field); break;
                    }
                }
            }
            catch (NotSupportedException error) { uncovered.Add(error.Message); }
            catch (Exception error) { errors.Add(error.Message); }
            string outcome = errors.Count > 0 ? "failed" : uncovered.Count > 0 ? "partial" : "passed";
            if (outcome == "failed") failed++; else if (outcome == "partial") partial++; else passed++;
            results.Add(new { Name = name, Outcome = outcome, VerifiedAssertions = assertions.Count - errors.Count, Uncovered = uncovered.Distinct().ToArray(), Errors = errors });
            if (errors.Count > 0) Console.WriteLine("FAIL " + name + ": " + string.Join("; ", errors.Take(3)));
        }
        string output = Path.GetFullPath(args[outputAt + 1]); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, JsonSerializer.Serialize(new { Complete = failed == 0 && partial == 0, Passed = passed, Failed = failed, Partial = partial,
            Source = Path.GetFullPath(args[inputAt + 1]), Scope = "Each verified assertion is reported. Unhandled phases/expectations remain partial rather than silently passing.", Results = results }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"CHARACTER_VECTORS passed={passed} failed={failed} partial={partial}");
        return failed > 0 ? 1 : partial > 0 ? 3 : 0;
    }

    private static List<CardInstance> Cards(JsonElement e, string key) => Strings(e, key).Select(id => new CardInstance(id)).ToList();
    private static List<string> Strings(JsonElement e, string key) => e.TryGetProperty(key, out var p)
        ? StringValues(p) : [];
    private static List<string> StringValues(JsonElement p) => p.ValueKind == JsonValueKind.Null ? [] :
        p.ValueKind == JsonValueKind.String ? [p.GetString()!] : p.EnumerateArray().Select(v => v.GetString()!).ToList();
    private static string Text(JsonElement e, string key, string fallback = "") => e.TryGetProperty(key, out var p) ? p.GetString() ?? fallback : fallback;
    private static int Number(JsonElement e, string key, int fallback = 0) => e.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out int value) ? value : fallback;
    private static bool Bool(JsonElement e, string key) => e.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.True;
    private static IEnumerable<CardInstance> AllCards(BattleState b) => b.Hand.Concat(b.DrawPile).Concat(b.Discard).Concat(b.Exhaust).Concat(b.Character?.InFlight.Select(p => p.Card) ?? []);
    private static string PowerKey(string name) => name switch
    {
        "AnticipatePower" => "temporary_dexterity", "DrawCardsNextTurnPower" => "draw_next_turn", "ShadowStepPower" => "double_damage_next_turn",
        "PiercingWailPower" => "restore_strength", "StarNextTurnPower" => "stars_next_turn", "RetainHandPower" => "retain_hand_once",
        "ForbiddenGrimoirePower" => "removal_rewards", "FriendshipPower" => "max_energy", "VeilpiercerPower" => "free_ethereal",
        "NoBlockPower" => "no_card_block", "BlockNextTurnPower" => "block_next_turn",
        "FocusedStrikePower" or "HotfixPower" or "SynchronizePower" or "HyperbeamFocusDownPower" => "temporary_focus",
        _ => Regex.Replace(name.EndsWith("Power") ? name[..^5] : name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant()
    };
    private static void SetPower(BattleState b, string name, int value)
    {
        if (name == "DexterityPower") b.Dexterity = value;
        else if (name == "StrengthPower") b.Strength = value;
        else b.Powers[PowerKey(name)] = value;
    }
    private static int PowerValue(BattleState b, string name) => name switch
    {
        "DexterityPower" => b.Dexterity, "StrengthPower" => b.Strength,
        "HyperbeamFocusDownPower" => -b.Powers.GetValueOrDefault("temporary_focus"),
        _ => b.Powers.GetValueOrDefault(PowerKey(name))
    };
    private static int EnemyPowerValue(EnemyState enemy, string name) => name switch
    {
        "VulnerablePower" or "Vulnerable" => enemy.Vulnerable, "WeakPower" or "Weak" => enemy.Weak, "PoisonPower" or "Poison" => enemy.Poison,
        "StrengthPower" => enemy.Strength, "DoomPower" => enemy.Doom,
        _ => enemy.Powers?.GetValueOrDefault(PowerKey(name)) ?? 0
    };
}
