# Shift工具箱 | Shift Toolbox

《深空当铺 / Probably Stolen》的独立辅助模组。从 QuickSL 0.9.9 拆分，
Mod ID `shift.toolbox`，初始版本 **0.0.1**，作者 **米德**。

无需安装 QuickSL、MelonLoader、BepInEx 或公共前置模组。使用游戏自己的
Mono / IMod / Harmony 加载器，仅声明 `files` 权限，不读写玩家存档。

## 功能

- 快速鉴定摘要、自动鉴定报价与可选自动提交、双击调用已有放大镜。
- 普通顾客对话快进；选择、重要事件和特殊对话保留原版处理。
- 水质、荧光莓与酿酒品质标注；原版语言键优先，缺失时安全回退。
- Shift 成分详情：容器列出名称、实际含量及占比，水龙头仅列占比；
  全部非零组分按占比降序排列，也支持滴管、量筒等小容器。
- 移动物品、倾倒或使用工具时，按住详情键仍可查看目标提示。
- Shift + 鼠标中键固定物品详情，跟随物品和容器关闭；不触发左键搬运。
- 化学成分标注、容器自动命名、水培营养液识别、优质试剂 `*` 标记。
- 自动搅拌、智能挤出（主成分至少 70% 且唯一配方时选品，不自动生产）。
- 快速萃取、快速化学反应、快速烧开水，三项均默认关闭，分别开启。
- 鱼池、净水器、水培和蒸发器预测；水培显示生长评分、剩余营养液和分品质产量。
- 运行中机器模组槽解锁，默认关闭，支持放入和取出，不解锁其他仓位。
- Shift 拖动窗口磁吸；Shift + 中键点击窗口标题/背景切换置顶，后置顶的在上。

化学主开关不控制独立的容器/水龙头详情开关。原版酿酒标注直接展示，
机器完整预测按住详情键展示，机器警报同时出现在普通提示中。
Vanilla Brewing Expansion 的配方容器保留扩展行为；对其营养果/梦帽菇入桶
附带的原版溶解行为有专门保护。灯牌回溯兼容归 QuickSL，不属于工具箱。

## 安装和设置

将 `ShiftToolbox.dll` 和 `release/manifest.xml` 放入
`<游戏目录>\Mods\ShiftToolbox\`，在游戏的模组列表启用并按提示重启。
不要把构建工具、测试宿主或游戏程序集放进 Mods。

主菜单或游戏内的模组设置 -> Shift工具箱 -> **打开Shift工具箱**。
独立面板的快捷键默认未绑定，可在工具箱设置中指定；详情键默认 Shift，
绑定任一 Shift 时左右均可使用。磁吸/固定手势仍使用物理 Shift。

设置保存于玩家数据目录的 `ShiftToolbox.settings.xml`。
首次启动只读导入同目录旧 `PSTools.settings.xml` 中的辅助功能设置，
已有工具箱设置优先；不导入回溯设置、旧 F8 面板键、面板位置或公告记录。
旧文件不修改。迁移完成后两边设置相互独立，删除旧配置不会影响已迁移值。

## 与 QuickSL 双装

两者可以分别单装。与**拆分后的 QuickSL** 双装时，使用一个面板的
“回溯 / QuickSL设置 / Shift工具箱”三个页面，每页由所属模组维护和保存。
两边的游戏模组设置入口都可打开共享面板。

没有共同 DLL，没有强制加载顺序，也不增加权限。QuickSL 回溯/读档时工具箱
暂停自动化并清理临时详情。改键时阻止占用另一边已用的按键；恢复默认时，
跨模组冲突的默认按键留空。手工 XML 中的重叠按键仍需自行修正。

旧 QuickSL 0.9.9 发布包仍自带工具功能。若同时安装这种旧包，工具箱暂停业务
以防重复执行，并提示更新 QuickSL；不会擅自禁用或改写旧模组。
当前拆分候选暂未升 QuickSL 版本，以是否支持协作协议区分，不靠版本号猜测。

## 构建与验证

需要 .NET 8 SDK 和游戏程序集，游戏路径不入 Git。

```powershell
.\scripts\Build.ps1 -GameDir "<游戏目录>"
.\scripts\Test.ps1 -GameDir "<游戏目录>"
.\scripts\Deploy.ps1 -GameDir "<游戏目录>"
```

也可设置环境变量 `PROBABLY_STOLEN_FULL_DIR`。可选双装协议验证：

```powershell
.\scripts\Test.ps1 -GameDir "<游戏目录>" -QuickSLDll "<QuickSL构建DLL>"
```

测试包括 56 项直接链接生产源码的规则测试、原生挂点/manifest/官方权限扫描、
隔离 XML 迁移，以及不加载 QuickSL 的游戏 Mono 离线夹具。
声明支持 0.46D 与 beta 1.0.0.16；本轮仅有 beta 原始程序集可供重验，
不以 beta 通过代替稳定版实机验证。

部署前关闭游戏；脚本备份旧安装并核对玩家目录既有文件未变化。
离线通过不等于 Unity 输入、窗口布局或实际游玩已验收。

## 维护与反馈

`src/ShiftToolbox` 为生产源码，`tests` 与 `scripts` 可独立运行，不依赖兄弟仓库。
`AGENT.md` 记录维护边界与跨模组协议。此仓库独立 Git 管理，暂未配置远程。

请附游戏/模组版本、其他模组列表、`ShiftToolbox.log` 及轮转文件、
`ShiftToolbox.settings.xml` 和 `Player.log`；回溯问题另附 `PSTools` 日志。
设置中的“查看日志”可查看末尾 400 行并复制路径，日志按 4 MiB 轮转三份。

## English

Independent utility mod for Probably Stolen, separated from QuickSL 0.9.9.
ID `shift.toolbox`, version **0.0.1**, author **米德**. No QuickSL or shared runtime
dependency is required; only the game's native loader and the `files` capability.

Includes inspection, water/brewing labels, held/pinned detail tooltips, chemistry
automation and projections, working-machine module access, window snapping and
pinning. Rapid extraction, rapid reactions, rapid boiling and module unlocking
default to off. Native localized terms are reused, with safe English fallbacks.

Open settings from the game's Mods settings. The panel hotkey is unbound initially;
details default to either Shift. Physical Shift + middle-click pins item details
or a window title. On first use, owned utility preferences are imported read-only
from legacy `PSTools.settings.xml`; existing toolbox values win.

With the split QuickSL installed, both use separate pages of one panel and keep
separate configuration files. Legacy bundled QuickSL suspends toolbox behavior
to prevent duplicate actions. No sibling repository is needed to build or test.
The commands above accept the game folder or `PROBABLY_STOLEN_FULL_DIR`.

Only beta 1.0.0.16 assemblies were available for this round. Offline rule/native
Mono tests do not verify Unity rendering or real gameplay. Attach toolbox logs,
settings and `Player.log` when reporting problems.
