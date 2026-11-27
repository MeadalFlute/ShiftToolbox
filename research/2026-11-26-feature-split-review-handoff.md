# Shift工具箱拆分审查入口

日期：2026-11-26。本轮玩家基本单装/双装验收回报未见明显问题，尚未发布。
ID `shift.toolbox`，版本0.0.1，作者米德；无额外capabilities，不依赖QuickSL/helper。

完整跨仓库入口在本地：
`D:\Program\GameProject\ProbablyStolenMod\research\2026-11-26-feature-split-review-handoff.md`。
审查需看两个仓库，但本仓库独立构建/测试仍不要求兄弟仓库存在。

基线 `5cc313146423981c0d56a9f05295a6ea18aecd18` 已含全部迁入工具代码，
不能只审查基线后的dirty差异。重点是Plugin、ToolboxIntegration、ToolboxPanel、
ToolboxRuntime/LoadGuard、MonoModConfig、NativeToolboxSettings、ToolboxFiles和部署脚本，
同时核对迁入业务挂点保留原本功能与第三方保护。

本轮准备审查再次运行完整Test.ps1：56现行规则、54挂点、原生manifest/零权限扫描
（773方法）、配置/协议/化学契约及不加载QuickSL的游戏Mono夹具通过；
真实输入/渲染仍依赖玩家验收，稳定0.46D本轮未重新实机。

当前构建/工具箱安装DLL均为192000字节，SHA256：
`1EA02591ACB9600F5D849CF2342E5CFECD6502432FB2428E970212B89A656B68`。
本轮未修改生产代码、部署、提交、推送或升版。

自检待审事项：

1. Plugin.SetHotkey交换同Mod键时，旧键转移到另一动作后没有再次验证跨Mod冲突。
   例如共享F8时面板与详情Shift互换，详情可能得到对方的F8面板键。
2. 先单装保存默认、退出再双装时，Load视已保存默认为显式偏好，同名旧值不会再迁移。
   这是“已有文件优先”，不等于“未手改项跨重启仍自动导入”；请确认语义并补缺失测试。
3. 专属API保存为最近有效备份后写主文件，不是原子rename；日志256KiB+3档整文件写入。
   评估失败容错，不重新申请files。
4. 共享页生命周期、协议异常、语言切换、不同面板键和改键输入门控需联合检查。

注意当前游戏目录QuickSL已恢复为旧发布包DF901AB7...，不是拆分候选977E9E6D...；
本轮保留现状未覆盖。不要用该安装文件替代源码候选审查。详见总入口的完整哈希与日志证据。
