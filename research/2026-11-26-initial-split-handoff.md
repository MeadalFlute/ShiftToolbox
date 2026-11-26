# Shift Toolbox 首次拆分候选

日期：2026-11-26。新独立仓库，`shift.toolbox` / 0.0.1 / 米德。
全部旧QuickSL工具业务已迁入，本仓库不含快照引擎，也不引用QuickSL/helper。
README/AGENT说明独立构建、设置迁移与协议v1；Build/Test/Deploy脚本不依赖兄弟仓库。
版本号未替QuickSL升级，未配置远程、未推送、未发布工坊。

## 当前部署

- `E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\ShiftToolbox`。
- DLL 187904 bytes，SHA256 `9A7A15DB24212C1142F237580E858B01C5C3BF5D4FDB1FBDEAF005E588029F66`。
- 回执 `out/deploy-20261126-215740/deployment.json`，95个既有玩家文件校验未变。
- 配套QuickSL候选主DLL `96CE2DD7D853E805BBEDCDA177036028884A9803E3DE361D2F820A0C12C17D12`。
- 尚未首次真实启动/迁移玩家设置；没有进入或保存游戏档。

## 已验证

56现行规则、54原生挂点、原生manifest和官方files-only扫描；HardFlags/Pending/Error空。
真实隔离XML的只读白名单导入、一次性与已有值优先、原子备份通过。
500组耗水/8种化学开关、容量和量器边界、跨DLL服务身份与输入/热键门控通过。
不加载QuickSL的独立游戏Mono回归和两包加真实VBE/灯牌夹具均通过，
408组确定品质分配与原版一致。离线宿主的Unity internal-call警告是已知限制。
最终源码仅做换行规范化后重建，部署/扫描基于该产物。

## 待验收和审查

共享面板、独立设置、首次偏好导入、Shift详情/固定/置顶、化学代表流程，
以及建点回溯后的工具恢复。分别单装时按原版要求重启后验证。
中英切换、改键/默认恢复、晨报关闭后的公告也需验收。
图形启动授权超时，未绕过；无实机结论，无DSH审查结果。
稳定0.46D原始程序集不可用，不能以beta结果代替稳定版验收。

完整跨仓库交接在QuickSL仓库
`research/2026-11-26-feature-split-handoff.md`；独立开发不需要该路径存在。
首次本地Git提交为迁移基线，后续改动用普通小提交；协议/迁移需两边联合测试。
