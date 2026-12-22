using System.Text;

public sealed class DebuggerMessage {
    public e_debuggerTag Tag => _tag;

    private StringBuilder _builder = default;
    private e_debuggerTag _tag = e_debuggerTag.tag_default;

    public DebuggerMessage(string message) {
        _builder = new StringBuilder(message);
    }

    public DebuggerMessage Clear() {
        _builder.Clear();
        return this;
    }

    public DebuggerMessage Append(string message) {
        _builder.Append(message);
        return this;
    }

    public DebuggerMessage Insert(int index, string message) {
        _builder.Insert(index, message);
        return this;
    }

    public DebuggerMessage UpdateTag(e_debuggerTag tag) {
        _tag = tag;
        return this;
    }

    public override string ToString() {
        return _builder.ToString();
    }
}