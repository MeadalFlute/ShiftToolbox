namespace ShiftToolbox
{
    internal static class UpdateNoticeContent
    {
        // Change when there is a new brief to show, not on every patch bump.
        internal const string Revision = "20261201-toolbox-intro";
        internal const float Duration = 8f;
        internal const string SummaryChinese = "一键看懂物品，少点几次鼠标。查看功能简报，挑出你想用的工具。";
        internal const string SummaryEnglish = "See more and click less. Browse the toolbox and pick the features you want.";
        internal const string DetailsChinese = "鉴定与接待\n双击物品快速鉴定，一眼看清物品摘要；鉴定委托可自动填报价或提交。也可开启顾客对话和电话寒暄快进，遇到选项由你决定。\n---\n"
            + "物品与液体\n默认按住 Shift 查看液体成分、含量和占比，Shift＋中键可固定详情。水质、酿酒品质和容器名称也能在悬停时看见。\n---\n"
            + "化学与机器\n自动搅拌、智能选择挤出产物；也可开启快速萃取、快速反应和快速烧水。按住详情键可查看水培、鱼池、净水器和蒸发器的预估结果；还可选择解锁运行中机器的模组槽。\n---\n"
            + "整理窗口\n拖动时可吸附其他窗口或游戏窗口边缘。默认按住 Shift 并用中键点击窗口标题栏或交易面板内任意可见位置，即可切换置顶。\n---\n"
            + "按你的习惯来\n用下方按钮打开设置，搜索功能、调整开关或改快捷键。之后也可按默认 F8，或从游戏的模组设置打开 Shift工具箱。";
        internal const string DetailsEnglish = "Appraisal and customers\nDouble-click an item to inspect it and see the appraisal summary. The toolbox can fill in quotes and optionally submit them. You can also skip routine greetings from customers and outgoing calls while keeping the choices.\n---\n"
            + "Items and liquids\nHold Shift by default to see liquid ingredients, amounts and percentages. Shift + middle-click pins the details. Hover to see water quality, brewing labels and descriptive container names.\n---\n"
            + "Chemistry and machines\nBlend automatically or let the toolbox pick the extrusion product. Fast extraction, reactions and boiling are optional. Hold the details key for hydroponic, fish tank, purifier and evaporator forecasts. You can also unlock module slots on running machines.\n---\n"
            + "Windows\nDrag windows to snap them together or to the game window edges. By default, Shift + middle-click a title bar or anywhere on the trade panel to pin it on top.\n---\n"
            + "Make it yours\nOpen settings below to search for features, switch them on or off, or change hotkeys. Come back any time with F8 (default) or open Shift Toolbox from the game's mod settings.";
        internal static float Progress(float now, float until, float duration) =>
            float.IsNaN(now) || float.IsNaN(until) || duration <= 0 || float.IsNaN(duration)
                ? 0 : 1 - System.Math.Max(0, System.Math.Min(1, (until - now) / duration));
        internal static string[] Sections(string text)
        {
            var sections = new System.Collections.Generic.List<string>();
            var lines = new System.Collections.Generic.List<string>();
            foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
            {
                if (line.Trim() == "---")
                {
                    if (lines.Count > 0) sections.Add(string.Join("\n", lines));
                    lines.Clear();
                }
                else if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
            }
            if (lines.Count > 0) sections.Add(string.Join("\n", lines));
            return sections.ToArray();
        }
    }
    internal sealed class UpdateNoticeSchedule
    {
        private string _shown;
        private float _readySince = -1, _visibleSince = -1;
        internal bool Acknowledged(string version, string persistedVersion) =>
            string.IsNullOrEmpty(version) || version == persistedVersion || version == _shown;
        internal bool Due(string version, string persistedVersion, bool ready, float now)
        {
            if (Acknowledged(version, persistedVersion)) return false;
            if (!ready) { _readySince = -1; return false; }
            if (_readySince < 0) _readySince = now;
            return now - _readySince >= .5f;
        }
        internal bool ConfirmVisible(bool visible, float now)
        {
            if (!visible) { _visibleSince = -1; return false; }
            if (_visibleSince < 0) _visibleSince = now;
            return now - _visibleSince >= 2f;
        }
        internal void Shown(string version) { _shown = version; _readySince = _visibleSince = -1; }
    }
}
