using System;
using System.Collections.Generic;

// 使用 UCT 在有限预算内搜索实验行动。
public sealed class ShallowMCTS
{
    private readonly int searchDepth; // 树搜索深度
    private readonly int simulationCount; // 模拟次数
    private readonly Random random; // 固定种子的随机源

    // 创建可复现的浅层搜索器。
    public ShallowMCTS(int depth = 2, int simulations = 32, int seed = 1)
    {
        searchDepth = Math.Max(1, depth);
        simulationCount = Math.Max(1, simulations);
        random = new Random(seed);
    }

    // 通过选择、扩展、随机模拟和回传选择当前行动。
    public ExperimentAction Select(ExperimentBattleState state, IReadOnlyList<ExperimentAction> actions, int actorId, ExperimentBattleSimulator simulator, Func<ExperimentBattleState, float> evaluate)
    {
        Node root = new Node(state, null, null, 0, new List<ExperimentAction>(actions));
        int totalSimulations = Math.Max(simulationCount, actions.Count);
        for (int simulation = 0; simulation < totalSimulations; simulation++)
        {
            Node node = root;
            while (!node.turnEnded && !ExperimentBattleSimulator.IsTerminal(node.state) && node.state.activePlayerId == actorId && node.depth < searchDepth && node.unexpandedActions.Count == 0 && node.children.Count > 0)
                node = SelectChild(node);

            if (!node.turnEnded && !ExperimentBattleSimulator.IsTerminal(node.state) && node.state.activePlayerId == actorId && node.depth < searchDepth && node.unexpandedActions.Count > 0)
            {
                int index = random.Next(node.unexpandedActions.Count);
                ExperimentAction action = node.unexpandedActions[index];
                node.unexpandedActions.RemoveAt(index);
                ExperimentBattleState next = action.actionType == UtilityAIActionType.EndTurn
                    ? node.state.Clone()
                    : simulator.Apply(node.state, action.actionType, node.state.activePlayerId, action.cardInstanceId, action.targetInstanceId);
                Node child = new Node(next, node, action, node.depth + 1, ExperimentBattleSimulator.CreateActions(next), action.actionType == UtilityAIActionType.EndTurn);
                node.children.Add(child);
                node = child;
            }

            float value = node.turnEnded ? evaluate(node.state) : Rollout(node.state, actorId, simulator, evaluate);
            for (Node current = node; current != null; current = current.parent)
            {
                current.visits++;
                current.valueSum += value;
            }
        }

        Node best = root.children[0];
        foreach (Node child in root.children)
            if (child.visits > best.visits || child.visits == best.visits && child.valueSum > best.valueSum)
                best = child;
        return best.action;
    }

    // 按 UCT 分数选择已扩展的后续行动。
    private Node SelectChild(Node parent)
    {
        Node best = parent.children[0];
        float bestScore = float.MinValue;
        foreach (Node child in parent.children)
        {
            float exploitation = child.valueSum / child.visits;
            float exploration = (float)Math.Sqrt(2f * Math.Log(parent.visits) / child.visits);
            float score = exploitation + exploration;
            if (score > bestScore)
            {
                bestScore = score;
                best = child;
            }
        }
        return best;
    }

    // 从搜索节点随机执行后续行动并计算局面价值。
    private float Rollout(ExperimentBattleState source, int actorId, ExperimentBattleSimulator simulator, Func<ExperimentBattleState, float> evaluate)
    {
        ExperimentBattleState state = source.Clone();
        int rolloutLimit = searchDepth * 4;
        for (int step = 0; step < rolloutLimit && !ExperimentBattleSimulator.IsTerminal(state) && state.activePlayerId == actorId; step++)
        {
            List<ExperimentAction> actions = ExperimentBattleSimulator.CreateActions(state);
            ExperimentAction action = actions[random.Next(actions.Count)];
            if (action.actionType == UtilityAIActionType.EndTurn) break;
            state = simulator.Apply(state, action.actionType, state.activePlayerId, action.cardInstanceId, action.targetInstanceId);
        }
        return evaluate(state);
    }

    // 保存搜索树中的一个局面节点。
    private sealed class Node
    {
        public readonly ExperimentBattleState state; // 当前局面
        public readonly Node parent; // 上一层节点
        public readonly ExperimentAction action; // 到达当前节点的行动
        public readonly int depth; // 当前搜索层数
        public readonly List<ExperimentAction> unexpandedActions; // 尚未扩展的行动
        public readonly bool turnEnded; // 是否结束当前搜索回合
        public readonly List<Node> children = new List<Node>(); // 已扩展的后续局面
        public int visits; // 模拟访问次数
        public float valueSum; // 累计局面价值

        // 创建一个搜索节点。
        public Node(ExperimentBattleState state, Node parent, ExperimentAction action, int depth, List<ExperimentAction> actions, bool endedTurn = false)
        {
            this.state = state;
            this.parent = parent;
            this.action = action;
            this.depth = depth;
            unexpandedActions = actions;
            turnEnded = endedTurn;
        }
    }
}
