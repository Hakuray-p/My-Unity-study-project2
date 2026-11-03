
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// 管理电脑对手的回合行动和目标选择。
public class AIController : PlayerController
{
    private bool isStarted; // 本回合是否已经开始行动
    private float timer; // 行动间隔计时
    [SerializeField] private UtilityAIProfile utilityProfile; // 当前对手的效用偏好
    private UtilityAIEvaluator utilityEvaluator; // 当前对手的行动评估器
    private readonly List<UtilityAIDecisionLog> decisionLogs = new List<UtilityAIDecisionLog>(); // 当前对局的决策记录

    public IReadOnlyList<UtilityAIDecisionLog> DecisionLogs => decisionLogs;

    // 初始化当前对手的行动评估器。
    private void Awake()
    {
        utilityEvaluator = new UtilityAIEvaluator(utilityProfile != null ? utilityProfile : CreateDefaultProfile());
    }

    // 创建默认的行动偏好配置。
    private UtilityAIProfile CreateDefaultProfile()
    {
        UtilityAIProfile profile = ScriptableObject.CreateInstance<UtilityAIProfile>();
        profile.hideFlags = HideFlags.HideAndDontSave;
        return profile;
    }
    // 回合开始后延迟允许 AI 行动。
    public override void TurnStart()
    {
        base.TurnStart();
        DOVirtual.DelayedCall(1f, () =>
        {
            ResumeTurn();
        });
    }

    // 恢复当前回合的行动计时。
    public void ResumeTurn()
    {
        timer = 0f;
        isStarted = isInTurn;
    }

    // 结束当前回合的 AI 行动。
    public override void TurnEnd()
    {
        base.TurnEnd();
        isStarted = false;
    }

    // 按行动间隔推进 AI 决策。
    private void Update()
    {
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

    // 评估并执行一项当前行动。
    private void TickOneStep()
    {
        if (!GM.Ins.BM.IsSettled) return;
        if (GM.Ins.BM.Tutorial.IsGuiding)
        {
            GM.Ins.BM.Tutorial.TakeEnemyTurn(this);
            return;
        }
        float startTime = Time.realtimeSinceStartup;
        UtilityAIAction action = utilityEvaluator.Evaluate(this);
        float decisionMilliseconds = (Time.realtimeSinceStartup - startTime) * 1000f;
        string cardName = action.card != null && action.card.cardData != null ? action.card.cardData.name : "无卡牌";
        string targetName = action.targetCard != null && action.targetCard.cardData != null ? action.targetCard.cardData.name : "无目标";
        decisionLogs.Add(new UtilityAIDecisionLog
        {
            playerId = playerId,
            actionType = action.actionType,
            cardName = cardName,
            targetName = targetName,
            score = action.score,
            decisionMilliseconds = decisionMilliseconds,
            result = "Selected",
            stateBefore = BattleStateSummary.Create(this),
            randomSeed = GM.Ins.BM.LaunchContext != null ? GM.Ins.BM.LaunchContext.randomSeed : 0
        });
        Debug.Log($"AI行动：回合对象{playerId}，类型{action.actionType}，卡牌{cardName}，目标{targetName}，评分{action.score:0.##}，依据{action.explanation}");
        switch (action.actionType)
        {
            case UtilityAIActionType.Summon:
                GM.Ins.BM.SummonCard(action.card);
                return;
            case UtilityAIActionType.CastSpell:
                GM.Ins.BM.CastSpell(action.card);
                return;
            case UtilityAIActionType.CastAbility:
                GM.Ins.BM.EM.TriggerCardEffect(TriggerType.Cast, action.card);
                return;
            case UtilityAIActionType.AttackCard:
                GM.Ins.BM.AttackCard(action.card, action.targetCard);
                return;
            case UtilityAIActionType.AttackPlayer:
                GM.Ins.BM.AttackPlayer(action.card, GM.Ins.BM.GetEnemyPlayer(playerId));
                return;
            default:
                GM.Ins.BM.OnClickTurnEnd(playerId);
                isStarted = false;
                return;
        }
    }

    // 从候选目标中挑选评分最高且不重复的目标。
    public TargetPack SelectBestTargets(List<CardController> targetCards, int num, Func<CardController, float> targetScore)
    {
        var autoTargetPack = new TargetPack();
        int selectCount = Math.Min(num, targetCards.Count);
        List<CardController> tempList = new List<CardController>(targetCards);
        for (int i = 0; i < selectCount; i++)
        {
            int bestIndex = 0;
            float bestScore = targetScore(tempList[0]);
            for (int j = 1; j < tempList.Count; j++)
            {
                float score = targetScore(tempList[j]);
                if (score <= bestScore) continue;
                bestIndex = j;
                bestScore = score;
            }

            CardController chosen = tempList[bestIndex];
            autoTargetPack.cards.Add(chosen);
            tempList.Remove(chosen);
        }
        return autoTargetPack;
    }

    // 使用当前效用配置选择效果目标。
    public TargetPack SelectBestTargets(List<CardController> targetCards, int num, bool enemyTarget, int effectValue = 0)
    {
        return SelectBestTargets(targetCards, num, target => utilityEvaluator.ScoreTargetForAI(target, effectValue, this));
    }

}
