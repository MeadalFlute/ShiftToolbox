# Shift Toolbox 设置布局与本地候选审查交接

日期：2026-11-27。版本仍为 0.0.1，ID 为 shift.toolbox，未提交、推送或上传。

## 本轮需求与改动

- 清理兼容性、Item Details 说明上下的大块留白。说明不再固定占用 96px，
  改用实际字体、文本及可用宽度测量高度；面板宽度或兼容性状态变化时重排。
- 原先部分标签注册的是 TMP 子节点，而创建时布局的是原生标签根节点。
  现在统一注册根节点，并清理标签自身的布局、边距与对齐，避免两套矩形互相影响。
- 子开关跟随父开关，整行（包括勾选框）每级右移 16px，右侧边界保持不变。
  每层增加一条淡色、不可射线命中的竖线，随对应行一起过滤及销毁。
- 自动提交/覆盖报价属于自动鉴定；水龙头/容器详情属于 Shift 详情；
  化学子项属于化学辅助，占比/纯度/评分再属于成分标注；磁吸修饰键和置顶按钮
  分别属于磁吸与置顶。水质/酿酒标注等独立选项没有被误挂在 Shift 主开关下。
- UI 按真实依赖显示子项可用状态；不改配置键、默认值或持久化值，不替玩家勾选。
- 搜索包含父级关键词。命中子项时保留祖先与章节，命中父项可展示其子项；
  不保留无内容章节、隐藏子项的竖线或占位。清除搜索恢复全部非空分组。
- 文本/宽度变化重排保留并约束滚动位置；仅修改搜索词时回到顶部。
- README 同步说明层级布局，删除已经不存在的“底部提示修改影响范围”说明。

## 本轮重点源码

- src/ShiftToolbox/ToolboxPanel.cs：根节点布局、文本测高、显式父子关系、
  过滤上下文、竖线及滚动位置。
- src/ShiftToolbox/SettingsSearch.cs：SettingsRowLayout 的几何与高度规则。
- tests/Rules/SettingsSearchTests.cs：整行缩进、同右边界、竖线位置、短/长文本高度。
- tests/Contracts/Program.cs：直接构造实际 SettingRow，验证父/子/多词/无结果/清空
  搜索与两层深度，不依赖一份另写的搜索模型。

本地工作树还包含此前尚未归档提交的改动，不能只审这几个文件就视为整个候选通过。
此前窗口、兼容性与拆分工作参考：

- research/2026-11-27-pin-layer-regression-handoff.md
- research/2026-11-27-pin-snap-naming-handoff.md
- research/2026-11-27-tooltip-window-compatibility-handoff.md
- research/2026-11-27-window-settings-handoff.md
- research/2026-11-26-feature-split-review-handoff.md

## 自动验证

运行以下命令通过，构建零警告、零错误：

```powershell
.\scripts\Test.ps1 -GameDir 'E:\SteamLibrary\steamapps\common\Probably Stolen' -QuickSLDll 'E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\ProbablyStolenTools\ProbablyStolenTools.dll'
```

- 70 组生产源码规则测试；实际设置层级/搜索及八种磁吸配置契约通过。
- 52 个原生 Harmony 挂点、原生 manifest 解析及官方扫描通过。
  Capabilities、Findings、HardFlags、Pending、Error 均为空。
- 独立游戏 Mono 夹具及双程序集协作协议测试通过。
- 离线 Mono 的 Unity 内部调用警告是宿主限制，不能据此声称 UI 已实机验证。
- git diff --check 通过；未启动游戏或调用 computer use。

## 部署与构建一致性

用户确认保存退出后，通过 scripts/Deploy.ps1 部署并备份旧构建。

- 回执：out/deploy-20261127-092441/deployment.json
- 安装目录：E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\ShiftToolbox
- 主 DLL SHA256：594D264CF0DF2484AE2B7925B2B61562436E131A5F307D278841C0EC1ACA3347
- 构建与安装 DLL 哈希由脚本核对一致；111 个已有玩家文件未变化，无设置迁移。
- QuickSL 源码及部署未改动。本轮只处理工具箱。

## 审查与验收重点

- 中英文、独立 480px 面板与双装共享面板中，兼容性说明不留大块空白，也不裁字。
- 所有子项的勾选框和文字一起缩进；两层成分选项层级正确，竖线不遮挡、不拦点击。
- 搜索评分/磁吸/Item Details 等，父级上下文正确；无结果后清空可恢复全部选项。
- 关闭父开关只改变子项可用状态，不重写子项偏好；重新开启后保留原勾选。
- 切换兼容性状态、窗口宽度或提示状态时不会把当前滚动位置强制拉回顶部。
- 上一轮交易平板/普通窗口置顶、按钮位置及缩放、取消/关闭后的层级恢复仍需实测；
  本轮没有宣称这些 Unity 行为已被自动化验证。

当前仅持有 beta 1.0.0.16 原始程序集；稳定版支持不以 beta 离线通过替代实机验收。
