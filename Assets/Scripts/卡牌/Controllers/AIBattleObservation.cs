using System.Collections.Generic;

// 电脑对手这一拍能看到的公开局面。
// 读的是战斗里现有的玩家和卡牌，不另存一份战况。日志行仍交给 BattleStateSummary。
// 对手手牌只有张数。这里没有对手手牌列表，也不读取任何一张对手手牌的牌面。
public sealed class AIBattleObservation
{
    private readonly PlayerController actor; // 正在决策的这一方
    private readonly PlayerController enemy; // 对手。只用来数公开信息和手牌张数

    private AIBattleObservation(PlayerController actor, PlayerController enemy)
    {
        this.actor = actor;
        this.enemy = enemy;
    }

    // 向现有战斗管理器要对手，再看这一方的公开局面。
    public static AIBattleObservation Capture(BattleManager battle, PlayerController actor)
    {
        PlayerController opponent = null;
        if (battle != null && actor != null)
            opponent = battle.GetEnemyPlayer(actor.playerId);
        return Capture(actor, opponent);
    }

    // 两边已经确定时直接看。决策日志也走这里。
    public static AIBattleObservation Capture(PlayerController actor, PlayerController enemy)
    {
        return new AIBattleObservation(actor, enemy);
    }

    public int Health => actor != null ? actor.playerHealth : 0; // 自己的生命
    public int Cost => actor != null ? actor.cost : 0; // 当前费用
    public int CostMax => actor != null ? actor.costMax : 0; // 费用上限
    public int HandCount => Count(actor != null ? actor.hands : null); // 自己的手牌张数
    public int DeckCount => Count(actor != null ? actor.deckCards : null); // 自己的牌库张数
    public int FieldCount => Count(actor != null && actor.field != null ? actor.field.cards : null); // 自己场上的人数
    public int GraveCount => Count(actor != null ? actor.graveCards : null); // 自己的墓地张数
    public int EnemyHealth => enemy != null ? enemy.playerHealth : 0; // 对手生命
    public int EnemyFieldCount => Count(enemy != null && enemy.field != null ? enemy.field.cards : null); // 对手场上的人数
    public int EnemyHandCount => Count(enemy != null ? enemy.hands : null); // 对手手牌只有张数

    // 自己的手牌。这是决策者自己的牌，不是对手的。
    public IReadOnlyList<CardController> HandCards => actor != null && actor.hands != null ? actor.hands.handCards : null;

    // 自己场上已经公开的牌面。
    public IReadOnlyList<CardController> FieldCards => actor != null && actor.field != null ? actor.field.cards : null;

    // 对手场上已经公开的牌面。不包括对手手牌。
    public IReadOnlyList<CardController> EnemyFieldCards => enemy != null && enemy.field != null ? enemy.field.cards : null;

    // 原来的一行局面日志。
    public string Summary => BattleStateSummary.Format(this);

    // 手牌张数。没有容器或没有列表时是 0，不往下读牌。
    private static int Count(HandContainer hands)
    {
        return Count(hands != null ? hands.handCards : null);
    }

    // 张数。列表不在时是 0。
    private static int Count(List<CardController> cards)
    {
        return cards != null ? cards.Count : 0;
    }
}
