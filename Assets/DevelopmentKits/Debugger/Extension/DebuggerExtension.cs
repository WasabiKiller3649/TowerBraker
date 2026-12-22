using System;
using UnityEngine;

public static class DebuggerExtension {
    /// <summary>
    /// 通常のメッセージを表示する
    /// </summary>
    [HideInCallstack]
    public static void Log(this DebuggerMessage message) {
        Debugger.Log(message.ToString(), message.Tag);
    }

    /// <summary>
    /// 警告メッセージを表示する
    /// </summary>
    [HideInCallstack]
    public static void LogWarning(this DebuggerMessage message) {
        Debugger.LogWarning(message.ToString(), message.Tag);
    }

    /// <summary>
    /// エラーメッセージを表示する
    /// </summary>
    [HideInCallstack]
    public static void LogError(this DebuggerMessage message) {
        Debugger.LogError(message.ToString(), message.Tag);
    }

    /// <summary>
    /// これまでのメッセージをゲーミングな色にする
    /// 彩度が高め
    /// </summary>
    [HideInCallstack]
    public static DebuggerMessage WithGaming(this DebuggerMessage message) {
        string gamingMessage = message.ToString();

        message.Clear();

        string[] colors = new string[] { "#FF0000", "#FF7F00", "#FFFF00", "#00FF00", "#0000FF", "#4B0082", "#9400D3" };
        for (int i = 0; i < gamingMessage.Length; i++) {
            message.Append($"<color={colors[i % colors.Length]}>{gamingMessage[i]}</color>");
        }
        return message;
    }

    /// <summary>
    /// これまでのメッセージをゲーミングな色にする
    /// 彩度が高めで、色が変わる感覚を指定できる
    /// </summary>
    /// <param name="interval">色が変わる感覚</param>
    [HideInCallstack]
    public static DebuggerMessage WithGaming(this DebuggerMessage message, int interval) {
        string gamingMessage = message.ToString();
        message.Clear();
        string[] colors = new string[] { "#FF0000", "#FF7F00", "#FFFF00", "#00FF00", "#0000FF", "#4B0082", "#9400D3" };
        for (int i = 0, count = 0, index = 0; i < gamingMessage.Length; i++, count++) {
            if (count > interval) {
                index++;
                count = 0;
            }

            message.Append($"<color={colors[index % colors.Length]}>{gamingMessage[i]}</color>");
        }
        return message;
    }

    /// <summary>
    /// これまでのメッセージをゲーミングな色にする
    /// パステルカラー
    /// </summary>
    [HideInCallstack]
    public static DebuggerMessage WithGamingLight(this DebuggerMessage message) {
        string gamingMessage = message.ToString();
        message.Clear();
        string[] colors = new string[] { "#FF9AA2", "#FFB347", "#FDFD96", "#77DD77", "#AEC6CF", "#CEACE6", "#CB99C9" };
        for (int i = 0; i < gamingMessage.Length; i++) {
            message.Append($"<color={colors[i % colors.Length]}>{gamingMessage[i]}</color>");
        }
        return message;
    }

    /// <summary>
    /// これまでのメッセージをゲーミングな色にする
    /// パステルカラーで、色が変わる感覚を指定できる
    /// </summary>
    /// <param name="interval">色が変わる感覚</param>
    [HideInCallstack]
    public static DebuggerMessage WithGamingLight(this DebuggerMessage message, int interval) {
        string gamingMessage = message.ToString();
        message.Clear();
        string[] colors = new string[] { "#FF9AA2", "#FFB347", "#FDFD96", "#77DD77", "#AEC6CF", "#CEACE6", "#CB99C9" };
        for (int i = 0, count = 0, index = 0; i < gamingMessage.Length; i++, count++) {
            if (count > interval) {
                index++;
                count = 0;
            }

            message.Append($"<color={colors[index % colors.Length]}>{gamingMessage[i]}</color>");
        }
        return message;
    }

    /// <summary>
    /// コンソールにこの関数を呼んだクラスの名前を付ける
    /// callerにはthisを入れる
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    [HideInCallstack]
    public static DebuggerMessage WithName<T>(this DebuggerMessage message, T caller) where T : class {
        Type callerType = typeof(T);
        message.Insert(0, $"{callerType.Name}: ");
        return message;
    }

    /// <summary>
    /// コンソールにラベルを付ける
    /// </summary>
    /// <param name="label">ラベル</param>
    [HideInCallstack]
    public static DebuggerMessage WithLabel(this DebuggerMessage message, string label) {
        message.Insert(0, $"{label}: ");
        return message;
    }

    /// <summary>
    /// これまでのメッセージ全体に色を付ける
    /// </summary>
    /// <param name="colorCode">色</param>
    [HideInCallstack]
    public static DebuggerMessage WithColor(this DebuggerMessage message, string colorCode) {
        message.Insert(0, $"<color={colorCode}>");
        message.Append("</color>");
        return message;
    }

    /// <summary>
    /// 管理用のタグをつける
    /// </summary>
    /// <param name="tag">管理用タグ</param>
    [HideInCallstack]
    public static DebuggerMessage WithTag(this DebuggerMessage message, e_debuggerTag tag) {
        message.UpdateTag(tag);
        message.Append($"\nTag: {tag}");
        return message;
    }
}