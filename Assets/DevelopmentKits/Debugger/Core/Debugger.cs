using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

/// <summary>
/// Debug.Logなどの代わりに使用できるクラス
/// ビルドで実行中はこれらの関数は呼ばれなくなる
/// </summary>
public sealed class Debugger {
    private static e_debuggerTag _tag = e_debuggerTag.tag_default;

    [Conditional("UNITY_EDITOR")]
    public static void SetLogTag(e_debuggerTag value) {
        _tag = value;
    }

    /// <summary>
    /// コンソールにメッセージを表示する
    /// </summary>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void Log(object message, e_debuggerTag tag = e_debuggerTag.tag_default) {
        if ((tag & _tag) == 0) {
            return;
        }
        UnityEngine.Debug.Log(message);
    }

    /// <summary>
    /// コンソールに警告メッセージを表示する
    /// </summary>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogWarning(object message, e_debuggerTag tag = e_debuggerTag.tag_default) {
        if ((tag & _tag) == 0) {
            return;
        }
        UnityEngine.Debug.LogWarning(message);
    }

    /// <summary>
    /// コンソールにエラーメッセージを表示する
    /// </summary>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogError(object message, e_debuggerTag tag = e_debuggerTag.tag_default) {
        if ((tag & _tag) == 0) {
            return;
        }
        UnityEngine.Debug.LogError(message);
    }

    /// <summary>
    /// コンソールにラベル付きメッセージを表示する
    /// </summary>
    /// <param name="label">ラベル</param>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogLabelled(string label, object message, e_debuggerTag tag) {
        if ((tag & _tag) == 0) {
            return;
        }
        UnityEngine.Debug.Log($"{label}: {message}\nTag: {tag}");
    }

    /// <summary>
    /// コンソールに色とラベル付きのメッセージを表示する
    /// </summary>
    /// <param name="color">The color to apply to the log output./param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogLabelled(string label, object message, e_debuggerTag tag, string color) {
        if ((tag & _tag) == 0) {
            return;
        }
        UnityEngine.Debug.Log($"<color={color}>{label}: {message}\nTag: {tag}</color>");
    }

    /// <summary>
    /// コンソールにこの関数を呼んだクラスの名前がついたメッセージを表示する
    /// callerにはthisを入れる
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogNamed<T>(T caller, object message, e_debuggerTag tag) where T : class {
        if ((tag & _tag) == 0) {
            return;
        }
        Type callerType = typeof(T);
        UnityEngine.Debug.Log($"{callerType.Name}: {message}\nTag: {tag}");
    }

    /// <summary>
    /// コンソールにこの関数を呼んだクラスの名前と色がついたメッセージを表示する
    /// callerにはthisを入れる
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    /// <param name="color">表示する色</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogNamed<T>(T caller, object message, e_debuggerTag tag, string color) where T : class {
        if ((tag & _tag) == 0) {
            return;
        }
        Type callerType = typeof(T);
        UnityEngine.Debug.Log($"<color={color}>{callerType.Name}: {message}\nTag: {tag}</color>");
    }

    /// <summary>
    /// アサーションをかける
    /// 失敗した場合はコンソールにこの関数を呼んだクラスの名前がついたメッセージを表示する
    /// callerにはthisを入れる
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    /// <param name="condition">条件</param>
    /// <param name="messageOnFailed">失敗時のメッセージ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void AssertNamed<T>(T caller, bool condition, object messageOnFailed) where T : class {
        Type callerType = typeof(T);
        UnityEngine.Debug.Assert(condition, $"From {callerType.Name}: {messageOnFailed}");
    }

    /// <summary>
    /// アサーションをかける
    /// 失敗した場合はコンソールにこの関数を呼んだクラスの名前と色がついたメッセージを表示する
    /// callerにはthisを入れる
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    /// <param name="condition">条件</param>
    /// <param name="messageOnFailed">失敗時のメッセージ</param>
    /// <param name="color">表示する色</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void AssertNamed<T>(T caller, bool condition, object messageOnFailed, string color) where T : class {
        Type callerType = typeof(T);
        UnityEngine.Debug.Assert(condition, $"<color={color}>From {callerType.Name}: {messageOnFailed}</color>");
    }

    /// <summary>
    /// コンソールに表示するメッセージの詳細設定を開始する
    /// チェーンメソッドで詳細設定を書き、Log, LogWarning, LogErrorのいずれかで実際にコンソールにメッセージが表示される
    /// </summary>
    /// <remarks>Conditioal属性の対象外なのでDebug.Log自体は実行されませんが、この関数とチェーンメソッド自体は実行されます</remarks>
    /// <param name="message">メッセージ</param>
    [HideInCallstack]
    public static DebuggerMessage Create(object message) {
        return new DebuggerMessage(message.ToString());
    }

    /// <summary>
    /// コンソールにゲーミングなメッセージを表示する
    /// 彩度が高め
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogGamingLight<T>(T caller, object message, e_debuggerTag tag = e_debuggerTag.tag_default) where T : class {
        if ((tag & _tag) == 0) {
            return;
        }

        Type callerType = typeof(T);
        StringBuilder builder = new StringBuilder();
        string messageString = message.ToString();
        string[] colors = new string[] { "#FF9AA2", "#FFB347", "#FDFD96", "#77DD77", "#AEC6CF", "#CEACE6", "#CB99C9" };

        for (int i = 0; i < messageString.Length; i++) {
            builder.Append($"<color={colors[i % colors.Length]}>{messageString[i]}</color>");
        }

        UnityEngine.Debug.Log($"{callerType.Name}: {builder.ToString()}</color>");
    }

    /// <summary>
    /// コンソールにゲーミングなメッセージを表示する
    /// パステルカラー
    /// </summary>
    /// <typeparam name="T">関数を呼んだクラスの型</typeparam>
    /// <param name="caller">関数を呼んだクラス</param>
    /// <param name="message">表示するメッセージ</param>
    /// <param name="tag">管理用タグ</param>
    [Conditional("UNITY_EDITOR"), HideInCallstack]
    public static void LogGaming<T>(T caller, object message, e_debuggerTag tag = e_debuggerTag.tag_default) where T : class {
        if ((tag & _tag) == 0) {
            return;
        }
        Type callerType = typeof(T);
        StringBuilder builder = new StringBuilder();
        string messageString = message.ToString();
        string[] colors = new string[] { "#FF0000", "#FF7F00", "#FFFF00", "#00FF00", "#0000FF", "#4B0082", "#9400D3" };

        for (int i = 0; i < messageString.Length; i++) {
            builder.Append($"<color={colors[i % colors.Length]}>{messageString[i]}</color>");
        }

        UnityEngine.Debug.Log($"{callerType.Name}: {builder.ToString()}</color>");
    }
}