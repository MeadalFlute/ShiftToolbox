using ShiftToolbox;

internal static class SettingsSearchTests
{
    internal static void Run(Action<string, Action> test, Action<bool> check)
    {
        test("prepared settings query is reusable across rows without changing token semantics", () =>
        {
            var words = SettingsSearch.Prepare("CHEM extr++");
            check(words.SequenceEqual(new[] { "chem", "extr" }));
            check(SettingsSearch.MatchesPrepared(words, "Chemistry", "Smart extrusion"));
            check(!SettingsSearch.MatchesPrepared(words, "Chemistry", "Water quality"));
            check(SettingsSearch.MatchesPrepared(words, "CHEMISTRY EXTRACTION"));
            check(SettingsSearch.Prepare(" +++ ").Length == 0);
        });
        test("settings search clears to all rows and ignores case and punctuation", () =>
        {
            check(SettingsSearch.Matches(null, "abc"));
            check(SettingsSearch.Matches(" ", "abc"));
            check(SettingsSearch.Matches("WINDOW pin", "Window Pinning"));
            check(SettingsSearch.Matches("shift+middle", "Shift + middle-click"));
        });
        test("settings search supports Chinese and English noncontiguous words", () =>
        {
            check(SettingsSearch.Matches("自动名", "容器自动改名", "Container auto naming"));
            check(SettingsSearch.Matches("auto nam", "Container auto naming", "自动改名"));
            check(SettingsSearch.Matches("chem extr", "化学辅助 Chemistry", "Smart extrusion"));
            check(!SettingsSearch.Matches("库存排列", "窗口置顶 Window pinning"));
        });
        test("settings search requires every query token and accepts configuration identifiers", () =>
        {
            check(SettingsSearch.Matches("win pin", "Windows.PinGesture"));
            check(SettingsSearch.Matches("wpg", "Windows.PinGesture"));
            check(!SettingsSearch.Matches("win absent", "Windows.PinGesture"));
            check(!SettingsSearch.Matches("zzz", "窗口", null));
            check(SettingsSearch.Matches("++", "任何设置"));
        });
        test("nested settings shift the entire row without moving its right edge", () =>
        {
            var root = SettingsRowLayout.Bounds(480, 10, 32, 0);
            var child = SettingsRowLayout.Bounds(480, 44, 32, 1);
            var grandchild = SettingsRowLayout.Bounds(480, 78, 32, 2);
            check(root.X == 4 && child.X == 20 && grandchild.X == 36);
            check(root.X + root.Width == child.X + child.Width);
            check(child.X + child.Width == grandchild.X + grandchild.Width);
            check(SettingsRowLayout.GuideX(0) > root.X && SettingsRowLayout.GuideX(0) < child.X);
            check(SettingsRowLayout.GuideX(1) > child.X && SettingsRowLayout.GuideX(1) < grandchild.X);
            check(SettingsRowLayout.Bounds(20, 0, 32, 2).Width == 1);
        });
        test("settings descriptions use measured text height instead of a fixed empty block", () =>
        {
            check(SettingsRowLayout.TextHeight(13.1f, 18) == 18);
            check(SettingsRowLayout.TextHeight(35, 18) == 39);
            check(SettingsRowLayout.TextHeight(80, 18) == 84);
            check(SettingsRowLayout.TextHeight(17, 32) == 32);
            check(SettingsRowLayout.Gap == 2);
        });
    }
}
