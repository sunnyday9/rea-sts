using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using Spire.Core;

if (args.Length >= 2 && args[0] == "--audit-assemblies")
    return AuditAssemblies(args[1], Argument("--report"));
if (args.Contains("--character-vectors")) return CharacterVectorChecks.Run(args);

var results = new List<CheckResult>();
var simulations = new List<SimulationResult>();
var scratch = Path.Combine(Argument("--scratch-root") ?? Path.Combine(Environment.CurrentDirectory, ".verification"), "core-checks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(scratch);
Run("starter-state-and-content", () =>
{
    var g = GameSession.New(4242);
    Equal(80, g.State.Hp, "starting HP"); Equal(99, g.State.Gold, "starting gold");
    Equal(10, g.State.Deck.Count, "starting deck size");
    Equal(5, g.State.Deck.Count(c => c.Id == "strike"), "starter Strikes");
    Equal(4, g.State.Deck.Count(c => c.Id == "defend"), "starter Defends");
    Equal(1, g.State.Deck.Count(c => c.Id == "bash"), "starter Bash");
    Require(Catalog.Cards.Count >= 30, "expected a substantial independently authored card set");
    Require(Catalog.Relics.Count >= 8, "expected a meaningful relic set");
    foreach (var (id, card) in Catalog.Cards)
    {
        Equal(id, card.Id, "card catalog identity");
        Require(!string.IsNullOrWhiteSpace(Catalog.Describe(new(id))), $"card {id} needs rules text");
    }
});
Run("strike-damage-energy-and-zone-transfer", () =>
{
    var g = Battle(["strike"]);
    Success(g.PlayCard(0, 0));
    Equal(94, Enemy(g).Hp, "Strike deals 6"); Equal(2, g.State.Battle!.Energy, "Strike costs 1");
    Equal(0, g.State.Battle.Hand.Count, "played card leaves hand");
    Equal("strike", g.State.Battle.Discard.Single().Id, "played attack enters discard");
});
Run("defend-stacks-and-enemy-block-absorbs", () =>
{
    var g = Battle(["defend", "defend", "strike"]);
    Success(g.PlayCard(0)); Success(g.PlayCard(0)); Equal(10, g.State.Battle!.Block, "two Defends");
    Enemy(g).Block = 5; Success(g.PlayCard(0, 0));
    Equal(99, Enemy(g).Hp, "enemy block absorbs five of six damage"); Equal(0, Enemy(g).Block, "block depleted");
});
Run("player-block-absorbs-before-hp-and-turn-resets", () =>
{
    var g = Battle(["defend"], draw: ["strike", "strike", "strike", "defend", "bash"]);
    Success(g.PlayCard(0)); Enemy(g).IntentDamage = 12; Success(g.EndTurn());
    Equal(73, g.State.Hp, "5 Block reduces incoming 12 to seven HP"); Equal(0, g.State.Battle!.Block, "block reset next turn");
    Equal(3, g.State.Battle.Energy, "energy restored next turn"); Equal(5, g.State.Battle.Hand.Count, "new five-card hand"); Equal(2, g.State.Battle.Turn, "turn counter advanced");
});
Run("vulnerable-last-turn-damage-matches-displayed-intent", () =>
{
    var g = GameSession.New(4242);
    Success(g.SelectNode(g.State.Nodes.First(n => g.IsNodeAvailable(n) && n.Kind == NodeKind.Combat).Id));
    var b = g.State.Battle!; b.Vulnerable = 1; b.Hand = [new("defend")];
    Success(g.PlayCard(0));
    int forecast = b.Enemies.Where(e => e.Hp > 0 && e.IntentKind == "attack").Sum(e => e.IntentDamage * e.IntentHits);
    Require(forecast > 0, "the actual opening encounter must telegraph an attack");
    int expectedHp = g.State.Hp - Math.Max(0, forecast - b.Block);
    Success(g.EndTurn()); Equal(expectedHp, g.State.Hp, "last-turn Vulnerable forecast must equal enemy-phase damage");
});
Run("bash-vulnerable-and-damage-rounding", () =>
{
    var g = Battle(["bash", "strike"]);
    Success(g.PlayCard(0, 0)); Equal(92, Enemy(g).Hp, "Bash damage"); Equal(2, Enemy(g).Vulnerable, "Bash vulnerability");
    Success(g.PlayCard(0, 0)); Equal(83, Enemy(g).Hp, "Vulnerable Strike deals nine");
    var weak = Battle(["strike"]); weak.State.Battle!.Weak = 1;
    Success(weak.PlayCard(0, 0)); Equal(96, Enemy(weak).Hp, "weak damage floors 4.5 to four");
    var both = Battle(["strike"]); both.State.Battle!.Weak = 1; both.State.Battle.Strength = 2; Enemy(both).Vulnerable = 1;
    Success(both.PlayCard(0, 0)); Equal(91, Enemy(both).Hp, "strength and both status multipliers");
});
Run("failed-actions-do-not-spend-resources", () =>
{
    var g = Battle(["strike"]); var b = g.State.Battle!;
    Require(!g.PlayCard(0, 500).Success, "out-of-range target rejected");
    Require(!g.PlayCard(-1, 0).Success, "out-of-range card rejected");
    Equal(3, b.Energy, "invalid targets preserve energy"); Equal(1, b.Hand.Count, "invalid targets preserve card"); Equal(100, Enemy(g).Hp, "invalid targets preserve HP");
    b.Energy = 0; Require(!g.PlayCard(0, 0).Success, "unaffordable card rejected"); Equal(1, b.Hand.Count, "unaffordable card retained");
});
Run("area-attack-hits-every-living-enemy", () =>
{
    var g = Battle(["cleave"], enemies: 3);
    Success(g.PlayCard(0));
    Require(g.State.Battle!.Enemies.All(e => e.Hp == 92), "Cleave deals eight to all three enemies");
});
Run("x-cost-and-multi-hit-attacks-account-per-hit", () =>
{
    var x = Battle(["whirlwind"], enemies: 3); Success(x.PlayCard(0));
    Equal(0, x.State.Battle!.Energy, "Whirlwind spends all three energy"); Require(x.State.Battle.Enemies.All(e => e.Hp == 85), "three five-damage hits to every enemy");
    var noEnergy = Battle(["whirlwind"]); noEnergy.State.Battle!.Energy = 0;
    Require(!noEnergy.PlayCard(0).Success, "zero-energy Whirlwind rejected"); Equal(1, noEnergy.State.Battle.Hand.Count, "rejected X-cost card retained");
    var hits = Battle(["twin_strike"]); Enemy(hits).Block = 6; Success(hits.PlayCard(0, 0));
    Equal(96, Enemy(hits).Hp, "six block absorbs across two five-damage hits"); Equal(0, Enemy(hits).Block, "multi-hit block exhausted");
});
Run("offering-exhausts-and-draws-without-duplicating-deck", () =>
{
    var g = Battle(["offering"], draw: ["strike", "defend", "bash", "strike", "defend"]);
    int initialCount = ZoneCount(g); Success(g.PlayCard(0));
    Equal(77, g.State.Hp, "Offering costs three HP"); Equal(5, g.State.Battle!.Energy, "Offering gains two energy");
    Equal(3, g.State.Battle.Hand.Count, "Offering draws three"); Equal(1, g.State.Battle.Exhaust.Count(c => c.Id == "offering"), "Offering exhausts");
    Equal(initialCount, ZoneCount(g), "combat zones conserve owned cards");
});
Run("save-reload-preserves-next-random-draw", () =>
{
    var g = Battle(["defend"], draw: ["strike", "defend"]);
    g.State.Battle!.Discard.AddRange(new[] { "bash", "strike", "defend", "strike", "defend", "strike" }.Select(x => new CardInstance(x)));
    Enemy(g).IntentDamage = 0;
    string path = Path.Combine(scratch, "mid-combat.json"); g.Save(path);
    var loaded = GameSession.Load(path);
    Equal(Snapshot(g), Snapshot(loaded), "entire persisted state roundtrip");
    Success(g.EndTurn()); Success(loaded.EndTurn());
    Equal(Snapshot(g), Snapshot(loaded), "next reshuffle/draw and RNG after reload");
});
Run("save-reload-preserves-random-attack-choices", () =>
{
    var g = Battle(["boomerang"], enemies: 3); string path = Path.Combine(scratch, "random-attack.json"); g.Save(path);
    var loaded = GameSession.Load(path); Success(g.PlayCard(0)); Success(loaded.PlayCard(0));
    Equal(Snapshot(g), Snapshot(loaded), "random attack targets and RNG preserved across reload");
});
Run("same-seed-produces-identical-map-and-opening", () =>
{
    var a = GameSession.New(8675309); var b = GameSession.New(8675309);
    Equal(Snapshot(a), Snapshot(b), "same-seed initial state");
    var node = a.State.Nodes.First(n => a.IsNodeAvailable(n) && n.Kind == NodeKind.Combat);
    Success(a.SelectNode(node.Id)); Success(b.SelectNode(node.Id));
    Equal(Snapshot(a), Snapshot(b), "same-seed opening combat");
});
Run("map-rejects-skipped-and-nonadjacent-nodes", () =>
{
    var g = GameSession.New(13);
    var far = g.State.Nodes.First(n => n.Row >= 2);
    Require(!g.IsNodeAvailable(far), "later row unavailable");
    Require(!g.SelectNode(far.Id).Success, "cannot skip rows"); Equal(0, g.State.Floor, "failed selection preserves floor");
    g.State.CurrentRow = 1; g.State.CurrentColumn = 0; g.State.Screen = GameScreen.Map;
    var across = g.State.Nodes.FirstOrDefault(n => n.Row == 2 && n.Column == 2);
    if (across != null) Require(!g.IsNodeAvailable(across), "cannot jump across two columns");
});
Run("generated-routes-have-no-orphans-dead-ends-or-crossings", () =>
{
    foreach (uint seed in Enumerable.Range(0, 1000).Select(i => (uint)i).Append(uint.MaxValue))
    for (int act = 1; act <= 3; act++)
    {
        var nodes = ExpeditionMap.Generate(seed, act);
        string context = $"seed {seed}, act {act}";
        Equal(nodes.Count, nodes.Select(n => n.Id).Distinct().Count(), "unique node IDs: " + context);
        Equal(1, nodes.Count(n => n.Kind == NodeKind.Boss), "one boss: " + context);
        Require(nodes.Where(n => n.Row == 0).All(n => n.Kind == NodeKind.Combat), "opening combats: " + context);
        Require(nodes.Where(n => n.Row < 2).All(n => n.Kind != NodeKind.Elite), "no early elites: " + context);
        Require(nodes.Count(n => n.Kind == NodeKind.Elite) >= 2, "elite choices: " + context);
        Require(nodes.Any(n => n.Kind == NodeKind.Shop), "shop choice: " + context);
        Require(nodes.Any(n => n.Kind == NodeKind.Event), "event choice: " + context);
        Require(nodes.Any(n => n.Kind == NodeKind.Rest && n.Row < 6), "mid-act shelter: " + context);
        Require(nodes.Where(n => n.Row == 6).All(n => n.Kind is NodeKind.Rest or NodeKind.Shop), "boss preparation: " + context);
        var reached = nodes.Where(n => n.Row == 0).Select(n => n.Id).ToHashSet();
        for (int row = 0; row < 7; row++)
        {
            var edges = new List<(MapNode From, MapNode To)>();
            foreach (MapNode node in nodes.Where(n => n.Row == row))
            {
                Require(reached.Contains(node.Id), "room reachable from start: " + context);
                Require(node.NextNodeIds is { Count: > 0 }, "room has an exit: " + context);
                foreach (string id in node.NextNodeIds!)
                {
                    MapNode next = nodes.Single(n => n.Id == id);
                    Require(next.Row == row + 1 && Math.Abs(next.Column - node.Column) <= 1, "legal edge: " + context);
                    Require(node.Kind != NodeKind.Elite || next.Kind != NodeKind.Elite, "no consecutive elites: " + context);
                    reached.Add(id); edges.Add((node, next));
                }
            }
            Require(!edges.Any(a => edges.Any(b => (a.From.Column - b.From.Column) * (a.To.Column - b.To.Column) < 0)), "no crossing edges: " + context);
        }
        Equal(nodes.Count, reached.Count, "all rooms and boss reachable: " + context);
        Equal(0, nodes.Single(n => n.Kind == NodeKind.Boss).NextNodeIds!.Count, "boss is terminal");
    }
});
Run("route-topology-and-room-types-vary-by-seed-and-act", () =>
{
    string Shape(List<MapNode> nodes) => string.Join(";", nodes.Select(n => $"{n.Row},{n.Column}:{string.Join(',', n.NextNodeIds!.Select(id => nodes.Single(next => next.Id == id).Column).Order())}"));
    string Rooms(List<MapNode> nodes) => string.Join(";", nodes.Select(n => $"{n.Row},{n.Column}:{n.Kind}"));
    var shapes = new HashSet<string>(); var rooms = new HashSet<string>();
    foreach (uint seed in Enumerable.Range(1, 128).Select(i => (uint)i))
    {
        var acts = Enumerable.Range(1, 3).Select(act => ExpeditionMap.Generate(seed, act)).ToArray();
        Equal(3, acts.Select(Shape).Distinct().Count(), "three distinct act layouts");
        foreach (var map in acts) { shapes.Add(Shape(map)); rooms.Add(Rooms(map)); }
        Equal(JsonSerializer.Serialize(acts[0]), JsonSerializer.Serialize(ExpeditionMap.Generate(seed, 1)), "repeatable route seed");
    }
    Require(shapes.Count > 370 && rooms.Count > 370, "expected varied layouts and room distributions across 384 maps");
});
Run("stored-route-connections-control-selection-and-survive-reload", () =>
{
    var g = GameSession.New(42);
    MapNode start = g.State.Nodes.First(n => n.Row < 6 && g.State.Nodes.Any(next => next.Row == n.Row + 1 &&
        Math.Abs(next.Column - n.Column) <= 1 && !ExpeditionMap.Connects(n, next)));
    g.State.CurrentRow = start.Row; g.State.CurrentColumn = start.Column;
    string before = Snapshot(g);
    MapNode blocked = g.State.Nodes.First(n => n.Row == start.Row + 1 && Math.Abs(n.Column - start.Column) <= 1 && !ExpeditionMap.Connects(start, n));
    Require(!g.SelectNode(blocked.Id).Success, "adjacent room without a route must be rejected");
    Equal(before, Snapshot(g), "invalid route preserves run and RNG");
    string path = Path.Combine(scratch, "branch-map.json"); g.Save(path);
    var loaded = GameSession.Load(path);
    Equal(Snapshot(g), Snapshot(loaded), "persist complete map graph");
    Equal(string.Join(',', g.State.Nodes.Where(g.IsNodeAvailable).Select(n => n.Id)),
        string.Join(',', loaded.State.Nodes.Where(loaded.IsNodeAvailable).Select(n => n.Id)), "same choices after reload");
    string nextId = g.State.Nodes.First(g.IsNodeAvailable).Id;
    Success(g.SelectNode(nextId)); Success(loaded.SelectNode(nextId));
    Equal(Snapshot(g), Snapshot(loaded), "same next room and random outcomes after reload");
});
Run("legacy-maps-retain-adjacency-and-next-act-gets-seeded-paths", () =>
{
    var g = GameSession.New(42);
    g.State.Nodes = Enumerable.Range(0, 7).SelectMany(row => Enumerable.Range(0, 3).Select(col =>
        new MapNode { Id = $"legacy-{row}-{col}", Row = row, Column = col, Kind = NodeKind.Combat })).ToList();
    g.State.Nodes.Add(new MapNode { Id = "legacy-boss", Row = 7, Column = 1, Kind = NodeKind.Boss });
    g.State.CurrentRow = 2; g.State.CurrentColumn = 0;
    string path = Path.Combine(scratch, "legacy-map.json"); g.Save(path);
    Require(!File.ReadAllText(path).Contains("NextNodeIds"), "old-format nodes retain their JSON shape");
    var loaded = GameSession.Load(path);
    Equal(Snapshot(g), Snapshot(loaded), "legacy map roundtrip");
    Equal("legacy-3-0,legacy-3-1", string.Join(',', loaded.State.Nodes.Where(loaded.IsNodeAvailable).Select(n => n.Id)), "legacy adjacency preserved");
    loaded.State.Screen = GameScreen.Reward;
    loaded.State.Reward = new RewardState { AfterBoss = true, GoldClaimed = true, CardClaimed = true };
    uint rng = loaded.State.RngState;
    Success(loaded.ContinueRewards());
    Equal(2, loaded.State.Act, "legacy expedition advances act");
    Require(loaded.State.Nodes.All(n => n.NextNodeIds is not null), "new act gains stored connections");
    Equal(JsonSerializer.Serialize(ExpeditionMap.Generate(42, 2)), JsonSerializer.Serialize(loaded.State.Nodes), "next-act route derived from seed/act");
    Equal(rng, loaded.State.RngState, "route generation does not consume gameplay RNG");
});
Run("rewards-are-once-only-and-persist-claimed-state", () =>
{
    var g = new GameSession(new GameState { Screen = GameScreen.Reward, Seed = 1, RngState = 1,
        Deck = [new("strike")], Reward = new RewardState { Gold = 20, Cards = [new("cleave"), new("defend")] } });
    Success(g.ClaimGold()); Equal(119, g.State.Gold, "claim gold once");
    Require(!g.ClaimGold().Success, "duplicate gold claim rejected"); Equal(119, g.State.Gold, "no duplicate gold");
    Success(g.TakeRewardCard(0)); Equal(2, g.State.Deck.Count, "one reward card added");
    Require(!g.TakeRewardCard(1).Success, "duplicate card choice rejected");
    string path = Path.Combine(scratch, "claimed.json"); g.Save(path); var loaded = GameSession.Load(path);
    Require(!loaded.ClaimGold().Success && !loaded.TakeRewardCard(0).Success, "reload cannot duplicate rewards");
});
Run("shop-buy-and-removal-are-affordable-and-once-only", () =>
{
    var g = new GameSession(new GameState { Screen = GameScreen.Shop, Gold = 20,
        Deck = Enumerable.Range(0, 10).Select(_ => new CardInstance("strike")).ToList(),
        Shop = new ShopState { Offers = [new ShopOffer { Card = new("cleave"), Price = 75 }] } });
    Require(!g.BuyShopOffer(0).Success, "unaffordable purchase rejected"); Equal(20, g.State.Gold, "rejected purchase preserves gold");
    g.State.Gold = 100; Success(g.BuyShopOffer(0)); Equal(25, g.State.Gold, "purchase price deducted"); Equal(11, g.State.Deck.Count, "purchased card enters deck");
    Require(!g.BuyShopOffer(0).Success, "sold offer cannot be purchased twice");
    g.State.Gold = 100; Require(!g.RemoveDeckCard(999).Success, "bad removal index rejected"); Equal(100, g.State.Gold, "invalid removal preserves gold");
    Success(g.RemoveDeckCard(0)); Equal(35, g.State.Gold, "removal price deducted"); Equal(10, g.State.Deck.Count, "one card removed");
    Require(!g.RemoveDeckCard(0).Success, "removal service once per shop");
});
Run("rest-is-a-single-heal-or-upgrade-choice", () =>
{
    var heal = new GameSession(new GameState { Screen = GameScreen.Rest, Hp = 40, Deck = [new("strike")] });
    Success(heal.RestHeal()); Require(heal.State.Hp > 40 && heal.State.Hp <= 80, "rest heals within max HP"); Equal(GameScreen.Map, heal.State.Screen, "rest returns to map");
    Require(!heal.RestHeal().Success, "cannot heal again outside rest");
    var upgrade = new GameSession(new GameState { Screen = GameScreen.Rest, Deck = [new("strike")] });
    Success(upgrade.RestUpgrade(0)); Require(upgrade.State.Deck[0].Upgraded, "rest upgrades chosen card"); Equal(GameScreen.Map, upgrade.State.Screen, "upgrade ends rest");
});
Run("starting-relic-heals-six-after-victory", () =>
{
    var g = Battle(["strike"]); g.State.Hp = 67; g.State.Relics = ["burning_blood"]; Enemy(g).Hp = 1;
    Success(g.PlayCard(0, 0)); Equal(73, g.State.Hp, "Burning Blood heals six"); Equal(GameScreen.Reward, g.State.Screen, "victory enters rewards");
});
Run("potions-consume-once-and-reject-invalid-targets", () =>
{
    var g = Battle(["strike"]); g.State.Potions = ["fire", "heal"];
    Require(!g.UsePotion(0, 99).Success, "fire potion invalid target rejected"); Equal(2, g.State.Potions.Count, "invalid potion target preserves inventory");
    Enemy(g).Block = 40; Success(g.UsePotion(0, 0)); Equal(80, Enemy(g).Hp, "fire potion ignores block"); Equal(40, Enemy(g).Block, "fire does not consume block");
    g.State.Hp = 75; Success(g.UsePotion(0)); Equal(80, g.State.Hp, "healing potion caps at max HP"); Equal(0, g.State.Potions.Count, "each potion consumed exactly once");
    Require(!g.UsePotion(0).Success, "missing potion rejected");
});
Run("three-bosses-progress-through-acts-to-victory", () =>
{
    var g = GameSession.New(42); int transitions = 0;
    for (int act = 1; act <= 3; act++)
    {
        Equal(act, g.State.Act, "expected act");
        g.State.Screen = GameScreen.Combat; g.State.Hp = 40;
        g.State.Battle = new BattleState { IsBoss = true, Hand = [new("strike")],
            Enemies = [new EnemyState { Id = "check", Name = "Check", Hp = 1, MaxHp = 1 }] };
        Success(g.PlayCard(0, 0)); Equal(GameScreen.Reward, g.State.Screen, "boss kill creates rewards");
        Collect(g); Success(g.ContinueRewards()); transitions++;
        if (act < 3) { Equal(GameScreen.Map, g.State.Screen, "next act map"); Equal(-1, g.State.CurrentRow, "next act starts at first row"); }
    }
    Equal(3, transitions, "three bosses traversed"); Equal(GameScreen.Victory, g.State.Screen, "third boss wins campaign");
});
Run("lethal-enemy-attack-ends-the-run", () =>
{
    var g = Battle(["defend"]); g.State.Hp = 1; Enemy(g).IntentDamage = 12;
    Success(g.EndTurn()); Equal(0, g.State.Hp, "HP clamps at zero"); Equal(GameScreen.Defeat, g.State.Screen, "lethal attack shows defeat");
});
Run("all-legacy-card-definitions-play-or-explicitly-reject-status-cards", () =>
{
    foreach (var id in Catalog.Cards.Values.Where(c => c.CharacterId == "ironclad").Select(c => c.Id))
    {
        var g = Battle([id, "strike", "defend"], draw: ["strike", "defend", "bash", "strike", "defend"], enemies: 3);
        g.State.Hp = g.State.MaxHp = 5000; g.State.Battle!.Energy = 30;
        foreach (var e in g.State.Battle.Enemies) e.Hp = e.MaxHp = 5000;
        var action = g.PlayCard(0, 0);
        if (id is "wound" or "burn" or "dazed") Require(!action.Success, $"status card {id} should reject play");
        else Require(action.Success, $"card {id} failed legal play: {action.Message}");
        Require(g.State.Hp is > 0 and <= 5000 && g.State.Battle.Energy >= 0, $"valid state after {id}");
    }
});
Run("bounded-real-campaign-policy-sweep", () =>
{
    foreach (uint seed in new uint[] { 1, 2, 3, 4, 5, 13, 42, 101, 777, 2026, 4242, 8675309 })
    {
        var g = GameSession.New(seed); int step = 0;
        for (; step < 5000 && g.State.Screen is not (GameScreen.Victory or GameScreen.Defeat); step++)
        {
            Require(g.State.Gold >= 0 && g.State.Hp >= 0 && g.State.Hp <= g.State.MaxHp, "campaign resource bounds");
            ActionResult action;
            switch (g.State.Screen)
            {
                case GameScreen.Map:
                    var available = g.State.Nodes.Where(g.IsNodeAvailable).ToArray();
                    Require(available.Length > 0, "campaign map has an available next room");
                    var chosen = available.OrderBy(n => n.Kind switch
                    {
                        NodeKind.Boss => 0,
                        NodeKind.Rest => g.State.Hp < g.State.MaxHp * .8 ? 1 : 4,
                        NodeKind.Event => 2,
                        NodeKind.Combat => 3,
                        NodeKind.Shop => 5,
                        _ => 6
                    }).ThenBy(n => n.Column).First();
                    action = g.SelectNode(chosen.Id); break;
                case GameScreen.Combat:
                    var battle = g.State.Battle!;
                    var alive = battle.Enemies.Select((e, i) => (e, i)).Where(x => x.e.Hp > 0).OrderBy(x => x.e.Hp).ToArray();
                    Require(alive.Length > 0, "combat must transition after last enemy dies");
                    if (g.State.Potions.Count > 0 && (g.State.Hp < g.State.MaxHp * .45 || (battle.IsBoss && battle.Turn == 1)))
                    {
                        action = g.UsePotion(0, alive[0].i);
                        if (action.Success) break;
                    }
                    int incoming = alive.Sum(x => x.e.IntentDamage * Math.Max(1, x.e.IntentHits));
                    var candidates = battle.Hand.Select((c, i) => (c, i))
                        .Where(x => g.GetCardCost(x.c) <= battle.Energy)
                        .OrderByDescending(x => Priority(x.c, battle, alive[0].e, incoming, g.State.Hp)).ToArray();
                    action = ActionResult.Fail("No playable card");
                    foreach (var candidate in candidates)
                    {
                        if (Priority(candidate.c, battle, alive[0].e, incoming, g.State.Hp) < 0) continue;
                        action = g.PlayCard(candidate.i, alive[0].i);
                        if (action.Success) break;
                    }
                    if (!action.Success) action = g.EndTurn();
                    break;
                case GameScreen.Reward:
                    var reward = g.State.Reward!;
                    if (!reward.GoldClaimed) action = g.ClaimGold();
                    else if (reward.RelicId != null && !reward.RelicClaimed) action = g.ClaimRelic();
                    else if (reward.PotionId != null && !reward.PotionClaimed && g.State.Potions.Count < 3) action = g.ClaimPotion();
                    else if (!reward.CardClaimed)
                    {
                        if (g.State.Deck.Count >= 21 || reward.Cards.Count == 0) action = g.SkipCardReward();
                        else
                        {
                            int pick = reward.Cards.Select((c, i) => (c, i)).OrderByDescending(x => RewardPriority(x.c)).First().i;
                            action = g.TakeRewardCard(pick);
                        }
                    }
                    else action = g.ContinueRewards();
                    break;
                case GameScreen.Shop:
                    int offer = g.State.Shop!.Offers.FindIndex(o => !o.Sold && o.Price <= g.State.Gold && (o.RelicId != null || (o.Card != null && g.State.Deck.Count < 17)));
                    action = offer >= 0 ? g.BuyShopOffer(offer) : g.LeaveShop(); break;
                case GameScreen.Rest:
                    int upgradeIndex = g.State.Deck.FindIndex(c => !c.Upgraded && c.Id != "strike" && c.Id != "defend");
                    if (upgradeIndex < 0) upgradeIndex = g.State.Deck.FindIndex(c => !c.Upgraded);
                    action = g.State.Hp < g.State.MaxHp * .8 || upgradeIndex < 0 ? g.RestHeal() : g.RestUpgrade(upgradeIndex);
                    break;
                case GameScreen.Event:
                    int choice = g.State.Event!.Id switch
                    {
                        "shrine" when g.State.Gold < 35 => 1,
                        "relic" when g.State.Gold < 60 => 2,
                        "library" when !g.State.Deck.Any(c => c.Id is "strike" or "defend") => 1,
                        _ => 0
                    };
                    action = g.ChooseEventOption(choice); break;
                default: throw new InvalidOperationException("Unknown campaign state");
            }
            Require(action.Success, $"seed {seed}, {g.State.Screen}: policy action failed: {action.Message}");
        }
        Require(step < 5000, $"seed {seed} campaign stalled beyond bounded action limit");
        simulations.Add(new(seed, g.State.Screen.ToString(), g.State.Act, g.State.Floor, g.State.BattlesWon, step));
    }
});

foreach (var (name, check) in CharacterChecks.Cases(scratch)) Run(name, check);

var report = new { Success = results.All(r => r.Passed), Tests = results.Count, Passed = results.Count(r => r.Passed), Results = results,
    PolicySweep = new { Runs = simulations.Count, Victories = simulations.Count(s => s.Outcome == "Victory"), Defeats = simulations.Count(s => s.Outcome == "Defeat"), Results = simulations,
        Scope = "A deterministic simple policy, without HP/damage injections. Win rate is evidence about this policy rather than a complete balance verdict." } };
string? reportPath = Argument("--report");
if (reportPath != null) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath))!); File.WriteAllText(reportPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true })); }
Console.WriteLine($"SPIRE_CHECKS total={report.Tests} passed={report.Passed} failed={report.Tests - report.Passed}");
return report.Success ? 0 : 1;

void Run(string name, Action test)
{
    try { test(); results.Add(new(name, true, null)); Console.WriteLine("PASS " + name); }
    catch (Exception ex) { results.Add(new(name, false, ex.ToString())); Console.WriteLine("FAIL " + name + ": " + ex.Message); }
}
string? Argument(string key) { int index = Array.IndexOf(args, key); return index >= 0 && index + 1 < args.Length ? args[index + 1] : null; }
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
static void Equal<T>(T expected, T actual, string message) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"{message}: expected {expected}, actual {actual}"); }
static void Success(ActionResult result) => Require(result.Success, result.Message);
static EnemyState Enemy(GameSession g) => g.State.Battle!.Enemies[0];
static int ZoneCount(GameSession g) { var b = g.State.Battle!; return b.Hand.Count + b.DrawPile.Count + b.Discard.Count + b.Exhaust.Count; }
static string Snapshot(GameSession g) => JsonSerializer.Serialize(g.State);
static GameSession Battle(string[] hand, string[]? draw = null, int enemies = 1)
{
    var h = hand.Select(x => new CardInstance(x)).ToList(); var d = (draw ?? []).Select(x => new CardInstance(x)).ToList();
    return new GameSession(new GameState { Screen = GameScreen.Combat, Seed = 777, RngState = 777,
        Deck = h.Concat(d).Select(c => c.Copy()).ToList(),
        Battle = new BattleState { Hand = h, DrawPile = d,
            Enemies = Enumerable.Range(0, enemies).Select(i => new EnemyState { Id = "check", Name = "Check", Hp = 100, MaxHp = 100, IntentDamage = 0 }).ToList() } });
}
static void Collect(GameSession g)
{
    var r = g.State.Reward!;
    if (!r.GoldClaimed) Success(g.ClaimGold());
    if (!r.CardClaimed) Success(g.SkipCardReward());
    if (r.RelicId != null && !r.RelicClaimed) Success(g.ClaimRelic());
    if (r.PotionId != null && !r.PotionClaimed && g.State.Potions.Count < 3) Success(g.ClaimPotion());
}
static int Priority(CardInstance card, BattleState battle, EnemyState target, int incoming, int hp)
{
    if (card.Id is "wound" or "burn" or "dazed") return -100;
    if (card.Id is "offering" or "bloodletting") return hp > 12 ? 70 : -100;
    if (card.Id == "body_slam") return battle.Block > 5 ? 65 : -10;
    if (card.Id == "entrench") return battle.Block >= 8 ? 65 : -10;
    if (card.Id == "limit_break") return battle.Strength > 0 ? 65 : -10;
    if (card.Id == "bash" && target.Vulnerable == 0 && target.Hp > 18) return 43;
    if (card.Id is "shockwave" or "disarm" or "uppercut") return target.Weak < 2 ? 42 : 24;
    var definition = Catalog.GetCard(card.Id);
    if (definition.Kind == CardKind.Power) return battle.Turn <= 3 ? 44 : 15;
    if (definition.Kind == CardKind.Attack) return 30 + (definition.Cost == 0 ? 4 : 0);
    if (card.Id is "battle_trance" or "pommel") return battle.Hand.Count < 8 ? 40 : 10;
    if (incoming > battle.Block) return 38;
    return 6;
}
static int RewardPriority(CardInstance card)
{
    if (card.Id is "offering" or "inflame" or "demon_form" or "disarm" or "shockwave" or "battle_trance") return 100;
    var definition = Catalog.GetCard(card.Id);
    return 20 * (int)definition.Rarity + (definition.Kind == CardKind.Attack ? 15 : 0) + (definition.Cost <= 1 ? 5 : 0);
}

static int AuditAssemblies(string folder, string? output)
{
    try
    {
        var records = new List<object>();
        foreach (string file in new[] { "ReaSpire.dll", "Spire.Core.dll" })
        {
            using var input = File.OpenRead(Path.Combine(folder, file)); using var pe = new PEReader(input);
            var reader = pe.GetMetadataReader();
            string[] references = reader.AssemblyReferences.Select(h => reader.GetString(reader.GetAssemblyReference(h).Name)).ToArray();
            string[] unexpected = references.Where(n => n != "Spire.Core" && n != "mscorlib" && n != "netstandard" && !n.StartsWith("System.", StringComparison.Ordinal) && !n.StartsWith("Microsoft.", StringComparison.Ordinal) && n != "System" && n != "WindowsBase").ToArray();
            Require(unexpected.Length == 0, $"Unexpected references in {file}: {string.Join(", ", unexpected)}");
            records.Add(new { File = file, References = references, Unexpected = unexpected });
        }
        var report = new { Success = true, Assemblies = records };
        string json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        if (output != null) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!); File.WriteAllText(output, json); }
        Console.WriteLine(json); return 0;
    }
    catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
}

internal sealed record CheckResult(string Name, bool Passed, string? Error);
internal sealed record SimulationResult(uint Seed, string Outcome, int Act, int Floor, int BattlesWon, int Actions);
