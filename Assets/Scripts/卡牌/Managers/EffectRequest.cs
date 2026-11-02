using System.Collections.Generic;

// 一次待执行的效果请求
struct EffectRequest
{
    public CardController card; // 触发效果的卡
    public List<CardEffect> effects; // 要按顺序执行的效果
}
