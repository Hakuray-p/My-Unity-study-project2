using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// 电脑对手。每 1.5 秒在结算完成后重新评估一步，执行当前效用最高的合法行动。
public class AIController : PlayerController
{
    private bool isStarted; // 本回合是否已经开始行动
    private float timer; // 行动间隔计时
    private BattleManager battle;
    private EffectManager effects;
    private PracticeTutorialController tutorial;
    [SerializeField] private UtilityAIProfile utilityProfile; // 可以在 Inspector 里换成另一份偏好
    private UtilityAIEvaluator utilityEvaluator;
    private readonly List<UtilityAIDecisionLog> decisionLogs = new List<UtilityAIDecisionLog>();

    public IReadOnlyList<UtilityAIDecisionLog> DecisionLogs => decisionLogs;

    // 战斗服务和评估器都准备好。评估器缺失时补一份默认权重。
    private void Awake()
    {
        BindBattleServices();
        EnsureEvaluator();
    }

    private void OnEnable()
    {
        BindBattleServices();
    }

    // 记下当前战斗入口，避免每一步都写一长串 GM.Ins.BM。
    private void BindBattleServices()
    {
        if (GM.Ins == null || GM.Ins.BM == null) return;
        battle = GM.Ins.BM;
        effects = battle.EM;
        tutorial = battle.Tutorial;
    }

    // 没有指定配置时，先读 Resources，再退回代码里的默认值。
    private void EnsureEvaluator()
    {
        if (utilityEvaluator != null) return;
        if (utilityProfile == null)
            utilityProfile = Resources.Load<UtilityAIProfile>("AI/UtilityAIProfile_Default");
        if (utilityProfile == null)
        {
            utilityProfile = ScriptableObject.CreateInstance<UtilityAIProfile>();
            utilityProfile.hideFlags = HideFlags.HideAndDontSave;
        }

        utilityEvaluator = new UtilityAIEvaluator(utilityProfile);
    }

    // 回合开始后延迟 1 秒才允许 AI 行动。
    public override void TurnStart()
    {
        base.TurnStart();
        DOVirtual.DelayedCall(1f, () =>
        {
            ResumeTurn();
        });
    }

    // 续战只恢复行动，不重复抽牌或增加费用。
    public void ResumeTurn()
    {
        timer = 0f;
        isStarted = isInTurn;
    }

    // 交出回合时停止当前行动计时。
    public override void TurnEnd()
    {
        base.TurnEnd();
        isStarted = false;
    }

    // 每隔 1.5 秒推进一步 AI 行动。
    private void Update()
    {
        BindBattleServices();
        if (isStarted && isInTurn && Time.timeScale > 0f)
        {
            timer += Time.deltaTime;
            if (timer >= 1.5f)
            {
                timer = 0f;
                TickOneStep();
            }
        }
    }

    // 结算完成后评估一步并立刻执行。效果动画期间什么都不做。
    private void TickOneStep()
    {
        if (battle == null || !battle.IsSettled) return;
        if (tutorial != null && tutorial.IsGuiding)
        {
            tutorial.TakeEnemyTurn(this);
            return;
        }

        EnsureEvaluator();
        float startTime = Time.realtimeSinceStartup;
        UtilityAIAction action = utilityEvaluator.Evaluate(this, battle);
        float decisionMilliseconds = (Time.realtimeSinceStartup - startTime) * 1000f;
        Remember(action, decisionMilliseconds);
        Execute(action);
    }

    // 记下这一步。局面摘要不包含对手手牌的牌名。
    private void Remember(UtilityAIAction action, float decisionMilliseconds)
    {
        string cardName = action.card != null && action.card.cardData != null ? action.card.cardData.name : "无卡牌";
        string targetName = action.targetCard != null && action.targetCard.cardData != null ? action.targetCard.cardData.name : "无目标";
        PlayerController enemy = battle.GetEnemyPlayer(playerId);
        int seed = battle.LaunchContext != null ? battle.LaunchContext.randomSeed : 0;
        decisionLogs.Add(new UtilityAIDecisionLog
        {
            playerId = playerId,
            actionType = action.actionType,
            cardName = cardName,
            targetName = targetName,
            score = action.score,
            decisionMilliseconds = decisionMilliseconds,
            explanation = action.explanation,
            stateBefore = BattleStateSummary.Create(this, enemy),
            randomSeed = seed
        });
        Debug.Log($"AI行动：回合对象{playerId}，类型{action.actionType}，卡牌{cardName}，目标{targetName}，评分{action.score:0.##}，依据{action.explanation}");
    }

    // 再问一次战斗系统能不能做，能做才执行。
    private void Execute(UtilityAIAction action)
    {
        switch (action.actionType)
        {
            case UtilityAIActionType.Summon:
                if (battle.CheckSummonCondition(action.card)) battle.SummonCard(action.card);
                return;
            case UtilityAIActionType.CastSpell:
                if (battle.CheckSpellCastCondition(action.card)) battle.CastSpell(action.card);
                return;
            case UtilityAIActionType.CastAbility:
                if (effects != null && effects.CanCastCard(action.card))
                    effects.TriggerCardEffect(TriggerType.Cast, action.card);
                return;
            case UtilityAIActionType.AttackCard:
                battle.AttackCard(action.card, action.targetCard);
                return;
            case UtilityAIActionType.AttackPlayer:
                battle.AttackPlayer(action.card, battle.GetEnemyPlayer(playerId));
                return;
            default:
                battle.OnClickTurnEnd(playerId);
                isStarted = false;
                return;
        }
    }

    // 从效果给的候选里按效用挑出不重复的目标。
    public TargetPack SelectBestTargets(List<CardController> targetCards, int num, bool weakestAlly = false)
    {
        var pack = new TargetPack();
        if (targetCards == null || num <= 0) return pack;
        EnsureEvaluator();
        var pool = new List<CardController>(targetCards);
        int selectCount = Math.Min(num, pool.Count);
        for (int i = 0; i < selectCount; i++)
        {
            int bestIndex = 0;
            float bestScore = utilityEvaluator.ScoreSelectionTarget(pool[0], this, weakestAlly);
            for (int j = 1; j < pool.Count; j++)
            {
                float score = utilityEvaluator.ScoreSelectionTarget(pool[j], this, weakestAlly);
                if (score > bestScore)
                {
                    bestIndex = j;
                    bestScore = score;
                }
            }

            pack.cards.Add(pool[bestIndex]);
            pool.RemoveAt(bestIndex);
        }

        return pack;
    }
}
