int passed = 0;
void Test(string name, Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
void Check(bool value) { if (!value) throw new Exception("Assertion failed"); }
ChemistryRulesTests.Run(Test, (value, message) => { if (!value) throw new Exception(message); });
CompositionDetailsTests.Run(Test, Check);
WindowSnapTests.Run(Test, Check);
SettingsSearchTests.Run(Test, Check);
TooltipCompatibilityTests.Run(Test, Check);
RapidBoilingTests.Run(Test, Check);
Console.WriteLine("Passed " + passed + " toolbox rule tests");
