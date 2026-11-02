// 事件对话当前处在哪个阶段。
enum DialogueState
{
    Normal, // 普通对话
    EventPrompt, // 事件待接取
    EventActive, // 事件进行中
    EventResolved // 事件已完成
}
