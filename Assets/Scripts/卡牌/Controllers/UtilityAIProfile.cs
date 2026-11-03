using UnityEngine;

[CreateAssetMenu(menuName = "ArkCard/战斗AI效用配置", fileName = "UtilityAIProfile")]
// 电脑对手的效用权重。伤害、生存、经济、连携分开调，不改战斗规则。
public class UtilityAIProfile : ScriptableObject
{
    [Header("伤害")]
    public float attackPlayerWeight = 1.2f; // 直接攻击玩家
    public float attackCardWeight = 1f; // 攻击场上角色
    public float killTargetWeight = 2.5f; // 能击杀时的额外收益
    public float threatWeight = 1.3f; // 敌方攻击力威胁

    [Header("生存")]
    public float healthWeight = 0.8f; // 生命、治疗和保人
    public float guardTargetWeight = 1.4f; // 守护角色
    public float faceHealthRiskWeight = 1.1f; // 反击或误伤自己

    [Header("经济")]
    public float resourceWeight = 0.5f; // 费用、抽牌、弃牌
    public float fieldWeight = 0.7f; // 场面身材

    [Header("连携")]
    public float comboWeight = 0.9f; // 这一步给后面的行动铺路

    [Header("结束回合")]
    public float endTurnBaseScore; // 没有更高分的合法行动时结束回合
}
