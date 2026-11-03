using UnityEngine;

[CreateAssetMenu(menuName = "ArkCard/战斗AI效用配置", fileName = "UtilityAIProfile")]
// 保存电脑对手的行动偏好。
public class UtilityAIProfile : ScriptableObject
{
    public float attackPlayerWeight = 1.2f; // 直接攻击玩家的权重
    public float attackCardWeight = 1f; // 攻击角色的权重
    public float killTargetWeight = 2.5f; // 完成击杀的权重
    public float guardTargetWeight = 1.4f; // 守护目标的权重
    public float threatWeight = 1.3f; // 敌方威胁的权重
    public float healthWeight = 0.8f; // 生命收益的权重
    public float fieldWeight = 0.7f; // 场面收益的权重
    public float resourceWeight = 0.5f; // 资源收益的权重
    public float faceHealthRiskWeight = 1.1f; // 反击损失的权重
    public float endTurnBaseScore; // 结束回合的基础评分
}
