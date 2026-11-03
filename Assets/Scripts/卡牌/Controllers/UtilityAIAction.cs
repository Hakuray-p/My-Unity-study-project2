using System;

// 电脑对手评估出来的一次行动。
public sealed class UtilityAIAction
{
    public UtilityAIActionType actionType; // 行动类型
    public CardController card; // 使用的卡牌
    public CardController targetCard; // 攻击目标
    public float score; // 效用分
    public string explanation; // 给日志看的简短依据
}

// 电脑对手可以比较的行动类型。
public enum UtilityAIActionType
{
    Summon, // 召唤角色
    CastSpell, // 打出法术
    CastAbility, // 发动场上主动效果
    AttackCard, // 攻击角色
    AttackPlayer, // 攻击玩家
    EndTurn // 结束回合
}

// 一局里面的一次决策记录，只记公开信息。
[Serializable]
public sealed class UtilityAIDecisionLog
{
    public int playerId; // 决策者编号
    public UtilityAIActionType actionType; // 选中的行动
    public string cardName; // 自己的卡牌名
    public string targetName; // 场上目标名，没有就是无目标
    public float score; // 效用分
    public float decisionMilliseconds; // 这次决策花了多久
    public string explanation; // 评分依据
    public string stateBefore; // 行动前的公开局面
    public int randomSeed; // 本局随机种子，没有开战上下文时是 0
}

// 把当前局面收成一行字。对手手牌只记张数，不记牌名。
public static class BattleStateSummary
{
    // 生成决策日志用的局面摘要。
    public static string Create(PlayerController player, PlayerController enemy)
    {
        int handCount = player != null && player.hands != null ? player.hands.handCards.Count : 0;
        int fieldCount = player != null && player.field != null && player.field.cards != null ? player.field.cards.Count : 0;
        int deckCount = player != null && player.deckCards != null ? player.deckCards.Count : 0;
        int graveCount = player != null && player.graveCards != null ? player.graveCards.Count : 0;
        int enemyHandCount = enemy != null && enemy.hands != null ? enemy.hands.handCards.Count : 0;
        int enemyFieldCount = enemy != null && enemy.field != null && enemy.field.cards != null ? enemy.field.cards.Count : 0;
        int enemyHealth = enemy != null ? enemy.playerHealth : 0;
        int health = player != null ? player.playerHealth : 0;
        int cost = player != null ? player.cost : 0;
        int costMax = player != null ? player.costMax : 0;
        return $"hp={health};cost={cost}/{costMax};hand={handCount};deck={deckCount};field={fieldCount};grave={graveCount};enemyHp={enemyHealth};enemyField={enemyFieldCount};enemyHand={enemyHandCount}";
    }
}
