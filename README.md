# Shift工具箱 | Shift Toolbox

[中文]() | [English](README_EN.md)

《深空当铺 / Probably Stolen》的辅助功能模组，从 QuickSL 拆分而来，可单独使用，也可与 QuickSL 同时安装。

## 功能

- 快速鉴定摘要、自动报价与可选自动提交，双击调用已有的放大镜。
- 普通顾客对话快进；选择、重要事件和特殊对话保留原版处理。
- 水质、荧光莓与酿酒品质标注；原版语言键优先，缺失时安全回退。
- Shift 成分详情：容器列出名称、实际含量与占比，全部非零组分按占比降序；支持滴管、量筒等小容器。
- 移动物品、倾倒或使用工具时，按住详情键仍可查看目标提示；Shift + 鼠标中键可固定详情。
- 化学成分标注、容器自动命名、水培营养液识别、优质试剂 `*` 标记。
- 自动搅拌、智能挤出（主成分至少 70% 且配方唯一时选品，不自动生产）。
- 快速萃取、快速化学反应、快速烧开水，三项默认关闭，可分别开启。
- 鱼池、净水器、水培和蒸发器预测；水培显示生长评分、剩余营养液与分品质产量。
- 运行中的机器模组槽解锁，默认关闭，只解锁模组槽。
- 拖动窗口自动磁吸（可设为需要 Shift）；Shift + 中键点击标题栏切换置顶，后置顶的在上。
- 设置页支持按中英名称、分类和配置键模糊搜索，清空后恢复全部分组。

## 安装

- **手动安装**：将 `ShiftToolbox.dll` 和 `manifest.xml` 放入 `<游戏目录>\Mods\ShiftToolbox\`，在游戏模组列表启用并按提示重启。
- **GitHub 版本**：从 [Releases](https://github.com/MeadalFlute/ShiftToolbox/releases) 下载压缩包，解压后放入上面的目录即可。
- 工坊上传在本模组正式发布后进行；请以 Releases 和工坊页面上的版本号为准。

单独安装即可使用全部功能。与拆分后的 QuickSL 同时安装时，两者共用一个功能面板，各自保存设置。

## 使用

- 打开面板：默认 **F8**，或主菜单 / 游戏内 → 模组设置 → Shift工具箱 → **打开Shift工具箱**。
- 详情键：默认 Shift，绑定任一 Shift 时左右均可使用；需要 Shift 的磁吸与固定手势仍使用物理 Shift。
- 靠前的“修改常规物品提示”总开关可统一关闭悬停标注、提示内改名和机器警报，不影响自动操作。
- 启用 AdvancedUI 时，工具箱会主动让出常规提示与详情提示，避免重复渲染；停用后自动恢复。
- 设置与日志保存在玩家数据目录的 `ModData\shift_toolbox\`，不读写游戏存档。

## 兼容说明

- **QuickSL**：拆分版通过公开服务协议共享面板；旧 0.9.x 完整包仍自带工具功能，同时安装时工具箱暂停业务以避免重复执行。
- **AdvancedUI / Item Details**：自动让出对应的提示渲染，不修改已保存设置。
- **Vanilla Brewing Expansion**：保留扩展自己的配方容器行为，并对其入桶溶解行为做了保护。
- **Proper Signboards**：灯牌回溯兼容归 QuickSL，不属于工具箱。

## 反馈

请附 `ShiftToolbox.log` 及其轮转文件、`ShiftToolbox.settings.xml`、`Player.log`，以及游戏与模组版本、其他模组列表。
回溯相关问题请同时附 QuickSL 的 `PSTools.log`。设置面板内可直接查看日志末尾并复制路径。

## 开发

需要 .NET 8 SDK 与游戏程序集，游戏路径不进入 Git。

```powershell
.\scripts\Build.ps1 -GameDir "<游戏目录>"
.\scripts\Test.ps1 -GameDir "<游戏目录>"
.\scripts\Deploy.ps1 -GameDir "<游戏目录>"
```

与 QuickSL 的协议联合验证可传入对端 DLL，测试会按 SHA256 冻结该副本：

```powershell
.\scripts\Test.ps1 -GameDir "<游戏目录>" -QuickSLDll "<QuickSL.dll>"
```

本模组不引用 QuickSL 或其布局程序集，只通过 `IServiceProvider` 协议共享面板。
不要新增公共前置、读取玩家存档或放宽权限声明；维护边界与协议细节见 `AGENT.md`。
离线测试通过不等于实机界面与输入验收。

## 许可证

本项目以 [AGPL-3.0](LICENSE) 发布。可以自由使用、修改和再分发；如果分发修改版，或以网络服务形式提供，需要按同一许可公开对应的完整源码。
