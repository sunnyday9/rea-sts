using System.Text.Json;

namespace Spire.Core;

public sealed class DecisionReplay
{
    public string Kind { get; set; } = "";
    public int Index { get; set; }
    public int TargetIndex { get; set; } = -1;
    public string NodeId { get; set; } = "";
    public string Before { get; set; } = "";
    public List<int[]> Choices { get; set; } = [];
}

public sealed partial class GameSession
{
    private bool _decisionExecuting;
    private DecisionReplay? _replayDecision;
    private int _replayChoice;
    private sealed class AwaitingCardChoice : Exception;

    // A deterministic action is rerun from its captured starting state using
    // the choices already made. This resumes the exact command order, including
    // choices raised inside draws and automatic plays, without serializing stacks
    // or applying any earlier effect twice to the committed state.
    private ActionResult RunDecision(DecisionReplay decision)
    {
        if (_decisionExecuting) return DispatchDecision(decision);
        if (State.PendingDecision is not null) return ActionResult.Fail("Finish the current card choice first.");
        decision.Before = JsonSerializer.Serialize(State, SaveOptions);
        return ExecuteDecision(decision);
    }

    private ActionResult ExecuteDecision(DecisionReplay decision)
    {
        _decisionExecuting = true; _replayDecision = decision; _replayChoice = 0;
        ActionResult result;
        try
        {
            result = DispatchDecision(decision);
            State.PendingDecision = null;
        }
        catch (AwaitingCardChoice)
        {
            State.PendingDecision = decision;
            result = ActionResult.Ok();
        }
        catch
        {
            State = JsonSerializer.Deserialize<GameState>(decision.Before, SaveOptions)!;
            throw;
        }
        finally { _decisionExecuting = false; _replayDecision = null; }
        if (result.Success) Notify();
        return result;
    }

    private ActionResult DispatchDecision(DecisionReplay decision) => decision.Kind switch
    {
        "card" => PlayCardCore(decision.Index, decision.TargetIndex),
        "turn" => EndTurnCore(),
        "node" => SelectNodeCore(decision.NodeId),
        "potion" => UsePotionCore(decision.Index, decision.TargetIndex),
        _ => throw new InvalidOperationException("Unknown saved decision kind.")
    };

    private void PublishChoice(CardChoice choice)
    {
        State.Battle!.Choice = choice;
        if (!_decisionExecuting || _replayDecision is not { } decision) return;
        if (_replayChoice >= decision.Choices.Count) throw new AwaitingCardChoice();
        int[] selected = decision.Choices[_replayChoice++];
        var result = ChooseCardsCore(selected, synchronous: true);
        if (!result.Success) throw new InvalidDataException("A recorded card choice no longer matches this decision: " + result.Message);
    }

    public ActionResult ChooseCards(IReadOnlyList<int> indices)
    {
        if (State.PendingDecision is not { } decision) return ChooseCardsCore(indices);
        var validated = ValidateChoice(indices);
        if (!validated.Success) return validated;
        decision.Choices.Add(indices.ToArray());
        State = JsonSerializer.Deserialize<GameState>(decision.Before, SaveOptions)
            ?? throw new InvalidDataException("Saved decision has no starting state.");
        return ExecuteDecision(decision);
    }

    private ActionResult ValidateChoice(IReadOnlyList<int> indices)
    {
        if (State.Screen != GameScreen.Combat || State.Battle?.Choice is not { } choice) return ActionResult.Fail("There is no card choice to finish.");
        var pile = ChoicePile(choice);
        if (indices is null || indices.Count < choice.Minimum || indices.Count > choice.Maximum || indices.Distinct().Count() != indices.Count ||
            indices.Any(i => !choice.AllowedIndices.Contains(i) || i < 0 || i >= pile.Count)) return ActionResult.Fail("Choose the required number of highlighted cards.");
        return ActionResult.Ok();
    }

    public ActionResult PlayCard(int handIndex, int targetIndex = -1) => RunDecision(new() { Kind = "card", Index = handIndex, TargetIndex = targetIndex });
    public ActionResult EndTurn() => RunDecision(new() { Kind = "turn" });
    public ActionResult SelectNode(string id) => RunDecision(new() { Kind = "node", NodeId = id });
    public ActionResult UsePotion(int potionIndex, int targetIndex = -1) => RunDecision(new() { Kind = "potion", Index = potionIndex, TargetIndex = targetIndex });
}
