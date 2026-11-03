using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// 将当前卡牌数据库导出为可用 Excel 打开的 CSV 表格。
public static class CardDataTableExporter
{
    private const string DatabasePath = "Assets/Resources/Data/ArkCardsDatabase.asset";

    // 导出基础卡牌字段和效果字段。
    [MenuItem("Tools/ArkCard/导出卡牌配置表")]
    public static void Export()
    {
        CardListSO database = AssetDatabase.LoadAssetAtPath<CardListSO>(DatabasePath);
        if (database == null) return;
        StringBuilder builder = new StringBuilder();
        builder.AppendLine("卡牌编号,卡牌类型,名称,费用,稀有度,阵营,商店售价,仅事件奖励,攻击力,生命值,效果描述,被动类型,效果列表");
        foreach (CardData card in database.cards)
        {
            StringBuilder effects = new StringBuilder();
            foreach (CardEffect effect in card.effects)
            {
                if (effects.Length > 0) effects.Append(" | ");
                effects.Append(effect.triggerType).Append(':').Append(effect.effectType).Append(':')
                    .Append(effect.effectCondition).Append(':').Append(effect.effectValue == null ? string.Empty : string.Join(';', effect.effectValue));
            }
            builder.AppendLine(string.Join(",", card.index, card.cardType, Csv(card.name), card.cost, card.rarity, Csv(card.archetype),
                card.shopPrice, card.eventRewardOnly ? 1 : 0, card.attack, card.health, Csv(card.effectDescription), card.passiveType, Csv(effects.ToString())));
        }
        string path = EditorUtility.SaveFilePanel("导出卡牌配置表", Application.dataPath, "ArkCardsDatabase.csv", "csv");
        if (string.IsNullOrEmpty(path)) return;
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        AssetDatabase.Refresh();
        Debug.Log($"卡牌配置表已导出：{path}");
    }

    // 直接把卡牌配置导出到项目根目录，便于查找和版本管理。
    [MenuItem("Tools/ArkCard/导出卡牌配置表到项目根目录")]
    public static void ExportToProject()
    {
        CardListSO database = AssetDatabase.LoadAssetAtPath<CardListSO>(DatabasePath);
        if (database == null) return;
        StringBuilder builder = new StringBuilder();
        builder.AppendLine("卡牌编号,卡牌类型,名称,费用,稀有度,阵营,商店售价,仅事件奖励,攻击力,生命值,效果描述,被动类型,效果列表");
        foreach (CardData card in database.cards)
        {
            StringBuilder effects = new StringBuilder();
            foreach (CardEffect effect in card.effects)
            {
                if (effects.Length > 0) effects.Append(" | ");
                effects.Append(effect.triggerType).Append(':').Append(effect.effectType).Append(':')
                    .Append(effect.effectCondition).Append(':')
                    .Append(effect.effectValue == null ? string.Empty : string.Join(';', effect.effectValue));
            }
            builder.AppendLine(string.Join(",", card.index, card.cardType, Csv(card.name), card.cost, card.rarity, Csv(card.archetype),
                card.shopPrice, card.eventRewardOnly ? 1 : 0, card.attack, card.health, Csv(card.effectDescription), card.passiveType, Csv(effects.ToString())));
        }
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ArkCardsDatabase.csv");
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        Debug.Log($"卡牌配置表已导出：{path}");
    }

    // 从 CSV 导入可编辑的基础卡牌字段，效果字段暂不覆盖 Unity 资源引用。
    [MenuItem("Tools/ArkCard/导入卡牌基础配置表")]
    public static void Import()
    {
        string path = EditorUtility.OpenFilePanel("导入卡牌基础配置表", Application.dataPath, "csv");
        if (string.IsNullOrEmpty(path)) return;
        CardListSO database = AssetDatabase.LoadAssetAtPath<CardListSO>(DatabasePath);
        if (database == null) return;
        string[] lines = File.ReadAllLines(path, Encoding.UTF8);
        for (int i = 1; i < lines.Length; i++)
        {
            string[] cells = ParseLine(lines[i]);
            if (cells.Length < 10 || !int.TryParse(cells[0], out int cardId)) continue;
            CardData card = database.GetData(cardId);
            if (card == null) continue;
            card.name = cells[2];
            if (int.TryParse(cells[3], out int cost)) card.cost = cost;
            card.archetype = cells[5];
            if (int.TryParse(cells[6], out int shopPrice)) card.shopPrice = shopPrice;
            card.eventRewardOnly = cells[7] == "1" || cells[7].Equals("true", System.StringComparison.OrdinalIgnoreCase);
            if (int.TryParse(cells[8], out int attack)) card.attack = attack;
            if (int.TryParse(cells[9], out int health)) card.health = health;
            if (cells.Length > 10) card.effectDescription = cells[10];
            if (cells.Length > 1 && Enum.TryParse(cells[1], true, out CardType cardType)) card.cardType = cardType;
            if (cells.Length > 4 && Enum.TryParse(cells[4], true, out CardRarity rarity)) card.rarity = rarity;
            if (cells.Length > 11 && Enum.TryParse(cells[11], true, out PassiveType passiveType)) card.passiveType = passiveType;
            EditorUtility.SetDirty(database);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"卡牌基础配置表已导入：{path}");
    }

    // 读取一行带引号转义的 CSV。
    private static string[] ParseLine(string line)
    {
        System.Collections.Generic.List<string> cells = new System.Collections.Generic.List<string>();
        StringBuilder cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char character = line[i];
            if (character == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (character == ',' && !quoted) { cells.Add(cell.ToString()); cell.Clear(); }
            else cell.Append(character);
        }
        cells.Add(cell.ToString());
        return cells.ToArray();
    }

    // 转义 CSV 单元格中的特殊字符。
    private static string Csv(string value)
    {
        string text = value ?? string.Empty;
        return $"\"{text.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ")}\"";
    }
}
