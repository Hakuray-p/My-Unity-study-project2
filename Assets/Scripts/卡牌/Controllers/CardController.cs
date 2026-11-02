using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// 战斗中的一张卡牌实例，记录当前攻防和所在区域
public class CardController : MonoBehaviour
{
    public CardData cardData; // 对应的卡牌数据
    public PlayerController player; // 持有者

    [FormerlySerializedAs("mumberAtk")]
    public int numberAtk; // 当前攻击力
    [FormerlySerializedAs("mumberHp")]
    public int numberHp; // 当前生命值
    [FormerlySerializedAs("mumberHpMax")]
    public int numberHpMax; // 生命值上限

    public bool ableAttack; // 本回合能不能攻击
    public bool ableCast; // 本回合能不能发动主动效果
    //public bool inField;
    public CardState cardState; // 当前所在区域（牌堆 / 手牌 / 场上 / 墓地）
    public CardDisplay cardDisplay; // 对应的显示组件

    [FormerlySerializedAs("isSlience")]
    public bool isSilence; // 是否被沉默

    // 用卡牌数据初始化这张实例
    public void Init(CardData _cardData, PlayerController _player)
    {
        cardData = _cardData;
        player = _player;
        numberAtk = cardData.attack;
        numberHp = cardData.health;
        numberHpMax = cardData.health;
        isSilence = false;
        ableCast = true;
        if (cardDisplay != null)
        {
            cardDisplay.Init(this);
            cardDisplay.UpdateDisplay();
            cardDisplay.ShowBack();
        }
    }

    // 扣血并广播受伤触发，血量归零就进死亡处理
    public void TakeDamage(int damage)
    {
        if (damage <= 0) return;

        numberHp -= damage;
        if (GM.Ins != null && GM.Ins.AM != null) GM.Ins.AM.PlayAudio(AudioType.Damage);
        EffectManager effects = GM.Ins != null && GM.Ins.BM != null ? GM.Ins.BM.EM : null;
        if (effects != null) effects.TriggerCardEffect(TriggerType.Hurt, this);
        if (numberHp <= 0)
        {
            if (GM.Ins != null && GM.Ins.BM != null) GM.Ins.BM.NumberDied(this);
        }

        if (cardDisplay != null) cardDisplay.UpdateDisplay();
    }

    // 回血，不超过上限
    public void Heal(int num)
    {
        numberHp += num;
        if (GM.Ins != null && GM.Ins.AM != null) GM.Ins.AM.PlayAudio(AudioType.Heal);
        if (numberHp >= numberHpMax)
        {
            numberHp = numberHpMax;
        }
        if (cardDisplay != null) cardDisplay.UpdateDisplay();
    }

}
