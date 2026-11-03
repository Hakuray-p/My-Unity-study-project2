using System.Collections.Generic;
using UnityEngine;

// 生成并比较当前战场上的规则型效用行动。
public sealed class UtilityAIEvaluator
{
    private readonly UtilityAIProfile profile;

    // 使用指定偏好创建行动评估器。
    public UtilityAIEvaluator(UtilityAIProfile aiProfile)
    {
        profile = aiProfile;
    }

    // 选择当前评分最高的合法行动。
    public UtilityAIAction Evaluate(AIController ai)
    {
        PlayerController enemyPlayer = GM.Ins.BM.GetEnemyPlayer(ai.playerId);
        UtilityAIAction bestAction = new UtilityAIAction
        {
            actionType = UtilityAIActionType.EndTurn,
            score = profile.endTurnBaseScore,
            explanation = "没有评分更高的合法行动"
        };

        foreach (CardController handCard in ai.hands.handCards)
        {
            if (handCard.cardData.cardType == CardType.MUMBER && GM.Ins.BM.CheckSummonCondition(handCard))
            {
                Consider(bestAction, new UtilityAIAction
                {
                    actionType = UtilityAIActionType.Summon,
                    card = handCard,
                    score = ScoreSummon(ai, handCard),
                    explanation = "场面身材与登场效果收益减去费用"
                });
            }

            if (handCard.cardData.cardType == CardType.SPELL &&
                GM.Ins.BM.CheckSpellCastCondition(handCard) &&
                HasUsableEffects(ai, handCard, TriggerType.None))
            {
                Consider(bestAction, new UtilityAIAction
                {
                    actionType = UtilityAIActionType.CastSpell,
                    card = handCard,
                    score = ScoreSpell(ai, handCard),
                    explanation = "法术效果收益减去费用"
                });
            }
        }

        foreach (CardController fieldCard in ai.field.cards)
        {
            if (GM.Ins.BM.EM.CanCastCard(fieldCard) && HasUsableEffects(ai, fieldCard, TriggerType.Cast))
            {
                Consider(bestAction, new UtilityAIAction
                {
                    actionType = UtilityAIActionType.CastAbility,
                    card = fieldCard,
                    score = ScoreAbility(ai, fieldCard),
                    explanation = "主动效果收益与场上角色价值"
                });
            }

            if (!fieldCard.ableAttack) continue;
            foreach (CardController targetCard in enemyPlayer.field.cards)
            {
                if (!GM.Ins.BM.IsAttackableTarget(targetCard)) continue;
                Consider(bestAction, new UtilityAIAction
                {
                    actionType = UtilityAIActionType.AttackCard,
                    card = fieldCard,
                    targetCard = targetCard,
                    score = ScoreAttackCard(fieldCard, targetCard),
                    explanation = "攻击力、击杀机会、守护和反击风险"
                });
            }

            if (GM.Ins.BM.IsAttackablePlayer(enemyPlayer))
            {
                Consider(bestAction, new UtilityAIAction
                {
                    actionType = UtilityAIActionType.AttackPlayer,
                    card = fieldCard,
                    score = ScoreAttackPlayer(fieldCard, enemyPlayer),
                    explanation = "直接伤害与终结机会"
                });
            }
        }

        return bestAction;
    }

    // 按效果结算规则检查卡牌是否至少有一项可执行效果。
    private bool HasUsableEffects(AIController ai, CardController card, TriggerType triggerType)
    {
        bool hasUsableEffect = false;
        foreach (CardEffect effect in card.cardData.effects)
        {
            if (effect.triggerType != triggerType) continue;
            if (!HasRequiredParameters(effect) || !HasConditionTarget(ai, effect)) return hasUsableEffect;
            if (HasEffectTarget(ai, card, effect)) hasUsableEffect = true;
        }

        return hasUsableEffect;
    }

    // 检查效果条件对应的状态是否满足。
    private bool HasConditionTarget(AIController ai, CardEffect effect)
    {
        PlayerController enemyPlayer = GM.Ins.BM.GetEnemyPlayer(ai.playerId);
        switch (effect.effectCondition)
        {
            case ConditionType.None:
                return true;
            case ConditionType.TwoMumber:
                return ai.field.cards.Count == 2;
            case ConditionType.ThreeMoreHand:
                return ai.hands.handCards.Count >= 3;
            case ConditionType.HasEnemy:
                return enemyPlayer.field.cards.Count > 0;
            case ConditionType.HasAlly:
                return ai.field.cards.Count > 0;
            case ConditionType.HasDiedMumber:
                return HasGraveMumber(ai);
            default:
                return true;
        }
    }

    // 检查效果实际需要的目标是否存在。
    private bool HasEffectTarget(AIController ai, CardController card, CardEffect effect)
    {
        PlayerController enemyPlayer = GM.Ins.BM.GetEnemyPlayer(ai.playerId);
        switch (effect.effectType)
        {
            case EffectType.DealDamageToEnemy:
            case EffectType.BuffEnemy:
            case EffectType.DestoryEnemy:
            case EffectType.SlienceEnemy:
            case EffectType.EnemyBackHand:
            case EffectType.DealDamageToRandomEnemy:
            case EffectType.DamageAllEnemy:
                return enemyPlayer.field.cards.Count > 0;
            case EffectType.DamageAll:
                return ai.field.cards.Count > 0 || enemyPlayer.field.cards.Count > 0;
            case EffectType.BuffAlly:
            case EffectType.BuffAlliesAll:
            case EffectType.BackHandAddCost:
                return ai.field.cards.Count > 0;
            case EffectType.HealAlly:
            case EffectType.HeallRandomAllies:
                return HasWoundedAlly(ai);
            case EffectType.OtherBackHand:
                return ai.field.cards.Count > (card.cardState == CardState.Field ? 1 : 0) ||
                    enemyPlayer.field.cards.Count > 0;
            case EffectType.DigMumber:
                return HasGraveMumber(ai);
            case EffectType.Revive:
                return !ai.field.IsFull && HasGraveMumber(ai);
            case EffectType.SearchMumberCostUp:
                return HasSearchableMumber(ai, GetEffectValue(effect, 0));
            case EffectType.SearchMumberTrigger:
                return HasSearchableTriggerMumber(ai, (TriggerType)GetEffectValue(effect, 0));
            case EffectType.BuffLowHpAlly:
                foreach (CardController ally in ai.field.cards)
                {
                    if (ally.mumberHp <= 2) return true;
                }

                return false;
            case EffectType.DropEnemyHand:
                return GetEffectValue(effect, 0) > 0 && enemyPlayer.hands.handCards.Count > 0;
            case EffectType.DropAndDraw:
                return GetEffectValue(effect, 0) > 0 &&
                    ai.hands.handCards.Count >= GetEffectValue(effect, 0);
            case EffectType.HealPlayer:
                return HasHealPlayerTarget(ai, enemyPlayer, effect);
            default:
                return true;
        }
    }

    // 检查效果参数是否满足结算器的要求。
    private static bool HasRequiredParameters(CardEffect effect)
    {
        int count = effect.effectValue == null ? 0 : effect.effectValue.Length;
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

    // 使用 AI 所属玩家判断目标阵营后评估目标。
    public float ScoreTargetForAI(CardController target, int effectValue, AIController ai)
    {
        bool targetIsEnemy = target.player.playerId != ai.playerId;
        return ScoreTargetValue(target, targetIsEnemy, effectValue);
    }

    // 计算单个目标的收益。
    private float ScoreTargetValue(CardController target, bool enemyTarget, int effectValue)
    {
        if (target == null || target.cardData == null) return float.MinValue;
        float attack = target.mumberAtk > 0 ? target.mumberAtk : target.cardData.attack;
        if (enemyTarget)
        {
            float score = attack * profile.threatWeight;
            if (effectValue > 0 && target.mumberHp <= effectValue) score += profile.killTargetWeight;
            if (target.cardData.passiveType == PassiveType.Guard && !target.isSlience)
                score += profile.guardTargetWeight;
            return score;
        }

        float missingHealth = Mathf.Max(0, target.mumberHpMax - target.mumberHp);
        float allyScore = attack * profile.fieldWeight + missingHealth * profile.healthWeight;
        if (target.cardData.passiveType == PassiveType.Guard && !target.isSlience)
            allyScore += profile.guardTargetWeight;
        if (effectValue > 0)
        {
            allyScore += Mathf.Min(missingHealth, effectValue) * profile.healthWeight * 4f;
            if (missingHealth <= 0) allyScore -= profile.healthWeight * 4f;
        }
        return allyScore;
    }

    // 用更高评分的行动替换当前选择。
    private static void Consider(UtilityAIAction bestAction, UtilityAIAction candidate)
    {
        if (candidate.score > bestAction.score) Copy(candidate, bestAction);
    }

    // 将候选行动写入最佳行动对象。
    private static void Copy(UtilityAIAction source, UtilityAIAction destination)
    {
        destination.actionType = source.actionType;
        destination.card = source.card;
        destination.targetCard = source.targetCard;
        destination.score = source.score;
        destination.explanation = source.explanation;
    }

    // 评估召唤角色卡的收益。
    private float ScoreSummon(AIController ai, CardController card)
    {
        float score = card.mumberAtk * profile.fieldWeight + card.mumberHp * profile.healthWeight;
        score += ai.field.cards.Count == 0 ? profile.fieldWeight : 0f;
        score += card.cardData.passiveType == PassiveType.Guard ? profile.guardTargetWeight : 0f;
        score += ScoreEffects(card, ai, TriggerType.Enter);
        if (ai.field.cards.Count >= 4)
            score -= (ai.field.cards.Count - 3) * profile.fieldWeight * 4f;
        return score - card.cardData.cost * profile.resourceWeight;
    }

    // 评估施放法术的收益。
    private float ScoreSpell(AIController ai, CardController card)
    {
        return ScoreEffects(card, ai, TriggerType.None) - card.cardData.cost * profile.resourceWeight;
    }

    // 评估发动场上角色技能的收益。
    private float ScoreAbility(AIController ai, CardController card)
    {
        return ScoreEffects(card, ai, TriggerType.Cast) + card.mumberAtk * profile.fieldWeight;
    }

    // 评估攻击敌方角色的收益。
    private float ScoreAttackCard(CardController attacker, CardController target)
    {
        float score = attacker.mumberAtk * profile.attackCardWeight;
        score += target.mumberHp <= attacker.mumberAtk ? profile.killTargetWeight * 3f : 0f;
        score += target.cardData.passiveType == PassiveType.Guard ? profile.guardTargetWeight : 0f;
        score += target.mumberAtk * profile.threatWeight;
        score -= target.mumberAtk >= attacker.mumberHp ? profile.faceHealthRiskWeight : 0f;
        return score;
    }

    // 评估直接攻击敌方玩家的收益。
    private float ScoreAttackPlayer(CardController attacker, PlayerController enemyPlayer)
    {
        float score = attacker.mumberAtk * profile.attackPlayerWeight;
        score += enemyPlayer.playerHealth <= attacker.mumberAtk ? profile.killTargetWeight * 5f : 0f;
        score += enemyPlayer.playerHealth <= 8 ? profile.attackPlayerWeight * 3f : 0f;
        return score;
    }

    // 根据卡牌效果估算行动收益。
    private float ScoreEffects(CardController card, AIController ai, TriggerType triggerType)
    {
        PlayerController enemyPlayer = GM.Ins.BM.GetEnemyPlayer(ai.playerId);
        float score = 0f;
        foreach (CardEffect effect in card.cardData.effects)
        {
            if (effect.triggerType != triggerType) continue;
            if (!HasRequiredParameters(effect) || !HasConditionTarget(ai, effect)) break;
            if (!HasEffectTarget(ai, card, effect)) continue;
            int value = GetEffectValue(effect, 0);
            switch (effect.effectType)
            {
                case EffectType.DealDamageToEnemy:
                    score += value * profile.threatWeight + ScoreBestEnemyTarget(ai, value);
                    break;
                case EffectType.DealDamageToRandomEnemy:
                    score += GetEffectValue(effect, 0) * GetEffectValue(effect, 1) * profile.threatWeight;
                    break;
                case EffectType.DamageAllEnemy:
                    score += value * enemyPlayer.field.cards.Count * profile.threatWeight;
                    break;
                case EffectType.DamageAll:
                    score += value * enemyPlayer.field.cards.Count * profile.threatWeight;
                    score -= value * ai.field.cards.Count * profile.faceHealthRiskWeight;
                    break;
                case EffectType.DestoryEnemy:
                    score += profile.killTargetWeight + ScoreBestEnemyTarget(ai, 0);
                    break;
                case EffectType.BuffEnemy:
                    score += -GetEffectValue(effect, 0) * profile.threatWeight;
                    score += -GetEffectValue(effect, 1) * profile.healthWeight;
                    score += ScoreBestEnemyTarget(ai, 0);
                    break;
                case EffectType.SlienceEnemy:
                    score += profile.threatWeight * 2f + ScoreBestEnemyTarget(ai, 0);
                    break;
                case EffectType.EnemyBackHand:
                case EffectType.OtherBackHand:
                    score += profile.threatWeight * 2f + ScoreBestEnemyTarget(ai, 0);
                    break;
                case EffectType.HealPlayer:
                    score += ScoreHealPlayer(ai, enemyPlayer, effect);
                    break;
                case EffectType.HealAlly:
                case EffectType.HeallRandomAllies:
                    score += ScoreBestAllyTarget(ai, value);
                    break;
                case EffectType.BuffSelf:
                    score += value * profile.fieldWeight + GetEffectValue(effect, 1) * profile.healthWeight;
                    break;
                case EffectType.BuffAlly:
                    score += GetEffectValue(effect, 0) * profile.fieldWeight +
                        GetEffectValue(effect, 1) * profile.healthWeight + ScoreBestAllyTarget(ai, 0);
                    break;
                case EffectType.BuffAlliesAll:
                    score += ai.field.cards.Count * (GetEffectValue(effect, 0) * profile.fieldWeight +
                        GetEffectValue(effect, 1) * profile.healthWeight);
                    break;
                case EffectType.BuffLowHpAlly:
                    score += GetEffectValue(effect, 0) * profile.fieldWeight +
                        GetEffectValue(effect, 1) * profile.healthWeight + ScoreBestLowHealthAlly(ai);
                    break;
                case EffectType.Draw:
                    score += value * profile.resourceWeight * 3f;
                    break;
                case EffectType.SearchMumberCostUp:
                case EffectType.SearchMumberTrigger:
                    score += profile.resourceWeight * 3f;
                    break;
                case EffectType.DigMumber:
                    score += ai.graveCards.Count * profile.resourceWeight + ScoreBestGraveMumber(ai);
                    break;
                case EffectType.Revive:
                    score += ai.graveCards.Count * profile.fieldWeight + ScoreBestGraveMumber(ai);
                    break;
                case EffectType.AddCost:
                    score += Mathf.Min(value, ai.costMax - ai.cost) * profile.resourceWeight * 2f;
                    break;
                case EffectType.AddCostMax:
                    score += ai.costMax < GameConst.costMax ? value * profile.resourceWeight * 2f : 0f;
                    break;
                case EffectType.BackHandAddCost:
                    score += profile.resourceWeight + ScoreBestAllyTarget(ai, 0);
                    break;
                case EffectType.DropEnemyHand:
                    score += Mathf.Min(value, enemyPlayer.hands.handCards.Count) * profile.resourceWeight * 2f;
                    score += ScoreKnownEnemyHand(ai, value) * profile.threatWeight;
                    break;
                case EffectType.DropAndDraw:
                    score += (GetEffectValue(effect, 1) - value) * profile.resourceWeight * 2f;
                    break;
                case EffectType.AttackAgain:
                    score += profile.attackPlayerWeight;
                    break;
            }
        }

        return score;
    }

    // 评估玩家已经公开的手牌威胁。
    private float ScoreKnownEnemyHand(AIController ai, int discardCount)
    {
        PlayerController enemyPlayer = GM.Ins.BM.GetEnemyPlayer(ai.playerId);
        float score = 0f;
        foreach (CardController card in enemyPlayer.hands.handCards)
        {
            if (!card.isPublicToOpponent || card.cardData == null) continue;
            score += card.cardData.cardType == CardType.MUMBER
                ? card.cardData.attack * profile.fieldWeight + card.cardData.health * profile.healthWeight
                : card.cardData.cost * profile.resourceWeight;
        }

        int handCount = enemyPlayer.hands.handCards.Count;
        return handCount == 0 ? 0f : score * Mathf.Min(discardCount, handCount) / handCount;
    }

    // 评估敌方场上最有价值的目标。
    private float ScoreBestEnemyTarget(AIController ai, int effectValue)
    {
        float bestScore = 0f;
        foreach (CardController target in GM.Ins.BM.GetEnemyPlayer(ai.playerId).field.cards)
        {
            bestScore = Mathf.Max(bestScore, ScoreTargetForAI(target, effectValue, ai));
        }

        return bestScore;
    }

    // 评估己方场上最有价值的目标。
    private float ScoreBestAllyTarget(AIController ai, int effectValue)
    {
        float bestScore = 0f;
        foreach (CardController target in ai.field.cards)
        {
            bestScore = Mathf.Max(bestScore, ScoreTargetForAI(target, effectValue, ai));
        }

        return bestScore;
    }

    // 评估低血量友军的强化收益。
    private float ScoreBestLowHealthAlly(AIController ai)
    {
        float bestScore = 0f;
        foreach (CardController target in ai.field.cards)
        {
            if (target.mumberHp <= 2)
                bestScore = Mathf.Max(bestScore, target.mumberAtk * profile.fieldWeight);
        }

        return bestScore;
    }

    // 评估墓地中最有价值的角色。
    private float ScoreBestGraveMumber(AIController ai)
    {
        float bestScore = 0f;
        foreach (CardController target in ai.graveCards)
        {
            if (target.cardData.cardType != CardType.MUMBER) continue;
            bestScore = Mathf.Max(bestScore, target.cardData.attack * profile.fieldWeight +
                target.cardData.health * profile.healthWeight);
        }

        return bestScore;
    }

    // 检查己方是否存在受伤角色。
    private static bool HasWoundedAlly(AIController ai)
    {
        foreach (CardController ally in ai.field.cards)
        {
            if (ally.mumberHp < ally.mumberHpMax) return true;
        }

        return false;
    }

    // 检查墓地是否存在角色。
    private static bool HasGraveMumber(AIController ai)
    {
        foreach (CardController card in ai.graveCards)
        {
            if (card.cardData.cardType == CardType.MUMBER) return true;
        }

        return false;
    }

    // 检查牌库中是否存在满足费用的角色。
    private static bool HasSearchableMumber(AIController ai, int cost)
    {
        foreach (CardController card in ai.deckCards)
        {
            if (card.cardData.cardType == CardType.MUMBER && card.cardData.cost >= cost) return true;
        }

        return false;
    }

    // 检查牌库中是否存在满足触发时点的角色。
    private static bool HasSearchableTriggerMumber(AIController ai, TriggerType triggerType)
    {
        foreach (CardController card in ai.deckCards)
        {
            if (card.cardData.cardType == CardType.MUMBER && card.cardData.HasEffect(triggerType)) return true;
        }

        return false;
    }

    // 检查治疗主角效果是否存在有效目标。
    private static bool HasHealPlayerTarget(AIController ai, PlayerController enemyPlayer, CardEffect effect)
    {
        int target = GetEffectValue(effect, 1);
        if ((target == 0 || target == 2) && ai.playerHealth < ai.playerHealthMax) return true;
        return (target == 1 || target == 2) && enemyPlayer.playerHealth < enemyPlayer.playerHealthMax;
    }

    // 计算治疗主角效果的收益。
    private float ScoreHealPlayer(AIController ai, PlayerController enemyPlayer, CardEffect effect)
    {
        int target = GetEffectValue(effect, 1);
        int heal = GetEffectValue(effect, 0);
        float score = 0f;
        if (target == 0 || target == 2)
            score += Mathf.Min(heal, ai.playerHealthMax - ai.playerHealth) * profile.healthWeight;
        if (target == 1 || target == 2)
            score -= Mathf.Min(heal, enemyPlayer.playerHealthMax - enemyPlayer.playerHealth) * profile.healthWeight;
        return score;
    }

    // 读取效果参数，参数缺失时返回默认值。
    private static int GetEffectValue(CardEffect effect, int index)
    {
        if (effect.effectValue == null || index < 0 || index >= effect.effectValue.Length) return 0;
        return effect.effectValue[index];
    }
}
