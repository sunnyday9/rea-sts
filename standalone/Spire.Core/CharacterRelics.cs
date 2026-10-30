namespace Spire.Core;

public sealed partial class GameSession
{
    private void RelicsOnStarsSpent(int stars)
    {
        if (stars <= 0) return;
        var b = State.Battle!; var r = Resources;
        if (HasRelic("mini_regent") && !r.MiniRegentTriggered) { b.Strength++; r.MiniRegentTriggered = true; }
        if (HasRelic("galactic_dust"))
        {
            State.RelicCounters ??= [];
            int total = State.RelicCounters.GetValueOrDefault("galactic_dust") + stars;
            b.Block += total / 10 * 10; State.RelicCounters["galactic_dust"] = total % 10;
        }
    }
    private void RelicsBeforeFirstDraw()
    {
        if (HasRelic("fencing_manual")) ForgeBlade(10);
        if (HasRelic("orange_dough")) GenerateColorless(2);
        if (HasRelic("funerary_mask")) GenerateSouls(3);
        if (HasRelic("big_hat"))
        {
            var pool = Catalog.RewardCards(Character.Id).Where(c => c.Keywords.HasFlag(CardKeyword.Ethereal) && Catalog.CanGenerateInCombat(c)).ToList();
            Shuffle(pool); foreach (var card in pool.Take(2)) GenerateCards(card.Id, 1);
        }
    }
    private void RelicsAfterHandFlush()
    {
        if (!HasRelic("bookmark")) return;
        var cards = State.Battle!.Hand.Where(c => Catalog.GetCard(c.Id).Cost >= 0 && GetCardCost(c) > 0).ToArray();
        if (cards.Length > 0) cards[Next(cards.Length)].UntilPlayedCostDelta--;
    }
}
