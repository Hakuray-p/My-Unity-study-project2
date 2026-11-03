using TMPro;
using UnityEngine;

// 显示城市积分、金币和附近目标的交互提示。
public sealed class CityHudView : MonoBehaviour
{
    [SerializeField] private TMP_Text pointsText; // 当前赛事积分
    [SerializeField] private TMP_Text goldText; // 当前金币
    [SerializeField] private TMP_Text statusText; // 城市临时消息
    [SerializeField] private GameObject interactionPrompt; // 按 E 交互提示
    [SerializeField] private TMP_Text interactionText; // 当前交谈或调查的说明

    // 从现有存档数据刷新数值和临时消息。
    public void Refresh(int points, int gold, string status)
    {
        pointsText.text = points.ToString();
        goldText.text = gold.ToString();
        statusText.text = status;
    }

    // 共用按 E 提示，调查优先于附近角色的交谈。
    public void ShowInteraction(WorldInteractionActor actor, bool canInvestigate)
    {
        bool visible = canInvestigate || actor != null;
        if (interactionPrompt.activeSelf != visible) interactionPrompt.SetActive(visible);
        if (visible) interactionText.text = canInvestigate ? "调查" : "与" + actor.dialogue.displayName + "交谈";
    }
}
