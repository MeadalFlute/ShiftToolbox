# 设置布局审查处理回执

日期：2026-11-27。对应 `2026-11-27-settings-layout-review-ds.md`。
审查原结论为无阻断项；本轮选择局部修复，不将所有维护建议视作已证实缺陷。

## 已处理

| 审查项 | 处理 |
| --- | --- |
| P2-1 开关标签宽度硬编码 | 在最终缩进位置更新 RectTransform 后读取原生 TMP 实际宽度；仅未取得有效宽度时使用原有 36px 备用估算。不是额外增加一行空白。 |
| P2-2 依赖关系三份定义 | SettingRow 保存自身 Config，ParentsEnabled 遍历已声明父链；删除 IsChemistryChild 和逐功能门控分支。缩进、搜索上下文和交互依赖共用 Parent。增加实际生产类型的两级父链四组合契约。 |
| P3-2 兼容性文案和开关状态 | 按语言及两个兼容性标志缓存文案；只有勾选或可用性改变才写 Toggle。语言重建和兼容状态变化仍生效。 |
| P3-4 对端测试不可复现 | Test.ps1 自动按 SHA256 留存 QuickSL DLL，并验证复制后一致性；以后测试使用留存路径而不是活动安装目录。 |
| 搜索文本排版重复 | 查询分词/标准化每次筛选只做一次；每行缓存文本、实际宽度、字体、字号、字形及测高结果。文本/宽度/语言重建变化会重新测量。 |
| 每帧置顶层级改写 | 仅 pinRoot 不是末尾兄弟时调整；仅窗口需要重新挂入 pinRoot 时释放原生 adoption。保留 LateUpdate 顺序检查和原生 SyncScale，以兼容第三方焦点/缩放变化。 |
| 每帧平板徽标排版 | 字体/材质/字号/字形、标记、标题尺寸/位置/实际矩形及缩放未改变时跳过重新排版；变动时使用既有布局与恢复逻辑。不写顾客名称。 |
| 改键枚举分配 | 缓存 KeyCode 数组，不再在捕获的每帧重新枚举分配。 |
| Release 清理遗漏 | Release 在销毁运行根前调用 Clear，并以 finally 保证根释放；普通 OnDisable 的已有清理保留，清理方法可重复调用。 |

## 保留或暂缓

- P3-1：保留搜索词跨关闭/语言重建的记忆行为。已有可见搜索框、清除按钮和无结果提示；没有玩家反馈证明应更改此交互。
- P3-3：极窄共享宿主仍可能产生高行。独立窗口固定 480px；不在本轮擅自限制兄弟模组宿主，也不以单行截断隐藏完整设置文本。窄宽度问题作为残留边界记录。
- 图钉悬停仍每帧维持原生 tooltip，避免原生/其他 mod 隐藏提示后无法恢复；未改变 overlay 生命周期。
- OptionalModCompatibility 扫描缓存暂缓，不引入最多一秒的启停失效窗口；已有 tooltip 兼容检测为一秒周期。
- 未扩大为全仓 catch 重构或改变面板异常后的关闭/冷却策略；该项需要独立故障复现和生命周期测试。
- ID 常量已有集中定义及状态变化日志；未添加逐帧或每秒重复的“未检测到”日志。
- DS 的搜索 1–2ms 为估算，本轮没有游戏 profiler 数据，不宣称实际帧耗时已测或显著提升。

## 验证

完整 Test.ps1 通过，构建零警告、零错误：

```powershell
.\scripts\Test.ps1 -GameDir 'E:\SteamLibrary\steamapps\common\Probably Stolen' `
  -QuickSLDll 'D:\Program\GameProject\ShiftToolbox\out\peer-quicksl\2E7CFF419C3DB58913486680E53C87ADD0CEFC3AD9837C9FF98DEB44BF02C781\ProbablyStolenTools.dll'
```

- 71 组规则、实际设置父链/搜索契约、52 个原生 Harmony 挂点检查通过。
- 官方加载器扫描：Capabilities、Findings、HardFlags、Error、Pending 均为空，843 methods。
- 独立游戏 Mono 夹具、双程序集协议通过；离线 Unity internal-call 提示不代表实机验收。
- 固定对端为拆分版 QuickSL，不是旧版 hotfix；哈希为上述目录名。
- git diff --check 通过。未启动游戏、未调用 computer use。

## 部署

确认没有游戏进程后，使用 Deploy.ps1 备份并部署。

- 回执：`out/deploy-20261127-094957/deployment.json`。
- DLL SHA256：`EA4FC351241449ABA390FA9FE6898C3B30F0ADE89C778AD6836203F13862AAD4`。
- 构建与安装 DLL 哈希一致；111 个既有玩家文件未变化，无设置迁移。
- QuickSL 未改动；未提交、推送、上传、升版或增加权限。

## 实机复验

- 中英文搜索、清空、父开关及两级子开关灰显，确认勾选偏好保持。
- 独立及共享设置面板中，长文本换行无裁切、无新增大面积留白。
- 平板与普通窗口置顶/取消、多个置顶顺序、拖动及 UI 缩放；关闭/停用后恢复。

生产文件：ToolboxPanel.cs、SettingsSearch.cs、NativeWindowGestures.cs、ToolboxRuntime.cs。
其余已有未提交改动不属于本轮新增，不应以本回执代替前序轮次整体审查。

## 实机反馈后的灰显修复

玩家已确认改变尺寸后的换行正常、置顶未发现问题；父开关关闭后，未勾选的子项
变灰，但已勾选的子项未明显变灰。此前只使用 Toggle.interactable，其原生视觉
转换仅覆盖 targetGraphic，不保证文字和勾选图形同步灰显。

本次为每个工具箱设置开关根节点加入自己的 CanvasGroup：祖先关闭时整行 alpha
为 0.45，恢复时为 1。仍用 interactable 阻止点击，不清空勾选状态，不修改偏好。
初始化及逐帧更新共用 RefreshSetting，未变的状态不重写。父链仍只有一份定义。

- 新增实际生产类型契约：父/中间层四种组合下，叶子已勾选/未勾选均得到一致的
  禁用透明度，原有偏好保持，根开关不因自身未勾选而变淡。
- 完整 Test.ps1 退出 0；71 组规则、52 挂钩、独立 Mono 和固定对端协议通过。
- 官方扫描各风险列表仍为空，845 methods。离线测试不覆盖真实渲染颜色。
- 最新部署回执：`out/deploy-20261127-095623/deployment.json`，取代上面的部署。
- 最新 DLL SHA256：`A15D4C6C4E8F12FDA4D1F731928AC17E895E81768E6E39A6B6A1FD7ECB2CA951`。
- 部署前确认游戏退出。仅工具箱 DLL/manifest 部署；玩家文件验证结果见该回执。
- 需玩家确认整行变淡效果、不可点击，以及重新开启父开关后恢复且保留勾选。

## 独立复核（DS，2026-11-27 10:00，Asia/Hong_Kong）

复核者按上文逐条验证（只读，未改生产代码、未提交、未推送、未部署）。命令与结果：

```powershell
.\scripts\Test.ps1 -GameDir 'E:\SteamLibrary\steamapps\common\Probably Stolen' `
  -QuickSLDll 'E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\ProbablyStolenTools\ProbablyStolenTools.dll'
```

- 退出 0；`0 个警告 / 0 个错误`；`Passed 71 toolbox rule tests`；`PASS 52 native hook signatures`；
  `SCAN MethodsScanned: 845`，Capabilities/Findings/HardFlags/Error/Pending 均空；`git diff --check` 通过。
  日志：`out/receipt-settings-layout-test.log`（13336 B，`8A0FD634…`）。
- 对端冻结：`out/peer-quicksl/2E7CFF41…781/ProbablyStolenTools.dll` 464896 B，哈希与目录名一致；
  二进制含 `ToolboxBridge`/`PeerKeyUsed`、不含 `ChemistryAutomation`，确为拆分版而非旧全量包。
  `Test.ps1` 会按 SHA256 复制到该目录并在复制后校验，符合“不再依赖活动安装目录”的声明。
- 部署：`out/deploy-20261127-094957`（`EA4FC351…`）与 `out/deploy-20261127-095623`
  （`A15D4C6C4E8F12FDA4D1F731928AC17E895E81768E6E39A6B6A1FD7ECB2CA951`）两份回执均为
  `PlayerFilesVerified=111`、`InGameValidated=false`；当前构建与安装 DLL 均为 `A15D4C6C…`/215040 B，
  安装目录只有 `manifest.xml`（`932A3259…`，未变）与 `ShiftToolbox.dll`。
- 未发布：`HEAD=5cc3131`，无 remote、无 tag，manifest 仍为 `0.0.1`；工作树 30 项已改 + 17 项未跟踪。
- 代码声明抽查：`IsChemistryChild` 已删除（0 处）；`ParentsEnabled` 走单一 `Parent` 链（38）；
  `VisualAlpha` 0.45/1（40）与 `CanvasGroup`（294）存在；`RefreshSetting` 仅在变化时写
  `interactable`/`alpha`（299-306）；`CompatibilityMessage` 按语言+两标志缓存（166-181）；
  `CaptureKeys` 静态缓存（12、159）；`Release` 先 `Clear` 再 `finally` 释放根（ToolboxRuntime.cs）；
  置顶层级仅在 pinRoot 非末尾兄弟时调整（NativeWindowGestures.cs:142）；平板徽标按字体/材质/
  字号/字形/文本/标题矩形/缩放全等则跳过（245-254）；`LayoutRows` 先定位再读 TMP 实际宽度并缓存
  （391-408），回退仍为 `width - TextInset`（396）。
- 新增测试确为真实断言：`SettingsSearchTests.cs:7-14` 覆盖 `Prepare/MatchesPrepared`；
  `tests/Contracts/Program.cs:64-78` 用生产类型断言父/中间层四组合的 `VisualAlpha` 与根开关不变淡。

时序澄清（复核者按玩家说明修订）：第 54-58 行是玩家实机确认的基础项，随后玩家在同一轮反馈
“已勾选子项未明显变灰”，才有第 63-80 行的 CanvasGroup 修复与再次请求复验。这不是两份结论互相
否定，而是“通过 → 反馈 → 修复 → 待复验”的顺序在文档里没有写清。建议在第 54 行加一句
“以下为玩家本轮实机确认，灰显问题在其后由玩家反馈”，而不是删改结论。

无法从仓库验证的声明：第 54-58 行三项实机复验（搜索/清空、换行、平板与普通窗口置顶顺序与
UI 缩放）来自玩家实机结论，本目录没有对应的自动化证据；前序
`2026-11-27-pin-layer-regression-handoff.md` 明确要求“玩家验证前不得标注 live-accepted”，
建议在回执里标注来源（玩家反馈 vs 自动测试）。部署时“游戏已退出”只能由操作者保证（当前无游戏进程）。

残留风险（复核新增，均非阻断）：

1. 测量依赖原生布局已完成：`ForceUpdateRectTransforms()` 只更新锚点矩形，不驱动父级 `LayoutGroup`。
   若标签宽度由父级布局组决定，首帧可能读到旧宽度并落入缓存（缓存键只含文本/宽度/字体/字号/字形）。
   实机通过说明当前 prefab 下可用；换 UI 缩放、字体或 prefab 时需要复测，或改为布局回调后二次测量。
2. 每轮 `LayoutRows` 对每行调用 `Row()` 两次（392 定位、410 定高），多一次 `GetComponent`；
   只在重排时发生，可忽略。
3. 窄面板（P3-3）与 `OptionalModCompatibility` 缓存（P3-2 类）按回执“暂缓”处理，理由成立；
   若以后接入 1 秒缓存，注意 tooltip 路径的启停延迟会被玩家感知为“改了设置没立刻生效”。

结论：自动化验证、对端冻结、构建/安装哈希与“未发布”四项与回执一致，可作为本轮的处理记录；
但“实机验收”仍以玩家对整行变淡、不可点击、重开父开关后恢复的复验为准，本复核不代为宣称。
