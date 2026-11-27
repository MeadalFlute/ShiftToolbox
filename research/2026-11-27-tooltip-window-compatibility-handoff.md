# 2026-11-27 Tooltip与窗口兼容修复

本轮仅修改Shift工具箱0.0.1开发候选，未提交/升版/推送，未启动游戏或修改玩家设置/存档。

## 当前部署状态

玩家保存并退出后，已通过scripts/Deploy.ps1部署并核对安装DLL。
已部署DLL SHA256：C91E2505D4EE6F4E3A0193D62EB746992F09F02497041EC189080E7A9C02E136。
部署回执：out/deploy-20261127-083058/deployment.json；111个玩家文件校验通过，未改写设置。
旧部署SHA256：F0F2970728ECB81DAE85703D4AD2B75E50B9E8073766CC339BF75E2D826E4E22。
旧DLL备份：out/deploy-20261127-083058/previous/ShiftToolbox.dll，可用于扫描器对照。
QuickSL未改动；本轮未安排新的关机，尚待真实游戏UI验收。

## 行为

- 移除标题栏双击置顶方案与其设置入口；固定为Shift+中键，可选独立P按钮仍保留。
- 旧Windows.PinGesture键不再读取，保留XML中的旧值但不产生行为。
- AdvancedUI启用时，工具箱保守让出全部tooltip修改（常规、Shift、强制显示和固定详情）。
- 仅Item Details启用时，让出常规tooltip修改，保留独立Shift详情。
- 不改写功能偏好；停用对应Mod后自动恢复，设置页显示当前有效避让状态。
- 无外部接管时，强制tooltip只在拖动、装备工具或按住鼠标时运行，普通Shift悬停交给原生流程。
- 交易平板置顶使用独立棕色小标记，不再写顾客名或挂接RefreshClientHeader；无顾客也能保留自身标记。
- 标记随取消置顶、窗口关闭/隐藏、回溯及停用清理，不进入游戏PixelElement业务图。

## 排查依据

本机工坊DLL：AdvancedUI tinyblack.advancedui.prototype；Item Details item_details 0.9.7；
显示顾客阵营show_client_faction 1.2.0；Mod Conflict Scanner conflict_scanner。
只读反编译材料位于out/compat-20261127，不打包或引用第三方程序集。

AdvancedUI接管OverlayHandler显示与ItemTooltipHandler输入；旧工具箱LateUpdate每帧强制ShowTooltip，
即使目标无Shift详情也会运行。Item Details与工具箱都追加常规水质/机器等内容，故优先退让。
阵营Mod在RefreshClientHeader后追加文本；工具箱原先又把带标记的结果当原始标题，存在重复前缀风险。
独立标记消除工具箱的标题写入，但不宣称已修复其他Mod在未置顶时发生的顾客名闪烁。

扫描器高危是启发式组合：PlayerStore.LoadGame挂点被归为savewrite，GetDisplayName被归为itemname。
旧LoadGame补丁实际只清理UI并维护载入门控，不读写存档；本轮改用官方OnGameLoadedInit事件，
保留入口保护及回溯协议reset，不再挂接存档IO。载入同步帧保护失败后不会永久卡住。

## 验证

- 构建零警告/错误；65规则；52原生挂点合约；官方Capabilities/Findings/Pending/HardFlags/Error全空。
- 工具箱独立游戏Mono夹具、与已部署QuickSL及双版本helper联合Mono夹具通过。
- 实际ConflictScanner.dll离线扫描旧DLL命中：
  itemmeta|GameItem|CanTarget、itemname|GameItem|GetDisplayName、savewrite|PlayerStore|LoadGame。
- 新DLL仅前两项，无savewrite，因此不再满足本次“存档+名称”高危条件。
- 可选复现入口：Contracts进程环境变量SHIFT_TOOLBOX_TEST_SCANNER_DLL；
  SHIFT_TOOLBOX_TEST_SCANNER_BASELINE指向本轮部署备份中的旧DLL（见部署回执）。
- 这不是第三方Mod在真实Unity中联合运行验证。Mono离线宿主预期internal-call提示不能当成游戏安装故障。

## 待实机

1. 重启游戏后，双击物品仍为原版行为，不再置顶；Shift+中键置顶/取消，独立按钮与详情固定无误。
2. AdvancedUI+Item Details同时启用，Shift悬停有/无详情物品，无重复或闪烁；工具箱显示避让状态。
3. 仅Item Details时常规提示不重复，Shift详情可用；两者皆停用时恢复工具箱功能，开关偏好不变。
4. 交易平板有/无顾客、切换顾客、置顶/取消与回溯，只有一个独立标记，无累积文本。
5. 若未置顶仍闪烁，停用工具箱对照，再区分显示顾客阵营与其他UI Mod；本轮未改第三方文件。
6. 冲突扫描器刷新/重启后不再显示该存档+名称组合高危；单装工具箱原生载入、QuickSL联合回溯正常。
