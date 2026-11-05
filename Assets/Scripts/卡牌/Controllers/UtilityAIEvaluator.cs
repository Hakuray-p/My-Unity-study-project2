using System.Collections.Generic;
using UnityEngine;

// 列出当前合法行动，用效用函数选出分数最高的一步。
// 对手未公开的手牌只看张数，不看是哪一张。
public sealed class UtilityAIEvaluator
{
    private readonly UtilityAIProfile profile;
    private BattleManager battle;
    private EffectManager effects;
    private AIController ai;
    private AIBattleObservation observation; // 这一拍的公开局面，对手手牌只有张数

    // 用一份权重配置创建评估器。
    public UtilityAIEvaluator(UtilityAIProfile aiProfile)
    {
        profile = aiProfile;
    }

    // 比较全部合法行动，返回分数最高的一个。平分时保留先列出的行动。
    public UtilityAIAction Evaluate(AIController actor, BattleManager battleManager)
    {
        ai = actor;
        battle = battleManager;
        effects = battleManager != null ? battleManager.EM : null;
        UtilityAIAction best = EndTurn();
        if (actor == null || battleManager == null) return best;

        observation = battleManager.Observe(actor);
        if (observation.HandCards != null)
        {
            foreach (CardController handCard in observation.HandCards)
            {
                if (handCard == null || handCard.cardData == null) continue;
                ConsiderHandCard(best, handCard);
            }
        }

        if (observation.FieldCards != null)
        {
            foreach (CardController fieldCard in observation.FieldCards)
            {
                if (fieldCard == null || fieldCard.cardData == null) continue;
                ConsiderFieldCard(best, fieldCard);
            }
        }

        return best;
    }

    // 给效果选目标打分。未公开的对手手牌一律 0 分，不读取牌面。
    public float ScoreSelectionTarget(CardController target, AIController actor, bool weakestAlly = false)
    {
        if (target == null || actor == null) return float.MinValue;
        bool opponent = target.player != null && target.player.playerId != actor.playerId;
        if (opponent && target.cardState == CardState.Hand) return 0f;
        if (target.cardData == null) return opponent ? float.MinValue : float.MaxValue;

        if (!opponent && target.cardState == CardState.Hand)
            return -PrintedValue(target);
        if (opponent)
            return EnemyValue(target);
        float allyValue = AllyValue(target);
        return weakestAlly ? -allyValue : allyValue;
    }

    // 弃掉若干张未知手牌的收益。只使用张数。
    public static float HiddenHandDiscardScore(int discardCount, int handCount, float resourceWeight)
    {
        if (discardCount <= 0 || handCount <= 0) return 0f;
        return Mathf.Min(discardCount, handCount) * resourceWeight * 2f;
    }

    // 手牌里的召唤和法术。
    private void ConsiderHandCard(UtilityAIAction best, CardController handCard)
    {
        if (handCard.cardData.cardType == CardType.Number && battle.CheckSummonCondition(handCard))
        {
            Consider(best, new UtilityAIAction
            {
                actionType = UtilityAIActionType.Summon,
                card = handCard,
                score = ScoreSummon(handCard),
                explanation = "场面身材、登场效果、连携，再减去费用"
            });
        }

        if (handCard.cardData.cardType != CardType.SPELL) return;
        if (!battle.CheckSpellCastCondition(handCard)) return;
        if (!TryScoreEffects(handCard, TriggerType.None, true, AfterSpell(handCard), out float effectScore)) return;
        Consider(best, new UtilityAIAction
        {
            actionType = UtilityAIActionType.CastSpell,
            card = handCard,
            score = effectScore + CurveCombo(handCard) - handCard.cardData.cost * profile.resourceWeight,
            explanation = "法术效果、费用和后续连携"
        });
    }

    // 场上的主动效果和攻击。
    private void ConsiderFieldCard(UtilityAIAction best, CardController fieldCard)
    {
        if (effects != null && effects.CanCastCard(fieldCard) &&
            TryScoreEffects(fieldCard, TriggerType.Cast, false, CurrentBoard(), out float abilityScore))
        {
            Consider(best, new UtilityAIAction
            {
                actionType = UtilityAIActionType.CastAbility,
                card = fieldCard,
                score = abilityScore,
                explanation = "主动效果的伤害、生存或连携"
            });
        }

        if (!fieldCard.ableAttack) return;
        PlayerController enemy = battle.GetEnemyPlayer(ai.playerId);
        if (enemy == null || observation == null || observation.EnemyFieldCards == null) return;
        foreach (CardController targetCard in observation.EnemyFieldCards)
        {
            if (!battle.IsAttackableTarget(targetCard)) continue;
            Consider(best, new UtilityAIAction
            {
                actionType = UtilityAIActionType.AttackCard,
                card = fieldCard,
                targetCard = targetCard,
                score = ScoreAttackCard(fieldCard, targetCard),
                explanation = "攻击伤害、击杀、守护和反击风险"
            });
        }

        if (!battle.IsAttackablePlayer(enemy)) return;
        Consider(best, new UtilityAIAction
        {
            actionType = UtilityAIActionType.AttackPlayer,
            card = fieldCard,
            score = ScoreAttackPlayer(fieldCard, enemy),
            explanation = "直接伤害，残血或斩杀时更高"
        });
    }

    // 结束回合是保底行动，分数不超过它就停手。
    private UtilityAIAction EndTurn()
    {
        return new UtilityAIAction
        {
            actionType = UtilityAIActionType.EndTurn,
            score = profile != null ? profile.endTurnBaseScore : 0f,
            explanation = "没有评分更高的合法行动"
        };
    }

    // 只在分数严格更高时替换。相等则留下先找到的行动。
    private static void Consider(UtilityAIAction best, UtilityAIAction candidate)
    {
        if (candidate.score <= best.score) return;
        best.actionType = candidate.actionType;
        best.card = candidate.card;
        best.targetCard = candidate.targetCard;
        best.score = candidate.score;
        best.explanation = candidate.explanation;
    }

    // 召唤收益：身材、守护、冲锋连携、登场效果，再扣费用和满场惩罚。
    private float ScoreSummon(CardController card)
    {
        float score = card.numberAtk * profile.fieldWeight + card.numberHp * profile.healthWeight;
        if (Count(ai.field) == 0) score += profile.fieldWeight;
        if (card.cardData.passiveType == PassiveType.Guard) score += profile.guardTargetWeight;
        if (card.cardData.passiveType == PassiveType.Rush && card.numberAtk > 0)
            score += card.numberAtk * profile.comboWeight;
        if (TryScoreEffects(card, TriggerType.Enter, false, AfterSummon(), out float effectScore))
            score += effectScore;
        int fieldAfter = Count(ai.field) + 1;
        if (fieldAfter >= 4) score -= (fieldAfter - 3) * profile.fieldWeight * 4f;
        score += CurveCombo(card);
        return score - card.cardData.cost * profile.resourceWeight;
    }

    // 攻击角色。横扫按战斗结算同样打到相邻角色。
    private float ScoreAttackCard(CardController attacker, CardController target)
    {
        float score = attacker.numberAtk * profile.attackCardWeight;
        bool lethal = target.numberHp <= attacker.numberAtk;
        if (lethal) score += profile.killTargetWeight * 3f;
        if (IsGuard(target)) score += profile.guardTargetWeight;
        score += target.numberAtk * profile.threatWeight;
        if (target.numberAtk >= attacker.numberHp) score -= profile.faceHealthRiskWeight;
        if (lethal && IsGuard(target) && HasReadyAttacker(attacker)) score += profile.comboWeight;
        if (attacker.cardData.passiveType != PassiveType.Swingle || target.player == null || target.player.field == null)
            return score;

        foreach (CardController neighbor in target.player.field.GetNeighborCards(target))
        {
            if (neighbor == null) continue;
            score += attacker.numberAtk * profile.attackCardWeight;
            if (neighbor.numberHp <= attacker.numberAtk) score += profile.killTargetWeight;
        }

        return score;
    }

    // 直接打玩家。能斩杀或对手残血时明显加分。
    private float ScoreAttackPlayer(CardController attacker, PlayerController enemy)
    {
        float score = attacker.numberAtk * profile.attackPlayerWeight;
        if (enemy.playerHealth <= attacker.numberAtk) score += profile.killTargetWeight * 5f;
        if (enemy.playerHealth <= 8) score += profile.attackPlayerWeight * 3f;
        return score;
    }

    // 按结算顺序累加效果分。条件和参数失败时，后面的效果也不会发生。
    private bool TryScoreEffects(CardController card, TriggerType triggerType, bool includeAll, BoardView view, out float score)
    {
        score = 0f;
        if (card.cardData == null || card.cardData.effects == null || effects == null) return false;
        bool usable = false;
        foreach (CardEffect effect in card.cardData.effects)
        {
            if (!includeAll && effect.triggerType != triggerType) continue;
            if (!effects.HasRequiredParameters(effect) || !ConditionMet(effect, view)) break;
            if (!TargetExists(card, effect, view)) continue;
            usable = true;
            score += ScoreEffect(card, effect, view);
        }

        return usable;
    }

    // 单个效果的效用。未知对手手牌只贡献张数。
    private float ScoreEffect(CardController card, CardEffect effect, BoardView view)
    {
        int first = Value(effect, 0);
        int second = Value(effect, 1);
        switch (effect.effectType)
        {
            case EffectType.DealDamageToEnemy:
                return first * profile.threatWeight + BestEnemy(first) + GuardBreakCombo(first, view, card);
            case EffectType.DealDamageToRandomEnemy:
                return second * first * profile.threatWeight + RandomKillScore(first, second);
            case EffectType.DamageAllEnemy:
                return AreaDamage(first, false, view) + GuardBreakCombo(first, view, card);
            case EffectType.DamageAll:
                return AreaDamage(first, true, view);
            case EffectType.DestroyEnemy:
                return profile.killTargetWeight + BestEnemy(0) + GuardBreakCombo(int.MaxValue, view, card);
            case EffectType.BuffEnemy:
                return -first * profile.threatWeight - second * profile.healthWeight + BestEnemy(0);
            case EffectType.SilenceEnemy:
            case EffectType.EnemyBackHand:
                return profile.threatWeight * 2f + BestEnemy(0);
            case EffectType.OtherBackHand:
                return EnemyCount() > 0 ? profile.threatWeight * 2f + BestEnemy(0) : -BestAlly();
            case EffectType.HealPlayer:
                return MissingHeroHealth(ai) <= 0 ? 0f : Mathf.Min(first, MissingHeroHealth(ai)) * profile.healthWeight;
            case EffectType.HealAlly:
                return BestHeal(first, 1);
            case EffectType.HealRandomAllies:
                return BestHeal(second, first);
            case EffectType.BuffSelf:
                return BuffScore(first, second, CanAttackAfterBuff(card, view) ? 1 : 0);
            case EffectType.BuffAlly:
                return BuffScore(first, second, ReadyAfter(view, card)) + BestBuffTarget(card, view, false);
            case EffectType.BuffLowHpAlly:
                return BuffScore(first, second, ReadyAfter(view, card)) + BestBuffTarget(card, view, true);
            case EffectType.BuffAlliesAll:
                return view.fieldCount * (first * profile.fieldWeight + second * profile.healthWeight) +
                    Mathf.Max(0, first) * ReadyAfter(view, card) * profile.comboWeight;
            case EffectType.Draw:
                return DrawScore(first);
            case EffectType.SearchNumberCostUp:
            case EffectType.SearchNumberTrigger:
                return profile.resourceWeight * 3f + BestSearch(effect);
            case EffectType.DigNumber:
                return BestGrave() + profile.resourceWeight;
            case EffectType.Revive:
                return BestGrave();
            case EffectType.AddCost:
                return first * profile.resourceWeight * 2f;
            case EffectType.AddCostMax:
                return ai.costMax < GameConst.costMax ? first * profile.resourceWeight * 2f : 0f;
            case EffectType.BackHandAddCost:
                return first * profile.resourceWeight * 2f - WeakestAlly();
            case EffectType.DropEnemyHand:
                return HiddenHandDiscardScore(first, EnemyHandCount(), profile.resourceWeight);
            case EffectType.DropAndDraw:
                return second * profile.resourceWeight * 3f - WeakestHandLoss(card, first);
            case EffectType.AttackAgain:
                return card.numberAtk * profile.comboWeight;
            default:
                return 0f;
        }
    }

    // 打出这张牌之后，费用还够再打另一张，记一次连携。
    private float CurveCombo(CardController played)
    {
        if (observation == null || observation.HandCards == null || played.cardData == null) return 0f;
        int remaining = observation.Cost - played.cardData.cost;
        foreach (CardController card in observation.HandCards)
        {
            if (card == null || card == played || card.cardData == null) continue;
            if (card.cardData.cost <= remaining) return profile.comboWeight;
        }

        return 0f;
    }

    // 强化攻击力，并且场上还有能攻击的角色时，记入连携。
    private float BuffScore(int attack, int health, int attackers)
    {
        return attack * profile.fieldWeight + health * profile.healthWeight +
            Mathf.Max(0, attack) * attackers * profile.comboWeight;
    }

    // 群体伤害。召唤预览要把新上场的自己也算进友方。
    private float AreaDamage(int damage, bool includeAllies, BoardView view)
    {
        float score = 0f;
        foreach (CardController enemy in EnemyCards())
        {
            score += damage * profile.threatWeight;
            if (enemy.numberHp <= damage) score += profile.killTargetWeight;
        }

        if (!includeAllies) return score;
        foreach (CardController ally in AllyCards())
            score -= damage * profile.faceHealthRiskWeight;
        if (view.countsSummon) score -= damage * profile.faceHealthRiskWeight;
        return score;
    }

    // 随机伤害能击倒的人数有限，只按较少的一边加击杀分。
    private float RandomKillScore(int count, int damage)
    {
        int dying = 0;
        foreach (CardController enemy in EnemyCards())
        {
            if (enemy.numberHp <= damage) dying++;
        }

        return Mathf.Min(count, dying) * profile.killTargetWeight;
    }

    // 清掉守护后，其余还能攻击的角色可以接着打脸。
    private float GuardBreakCombo(int damage, BoardView view, CardController card)
    {
        bool breaksGuard = false;
        foreach (CardController enemy in EnemyCards())
        {
            if (IsGuard(enemy) && enemy.numberHp <= damage) breaksGuard = true;
        }

        if (!breaksGuard || ReadyAfter(view, card) <= 0) return 0f;
        return profile.comboWeight;
    }

    // 强化之后这张卡还能不能马上攻击。冲锋召唤在登场效果之后可以攻击。
    private static bool CanAttackAfterBuff(CardController card, BoardView view)
    {
        if (card.ableAttack && card.numberAtk > 0) return true;
        return view.countsSummon && card.cardData.passiveType == PassiveType.Rush && card.numberAtk > 0;
    }

    // 算上刚召唤、带冲锋的自己。
    private int ReadyAfter(BoardView view, CardController card)
    {
        int ready = ReadyAttackerCount();
        if (view.countsSummon && card.cardData.passiveType == PassiveType.Rush && card.numberAtk > 0)
            ready++;
        return ready;
    }

    // 强化目标。低血强化只看生命不超过 2 的角色。
    private float BestBuffTarget(CardController card, BoardView view, bool lowHealthOnly)
    {
        float best = 0f;
        foreach (CardController ally in AllyCards())
        {
            if (lowHealthOnly && ally.numberHp > 2) continue;
            best = Mathf.Max(best, AllyValue(ally));
        }

        if (!view.countsSummon) return best;
        if (lowHealthOnly && card.numberHp > 2) return best;
        return Mathf.Max(best, card.numberAtk * profile.fieldWeight);
    }

    // 抽牌。牌库不够时，后面的抽牌会变成疲劳伤害。
    private float DrawScore(int drawCount)
    {
        int deckCount = observation != null ? observation.DeckCount : 0;
        int fromDeck = Mathf.Min(drawCount, deckCount);
        float score = fromDeck * profile.resourceWeight * 3f;
        int fatigue = ai.fatigueLevel;
        for (int i = fromDeck; i < drawCount; i++)
        {
            fatigue++;
            score -= fatigue * profile.healthWeight;
        }

        return score;
    }

    // 治疗最缺血的友方。治疗量不超过缺口。
    private float BestHeal(int heal, int count)
    {
        if (heal <= 0 || count <= 0) return 0f;
        var missing = new List<int>();
        foreach (CardController ally in AllyCards())
            missing.Add(Mathf.Max(0, ally.numberHpMax - ally.numberHp));
        missing.Sort();
        float score = 0f;
        int used = 0;
        for (int i = missing.Count - 1; i >= 0 && used < count; i--)
        {
            if (missing[i] <= 0) break;
            score += Mathf.Min(heal, missing[i]) * profile.healthWeight;
            used++;
        }

        return score;
    }

    // 弃掉自己最不值钱的手牌。正在打出的那张已经不在手里。
    private float WeakestHandLoss(CardController excluded, int discardCount)
    {
        if (discardCount <= 0 || observation == null || observation.HandCards == null) return 0f;
        var values = new List<float>();
        foreach (CardController card in observation.HandCards)
        {
            if (card == null || card == excluded || card.cardData == null) continue;
            values.Add(PrintedValue(card));
        }

        values.Sort();
        float loss = 0f;
        int count = Mathf.Min(discardCount, values.Count);
        for (int i = 0; i < count; i++) loss += values[i];
        return loss;
    }

    // 弹回最弱的友方，损失按它的场面价值算。
    private float WeakestAlly()
    {
        float weakest = float.MaxValue;
        bool found = false;
        foreach (CardController ally in AllyCards())
        {
            weakest = Mathf.Min(weakest, AllyValue(ally));
            found = true;
        }

        return found ? weakest : 0f;
    }

    // 敌方场上最值得处理的目标。
    private float BestEnemy(int damage)
    {
        float best = 0f;
        foreach (CardController enemy in EnemyCards())
        {
            float score = enemy.numberAtk * profile.threatWeight;
            if (damage > 0 && enemy.numberHp <= damage) score += profile.killTargetWeight;
            if (IsGuard(enemy)) score += profile.guardTargetWeight;
            best = Mathf.Max(best, score);
        }

        return best;
    }

    // 友方场上最有价值的目标。
    private float BestAlly()
    {
        float best = 0f;
        foreach (CardController ally in AllyCards())
            best = Mathf.Max(best, AllyValue(ally));
        return best;
    }

    // 自己墓地里最值得拿回来的角色。
    private float BestGrave()
    {
        float best = 0f;
        if (ai.graveCards == null) return best;
        foreach (CardController card in ai.graveCards)
        {
            if (card == null || card.cardData == null || card.cardData.cardType != CardType.Number) continue;
            best = Mathf.Max(best, card.cardData.attack * profile.fieldWeight + card.cardData.health * profile.healthWeight);
        }

        return best;
    }

    // 自己牌库里符合检索条件的最好角色。不查看对手牌库。
    private float BestSearch(CardEffect effect)
    {
        float best = 0f;
        if (ai.deckCards == null) return best;
        foreach (CardController card in ai.deckCards)
        {
            if (card == null || card.cardData == null || card.cardData.cardType != CardType.Number) continue;
            if (!SearchMatches(card, effect)) continue;
            best = Mathf.Max(best, card.cardData.attack * profile.fieldWeight + card.cardData.health * profile.healthWeight);
        }

        return best;
    }

    // 检索条件：费用下限，或指定触发时点。
    private static bool SearchMatches(CardController card, CardEffect effect)
    {
        if (effect.effectType == EffectType.SearchNumberCostUp)
            return card.cardData.cost >= Value(effect, 0);
        if (effect.effectType == EffectType.SearchNumberTrigger)
            return card.cardData.HasEffect((TriggerType)Value(effect, 0));
        return false;
    }

    // 效果实际有没有对象。没有对象时这一条不加分，但不会打断后面的效果。
    private bool TargetExists(CardController card, CardEffect effect, BoardView view)
    {
        switch (effect.effectType)
        {
            case EffectType.DealDamageToEnemy:
            case EffectType.BuffEnemy:
            case EffectType.DestroyEnemy:
            case EffectType.SilenceEnemy:
            case EffectType.EnemyBackHand:
            case EffectType.DealDamageToRandomEnemy:
            case EffectType.DamageAllEnemy:
                return EnemyCount() > 0;
            case EffectType.DamageAll:
                return view.fieldCount > 0 || EnemyCount() > 0;
            case EffectType.BuffAlly:
            case EffectType.BuffAlliesAll:
            case EffectType.BackHandAddCost:
                return view.fieldCount > 0;
            case EffectType.HealAlly:
            case EffectType.HealRandomAllies:
                return HasWoundedAlly();
            case EffectType.OtherBackHand:
                return OtherAllies(card, view) > 0 || EnemyCount() > 0;
            case EffectType.DigNumber:
                return HasGraveNumber();
            case EffectType.Revive:
                return view.fieldCount < GameConst.fieldMax && HasGraveNumber();
            case EffectType.SearchNumberCostUp:
            case EffectType.SearchNumberTrigger:
                return HasSearchMatch(effect);
            case EffectType.BuffLowHpAlly:
                return HasLowHealthAlly();
            case EffectType.DropEnemyHand:
                return Value(effect, 0) > 0 && EnemyHandCount() > 0;
            case EffectType.DropAndDraw:
                return Value(effect, 0) > 0;
            case EffectType.HealPlayer:
                return MissingHeroHealth(ai) > 0 && Value(effect, 0) > 0;
            case EffectType.Draw:
                return Value(effect, 0) > 0;
            case EffectType.AddCost:
                return Value(effect, 0) > 0;
            case EffectType.AddCostMax:
                return ai.costMax < GameConst.costMax && Value(effect, 0) > 0;
            default:
                return true;
        }
    }

    // 零攻零血的检索目标也算找得到，不能只靠分数判断。
    private bool HasSearchMatch(CardEffect effect)
    {
        if (ai.deckCards == null) return false;
        foreach (CardController card in ai.deckCards)
        {
            if (card != null && card.cardData != null && card.cardData.cardType == CardType.Number && SearchMatches(card, effect))
                return true;
        }

        return false;
    }

    // 发动条件按“这步已经做完”的场面判断，和结算时一致。
    private bool ConditionMet(CardEffect effect, BoardView view)
    {
        switch (effect.effectCondition)
        {
            case ConditionType.None:
                return true;
            case ConditionType.TwoNumber:
                return view.fieldCount == 2;
            case ConditionType.ThreeMoreHand:
                return view.handCount >= 3;
            case ConditionType.HasEnemy:
                return EnemyCount() > 0;
            case ConditionType.HasAlly:
                return view.fieldCount > 0;
            case ConditionType.HasDiedNumber:
                return HasGraveNumber();
            default:
                return true;
        }
    }

    // 当前场面，还没把这一步算进去。
    private BoardView CurrentBoard()
    {
        return new BoardView { fieldCount = Count(ai.field), handCount = HandCount(ai), countsSummon = false };
    }

    // 召唤已经上场、也已经离开手牌。
    private BoardView AfterSummon()
    {
        return new BoardView
        {
            fieldCount = Count(ai.field) + 1,
            handCount = Mathf.Max(0, HandCount(ai) - 1),
            countsSummon = true
        };
    }

    // 法术打出后离开手牌，场上人数不变。
    private BoardView AfterSpell(CardController spell)
    {
        return new BoardView
        {
            fieldCount = Count(ai.field),
            handCount = Mathf.Max(0, HandCount(ai) - (spell.cardState == CardState.Hand ? 1 : 0)),
            countsSummon = false
        };
    }

    // 除自己以外的友方数量。召唤预览里，新角色还不能当作“其他友方”。
    private int OtherAllies(CardController card, BoardView view)
    {
        bool selfOnField = view.countsSummon || card.cardState == CardState.Field;
        return selfOnField ? Mathf.Max(0, view.fieldCount - 1) : view.fieldCount;
    }

    // 场上除攻击者外，还有没有能继续攻击的角色。
    private bool HasReadyAttacker(CardController except)
    {
        foreach (CardController ally in AllyCards())
        {
            if (ally != except && ally.ableAttack && ally.numberAtk > 0) return true;
        }

        return false;
    }

    // 当前还能攻击的友方数量。
    private int ReadyAttackerCount()
    {
        int count = 0;
        foreach (CardController ally in AllyCards())
        {
            if (ally.ableAttack && ally.numberAtk > 0) count++;
        }

        return count;
    }

    // 友方有没有受伤角色。
    private bool HasWoundedAlly()
    {
        foreach (CardController ally in AllyCards())
        {
            if (ally.numberHp < ally.numberHpMax) return true;
        }

        return false;
    }

    // 友方有没有生命不超过 2 的角色。
    private bool HasLowHealthAlly()
    {
        foreach (CardController ally in AllyCards())
        {
            if (ally.numberHp <= 2) return true;
        }

        return false;
    }

    // 自己墓地里有没有角色。
    private bool HasGraveNumber()
    {
        if (ai.graveCards == null) return false;
        foreach (CardController card in ai.graveCards)
        {
            if (card != null && card.cardData != null && card.cardData.cardType == CardType.Number) return true;
        }

        return false;
    }

    // 对手手牌张数。只向观察要张数，不读取牌面。
    private int EnemyHandCount()
    {
        return observation != null ? observation.EnemyHandCount : 0;
    }

    // 对手场上的角色数量。
    private int EnemyCount()
    {
        int count = 0;
        foreach (CardController enemy in EnemyCards()) count++;
        return count;
    }

    // 对手场上的角色。牌面来自公开观察，不含对手手牌。
    private IEnumerable<CardController> EnemyCards()
    {
        IReadOnlyList<CardController> cards = observation != null ? observation.EnemyFieldCards : null;
        if (cards == null) yield break;
        foreach (CardController card in cards)
        {
            if (card != null) yield return card;
        }
    }

    // 自己场上的角色。
    private IEnumerable<CardController> AllyCards()
    {
        IReadOnlyList<CardController> cards = observation != null ? observation.FieldCards : null;
        if (cards == null) yield break;
        foreach (CardController card in cards)
        {
            if (card != null) yield return card;
        }
    }

    // 场上角色的当前价值。
    private float AllyValue(CardController target)
    {
        int attack = target.cardState == CardState.Field ? target.numberAtk : target.cardData.attack;
        int health = target.cardState == CardState.Field ? target.numberHp : target.cardData.health;
        int healthMax = target.cardState == CardState.Field ? target.numberHpMax : target.cardData.health;
        float score = attack * profile.fieldWeight + Mathf.Max(0, healthMax - health) * profile.healthWeight;
        if (IsGuard(target)) score += profile.guardTargetWeight;
        return score;
    }

    // 敌方场上角色的威胁。
    private float EnemyValue(CardController target)
    {
        int attack = target.cardState == CardState.Field ? target.numberAtk : target.cardData.attack;
        int health = target.cardState == CardState.Field ? target.numberHp : target.cardData.health;
        float score = attack * profile.threatWeight + profile.killTargetWeight / (1f + Mathf.Max(0, health));
        if (IsGuard(target)) score += profile.guardTargetWeight;
        return score;
    }

    // 手牌、牌库、墓地里的印刷价值，用来决定留哪张、弃哪张。
    private float PrintedValue(CardController target)
    {
        float score = target.cardData.cost * profile.resourceWeight;
        if (target.cardData.cardType != CardType.Number) return score;
        score += target.cardData.attack * profile.fieldWeight + target.cardData.health * profile.healthWeight;
        if (target.cardData.passiveType == PassiveType.Guard) score += profile.guardTargetWeight;
        return score;
    }

    // 有效守护才会挡住攻击。
    private static bool IsGuard(CardController card)
    {
        return card != null && card.cardData != null && card.cardData.passiveType == PassiveType.Guard && !card.isSilence;
    }

    // 主角还缺多少血。
    private static int MissingHeroHealth(PlayerController player)
    {
        if (player == null) return 0;
        return Mathf.Max(0, player.playerHealthMax - player.playerHealth);
    }

    // 读取效果参数，缺了就当 0。
    private static int Value(CardEffect effect, int index)
    {
        if (effect.effectValue == null || index < 0 || index >= effect.effectValue.Length) return 0;
        return effect.effectValue[index];
    }

    // 场上人数。当前这一方用观察里的公开人数。
    private int Count(FieldController field)
    {
        if (observation != null && ai != null && field == ai.field) return observation.FieldCount;
        if (field == null || field.cards == null) return 0;
        return field.cards.Count;
    }

    // 自己的手牌张数。当前这一方用观察里的张数，不另数一遍。
    private int HandCount(PlayerController player)
    {
        if (observation != null && player == ai) return observation.HandCount;
        if (player == null || player.hands == null || player.hands.handCards == null) return 0;
        return player.hands.handCards.Count;
    }

    // 评估效果时使用的场面人数。
    private struct BoardView
    {
        public int fieldCount; // 这一步结算后的友方人数
        public int handCount; // 这一步结算后的手牌数
        public bool countsSummon; // 这次行动会先把角色召唤上场
    }
}
