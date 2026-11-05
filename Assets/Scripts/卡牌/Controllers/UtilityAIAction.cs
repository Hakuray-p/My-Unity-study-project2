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
// 张数来自 AIBattleObservation，这里只保留原来的日志格式。
public static class BattleStateSummary
{
    // 生成决策日志用的局面摘要。
    public static string Create(PlayerController player, PlayerController enemy)
    {
        return AIBattleObservation.Capture(player, enemy).Summary;
    }

    // 按原来的字段顺序拼一行。观察缺失时各数都是 0。
    public static string Format(AIBattleObservation view)
    {
        if (view == null)
            return "hp=0;cost=0/0;hand=0;deck=0;field=0;grave=0;enemyHp=0;enemyField=0;enemyHand=0";
        return $"hp={view.Health};cost={view.Cost}/{view.CostMax};hand={view.HandCount};deck={view.DeckCount};field={view.FieldCount};grave={view.GraveCount};enemyHp={view.EnemyHealth};enemyField={view.EnemyFieldCount};enemyHand={view.EnemyHandCount}";
    }
}
