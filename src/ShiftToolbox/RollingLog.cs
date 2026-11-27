using System;
using System.Text;

namespace ShiftToolbox
{
    internal static class RollingLog
    {
        private static readonly object Gate = new();
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        internal static void Append(string path, string line, long maxBytes = 256L * 1024, int archives = 3)
        {
            if (maxBytes < 1 || archives < 1) throw new ArgumentOutOfRangeException();
            string record = line + Environment.NewLine;
            lock (Gate)
            {
                string current = ToolboxFiles.Read(path) ?? "";
                if (current.Length > 0 && Utf8.GetByteCount(current) + Utf8.GetByteCount(record) > maxBytes)
                {
                    for (int i = archives - 1; i >= 1; i--)
                    {
                        string previous = ToolboxFiles.Read(path + "." + i);
                        if (previous != null) ToolboxFiles.Write(path + "." + (i + 1), previous);
                        else ToolboxFiles.Delete(path + "." + (i + 1));
                    }
                    ToolboxFiles.Write(path + ".1", current);
                    current = "";
                }
                ToolboxFiles.Write(path, current + record);
            }
        }
    }

    internal sealed class DiagnosticGate
    {
        private string _last;
        private double _at;
        private int _suppressed;

        internal bool ShouldWrite(string state, double now, out int suppressed)
        {
            suppressed = 0;
            if (state == _last && now >= _at && now - _at < 60)
            {
                _suppressed++;
                return false;
            }
            _last = state;
            _at = now;
            suppressed = _suppressed;
            _suppressed = 0;
            return true;
        }

        internal void Reset() { _last = null; _at = 0; _suppressed = 0; }
    }
}
