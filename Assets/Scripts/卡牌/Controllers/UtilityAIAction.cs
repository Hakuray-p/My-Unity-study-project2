using System;
using System.Collections.Generic;
using UnityEngine;

// 表示一次由电脑对手评估的行动。
public sealed class UtilityAIAction
{
    public UtilityAIActionType actionType; // 行动类型
    public CardController card; // 执行动作的卡牌
    public CardController targetCard; // 行动目标
    public float score; // 行动评分
    public string explanation; // 评分依据

}

// 表示电脑对手选择的行动类型。
public enum UtilityAIActionType
{
    Summon, // 召唤角色
    CastSpell, // 施放法术
    CastAbility, // 发动主动效果
    AttackCard, // 攻击角色
    AttackPlayer, // 攻击玩家
    EndTurn // 结束回合
}

// 表示不依赖 Unity 对象的实验行动。
[Serializable]
public sealed class ExperimentAction
{
    public UtilityAIActionType actionType; // 行动类型
    public int cardInstanceId; // 实体卡牌编号
    public int targetInstanceId; // 实体目标编号
}

// 记录一次效用 AI 决策，供实验统计和运行日志使用。
[Serializable]
public sealed class UtilityAIDecisionLog
{
    public int playerId; // 决策者编号
    public int turnNumber; // 决策发生的回合
    public UtilityAIActionType actionType; // 选择的行动类型
    public string cardName; // 使用的卡牌名称
    public string targetName; // 目标名称
    public float score; // 行动评分
    public float decisionMilliseconds; // 决策耗时
    public string result; // 行动结果
    public string stateBefore; // 行动前状态摘要
    public string stateAfter; // 行动后状态摘要
    public int randomSeed; // 本局随机种子
}

// 保存一场实验对局的统计结果。
[Serializable]
public sealed class ExperimentMatchResult
{
    public string policy101; // 101 号玩家策略
    public string policy102; // 102 号玩家策略
    public int seed; // 随机种子
    public int deckSeed; // 牌组洗牌种子
    public int winnerPlayerId; // 获胜方
    public string winnerPolicy; // 获胜策略
    public string terminalReason; // 结束原因
    public int turns; // 对局回合数
    public int firstPlayerId; // 先手玩家编号
    public int attacks101; // 101 号玩家攻击次数
    public int attacks102; // 102 号玩家攻击次数
    public int kills101; // 101 号玩家击杀次数
    public int kills102; // 102 号玩家击杀次数
    public int summons101; // 101 号玩家召唤次数
    public int summons102; // 102 号玩家召唤次数
    public int spells101; // 101 号玩家施法次数
    public int spells102; // 102 号玩家施法次数
    public float decisionMilliseconds101; // 101 号玩家决策耗时
    public float decisionMilliseconds102; // 102 号玩家决策耗时
    public int decisionCount101; // 101 号玩家决策次数
    public int decisionCount102; // 102 号玩家决策次数
    public int resourceUsage101; // 101 号玩家费用消耗
    public int resourceUsage102; // 102 号玩家费用消耗
}

// 生成可记录和比较的战斗状态摘要。
public static class BattleStateSummary
{
    // 根据玩家和战场数据生成稳定摘要。
    public static string Create(PlayerController player)
    {
        int handCount = player.hands == null ? 0 : player.hands.handCards.Count;
        int deckCount = player.deckCards == null ? 0 : player.deckCards.Count;
        int fieldCount = player.field == null ? 0 : player.field.cards.Count;
        int graveCount = player.graveCards == null ? 0 : player.graveCards.Count;
        PlayerController enemy = GM.Ins.BM.GetEnemyPlayer(player.playerId);
        List<string> knownEnemyCards = new List<string>();
        int unknownEnemyHandCount = 0;
        foreach (CardController card in enemy.hands.handCards)
        {
            if (card.isPublicToOpponent) knownEnemyCards.Add(card.cardData.name);
            else unknownEnemyHandCount++;
        }

        return $"p={player.playerId};hp={player.playerHealth};cost={player.cost}/{player.costMax};hand={handCount};deck={deckCount};field={fieldCount};grave={graveCount};enemyField={enemy.field.cards.Count};enemyGrave={enemy.graveCards.Count};enemyKnownHand={string.Join(",", knownEnemyCards)};enemyUnknownHand={unknownEnemyHandCount}";
    }
}

// 表示不依赖 Unity 场景对象的可复制实验战斗状态。
[Serializable]
public sealed class ExperimentBattleState
{
    public int turn; // 当前回合
    public int activePlayerId; // 当前行动方
    public int randomSeed; // 固定随机种子
    public int deckSeed; // 牌组洗牌种子
    public List<ExperimentPlayerState> players = new List<ExperimentPlayerState>(); // 双方状态
    // 深复制当前实验状态。
    public ExperimentBattleState Clone()
    {
        ExperimentBattleState copy = new ExperimentBattleState { turn = turn, activePlayerId = activePlayerId, randomSeed = randomSeed, deckSeed = deckSeed };
        foreach (ExperimentPlayerState player in players) copy.players.Add(player.Clone());
        return copy;
    }
}

// 表示实验中的一方状态。
[Serializable]
public sealed class ExperimentPlayerState
{
    public int playerId; // 玩家编号
    public int health; // 当前生命
    public int healthMax; // 生命上限
    public int cost; // 当前费用
    public int costMax; // 费用上限
    public List<ExperimentCardState> deck = new List<ExperimentCardState>(); // 牌库
    public List<ExperimentCardState> hand = new List<ExperimentCardState>(); // 手牌
    public List<ExperimentCardState> field = new List<ExperimentCardState>(); // 场上
    public List<ExperimentCardState> grave = new List<ExperimentCardState>(); // 墓地
    public int attackCount; // 攻击动作次数
    public int killCount; // 击杀角色次数
    public int summonCount; // 召唤次数
    public int spellCount; // 法术次数
    public int decisionCount; // 决策次数
    public float decisionMilliseconds; // 决策耗时
    public int resourceSpent; // 累计费用消耗

    // 深复制当前玩家状态。
    public ExperimentPlayerState Clone()
    {
        ExperimentPlayerState copy = new ExperimentPlayerState { playerId = playerId, health = health, healthMax = healthMax, cost = cost, costMax = costMax, attackCount = attackCount, killCount = killCount, summonCount = summonCount, spellCount = spellCount, decisionCount = decisionCount, decisionMilliseconds = decisionMilliseconds, resourceSpent = resourceSpent };
        CopyCards(deck, copy.deck); CopyCards(hand, copy.hand); CopyCards(field, copy.field); CopyCards(grave, copy.grave);
        return copy;
    }

    // 复制一组卡牌状态。
    private static void CopyCards(List<ExperimentCardState> source, List<ExperimentCardState> destination)
    {
        foreach (ExperimentCardState card in source) destination.Add(card.Clone());
    }
}

// 表示实验中的单张卡状态。
[Serializable]
public sealed class ExperimentCardState
{
    public int instanceId; // 实体卡牌编号
    public int cost; // 卡牌费用
    public CardType cardType; // 卡牌类型
    public PassiveType passiveType; // 卡牌被动类型
    public int attack; // 当前攻击力
    public int health; // 当前生命值
    public int healthMax; // 生命上限
    public bool ableAttack; // 是否可以攻击
    public bool ableCast; // 本回合是否可以发动主动效果
    public bool silenced; // 是否被沉默
    public List<ExperimentEffectState> effects = new List<ExperimentEffectState>(); // 实验效果

    // 深复制当前卡牌状态。
    public ExperimentCardState Clone()
    {
        var copy = new ExperimentCardState { instanceId = instanceId, cost = cost, cardType = cardType, passiveType = passiveType, attack = attack, health = health, healthMax = healthMax, ableAttack = ableAttack, ableCast = ableCast, silenced = silenced };
        foreach (ExperimentEffectState effect in effects) copy.effects.Add(effect.Clone());
        return copy;
    }
}

// 表示实验状态中的一项卡牌效果。
[Serializable]
public sealed class ExperimentEffectState
{
    public TriggerType triggerType; // 触发时点
    public EffectType effectType; // 效果类型
    public ConditionType effectCondition; // 发动条件
    public int[] values; // 效果参数

    // 深复制效果数据。
    public ExperimentEffectState Clone()
    {
        return new ExperimentEffectState { triggerType = triggerType, effectType = effectType, effectCondition = effectCondition, values = values == null ? null : (int[])values.Clone() };
    }
}

// 在纯数据战斗状态上执行基础实验行动。
public sealed class ExperimentBattleSimulator
{
    private static readonly int[] experimentDeckCardIds = { 1208, 1212, 1236, 1237, 1258, 1214, 1239, 1240, 1243, 1248 }; // 双方共用的固定测试牌组

    // 使用项目卡牌数据库创建双方相同的固定测试牌组。
    public static ExperimentBattleState CreateMatch(int seed, int deckSeed, CardListSO database, int firstPlayerId = 101)
    {
        var state = new ExperimentBattleState { turn = 1, activePlayerId = firstPlayerId, randomSeed = seed, deckSeed = deckSeed };
        var first = new ExperimentPlayerState { playerId = 101, health = GameConst.initalHealth, healthMax = GameConst.initalHealth, cost = 1, costMax = 1 };
        var second = new ExperimentPlayerState { playerId = 102, health = GameConst.initalHealth, healthMax = GameConst.initalHealth, cost = 1, costMax = 1 };
        for (int copy = 0; copy < 3; copy++)
        {
            AddDeck(first, experimentDeckCardIds, database);
            AddDeck(second, experimentDeckCardIds, database);
        }
        state.players.Add(first);
        state.players.Add(second);
        Shuffle(first.deck, new System.Random(deckSeed + first.playerId));
        Shuffle(second.deck, new System.Random(deckSeed + second.playerId));
        Draw(state.players.Find(player => player.playerId == firstPlayerId), 3);
        Draw(state.players.Find(player => player.playerId != firstPlayerId), 3);
        return state;
    }

    // 把卡牌数据库记录转换为实验卡牌状态。
    private static void AddDeck(ExperimentPlayerState player, IReadOnlyList<int> cardIds, CardListSO database)
    {
        foreach (int cardId in cardIds)
        {
            CardData data = database == null ? null : database.GetData(cardId);
            if (data == null) continue;
            ExperimentCardState card = new ExperimentCardState
            {
                instanceId = player.playerId * 1000 + player.deck.Count,
                cost = data.cost,
                attack = data.attack,
                health = data.health,
                healthMax = data.health,
                cardType = data.cardType,
                passiveType = data.passiveType,
                ableCast = true
            };
            foreach (CardEffect effect in data.effects)
                card.effects.Add(new ExperimentEffectState { triggerType = effect.triggerType, effectType = effect.effectType, effectCondition = effect.effectCondition, values = effect.effectValue == null ? null : (int[])effect.effectValue.Clone() });
            player.deck.Add(card);
        }
    }

    // 使用固定随机源洗牌。
    private static void Shuffle(List<ExperimentCardState> cards, System.Random random)
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int index = random.Next(i + 1);
            ExperimentCardState card = cards[i];
            cards[i] = cards[index];
            cards[index] = card;
        }
    }

    // 生成一场对局的统计结果。
    public static ExperimentMatchResult CreateResult(ExperimentBattleState state, string policy101, string policy102, int winnerPlayerId, int firstPlayerId)
    {
        var player101 = state.players.Find(player => player.playerId == 101);
        var player102 = state.players.Find(player => player.playerId == 102);
        return new ExperimentMatchResult
        {
            policy101 = policy101,
            policy102 = policy102,
            seed = state.randomSeed,
            deckSeed = state.deckSeed,
            winnerPlayerId = winnerPlayerId,
            winnerPolicy = winnerPlayerId == 101 ? policy101 : winnerPlayerId == 102 ? policy102 : "Draw",
            terminalReason = player101.health <= 0 && player102.health <= 0 ? "DoubleKnockout" : player101.health <= 0 || player102.health <= 0 ? "Knockout" : "TurnLimit",
            turns = IsTerminal(state) ? state.turn : Math.Max(0, state.turn - 1),
            firstPlayerId = firstPlayerId,
            attacks101 = player101.attackCount,
            attacks102 = player102.attackCount,
            kills101 = player101.killCount,
            kills102 = player102.killCount,
            summons101 = player101.summonCount,
            summons102 = player102.summonCount,
            spells101 = player101.spellCount,
            spells102 = player102.spellCount,
            decisionMilliseconds101 = player101.decisionMilliseconds,
            decisionMilliseconds102 = player102.decisionMilliseconds,
            decisionCount101 = player101.decisionCount,
            decisionCount102 = player102.decisionCount,
            resourceUsage101 = player101.resourceSpent,
            resourceUsage102 = player102.resourceSpent
        };
    }

    // 运行双方策略明确的纯数据实验对局。
    public static ExperimentMatchResult RunMatch(int seed, string policy101, string policy102, int maxTurns = 50, int firstPlayerId = 101, CardListSO database = null, int deckSeed = -1)
    {
        if (database == null) database = Resources.Load<CardListSO>("Data/ArkCardsDatabase");
        var state = CreateMatch(seed, deckSeed < 0 ? seed : deckSeed, database, firstPlayerId);
        var simulator = new ExperimentBattleSimulator();
        int actionLimit = Math.Max(1, maxTurns) * 20;
        for (int i = 0; i < actionLimit && state.turn <= maxTurns && !IsTerminal(state); i++)
        {
            List<ExperimentAction> actions = CreateActions(state);
            if (actions.Count == 0) break;
            var actor = state.players.Find(player => player.playerId == state.activePlayerId);
            string policy = actor.playerId == 101 ? policy101 : policy102;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var action = SelectPolicy(state, actions, policy, simulator, seed + i);
            stopwatch.Stop();
            actor.decisionCount++;
            actor.decisionMilliseconds += (float)stopwatch.Elapsed.TotalMilliseconds;
            state = simulator.Apply(state, action.actionType, state.activePlayerId, action.cardInstanceId, action.targetInstanceId);
        }
        var loser = state.players.Find(player => player.health <= 0);
        var winner = loser == null ? null : state.players.Find(player => player.playerId != loser.playerId && player.health > 0);
        int winnerPlayerId = winner == null ? 0 : winner.playerId;
        ExperimentMatchResult result = CreateResult(state, policy101, policy102, winnerPlayerId, firstPlayerId);
        if (!IsTerminal(state) && state.turn <= maxTurns) result.terminalReason = "ActionLimit";
        return result;
    }

    // 按实验策略选择当前行动。
    private static ExperimentAction SelectPolicy(ExperimentBattleState state, List<ExperimentAction> actions, string policy, ExperimentBattleSimulator simulator, int seed)
    {
        if (policy.StartsWith("MCTS-", StringComparison.OrdinalIgnoreCase))
        {
            int depth = int.Parse(policy.Substring(5));
            return new ShallowMCTS(depth, 32, seed).Select(state, actions, state.activePlayerId, simulator, value => Evaluate(value, state.activePlayerId));
        }
        if (string.Equals(policy, "Random", StringComparison.OrdinalIgnoreCase))
            return actions[new System.Random(seed).Next(actions.Count)];
        if (string.Equals(policy, "WeakRule", StringComparison.OrdinalIgnoreCase))
            return actions.Find(action => action.actionType == UtilityAIActionType.AttackPlayer) ?? actions.Find(action => action.actionType == UtilityAIActionType.Summon) ?? actions[0];
        return SelectUtilityAction(state, actions, simulator);
    }

    // 按行动后的局面收益选择效用策略行动。
    private static ExperimentAction SelectUtilityAction(ExperimentBattleState state, List<ExperimentAction> actions, ExperimentBattleSimulator simulator)
    {
        var bestAction = actions[0];
        float bestScore = float.MinValue;
        foreach (ExperimentAction action in actions)
        {
            var next = action.actionType == UtilityAIActionType.EndTurn
                ? state
                : simulator.Apply(state, action.actionType, state.activePlayerId, action.cardInstanceId, action.targetInstanceId);
            float score = Evaluate(next, state.activePlayerId) - Evaluate(state, state.activePlayerId);
            if (action.actionType == UtilityAIActionType.AttackCard) score += 0.5f;
            if (score > bestScore) { bestScore = score; bestAction = action; }
        }
        return bestAction;
    }
    // 生成当前行动方的实验合法行动。
    public static List<ExperimentAction> CreateActions(ExperimentBattleState state)
    {
        var actions = new List<ExperimentAction>();
        var actor = state.players.Find(item => item.playerId == state.activePlayerId);
        var enemy = state.players.Find(item => item.playerId != state.activePlayerId);
        if (actor == null || enemy == null) return actions;
        actions.Add(new ExperimentAction { actionType = UtilityAIActionType.EndTurn });
        foreach (ExperimentCardState card in actor.hand)
            if (card.cardType == CardType.MUMBER && card.cost <= actor.cost && actor.field.Count < 5)
                AddPlayActions(actions, state, card, UtilityAIActionType.Summon);
            else if (card.cardType == CardType.SPELL && card.cost <= actor.cost)
                AddPlayActions(actions, state, card, UtilityAIActionType.CastSpell);
        foreach (ExperimentCardState attacker in actor.field)
        {
            if (attacker.ableCast && !attacker.silenced && HasUsableEffects(attacker, actor, enemy, TriggerType.Cast))
                AddPlayActions(actions, state, attacker, UtilityAIActionType.CastAbility);
            if (!attacker.ableAttack) continue;
            foreach (ExperimentCardState target in enemy.field)
            {
                if (!CanAttackTarget(enemy, target)) continue;
                actions.Add(new ExperimentAction { actionType = UtilityAIActionType.AttackCard, cardInstanceId = attacker.instanceId, targetInstanceId = target.instanceId });
            }
            if (!enemy.field.Exists(item => item.passiveType == PassiveType.Guard && item.health > 0 && !item.silenced))
                actions.Add(new ExperimentAction { actionType = UtilityAIActionType.AttackPlayer, cardInstanceId = attacker.instanceId });
        }
        return actions;
    }

    // 为出牌行动生成需要的目标选择。
    private static void AddPlayActions(List<ExperimentAction> actions, ExperimentBattleState state, ExperimentCardState card, UtilityAIActionType actionType)
    {
        var actor = state.players.Find(player => player.playerId == state.activePlayerId);
        var enemy = state.players.Find(player => player.playerId != state.activePlayerId);
        var targets = new List<ExperimentCardState>();
        bool hasUsableEffect = false;
        TriggerType triggerType = actionType == UtilityAIActionType.Summon ? TriggerType.Enter : TriggerType.None;
        if (actionType == UtilityAIActionType.CastAbility) triggerType = TriggerType.Cast;
        foreach (ExperimentEffectState effect in card.effects)
        {
            if (effect.triggerType != triggerType) continue;
            if (!HasRequiredParameters(effect) || !ConditionMet(effect, actor, enemy)) break;
            if (RequiresTarget(effect))
            {
                List<ExperimentCardState> candidates = GetEffectTargets(effect, card, actor, enemy);
                AddTargets(targets, candidates);
                hasUsableEffect |= candidates.Count > 0;
            }
            else
            {
                hasUsableEffect = true;
            }
        }

        if (!hasUsableEffect && actionType != UtilityAIActionType.Summon) return;
        if (targets.Count == 0)
        {
            actions.Add(new ExperimentAction { actionType = actionType, cardInstanceId = card.instanceId });
            return;
        }

        foreach (ExperimentCardState target in targets)
            actions.Add(new ExperimentAction { actionType = actionType, cardInstanceId = card.instanceId, targetInstanceId = target.instanceId });
    }

    // 判断效果是否需要选择一张角色卡。
    private static bool RequiresTarget(ExperimentEffectState effect)
    {
        switch (effect.effectType)
        {
            case EffectType.DealDamageToEnemy:
            case EffectType.BuffAlly:
            case EffectType.HealAlly:
            case EffectType.EnemyBackHand:
            case EffectType.BuffEnemy:
            case EffectType.SlienceEnemy:
            case EffectType.OtherBackHand:
            case EffectType.DigMumber:
            case EffectType.DestoryEnemy:
            case EffectType.Revive:
            case EffectType.BackHandAddCost:
            case EffectType.BuffLowHpAlly:
                return true;
            default:
                return false;
        }
    }

    // 返回当前效果的合法目标。
    private static List<ExperimentCardState> GetEffectTargets(ExperimentEffectState effect, ExperimentCardState source, ExperimentPlayerState actor, ExperimentPlayerState enemy)
    {
        var targets = new List<ExperimentCardState>();
        switch (effect.effectType)
        {
            case EffectType.DealDamageToEnemy:
            case EffectType.BuffEnemy:
            case EffectType.SlienceEnemy:
            case EffectType.EnemyBackHand:
            case EffectType.DestoryEnemy:
                targets.AddRange(enemy.field);
                break;
            case EffectType.BuffAlly:
            case EffectType.HealAlly:
            case EffectType.BackHandAddCost:
                targets.AddRange(actor.field);
                break;
            case EffectType.OtherBackHand:
                foreach (ExperimentCardState ally in actor.field)
                    if (ally != source) targets.Add(ally);
                targets.AddRange(enemy.field);
                break;
            case EffectType.DigMumber:
            case EffectType.Revive:
                foreach (ExperimentCardState card in actor.grave)
                    if (card.cardType == CardType.MUMBER) targets.Add(card);
                break;
            case EffectType.BuffLowHpAlly:
                foreach (ExperimentCardState ally in actor.field)
                    if (ally.health <= 2) targets.Add(ally);
                break;
        }

        return targets;
    }

    // 合并目标并去除同一实体的重复候选。
    private static void AddTargets(List<ExperimentCardState> targets, List<ExperimentCardState> candidates)
    {
        foreach (ExperimentCardState candidate in candidates)
            if (!targets.Contains(candidate)) targets.Add(candidate);
    }

    // 检查一张卡至少存在一项当前可执行效果。
    private static bool HasUsableEffects(ExperimentCardState card, ExperimentPlayerState actor, ExperimentPlayerState enemy, TriggerType triggerType)
    {
        foreach (ExperimentEffectState effect in card.effects)
        {
            if (effect.triggerType != triggerType) continue;
            if (!HasRequiredParameters(effect) || !ConditionMet(effect, actor, enemy)) return false;
            if (!RequiresTarget(effect) || GetEffectTargets(effect, card, actor, enemy).Count > 0) return true;
        }

        return false;
    }

    // 检查效果参数是否满足结算器要求。
    private static bool HasRequiredParameters(ExperimentEffectState effect)
    {
        int count = effect.values == null ? 0 : effect.values.Length;
        switch (effect.effectType)
        {
            case EffectType.BuffSelf:
            case EffectType.BuffAlliesAll:
            case EffectType.DealDamageToRandomEnemy:
            case EffectType.HeallRandomAllies:
            case EffectType.BuffEnemy:
            case EffectType.BuffLowHpAlly:
            case EffectType.DropAndDraw:
                return count >= 2;
            case EffectType.SearchMumberCostUp:
            case EffectType.SearchMumberTrigger:
            case EffectType.BackHandAddCost:
            case EffectType.Draw:
            case EffectType.DamageAllEnemy:
            case EffectType.DamageAll:
            case EffectType.AddCost:
            case EffectType.AddCostMax:
            case EffectType.DropEnemyHand:
            case EffectType.DealDamageToEnemy:
            case EffectType.HealAlly:
            case EffectType.HealPlayer:
                return count >= 1;
            default:
                return true;
        }
    }

    // 判断实验攻击目标是否合法。
    private static bool CanAttackTarget(ExperimentPlayerState enemy, ExperimentCardState target)
    {
        var guard = enemy.field.Find(item => item.passiveType == PassiveType.Guard && item.health > 0 && !item.silenced);
        return guard == null || target == guard;
    }

    // 计算纯数据状态的基础局面价值。
    public static float Evaluate(ExperimentBattleState state, int perspectivePlayerId)
    {
        var player = state.players.Find(item => item.playerId == perspectivePlayerId);
        var enemy = state.players.Find(item => item.playerId != perspectivePlayerId);
        if (player == null || enemy == null) return 0f;
        float score = player.health - enemy.health + FieldValue(player.field) - FieldValue(enemy.field) + (player.hand.Count - enemy.hand.Count) * 0.2f;
        score += (player.cost - enemy.cost) * 0.15f;
        score += (player.grave.Count - enemy.grave.Count) * 0.1f;
        if (enemy.health <= 0) score += 1000f;
        if (player.health <= 0) score -= 1000f;
        return score;
    }

    // 计算角色列表的场面价值。
    private static float FieldValue(List<ExperimentCardState> cards)
    {
        float value = 0f;
        foreach (ExperimentCardState card in cards)
        {
            value += card.attack + card.health * 0.5f;
            if (card.ableAttack) value += 0.4f;
        }
        return value;
    }

    // 复制状态并执行一项基础行动。
    public ExperimentBattleState Apply(ExperimentBattleState source, UtilityAIActionType actionType, int actorId, int cardInstanceId = 0, int targetInstanceId = 0)
    {
        var state = source.Clone();
        var actor = state.players.Find(player => player.playerId == actorId);
        var enemy = state.players.Find(player => player.playerId != actorId);
        if (actor == null || enemy == null) return state;
        switch (actionType)
        {
            case UtilityAIActionType.Summon:
                ExperimentCardState summoned = Summon(actor, cardInstanceId);
                if (summoned == null) break;
                actor.summonCount++;
                actor.resourceSpent += summoned.cost;
                ApplyEffects(state, actor, enemy, summoned, TriggerType.Enter, targetInstanceId);
                break;
            case UtilityAIActionType.CastSpell:
                ExperimentCardState spell = CastSpell(actor, cardInstanceId);
                if (spell == null) break;
                actor.spellCount++;
                actor.resourceSpent += spell.cost;
                ApplyEffects(state, actor, enemy, spell, TriggerType.None, targetInstanceId);
                break;
            case UtilityAIActionType.CastAbility:
                ExperimentCardState ability = actor.field.Find(item => item.instanceId == cardInstanceId && item.ableCast && !item.silenced);
                if (ability == null || !HasUsableEffects(ability, actor, enemy, TriggerType.Cast)) break;
                ability.ableCast = false;
                ApplyEffects(state, actor, enemy, ability, TriggerType.Cast, targetInstanceId);
                break;
            case UtilityAIActionType.AttackCard:
                if (AttackCard(actor, enemy, cardInstanceId, targetInstanceId)) actor.attackCount++;
                break;
            case UtilityAIActionType.AttackPlayer:
                if (AttackPlayer(actor, enemy, cardInstanceId)) actor.attackCount++;
                break;
            case UtilityAIActionType.EndTurn:
                EndTurn(state, actor, enemy);
                break;
        }
        return state;
    }

    // 从手牌施放一张可用法术。
    private static ExperimentCardState CastSpell(ExperimentPlayerState actor, int cardInstanceId)
    {
        var card = actor.hand.Find(item => item.instanceId == cardInstanceId && item.cardType == CardType.SPELL && item.cost <= actor.cost);
        if (card == null) return null;
        actor.hand.Remove(card);
        actor.cost -= card.cost;
        actor.grave.Add(card);
        return card;
    }

    // 结算实验牌组使用的确定性卡牌效果。
    private static void ApplyEffects(ExperimentBattleState state, ExperimentPlayerState actor, ExperimentPlayerState enemy, ExperimentCardState source, TriggerType triggerType, int targetInstanceId)
    {
        foreach (ExperimentEffectState effect in source.effects)
        {
            if (effect.triggerType != triggerType) continue;
            if (!ConditionMet(effect, actor, enemy) || !HasRequiredParameters(effect)) break;
            int value = effect.values == null || effect.values.Length == 0 ? 0 : effect.values[0];
            var target = FindCard(state, targetInstanceId);
            if (effect.effectType == EffectType.Draw) Draw(actor, value);
            else if (effect.effectType == EffectType.HealPlayer)
            {
                int recipient = effect.values.Length > 1 ? effect.values[1] : 0;
                if (recipient == 0 || recipient == 2) actor.health = Math.Min(actor.healthMax, actor.health + value);
                if ((recipient == 1 || recipient == 2) && enemy != null) enemy.health = Math.Min(enemy.healthMax, enemy.health + value);
            }
            else if (effect.effectType == EffectType.AddCost) actor.cost += value;
            else if (effect.effectType == EffectType.AddCostMax) actor.costMax = Math.Min(GameConst.costMax, actor.costMax + value);
            else if (effect.effectType == EffectType.AttackAgain) source.ableAttack = true;
            else if (effect.effectType == EffectType.DamageAllEnemy) DamageAll(enemy, value, actor);
            else if (effect.effectType == EffectType.DamageAll) { DamageAll(actor, value, actor); DamageAll(enemy, value, actor); }
            else if (effect.effectType == EffectType.BuffAlliesAll) BuffAll(actor.field, effect.values);
            else if (effect.effectType == EffectType.BuffSelf) BuffCard(source, effect.values);
            else if (effect.effectType == EffectType.DestoryEnemy && target != null && enemy.field.Contains(target))
            {
                target.health = 0;
                MoveDead(enemy, target, actor);
            }
            else if (effect.effectType == EffectType.BuffAlly && target != null && actor.field.Contains(target)) BuffCard(target, effect.values);
            else if (effect.effectType == EffectType.BuffEnemy && target != null && enemy.field.Contains(target)) BuffCard(target, effect.values);
            else if (effect.effectType == EffectType.HealAlly && target != null && actor.field.Contains(target)) target.health = Math.Min(target.healthMax, target.health + value);
            else if (effect.effectType == EffectType.SlienceEnemy && target != null && enemy.field.Contains(target)) target.silenced = true;
            else if (effect.effectType == EffectType.EnemyBackHand && target != null && enemy.field.Remove(target)) { target.ableAttack = false; enemy.hand.Add(target); }
            else if (effect.effectType == EffectType.OtherBackHand && target != null)
            {
                ExperimentPlayerState owner = actor.field.Contains(target) ? actor : enemy;
                if (owner != actor || target != source)
                {
                    owner.field.Remove(target);
                    owner.hand.Add(target);
                    target.ableAttack = false;
                    target.ableCast = false;
                }
            }
            else if (effect.effectType == EffectType.DigMumber && target != null && actor.grave.Remove(target)) actor.hand.Add(target);
            else if (effect.effectType == EffectType.Revive && target != null && actor.field.Count < 5 && actor.grave.Remove(target)) actor.field.Add(target);
            else if (effect.effectType == EffectType.BackHandAddCost && target != null && actor.field.Remove(target))
            {
                actor.hand.Add(target);
                target.ableAttack = false;
                target.ableCast = false;
                actor.cost += value;
            }
            else if (effect.effectType == EffectType.BuffLowHpAlly && target != null && actor.field.Contains(target) && target.health <= 2)
                BuffCard(target, effect.values);
        }
    }

    // 判断卡牌效果当前是否满足发动条件。
    private static bool ConditionMet(ExperimentEffectState effect, ExperimentPlayerState actor, ExperimentPlayerState enemy)
    {
        if (effect.effectCondition == ConditionType.None) return true;
        if (effect.effectCondition == ConditionType.TwoMumber) return actor.field.Count == 2;
        if (effect.effectCondition == ConditionType.ThreeMoreHand) return actor.hand.Count >= 3;
        if (effect.effectCondition == ConditionType.HasEnemy) return enemy != null && enemy.field.Count > 0;
        if (effect.effectCondition == ConditionType.HasAlly) return actor.field.Count > 0;
        if (effect.effectCondition == ConditionType.HasDiedMumber) return actor.grave.Exists(card => card.cardType == CardType.MUMBER);
        return false;
    }

    // 按实体编号查找当前区域中的卡牌。
    private static ExperimentCardState FindCard(ExperimentBattleState state, int instanceId)
    {
        foreach (ExperimentPlayerState player in state.players)
        {
            var card = player.deck.Find(item => item.instanceId == instanceId) ?? player.hand.Find(item => item.instanceId == instanceId) ?? player.field.Find(item => item.instanceId == instanceId) ?? player.grave.Find(item => item.instanceId == instanceId);
            if (card != null) return card;
        }
        return null;
    }

    // 对场上角色造成伤害并记录敌方击杀。
    private static void DamageAll(ExperimentPlayerState player, int damage, ExperimentPlayerState attacker)
    {
        if (player == null) return;
        foreach (ExperimentCardState card in new List<ExperimentCardState>(player.field)) { card.health -= damage; MoveDead(player, card, attacker); }
    }

    // 按效果参数强化一张角色卡。
    private static void BuffCard(ExperimentCardState card, int[] values)
    {
        if (values == null || values.Length < 2) return;
        card.attack += values[0];
        card.health += values[1];
        card.healthMax += values[1];
    }

    // 按效果参数强化一组角色卡。
    private static void BuffAll(List<ExperimentCardState> cards, int[] values)
    {
        foreach (ExperimentCardState card in cards) BuffCard(card, values);
    }

    // 在实验状态中召唤一张角色卡。
    private static ExperimentCardState Summon(ExperimentPlayerState actor, int cardInstanceId)
    {
        var card = actor.hand.Find(item => item.instanceId == cardInstanceId);
        if (card == null || actor.field.Count >= 5 || actor.cost < card.cost) return null;
        actor.hand.Remove(card); card.ableAttack = card.passiveType == PassiveType.Rush; actor.field.Add(card); actor.cost -= card.cost;
        return card;
    }

    // 在实验状态中结算角色攻击。
    private bool AttackCard(ExperimentPlayerState actor, ExperimentPlayerState enemy, int attackerId, int targetId)
    {
        var attacker = actor.field.Find(item => item.instanceId == attackerId && item.ableAttack);
        var target = enemy.field.Find(item => item.instanceId == targetId);
        if (attacker == null || target == null) return false;
        bool guarded = enemy.field.Exists(item => item.passiveType == PassiveType.Guard && item.health > 0 && !item.silenced);
        bool targetIsGuard = target.passiveType == PassiveType.Guard && !target.silenced;
        if (guarded && !targetIsGuard) return false;
        attacker.ableAttack = false;
        target.health -= attacker.attack;
        attacker.health -= target.attack;
        MoveDead(enemy, target, actor);
        MoveDead(actor, attacker, enemy);
        return true;
    }

    // 在实验状态中结算直接攻击。
    private bool AttackPlayer(ExperimentPlayerState actor, ExperimentPlayerState enemy, int attackerId)
    {
        var attacker = actor.field.Find(item => item.instanceId == attackerId && item.ableAttack);
        if (attacker == null || enemy.field.Exists(item => item.passiveType == PassiveType.Guard && item.health > 0 && !item.silenced)) return false;
        attacker.ableAttack = false; enemy.health = Math.Max(0, enemy.health - attacker.attack);
        return true;
    }

    // 将生命值归零的角色移入墓地。
    private static void MoveDead(ExperimentPlayerState player, ExperimentCardState card, ExperimentPlayerState killer)
    {
        if (card.health > 0) return;
        player.field.Remove(card); player.grave.Add(card);
        if (killer != player) killer.killCount++;
    }

    // 判断实验状态是否已经结束。
    public static bool IsTerminal(ExperimentBattleState state)
    {
        foreach (ExperimentPlayerState player in state.players)
            if (player.health <= 0) return true;
        return false;
    }

    // 处理牌库为空时的疲劳伤害。
    public static void Draw(ExperimentPlayerState player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (player.deck.Count == 0)
            {
                player.health = Math.Max(0, player.health - 1);
                continue;
            }
            if (player.hand.Count >= 7) continue;
            ExperimentCardState card = player.deck[0];
            player.deck.RemoveAt(0);
            player.hand.Add(card);
        }
    }

    // 切换实验状态中的行动方并恢复基础费用。
    private static void EndTurn(ExperimentBattleState state, ExperimentPlayerState actor, ExperimentPlayerState enemy)
    {
        ApplyTurnEffects(actor, enemy, TriggerType.End);
        state.activePlayerId = enemy.playerId; state.turn += 1; enemy.costMax = Math.Min(GameConst.costMax, enemy.costMax + 1); enemy.cost = enemy.costMax;
        foreach (ExperimentCardState card in enemy.field) card.ableAttack = true;
        foreach (ExperimentCardState card in enemy.field) card.ableCast = true;
        Draw(enemy, 1);
        ApplyTurnEffects(enemy, actor, TriggerType.Start);
    }

    // 结算实验状态中支持的回合开始与结束效果。
    private static void ApplyTurnEffects(ExperimentPlayerState player, ExperimentPlayerState enemy, TriggerType triggerType)
    {
        foreach (ExperimentCardState card in player.field)
        {
            if (card.silenced) continue;
            foreach (ExperimentEffectState effect in card.effects)
            {
                if (effect.triggerType != triggerType || !ConditionMet(effect, player, enemy)) continue;
                if (effect.values == null || effect.values.Length == 0) continue;
                int value = effect.values[0];
                if (effect.effectType == EffectType.BuffSelf) BuffCard(card, effect.values);
                else if (effect.effectType == EffectType.Draw) Draw(player, value);
                else if (effect.effectType == EffectType.HealPlayer) player.health = Math.Min(player.healthMax, player.health + value);
                else if (effect.effectType == EffectType.AddCostMax) player.costMax = Math.Min(GameConst.costMax, player.costMax + value);
            }
        }
    }
}

