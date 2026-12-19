# 代码与验证入口

以下路径相对 `MingYu/`，另有说明的除外。用 `MingYu.csproj` 和仓库根 `tools/Build.ps1` 确认 Godot .NET 与目标框架。`Main`、`Battle`、`Hud` 用 C# partial class 分文件，先找方法的调用方和对应模式，再按职责修改。

| 任务 | 先沿这条路径读 | 对应验证入口（`Tests/`） |
| --- | --- | --- |
| 起局、输入、暂停与重开 | `Main.cs` 的 `Select`、`HandleInput`、`Complete`，`Interface/Controls.cs`，`Run/ArtSelection.cs` → `Run/ExpeditionFlow.cs` | `Tour.cs`、`ExpeditionTour.cs`。检查正式出征和练习、清房领奖后暂停再恢复 |
| 房间、选门、钟印与升阶 | `Run/ExpeditionRooms.cs` → `Run/ExpeditionRun.cs` 的 `PrepareReward`、`TakeReward` → `Interface/ExpeditionMenus.cs`。核对 `Run/Blessings.cs`、`Run/Disciplines.cs` 和实际生效的 `Combat/` 代码 | `ExpeditionChecks.cs`、`ExpeditionRoutes.cs`、`ArtChecks.cs`。查前置、重复、满阶回退、每房单奖和选门 |
| 地图、增援与路径 | `Run/WorldMaps.cs` 定义场地，`Run/ExpeditionPaths.cs` 负责站点和门，`Run/JourneyWaves.cs` 负责接敌。对照 `Run/StreetProps.cs`、`Combat/FieldNavigation.cs` 与 `Art/StreetFixtures.cs` | `MapChecks.cs`、`StreetChecks.cs`、`PaceChecks.cs`、`WorldTour.cs`。检查箱桶完好时可达、侧翼、波间空档及到门距离 |
| 格挡、反击、打击感 | `Combat/Battle.cs` 的 `Step` → `PlayerMoves.cs`、`Guard.cs`、`Damage.cs`。同目录 `CounterTime.cs`、`RoomClearBeat.cs`、`UltimateBeat.cs` 分管完美格挡、清房和击飞慢放 | `ParryChecks.cs`、`CounterTimeChecks.cs`、`ImpactChecks.cs`、`UltimateBeatChecks.cs`。核对时间作用对象、命中次数和输入窗口 |
| 敌招与视听预警 | `Combat/Enemies.cs`、`Combat/BossDance.cs` 管招式，`Combat/AttackChain.cs` 的 `EnemyAttackChain.Read` 和 `Battle.ParryCue` 提供显示依据。查 `Art/FightView.cs`、`Interface/AttackChainCues.cs`、`Audio/` | `BossDanceChecks.cs`、`ComboCueChecks.cs`、`DuelTour.cs`。有 `--qa-warnings` 时再查 `WarningPreview.cs`。表现调整保持招式承诺、判定和格挡窗口 |
| 模型、绑定与动作 | `Art/ArtSource.cs`、`Art/LionRig.cs`、`Art/GuardRig.cs`、`Art/GuardMotion.cs`。核对骨名、动作采样、挂点和战斗时间 | `LionChecks.cs`、`GuardChecks.cs`、`LionStudy.cs`、`GuardStudy.cs`。区分直接读取 GLB 和已导入资源 |

**容易走错的分支**　正式出征经 `StartExpedition`、`CompleteJourney`、`Screen.Reward`。旧 `Screen.Pick` 与 `Screen.Path` 仍在 `Main.cs` 中。仅调整 `Blessings.Deal` 可能影响旧流程，正式奖励还要看 `PrepareReward` 如何组合和洗牌。标题、对练、旧演示与正式首领也可能用不同招表。

**资产交接**　以下从仓库根起算。按同一资产核对生成脚本、Blender 源与游戏 GLB。`tools/Blender/` 下的 `Lion`、`Guardians`、`FieldProps`、`FieldStructures` 分别对应 `art-source/` 下的 `bronze-lion`、`ghost-market`、`field-props`、`field-structures`，运行目录在 `MingYu/Art/` 下与工具目录同名。检查 PNG、BLEND、GLB 的 LFS 内容是否实际可用。`output/imagegen/` 是概念参考，实机留证放在 `docs/鸣狱/实机/<完整版本号>/`。

## 选择验证范围

只读交接不启动游戏或构建。开发任务需要验证时，先核实当前分工和工作区是否可用。下列命令以仓库根为起点。记录当前改动对应的实测结果，不能移用旧日志。

- **本机全量**　`& .\tools\Build.ps1` 依次执行 C# 构建、Godot 无头 `--qa-check` 和根启动器生成。核对退出码、`MINGYU checks failed: 0` 及相关路线输出。此脚本会写入本机产物。`鸣狱.exe --verify` 另跑可视流程，见 `tools/LocalPlayer.cs`。
- **专项模拟**　需要匹配当前源码的已构建 DLL。按 `tools/Build.ps1` 找控制台引擎，用 `--headless --path .\MingYu -- --qa-check` 后接一个专项参数。`--qa-paths` 检查出征与路线，`--qa-boss` 检查首领，`--qa-pace` 检查中段节奏，`--qa-pace --extended` 单独检查早晚房间。专项会提前返回，结果只覆盖对应分支。注册点在 `MingYu/Tests/Checks.cs`。
- **画面与交互**　按 `MingYu/Tests/Preview.cs` 确认本次可用参数。使用图形模式，传入 `--path .\MingYu -- --qa-1080 --qa-tour <已创建的独立绝对输出目录>`。按需将 `--qa-tour` 换成 `--qa-combat`、`--qa-streets` 或 `--qa-warnings`，输出目录放最后。核对退出码、对应通过标记和关键截图。手感与实际游玩帧率留给真人复测。
- **明确要求打包时**　从版本管理规则核准编号和范围。并行开发时冻结所选 `MingYu/` 源码，核对清单、脚本、标题和说明。`tools/Playtest/Package.ps1 -Version <三段号> -Source <冻结的工程目录>` 后用 `tools/Playtest/Verify.ps1 -Version <同号>` 隔离验包。先看两个脚本的 `ValidatePattern` 和版本相关断言，不能擅自去掉 dev/rc 后缀或复用已有包号。
