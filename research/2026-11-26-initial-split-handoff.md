# Shift Toolbox 首次拆分候选

日期：2026-11-26。新独立仓库，`shift.toolbox` / 0.0.1 / 米德。
最终审查补充见本仓库 `research/2026-11-26-feature-split-review-handoff.md`，优先于下方阶段状态。
全部旧QuickSL工具业务已迁入，本仓库不含快照引擎，也不引用QuickSL/helper。
README/AGENT说明独立构建、设置迁移与协议v1；Build/Test/Deploy脚本不依赖兄弟仓库。
版本号未替QuickSL升级，未配置远程、未推送、未发布工坊。

## 当前部署（23:28续修覆盖初轮）

- `E:\SteamLibrary\steamapps\common\Probably Stolen\Mods\ShiftToolbox`。
- DLL SHA256 `1EA02591ACB9600F5D849CF2342E5CFECD6502432FB2428E970212B89A656B68`，构建/部署一致。
- 回执 `out/deploy-20261126-232816/deployment.json`，102个既有玩家文件部署时校验未变。
- 配套QuickSL候选主DLL `977E9E6DD102CB55D7AC4951284674514031C9280BA6029F2DAFA28E797C2F57`。
- 两边部署时游戏已关闭；之后已真实启动并测试，玩家运行后的文件变化不能由旧hash排除。
- 工具箱已有初始提交后的dirty修改，未再提交/配置远程/推送/升版。

## 续修要点

- 工具箱默认F8，主菜单/进档均可开；一次性迁移早期None，保留自定义键及后续主动停用。
- 原生注册WaterQuality.Enabled/Chemistry.Enabled启用齿轮，页面追加完整面板入口。
  XML为启动真源，双向同步，disable取消订阅。
- manifest Capabilities为空。只使用官方ModHelper专属数据API，不需files；
  设置/日志位于`<persistentDataPath>/ModData/shift_toolbox/`。
- 配置保存先备份最近有效XML，再写主文件，不是原子替换；缺失/损坏尝试.bak，
  损坏原件另行保留，均无效时警告默认。日志256KiB+三份，官方无append故整文件读写。
- 旧QuickSL白名单设置通过已验证protocol/modId后的legacySettings导入，不读根文件。
  已有值/用户修改优先，延迟导入会同步已绑定条目；无QuickSL时保持独立默认。
- 部署脚本仅目标缺失时验证/备份/等hash复制早期本地工具箱XML，原件不动。
- 协议v1可选panelKey/actionKeys允许共用F8，QuickSL单独消费；业务键仍拒绝冲突。
- QuickSL回溯失败为原生无父Transform视图误判，已修复且日志四次恢复成功；
  工具箱reset-before-restore继续保留，不放宽视图销毁/恢复安全检查。

## 已验证

56现行规则、54原生挂点、原生manifest和官方零权限扫描（773方法）；HardFlags/Pending/Error空。
隔离XML白名单/延迟导入、已有值/用户修改优先、一次性F8、备份/损坏恢复通过。
原生HasSettings/双向镜像/取消订阅和共享F8/业务冲突测试通过。
500组耗水/8种化学开关、容量和量器边界、跨DLL服务身份与输入/热键门控通过。
不加载QuickSL的独立游戏Mono回归和两包加真实VBE/灯牌夹具均通过，
408组确定品质分配与原版一致。离线宿主的Unity internal-call警告是已知限制。
最终源码已完整重建/扫描/测试，hash与上述部署一致。

## 待验收和审查

共享面板、独立设置、首次偏好导入、Shift详情/固定/置顶、化学代表流程，
以及建点回溯后的工具恢复。分别单装时按原版要求重启后验证。
中英切换、改键/默认恢复、晨报关闭后的公告也需验收。
双装主菜单F8打开/关闭已观察，QuickSL实机日志四次恢复diff=0/474-578ms；
工具箱单装F8/原生入口和物品视觉仍待玩家确认。初轮授权受阻未绕过，后由玩家手动启用。
玩家返回按Escape后停止自动UI，余下由玩家验收；本轮无DSH审查结果。
稳定0.46D原始程序集不可用，不能以beta结果代替稳定版验收。

完整跨仓库交接在QuickSL仓库
`research/2026-11-26-feature-split-handoff.md`；独立开发不需要该路径存在。
首次本地Git提交为迁移基线，后续改动用普通小提交；协议/迁移需两边联合测试。
