public enum GameFlowState
{
    None,
    Dealing,
    PlayerSelecting,
    PlayerAnimatingPlay,
    BotThinking,
    BotAnimatingPlay,
    AwaitingPlayerLiarDecision,
    ResolvingLiar,
    RoundEnd,
    GameOver
}
