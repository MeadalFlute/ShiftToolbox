int passed = 0;
void Test(string name, Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
void Check(bool value) { if (!value) throw new Exception("Assertion failed"); }
ChemistryRulesTests.Run(Test, (value, message) => { if (!value) throw new Exception(message); });
Test("Toolbox auto blend is available on stable 0.46D and yields on Beta or unknown builds", () =>
{
    Check(ShiftToolbox.ChemistryRules.ToolboxAutoBlendSupported("0.46D"));
    Check(!ShiftToolbox.ChemistryRules.ToolboxAutoBlendSupported("1.0.0.16"));
    Check(!ShiftToolbox.ChemistryRules.ToolboxAutoBlendSupported("1.0.1.2"));
    Check(!ShiftToolbox.ChemistryRules.ToolboxAutoBlendSupported(null));
});
Test("group blend stages compatible ingredients, skips another product and reserves a native tail",
    () => ChemistryRulesTests.GroupPrefix(Check));
CompositionDetailsTests.Run(Test, Check);
WindowSnapTests.Run(Test, Check);
SettingsSearchTests.Run(Test, Check);
TooltipCompatibilityTests.Run(Test, Check);
RapidBoilingTests.Run(Test, Check);
Test("a new toolbox brief waits for a stable shop and remembers acknowledgement", () =>
{
    var schedule = new ShiftToolbox.UpdateNoticeSchedule();
    string revision = ShiftToolbox.UpdateNoticeContent.Revision;
    Check(!schedule.Due(revision, "old-brief", true, 1f));
    Check(!schedule.Due(revision, "old-brief", false, 2f));
    Check(!schedule.Due(revision, "old-brief", true, 3f));
    Check(schedule.Due(revision, "old-brief", true, 3.5f));
    Check(!schedule.ConfirmVisible(true, 4f));
    Check(!schedule.ConfirmVisible(false, 5f));
    Check(!schedule.ConfirmVisible(true, 6f));
    Check(!schedule.ConfirmVisible(true, 7.5f));
    Check(schedule.ConfirmVisible(true, 8f));
    schedule.Shown(revision);
    Check(!schedule.Due(revision, "old-brief", true, 20f));
    Check(!new ShiftToolbox.UpdateNoticeSchedule().Due(revision, revision, true, 20f));
});
Console.WriteLine("Passed " + passed + " toolbox rule tests");
