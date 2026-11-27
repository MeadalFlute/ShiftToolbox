# Shift Toolbox 设置布局轮次复查（DS）

日期：2026-11-27（Asia/Hong_Kong）。复查对象：`research/2026-11-27-settings-layout-review-handoff.md`
及其声明的源码、测试、README 与部署回执。本轮只做代码与文档复查：未修改生产代码、
未提交、未推送、未部署、未升版、未上传。实机部分仅采信玩家“UI 布局已测、未发现问题”的反馈。

## 结论

**无阻断项。** 交接文档的描述与源码一致：标签改为注册原生标签根节点、说明按实测文本高度
换行、父子整行缩进与竖线、搜索含父级上下文、重排保留且约束滚动位置，均可在源码与自动
测试中复核。提出 2 条 P2 建议与 3 条 P3 建议，另有 1 条关于验证可复现性的 P3。

- P1：无。
- P2：`36px` 换行宽度为硬编码估算；设置依赖关系在三个地方平行硬编码。
- P3：搜索词跨开关保留；面板打开期间每帧重建兼容性文案并逐帧写 `interactable`；
  极窄面板下行高膨胀；`-QuickSLDll` 指向活动安装目录导致联合测试不可复现。

## 复核范围与证据

读到并逐行核对的源码：`src/ShiftToolbox/ToolboxPanel.cs`（419 行全文）、
`src/ShiftToolbox/SettingsSearch.cs`（41 行全文）、`tests/Rules/SettingsSearchTests.cs`、
`tests/Contracts/Program.cs`（层级/搜索与联合协议两段）、`README.md` 差异、`AGENT.md` 本轮段。
用反编译存根确认了 `CustomUIElement.Rect` 是元素根、`text` 是子节点 TMP，与交接文档
“原先注册 TMP 子节点”的前提一致。

自动验证按交接文档的命令复跑，结果一致：

```
.\scripts\Test.ps1 -GameDir 'E:\SteamLibrary\steamapps\common\Probably Stolen' `
  -QuickSLDll 'E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\ProbablyStolenTools\ProbablyStolenTools.dll'
```

- 退出码 0；构建 `0 个警告 / 0 个错误`。
- `Passed 70 toolbox rule tests`；`PASS 52 native hook signatures`。
- 官方扫描：`Capabilities/Findings/HardFlags/Error/Pending` 均为空，`MethodsScanned: 840`。
- `git diff --check` 无输出（退出码 0）。
- 当前构建 `src/ShiftToolbox/bin/Release/Mono/ShiftToolbox.dll` = `594D264CF0DF2484…`
  /213504 B，与安装目录、`out/deploy-20261127-092441/deployment.json` 记录一致；
  回执 `PlayerFilesVerified=111`、`LegacySettingsCopied=false`、`InGameValidated=false`。
- Mono 宿主的 `internal call … out of sync` 提示属离线宿主限制，与交接文档说明一致，
  不构成游戏内故障证据。

## 逐条核对交接声明

| 交接声明 | 复核结果 |
| --- | --- |
| 说明不再固定占 96px，按实际字体/文本/宽度测高 | 源码已无 `96` 常量；`SettingsRowLayout.TextHeight` = `max(min, ceil(measured)+4)`（SettingsSearch.cs:12），`LayoutRows` 用 `GetPreferredValues(text, width - inset, ∞)`（ToolboxPanel.cs:369-370）。 |
| 标签统一注册根节点并清理自身布局/边距/对齐 | `Label()` 关闭根节点 `LayoutGroup`、关闭子 TMP 的 `ContentSizeFitter` 并拉伸、`margin=0`、`TopLeft`、`raycastTarget=false`（392-407）；各处 `Register` 均传 `element.Rect`（221/225/229/232/243/285）。 |
| 子开关跟随父开关，整行右移 16px，右边界不变 | `Bounds` 左边界 `Padding + depth*Indent`、宽度 `width - 2*Padding - depth*Indent`（SettingsSearch.cs:10）；`Row()` 以 `sizeDelta.x = -(2*Padding+inset)`、`anchoredPosition.x = inset/2` 精确复现，右边界恒为 `width - Padding`（408-416）。测试 29-40 覆盖。 |
| 每层一条淡色、不可射线命中的竖线，随行过滤/销毁 | `Register` 为 `0..Depth-1` 建 1px `Image`，`raycastTarget=false`，高度 `height+Gap`（294-309）；`LayoutRows` 里与行一起 `SetActive`（380）。 |
| 依赖分组与真实父子一致 | 嵌套（236-276）、`IsChemistryChild`（165-167）、`UpdatePanel` 的 `interactable` 规则（129-140）三处逐一对照，当前**完全一致**（见 P2-2 的维护风险）。 |
| 搜索含父级关键词、命中子项保留祖先、命中父项展示子项、不保留空章节/竖线/占位 | `VisibleRows`（337-352）按“自身/分组/祖先/组祖先”匹配并对命中项补祖先与组；隐藏行不参与 `Row()` 定位，故无占位；测试 Program.cs:45-52 用真实 `SettingRow` 断言四种查询。 |
| 文本/宽度变化重排保留并约束滚动；仅改搜索词回顶部 | `LayoutRows(resetScroll)`：`Filter()` 传 `true`（351），宽度变化与兼容性变化传 `false`（154-155），位置 `Clamp(scroll, 0, height+4-viewport)`（366-367）。 |
| README 同步层级说明、删掉失效的“底部提示影响范围” | README 已加入“子功能紧跟父开关并整体缩进，细竖线表示从属层级；搜索子功能时保留父开关”与“兼容性说明按当前文本和面板宽度自动换行，不预留固定高度”；`Select-String '底部|范围|96px'` 无命中。 |

## 发现

### P2-1 开关行换行宽度按 36px 硬编码估算（ToolboxPanel.cs:285、369-370）

`Register(..., parent, builder.Last.text, 36)` 把开关标签的可用宽度记为“行宽 − 36”，
但 `CustomUIElement.text` 的宽度由原生 toggle 预制体的布局决定，代码里没有来源依据。
若实际标签宽度**小于** 36 的估算，测高会偏小，最后一行可能被裁；若**大于**，
则会重新出现本轮刚清掉的空白。`Label()` 路径没有这个问题（TMP 被拉伸到行宽，测宽与实际一致）。

建议：首次布局后读 `builder.Last.text.rectTransform.rect.width` 作为真实可用宽度
（为 0 时回退 36），或在 `TextHeight` 上再加一行行高的安全余量。玩家实机已通过，
因此这是**残留风险而非本轮缺陷**；游戏更新 toggle 预制体或 UI 缩放变化时需要复测。

### P2-2 同一份依赖关系在三个地方平行硬编码

- 嵌套父级：`BuildOptions` 逐项传 `parent`（236-276）
- 可用性归类：`IsChemistryChild`（165-167）
- 交互状态：`UpdatePanel` 内的 `interactable` 规则（129-140）

当前三处一致（化学 8 项、成分 3 项、窗口/详情/鉴定各 2 项），但下一次新增子项时，
只补其中一两处就会静默漂移：例如新化学子项漏进 `IsChemistryChild`，化学主开关关闭时
它仍可点击；新子项漏进 `interactable` 规则，父开关就不再生效。这类漂移不会让任何
现有测试失败。

建议：改为单一表驱动（`ConfigEntry → 父 Entry + 可用性谓词`），由它同时生成行、
缩进与 `interactable`；并在 Rules/Contracts 中断言“每个注册了父级的行都在表里、
每个谓词引用的 Entry 都已注册”。

### P3-1 搜索词跨开关保留（18、322；ClearPage 79-89 未重置 `_query`）

关闭面板再打开（或切换语言重建）时搜索框会带回上次的查询并继续过滤。空结果时有
“没有匹配的设置”行，但顶栏除了搜索框本身没有“正在筛选”的提示，容易让玩家以为
选项丢了。建议在 `ClearPage` 清空 `_query`（语言重建可保留），或加一个可点的筛选标记。

### P3-2 面板打开期间每帧重建兼容性文案并写 `interactable`（129-149、168-175）

`CompatibilityMessage()` 每帧做两次本地化取值 + 拼接，再与旧值比较；`_toggles` 里
每个开关每帧写 `interactable` 与 `SetIsOnWithoutNotify`。功能正确，但面板开着就持续
产生小对象与 UI 置脏。建议按 `(AdvancedUI, ItemDetails, locale)` 缓存文案，
`interactable` 只在门控状态变化时写。

### P3-3 极窄面板下行高膨胀（SettingsSearch.cs:10；ToolboxPanel.cs:369）

`Bounds` 把宽度 `Clamp` 到最小 1，`LayoutRows` 又以 `max(1, width - 36)` 测高。
共享面板被拖得很窄时，每行会退化成“每行一字”的极高行，`_height` 迅速变大；
滚动位置仍被夹在 0，不会崩溃，但布局不可用。建议给内容宽度设一个可读下限
（例如 160px）并在此之下退化为单行省略，或对独立面板限制最小尺寸。

### P3-4 联合协议测试依赖活动安装目录，结果不可复现

`scripts/Test.ps1 -QuickSLDll` 指向 `Mods\ProbablyStolenTools\ProbablyStolenTools.dll`。
本次复跑时该文件已是拆分版 `2E7CFF419C3DB589…`/464896 B（01:42 部署），
而不是 0.9.10 发布版 `CF7751B4…`；因此 `PASS dual-assembly …` 的握手对象是拆分版，
证据本身有效，但**同一份交接文档在不同时间复跑会对上不同 DLL**。
建议把对端 DLL 复制到 `out/peer-quicksl/` 并在回执里记录哈希。

## 无需求改的观察

- 兼容性说明挂在“修改常规物品提示（总开关）”下（243），因此获得 16px 缩进与一条竖线；
  它与该开关确实是同一件事（AdvancedUI/ItemDetails 让出提示控制），搜索其关键词时
  也把该开关一并带出，读起来是“这个开关的说明”，语义成立。
- 竖线按行生成、高度含 `Gap`，视觉上是分段虚线而非连续竖线；与“随对应行一起过滤及
  销毁”的描述一致，属既有观感取舍，不构成问题。
- `VisibleRows` 保证父级始终可见，因此不会出现“子项可见而父行/竖线缺失”的孤立状态；
  因为 `Register` 总是先注册父级（294-309），`Depth` 与竖线数量也不会算错。

## 未覆盖与边界

- 实机：仅玩家对本轮描述项（中英文、480px 独立面板、双装共享面板、无大块留白不裁字、
  缩进与竖线、搜索上下文、父子勾选保持、重排不跳顶）做了人工确认；TMP 换行/裁剪、
  UI 缩放、字体回退、letterbox、共享面板 380px 等仍无自动化证据。
- 工作树还含约 30 项此前未归档提交的改动（窗口手势、置顶层级、tooltip 兼容、拆分协作），
  本轮没有逐一重审；这些轮次交接文档里声明的实机边界仍然有效。
- 不宣称本轮已完成 Unity 验收、工坊可见性验证，或部署回执之外的安装状态；
  回执本身 `InGameValidated=false`。

## 补充：性能与对原版的影响（同一轮追问）

上面是对布局正确性的复查；这一段回答“有没有性能问题 / 过度防御 / 兼容会不会影响原版”，
范围扩到常驻每帧路径与兼容层，结论按影响排序。

### 每帧/每次输入的热点（有则修，不影响正确性）

1. **置顶窗口每帧改写层级**（`NativeWindowGestures.cs:359-370` → `119-153`）：只要存在被固定
   窗口，`LateTick` 每帧调用 `Raise()`，其中 `_pinRoot.SetAsLastSibling()`（135）无条件执行，
   并 `UIFamilyLayer.SyncScale()`、遍历全部置顶项。层级写入会让所在 Canvas 失效重建，
   固定项越多越明显。建议：仅当 `_pinRoot` 之后确实还有兄弟、或挂载关系变化时才动层级，
   其余交给 `Front`/`Opened` 事件（它们已经调用 `Raise`）。
2. **置顶平板每帧 TMP 全量排版**（`Tick` 321-331 → `DecorateTablet` 238-281）：每帧对每个置顶
   平板执行 `badge.GetPreferredValues(text)`（一次完整文本排版）、两次无条件写
   `title.sizeDelta/anchoredPosition`（264-279）与 `GetColorFromPalette`。建议按
   （字体、字号、文本、标题宽度）缓存宽度，位置写入前判等。
3. **设置面板每敲一个字符重排全表**（`ToolboxPanel.cs:351` → `354-387`）：`Filter()` 以
   `resetScroll=true` 调用 `LayoutRows`，对每个可见行做 `GetPreferredValues`（369-370），
   同时 `SettingsSearch.Matches` 每行都 `query.Split` + `StringBuilder`（SettingsSearch.cs:21、35）。
   按 TMP 单次排版 30–60µs 估算，40 行可见时每次按键约 1–2ms，中文输入法逐字提交会看到顿感。
   建议缓存行高（键：行文本 + 宽度），或把重排合并到下一帧。
4. **兼容性文案每帧重建**（`ToolboxPanel.cs:168-175`，调用点 141-149）：打开面板期间每帧
   构造 2 个本地化字符串再比较，纯小对象分配。按 `(AdvancedUi, ItemDetails, locale)` 缓存即可。
5. **改键捕获期间每帧 `Enum.GetValues(typeof(KeyCode))`**（158）：每次分配 500+ 元素数组并装箱
   枚举，只在捕获的几秒内发生；静态缓存一次即可。
6. **图钉悬停时每帧重开提示**（`NativeWindowGestures.cs:602` → `Show()`）：`OverlayHandler.ShowTooltip`
   每帧被调用，原版 overlay 会重新排版/定位。建议鼠标位置或文本变化时才重显示。

可以忽略的部分：面板关闭时 `Update` 只做 `Plugin.Down(CfgKeyPanel)` 与 `_page == null` 早退
（104-121）；`PinnedCompositionTooltip`/`QuickInspectionPatch` 在空状态早退（101/68）；
`ToolboxIntegration.Tick` 每秒一次（87-88）；`Toggle.SetIsOnWithoutNotify` 与
`Selectable.interactable` 在值未变时由 Unity 侧短路，每帧赋值不是热点。

### 过度防御

- 全仓 **102 处 `catch`，其中 35 处是空 `catch { }`**。`ToolboxPanel.Update`（94-102）对任何异常
  的反应是**销毁面板 + 停 5 秒**，而日志按 `_error` 只写第一条：真实 bug 会表现成“面板自己
  关了、日志只有一行”，可诊断性差。建议把面板级兜底降为“本帧跳过”，把 `catch {}` 收窄到
  确实无害的销毁/还原路径。
- `Guard()` 包裹所有输入回调（10 处）是合理设计：单个事件异常不会进原版调用栈。
- `ToolboxIntegration.Read` 异常时返回 `true`（视为 busy）是正确方向的 fail-closed。
- `OptionalModCompatibility.IsRunning`（OptionalModCompatibility.cs:3）每次调用都重扫
  `ModLoader.Mods` 并比较字符串，而它被 tooltip/合成路径逐项调用（`LiquidComposition.cs:54/81/88`、
  `ChemistryAutomation.cs:65/227/270`）。建议挂在已有的每秒 `Tick` 上缓存布尔。

### 对原版的影响

1. **挂点层**：52 个已安装挂点中有 15 个 Prefix（可短路原版方法），37 个 Postfix（观察/追加）。
   Prefix 短路集中在快速反应、快速煮沸、自动鉴定、双击查看、模块槽解锁、跳过对话、提示改写
   一类功能上；关闭开关即恢复原版路径，不存在“关了还拦”的情况。
2. **默认开启、会改变原版观感的功能**（`Plugin.cs:160-241`）：自动鉴定、默认提示改写
   `ModifyRegular=true`、化学标注与自动搅拌/智能萃取、快速查看、窗口磁吸与置顶均为 `true`；
   `SnapRequiresShift`、`PinButton`、`UnlockWorkingModules`、`RapidReactions`、`RapidBoiling`、
   `SkipCustomerDialogue` 为 `false`。也就是说“装了就有改动”是设计如此，而不是兼容层带来的。
3. **对原版对象的写入点**：窗口标题加 `<color>` 前缀（`Decorate` 182-190）、把置顶窗口临时
   `SetParent` 到自己的 `_pinRoot`（148）、向原版标题节点追加子 GameObject（`PinControl` 456、
   平板徽标 243）。正常路径都会恢复：`Restore`（203-236）、`Disable`（398-413，先还原再销毁
   `_pinRoot`）、`Plugin.OnDisable`→`Clear`→`Release`（265-278）。**缺口**：`ToolboxRuntime.Release()`
   只销毁 `_root`，不调用 `NativeWindowGestures.Disable()`，而 `_pinRoot` 挂在游戏
   `UIFamilyLayer.RaisedCanvas` 下；若将来出现“运行中卸载 mod”的路径，置顶窗口会留在被临时
   父节点下。建议在 `Release()` 里补一次 `Clear()`。
4. **存档/物品层**：不读写存档（`ToolboxLoadGuard` 在读档/存盘期间整体暂停，30/38）；机器模组槽
   解锁只改内存且默认关闭；自动化只在玩家交互时介入，不落盘额外状态。
5. **兼容层本身**：`TooltipCompatibility`（15-27）按 mod ID 字符串（`tinyblack.advancedui.prototype`、
   `item_details`）每秒检测一次；命中后让出提示控制但**不会移除已安装的 52 个挂点**，原版调用
   仍会进 Prefix 做几次布尔判断（可忽略，但不是零）。脆弱点：ID 硬编码，对方改名/改 ID 就失效，
   会退回“两边都改写提示”的叠加状态；VBE 同理依赖 `vanilla.brewing.expansion` 这个 ID。
   建议：ID 列表集中成常量并在日志里打印“检出/未检出”，便于用户自查。

### 结论

设置布局这一轮没有把成本加进每帧路径（除第 3 条“按键重排”外都是事件驱动）；现有热点几乎都
来自更早的窗口置顶/提示轮次。若只修 4 处，建议顺序：3（打字手感）→ 1、2（置顶窗口 CPU）→ 4，
都是几十行内的局部改动，不影响本轮已验收的布局行为。
