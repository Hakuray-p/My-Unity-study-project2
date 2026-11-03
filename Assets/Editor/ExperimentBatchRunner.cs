using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// 批量运行双策略对局并导出统计结果。
public static class ExperimentBatchRunner
{
    private const int MatchesPerMatchup = 200; // 每组对阵的局数
    private const int MaxTurns = 50; // 单局最大回合数

    // 在项目根目录生成不覆盖已有文件的实验结果。
    [MenuItem("Tools/ArkCard/运行AI实验并导出到项目根目录")]
    public static void RunToProjectRoot()
    {
        var directory = Directory.GetParent(Application.dataPath).FullName;
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string path = Path.Combine(directory, $"ai_experiment_results_{timestamp}.csv");
        int suffix = 1;
        while (File.Exists(path))
            path = Path.Combine(directory, $"ai_experiment_results_{timestamp}_{suffix++:00}.csv");
        RunExport(path);
    }

    // 通过文件选择器运行完整对阵并保存结果。
    [MenuItem("Tools/ArkCard/运行AI实验并导出CSV")]
    public static void Run()
    {
        string path = EditorUtility.SaveFilePanel("保存 AI 实验结果", Application.dataPath, "ai_experiment_results.csv", "csv");
        if (!string.IsNullOrEmpty(path)) RunExport(path);
    }

    // 检查固定种子下的对局结果是否可复现。
    [MenuItem("Tools/ArkCard/验证AI实验固定种子")]
    public static void ValidateDeterministicMatch()
    {
        CardListSO database = AssetDatabase.LoadAssetAtPath<CardListSO>("Assets/Resources/Data/ArkCardsDatabase.asset");
        ExperimentBattleState initial = ExperimentBattleSimulator.CreateMatch(20261014, 20261014, database);
        foreach (ExperimentPlayerState player in initial.players)
        {
            List<int> instanceIds = new List<int>();
            instanceIds.AddRange(player.deck.ConvertAll(card => card.instanceId));
            instanceIds.AddRange(player.hand.ConvertAll(card => card.instanceId));
            if (instanceIds.Count != 30 || instanceIds.Count != new System.Collections.Generic.HashSet<int>(instanceIds).Count)
                throw new InvalidOperationException("实验牌组数量或实体卡牌编号不正确。");
        }

        ExperimentMatchResult first = ExperimentBattleSimulator.RunMatch(20261014, "Utility", "MCTS-2", 12, 101, database, 20261014);
        ExperimentMatchResult second = ExperimentBattleSimulator.RunMatch(20261014, "Utility", "MCTS-2", 12, 101, database, 20261014);
        bool matches = first.winnerPlayerId == second.winnerPlayerId && first.winnerPolicy == second.winnerPolicy
            && first.terminalReason == second.terminalReason && first.turns == second.turns
            && first.attacks101 == second.attacks101 && first.attacks102 == second.attacks102
            && first.kills101 == second.kills101 && first.kills102 == second.kills102
            && first.summons101 == second.summons101 && first.summons102 == second.summons102
            && first.spells101 == second.spells101 && first.spells102 == second.spells102
            && first.decisionCount101 == second.decisionCount101 && first.decisionCount102 == second.decisionCount102
            && first.resourceUsage101 == second.resourceUsage101 && first.resourceUsage102 == second.resourceUsage102;
        if (!matches) throw new InvalidOperationException("相同种子的实验对局产生了不同结果。");
        Debug.Log($"固定种子验证通过：winner={first.winnerPlayerId}, turns={first.turns}, decisions={first.decisionCount101 + first.decisionCount102}");
    }

    // 执行 Utility 对照基线与不同搜索深度的批量实验。
    private static void RunExport(string path)
    {
        if (File.Exists(path))
        {
            Debug.LogError($"实验结果文件已存在，未覆盖：{path}");
            return;
        }
        CardListSO database = AssetDatabase.LoadAssetAtPath<CardListSO>("Assets/Resources/Data/ArkCardsDatabase.asset");
        if (database == null)
        {
            Debug.LogError("找不到卡牌数据库，实验已取消。");
            return;
        }

        string[][] matchups =
        {
            new[] { "Utility", "Random" },
            new[] { "Utility", "WeakRule" },
            new[] { "Utility", "MCTS-1" },
            new[] { "Utility", "MCTS-2" },
            new[] { "Utility", "MCTS-3" }
        };
        var builder = new StringBuilder();
        builder.AppendLine("策略A,策略B,101号策略,102号策略,种子,牌组种子,先手,获胜方,获胜策略,结束原因,玩家回合数,101攻击次数,102攻击次数,101击杀次数,102击杀次数,101召唤次数,102召唤次数,101法术次数,102法术次数,101决策次数,102决策次数,101决策总耗时毫秒,102决策总耗时毫秒,101平均决策毫秒,102平均决策毫秒,101费用消耗,102费用消耗,牌组");
        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        for (int matchupIndex = 0; matchupIndex < matchups.Length; matchupIndex++)
        {
            builder.Clear();
            string policyA = matchups[matchupIndex][0];
            string policyB = matchups[matchupIndex][1];
            for (int match = 0; match < MatchesPerMatchup; match++)
            {
                bool policyAControls101 = match / 2 % 2 == 0;
                string policy101 = policyAControls101 ? policyA : policyB;
                string policy102 = policyAControls101 ? policyB : policyA;
                int firstPlayerId = match % 2 == 0 ? 101 : 102;
                int seed = 20261014 + matchupIndex * 1000 + match;
                int deckSeed = 20261014 + matchupIndex * 1000 + match / 4;
                ExperimentMatchResult result = ExperimentBattleSimulator.RunMatch(seed, policy101, policy102, MaxTurns, firstPlayerId, database, deckSeed);
                float average101 = result.decisionCount101 == 0 ? 0f : result.decisionMilliseconds101 / result.decisionCount101;
                float average102 = result.decisionCount102 == 0 ? 0f : result.decisionMilliseconds102 / result.decisionCount102;
                builder.AppendLine(string.Join(",", policyA, policyB, result.policy101, result.policy102, result.seed, result.deckSeed, result.firstPlayerId,
                    result.winnerPlayerId, result.winnerPolicy, result.terminalReason, result.turns,
                    result.attacks101, result.attacks102, result.kills101, result.kills102,
                    result.summons101, result.summons102, result.spells101, result.spells102,
                    result.decisionCount101, result.decisionCount102, result.decisionMilliseconds101, result.decisionMilliseconds102,
                    average101, average102, result.resourceUsage101, result.resourceUsage102, "SharedExperimentalDeck"));
            }
            File.AppendAllText(path, builder.ToString(), new UTF8Encoding(false));
            Debug.Log($"AI 实验进度：{(matchupIndex + 1) * MatchesPerMatchup}/{matchups.Length * MatchesPerMatchup} 局");
        }

        AssetDatabase.Refresh();
        Debug.Log($"AI 实验结果已导出：{path}");
    }
}
