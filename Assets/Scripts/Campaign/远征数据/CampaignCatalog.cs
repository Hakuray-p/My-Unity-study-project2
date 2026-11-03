using System;
using System.Collections.Generic;
using UnityEngine;

// 查询城市赛事资源与事件内容，卡牌数据从 CardListSO 获取。
public static class CampaignCatalog
{
    private static CardListSO cardDatabase; // 卡牌数据库，由 DataManager 在开场时传入

    private static CampaignCatalogData content; // 城市赛事总表资源
    private static CampaignCatalogData Content => content != null ? content :
        content = Resources.Load<CampaignCatalogData>("Campaign/FirstCityCampaign"); // 首次查询时读取配置

    // 城市里的事件点内容，位置由场景里的交互点决定
    private static readonly List<CampaignEventData> events = new List<CampaignEventData>
    {
        new CampaignEventData
        {
            eventId = "first_light_event_01",
            cityId = "first_light",
            displayName = "熄灭的警报灯与两碗放凉的杂烩汤",
            eventType = CampaignEventType.Investigation,
            eventDialogue = new[]
            {
                Line("blackcat", "退后！说了这是城防紧急状态——"),
                Line("shizuku", "是我。你在集市买完汤就跑了，饭盒还落在长椅上。"),
                Line("blackcat", "……你一路找过来的？汤先放着，我能处理。"),
                Line("shizuku", "你的手抖成这样，连工具都拿不稳。把灯给我。"),
                Line("blackcat", "裂痕的共鸣还没稳定。不是把灯照过去就能解决的。"),
                Line("shizuku", "那就告诉我该看哪里。我不乱碰，你也别一个人硬撑。"),
                Line("blackcat", "……去桥前看看那张旧卡。先核对卡背，再把压歪的卡扶正。我留在这里看读数。"),
                Line("shizuku", "明白。汤也给你留着，回来别再说没空吃。")
            },
            completionDialogue = new[]
            {
                Line("blackcat", "读数降下来了。你没受伤吧？"),
                Line("shizuku", "没有。卡背那行字你看到了吗？“下次，一起参赛。”"),
                Line("blackcat", "嗯。是那张纪念卡留下的共鸣，不是有人在破坏比赛。我会把记录补全。"),
                Line("shizuku", "先补一顿饭。汤已经凉了，吃这个。"),
                Line("blackcat", "……你还带了饭团？"),
                Line("shizuku", "本来给自己留的。分你一个，报告就别把我写成什么英勇的热心市民了。"),
                Line("blackcat", "这个我不能保证。不过……味道有点淡。"),
                Line("shizuku", "吃我的还挑。"),
                Line("blackcat", "明天我带你去一家加足了胡椒的店。")
            },
            objectiveText = "去南侧楼梯下的桥前调查裂痕；靠近光圈后按 E。",
            completeText = "旧卡被扶正，光点渐渐平息。卡背写着：下次，一起参赛。回黑猫少女处选择“事件回顾”，接着聊完这件事。",
            reviewText = "裂痕已经平息，旧卡上的约定被记录下来了。",
            goldReward = 20,
            cardRewardId = 1202,
            cardRewardName = "自奏圣乐·嬉游曲恶魔"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_cat",
            goldReward = 50,
            cardRewardId = 1305,
            cardRewardName = "巨盾守卫者",
            cityId = "first_light",
            displayName = "猫薄荷、烘焙机与第三回合的算盘",
            eventType = CampaignEventType.Battle,
            eventBattleMatchId = "first_light_practice",
            eventDialogue = new[]
            {
                Line("cat", "喵呜！凡人，休想偷窥本座正在研发的卡牌热压附魔技术！"),
                Line("shizuku", "附魔我不懂，但如果你再把卡套放进加热槽，企鹅就该带着灭火器来了。"),
                Line("cat", "那种按秒生活的呆鸟怎么可能理解卡牌的温度！"),
                Line("shizuku", "它只要理解烟是从哪儿冒出来的就够了。先拔电。"),
                Line("cat", "……拔了喵。闲话少说，既然踏入本座的结界，不打一场就别想走！"),
                Line("shizuku", "等一下。你拿湿纸巾把手擦了，别把面包屑洗进我的牌里。"),
                Line("cat", "赌注就是本座头顶这撮呆毛！输了的人明天擦牌桌！"),
                Line("shizuku", "那撮毛你自己留着。我倒想看看，待会儿是谁擦桌子。")
            },
            completionDialogue = new[]
            {
                Line("cat", "……喵？！"),
                Line("shizuku", "呼，手都出汗了。你认真起来，和刚才完全是两个人。"),
                Line("cat", "侥幸，纯粹是概率学上的低级偶发事件喵！"),
                Line("shizuku", "那这个偶发事件，能让你把抹布拿起来吗？"),
                Line("cat", "本座先把牌收好！……你刚才没有急着把手牌全打出去，这一点还算凑合。"),
                Line("shizuku", "这句夸奖我收下了。桌子也别忘了。")
            },
            defeatDialogue = new[]
            {
                Line("cat", "抓到了喵！这次轮到你擦桌子！"),
                Line("shizuku", "认账。刚才我太急着出牌了，没给后面留费用。"),
                Line("cat", "先休息一下，本座可没说只准你试一次。"),
                Line("shizuku", "等我擦完。这回你别在旁边抢着报答案。")
            },
            objectiveText = "完成猫姬的加练对局；这场不计算正式赛事积分。",
            completeText = "猫姬的加练结束了，擦桌子的赌约也有了结果。",
            reviewText = "猫姬还记着那块没擦干净的牌桌。"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_rebecca",
            goldReward = 50,
            cardRewardId = 1301,
            cardRewardName = "古遗物-勇士盾",
            cityId = "first_light",
            displayName = "第七条条例与被打翻的红墨水",
            eventType = CampaignEventType.Battle,
            eventBattleMatchId = "first_light_rebecca_challenge",
            eventDialogue = new[]
            {
                Line("rebecca", "根据《城市管理附则》第十九条，在走廊正中央发呆超过五秒，即构成蓄意制造拥堵！"),
                Line("shizuku", "我已经靠边了。倒是你，先看看脚下，地毯卷起来了。"),
                Line("rebecca", "风纪部的步伐永远经过精密测量——哇啊！"),
                Line("shizuku", "扶好了。文件给我，红墨水差一点就倒了。"),
                Line("rebecca", "……你刚才接住卡牌的手法，是专门练过的？"),
                Line("shizuku", "只是本能反应。你可以先接文件，再审我。"),
                Line("rebecca", "那就来一场合规审查模拟战！让我看看你实际怎么出牌。"),
                Line("shizuku", "打牌可以。先说好，输赢和参赛资格没关系，你不能临时加条例。"),
                Line("rebecca", "……当然。模拟战而已。")
            },
            completionDialogue = new[]
            {
                Line("rebecca", "审查完毕！操作完全合规，之前的怀疑全部撤销。"),
                Line("shizuku", "原来赢一场，接文件也能变成合规操作。"),
                Line("rebecca", "不是这个意思！……我刚才不该没问清楚就怀疑你。抱歉。"),
                Line("shizuku", "这句倒比审查报告好懂。"),
                Line("rebecca", "另外，多谢你扶了我一把。文件我会分两趟搬。"),
                Line("shizuku", "嗯。墨水瓶也记得拧紧。")
            },
            defeatDialogue = new[]
            {
                Line("rebecca", "这局是我赢了。不过，你的出牌没有违规。"),
                Line("shizuku", "所以你打之前那一大段指控，可以撤回了？"),
                Line("rebecca", "可以。抱歉。还有，刚才谢谢你接住文件。"),
                Line("shizuku", "好。牌先收着，等我理清刚才那一步，再跟你打一局。")
            },
            objectiveText = "完成蕾贝卡的合规审查模拟战；不会扣除正式参赛资格。",
            completeText = "模拟战结束，蕾贝卡撤回了没根据的怀疑。",
            reviewText = "蕾贝卡已经把文件分成了两摞。"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_fei",
            goldReward = 50,
            cardRewardId = 1302,
            cardRewardName = "盾碎",
            cityId = "first_light",
            displayName = "黄昏的断剑、热麦茶与无限制加时赛",
            eventType = CampaignEventType.Battle,
            eventBattleMatchId = "first_light_fei_challenge",
            eventDialogue = new[]
            {
                Line("fei", "喂，还能不能摸牌？我今天还没打够！"),
                Line("shizuku", "你先把剑挪开，离我的卡套只有这么一点了。喝口茶，歇十分钟。"),
                Line("fei", "打牌的时候谁喝这种老爷爷喝的东西……哈，烫死了！"),
                Line("shizuku", "还冒着热气呢，谁让你一口喝完。"),
                Line("fei", "喂，雫。你打牌的时候，怎么老是不吭声？赢了也不喊一声。"),
                Line("shizuku", "喊出来又不会增加卡牌的攻击力。"),
                Line("fei", "但会让我知道你真的在看着我啊！别一副随时准备自己收牌走人的样子。"),
                Line("shizuku", "……我没打算走。茶还没喝完。"),
                Line("fei", "那就再来一局！输的人明天去买麦茶，这回你可得认真点。"),
                Line("shizuku", "我一直都很认真。买麦茶的钱，你最好现在就准备好。")
            },
            completionDialogue = new[]
            {
                Line("shizuku", "赢了。明天两袋麦茶，别买错。"),
                Line("fei", "听见了听见了！你刚才最后一下，总算抬头看我了。"),
                Line("shizuku", "我要确认你有没有偷偷把牌收起来当没输过。"),
                Line("fei", "我才不赖账！……再打一局？"),
                Line("shizuku", "明天。今天真没茶了。"),
                Line("fei", "行，那明天等我买完茶！")
            },
            defeatDialogue = new[]
            {
                Line("fei", "我赢了！麦茶归你买！"),
                Line("shizuku", "好，认账。你最后那一下，我确实没留住。"),
                Line("fei", "现在呢，要不要再来？我还能陪你打。"),
                Line("shizuku", "先让我把这局想明白。别催，茶不会赖你的。")
            },
            objectiveText = "完成绯的加时切磋；麦茶是剧情约定，不扣游戏金币。",
            completeText = "加时赛结束，明天的麦茶有人负责了。",
            reviewText = "绯答应先买麦茶，再来约下一局。"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_merchant",
            goldReward = 50,
            cardRewardId = 1306,
            cardRewardName = "非常食",
            cityId = "first_light",
            displayName = "账本夹层里的借据与两枚生锈的铜币",
            eventType = CampaignEventType.Investigation,
            eventDialogue = new[]
            {
                Line("merchant", "来得正好，帮我看看旁边那包旧卡套还能不能用。"),
                Line("shizuku", "先问清楚。“看看”要不要收钱？"),
                Line("merchant", "修复古董卡套，服务费三枚银币。熟客收两枚。"),
                Line("shizuku", "明明是你拜托我看的。真古董也不会塞在烂纸箱底下。"),
                Line("merchant", "嘴还挺利。三年前有人拿这套卡套和两张牌，押了二十枚金币去外地求医。"),
                Line("merchant", "他说等比赛结束、搭档病好了，就拿金牌回来赎。后来比赛延期，人也没回来。"),
                Line("shizuku", "所以你一直留着。"),
                Line("merchant", "借据还在，东西当然不能丢。去看看背面脱胶没有，别给我撕坏了。")
            },
            completionDialogue = new[]
            {
                Line("shizuku", "背面脱胶了，我把翘起来的地方压平了。你收回去时别再折。"),
                Line("merchant", "手艺还行，勉强省下一笔维护费。"),
                Line("shizuku", "借据我也看到了。利息那一栏，你写的是零。"),
                Line("merchant", "看错了！那是笔误！老子是商人，不做赔本买卖！"),
                Line("shizuku", "好，笔误。这两枚旧铜币算材料费。"),
                Line("shizuku", "在他们回来结账以前，你就继续当债主，好好替他们守着吧。"),
                Line("merchant", "……这包蜜饯拿着。昨天的赠品，吃了不许找我退赔。"),
                Line("shizuku", "包装上的日期明明是今天。算了，谢啦。")
            },
            objectiveText = "检查商人附近光圈标出的旧卡套；靠近后按 E。",
            completeText = "旧卡套已检查、压平。回商人处选择“闲聊”，交还卡套。",
            reviewText = "旧卡套仍由商人保管，等失主回来。"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_kong",
            goldReward = 50,
            cardRewardId = 1307,
            cardRewardName = "恩惠之雨",
            cityId = "first_light",
            displayName = "不吹风的午后、纸飞机与没有歌词的调子",
            eventType = CampaignEventType.Investigation,
            eventDialogue = new[]
            {
                Line("kong", "今天的水，一直在叹气呢。有一只小虫子转了三圈才游出来，雫听到了吗？"),
                Line("shizuku", "没有。我只听到风把水流吹向桥墩的声音。"),
                Line("kong", "那也很不错呀。你翻牌的声音很轻，我坐这里都差点没听见。"),
                Line("shizuku", "太用力的话，卡膜边缘会翘起来。"),
                Line("kong", "也因为你怕打扰别人吧。想坐近一点，又总是留这么大一块空位。"),
                Line("shizuku", "……有时候走得太近，别人会觉得困扰。"),
                Line("kong", "我没有。给你，刚折的纸飞机。"),
                Line("shizuku", "拿记分纸折的？这边还有一笔。"),
                Line("kong", "废掉的那张。试试能飞多远吧，落下以后，我们再去看看。")
            },
            completionDialogue = new[]
            {
                Line("shizuku", "找到了。纸角有一点湿，不过还能折。"),
                Line("kong", "飞得真远。我刚才以为你会把它扔回我这边。"),
                Line("shizuku", "那不是一伸手就能接住了？"),
                Line("kong", "也挺好呀。不用每次都扔那么远。"),
                Line("shizuku", "……下次吧。今天这架先晾着。"),
                Line("kong", "你还要去训练馆吗？"),
                Line("shizuku", "晚一点去。你刚才哼的那段，还没听完。"),
                Line("kong", "好。那你坐过来一点。")
            },
            objectiveText = "到空附近的光圈处查看纸飞机的落点，按 E 捡回。",
            completeText = "纸飞机已捡回。回空身边选择“事件回顾”，听完她的调子。",
            reviewText = "纸飞机还夹在记分纸里，那天下午没有急着赶路。"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_penguin",
            goldReward = 50,
            cardRewardId = 1304,
            cardRewardName = "古遗物-神盾",
            cityId = "first_light",
            displayName = "被咖啡染脏的七号赛程表",
            eventType = CampaignEventType.Investigation,
            eventDialogue = new[]
            {
                Line("penguin", "终结……完全的毁灭……"),
                Line("shizuku", "先别嚎了。牛奶放这儿，告诉我哪张表出了问题。"),
                Line("penguin", "第一，明早比赛连着排了十二场；第二，备用表上全是咖啡；第三，计分板还没有充能！"),
                Line("shizuku", "计分板可以先换黑板。备用表有盖章的副本吗？"),
                Line("penguin", "有，在旁边那叠备忘录下面。可七号赛程表的名字已经看不清了。"),
                Line("shizuku", "那就拿副本核对。你先别再往上放杯子。"),
                Line("penguin", "先声明，没有核对过的表不能贴出去！"),
                Line("shizuku", "知道。我查完再拿给你，不替你盖章。")
            },
            completionDialogue = new[]
            {
                Line("shizuku", "找到了。三张副本都有章，我把七号表被咖啡盖住的名字核对过了。"),
                Line("penguin", "第一，换黑板会打乱原来的流程；第二，临时找计分员——"),
                Line("shizuku", "计分员由你来安排。我只把能用的表找齐了。第三，你的牛奶要凉了。"),
                Line("penguin", "……第一，本裁判官绝不是因为贪喝牛奶才妥协的。"),
                Line("shizuku", "嗯。"),
                Line("penguin", "第二，你整理的格式勉强符合标准。第三……你真的不考虑来领一份全职薪水吗？"),
                Line("shizuku", "敬谢不敏。我还要比赛。到时候哨子吹响一点，别打瞌睡。")
            },
            objectiveText = "到企鹅附近的光圈处核对赛程副本，按 E 调查。",
            completeText = "赛程副本已核对。回企鹅处选择“事件回顾”，交回整理好的表。",
            reviewText = "七号赛程表重新誊清了，牛奶没有再放在纸上。"
        },
        new CampaignEventData
        {
            eventId = "first_light_event_archer",
            goldReward = 50,
            cardRewardId = 1303,
            cardRewardName = "闪电风暴",
            cityId = "first_light",
            displayName = "磨损的弓弦、投影的短刀与无言的晚饭",
            eventType = CampaignEventType.Investigation,
            eventDialogue = new[]
            {
                Line("archer", "新人有空在这儿游荡，不如回去把明天要用的卡检查一遍。"),
                Line("shizuku", "已经检查过了。你在找什么？"),
                Line("archer", "一枚旧搭扣。弓弦上卸下来的，不值钱。"),
                Line("shizuku", "不值钱也找了半天。上面是不是有一道刻痕？"),
                Line("archer", "……你见过？"),
                Line("shizuku", "刚才那边有一点反光。我去看看，你别再往碎石里踢了。"),
                Line("archer", "看清脚下。找不到就算了，别为了捡它摔下去。"),
                Line("shizuku", "知道。我只是捡个东西。")
            },
            completionDialogue = new[]
            {
                Line("shizuku", "是这个吧？这枚搭扣，更适合留在你的弓上。"),
                Line("archer", "不过是用旧了的零件，商人连收都懒得收。"),
                Line("shizuku", "可我听商人说，那次对手没来的比赛，你在台下攥着它坐了很久。"),
                Line("archer", "……那老家伙，连这些也跟你说。"),
                Line("shizuku", "你总说别为了赢硬撑。轮到自己，倒是连一句在意都不肯认。"),
                Line("archer", "在意又不会改变结果。……算了，搭扣给我。"),
                Line("archer", "拿去。"),
                Line("shizuku", "这食盒还热着。给我的？"),
                Line("archer", "多准备的一份。别等明天比赛时饿得拿不稳牌，再来问我为什么输。"),
                Line("shizuku", "好，多谢款待，弓兵先生。")
            },
            objectiveText = "到神秘弓兵附近的光圈处寻找旧搭扣，按 E 调查。",
            completeText = "找到了刻着旧痕的弓弦搭扣。回神秘弓兵处选择“事件回顾”，把它还给他。",
            reviewText = "旧搭扣回到了弓兵手里，雫带走了一份还热着的晚饭。"
        }
    };

    public static IReadOnlyList<CityData> Cities => Content.cities; // 所有城市
    public static IReadOnlyList<CampaignEventData> Events => events; // 所有事件

    // 按 id 取城市，找不到返回 null
    public static CityData GetCity(string cityId)
    {
        return Content.cities.Find(city => city.cityId == cityId);
    }

    // 按 id 取比赛，找不到返回 null
    public static MatchData GetMatch(string matchId)
    {
        return Content.matches.Find(match => match.matchId == matchId);
    }

    // 按 id 取事件，找不到返回 null
    public static CampaignEventData GetEvent(string eventId)
    {
        return events.Find(campaignEvent => campaignEvent.eventId == eventId);
    }


    // 创建一条集中事件对白。
    private static DialogueLine Line(string speakerId, string text)
    {
        return new DialogueLine { speakerId = speakerId, text = text };
    }

    // 卡牌数据库是否已经就位
    public static bool HasCardDatabase => cardDatabase != null;

    // 由 DataManager 在开场时把卡牌数据库交进来，之后才能查卡
    public static void SetCardDatabase(CardListSO database)
    {
        cardDatabase = database;
    }

    // 按 id 取卡牌数据，数据库还没就位时返回 null
    public static CardData GetCardData(int cardId)
    {
        return cardDatabase == null ? null : cardDatabase.GetData(cardId);
    }

    // 生成第一城商店的商品列表，数据库为空时按编号区间兜底
    public static IReadOnlyList<CardShopEntry> GetFirstCityShop()
    {
        var entries = new List<CardShopEntry>();
        if (cardDatabase != null && cardDatabase.cards != null && cardDatabase.cards.Count > 0)
        {
            foreach (CardData cardData in cardDatabase.cards)
            {
                if (cardData != null && !cardData.eventRewardOnly) entries.Add(CreateShopEntry(cardData));
            }

            return entries;
        }

        for (int cardId = 1001; cardId <= 1017; cardId++)
        {
            CardData cardData = GetCardData(cardId);
            if (cardData == null || !cardData.eventRewardOnly) entries.Add(CreateShopEntry(cardId));
        }
        for (int cardId = 1101; cardId <= 1112; cardId++)
        {
            CardData cardData = GetCardData(cardId);
            if (cardId != 1103 && (cardData == null || !cardData.eventRewardOnly)) entries.Add(CreateShopEntry(cardId));
        }
        return entries;
    }

    // 数据库里查不到时，按编号区间给一个兜底商品
    private static CardShopEntry CreateShopEntry(int cardId)
    {
        CardData cardData = GetCardData(cardId);
        if (cardData != null) return CreateShopEntry(cardData);

        CardRarity rarity = GetLegacyRarity(cardId);
        return new CardShopEntry
        {
            cardId = cardId,
            rarity = rarity,
            price = rarity == CardRarity.Common ? 30 : rarity == CardRarity.Rare ? 60 : 100,
            archetype = cardId >= 1100 ? "先锋" : "干员"
        };
    }

    // 用卡牌数据生成商品，卡上没填售价时按稀有度补默认值
    private static CardShopEntry CreateShopEntry(CardData cardData)
    {
        CardRarity rarity = cardData.rarity;
        int price = cardData.shopPrice > 0 ? cardData.shopPrice : GetDefaultPrice(rarity);
        return new CardShopEntry
        {
            cardId = cardData.index,
            rarity = rarity,
            price = price,
            archetype = string.IsNullOrEmpty(cardData.archetype) ?
                (cardData.index >= 1100 ? "先锋" : "干员") : cardData.archetype
        };
    }

    // 取一张卡的稀有度，卡牌数据缺失时用兜底表判断
    public static CardRarity GetRarity(int cardId)
    {
        CardData cardData = GetCardData(cardId);
        return cardData == null ? GetLegacyRarity(cardId) : cardData.rarity;
    }

    // 卡牌数据缺失时按编号区间判断稀有度
    private static CardRarity GetLegacyRarity(int cardId)
    {
        if (cardId == 1107 || (cardId >= 1006 && cardId <= 1008) || cardId == 1010 ||
            cardId == 1012 || cardId == 1017 || cardId == 1111) return CardRarity.Limited;
        if (cardId == 1005 || cardId == 1102 || cardId == 1106 || cardId == 1108) return CardRarity.Rare;
        return CardRarity.Common;
    }

    // 按稀有度给一个默认售价
    private static int GetDefaultPrice(CardRarity rarity)
    {
        return rarity == CardRarity.Common ? 30 : rarity == CardRarity.Rare ? 60 : 100;
    }

    private const int DeckCopies = 3; // 预置卡组里每种卡的份数

    private static readonly int[] starterCardIds = // 玩家初始卡组，1 费到 5 费混编
    {
        1203, 1205, 1214, 1209, 1201, 1202, 1211, 1204, 1206, 1213
    };

    private static readonly int[] enemyCardIds = // 练习和第一场用的敌方卡组，偏低费
    {
        1220, 1203, 1209, 1215, 1218, 1245, 1268, 1231, 1263, 1258
    };

    private static readonly int[] eliteEnemyCardIds = // 后面几场用的敌方卡组，1 费到 5 费铺满
    {
        1243, 1232, 1205, 1216, 1261, 1264, 1204, 1206, 1207, 1212
    };

    // 取某套预置卡组，0 是玩家初始卡组，2 是后面的敌方卡组，其余编号走初级敌方卡组
    public static List<int> GetDeck(int deckId)
    {
        int[] cardIds = deckId == 0 ? starterCardIds : deckId == 2 ? eliteEnemyCardIds : enemyCardIds;
        var deck = new List<int>();
        for (int copy = 0; copy < DeckCopies; copy++)
        {
            foreach (int cardId in cardIds) deck.Add(cardId);
        }

        return deck;
    }
}
