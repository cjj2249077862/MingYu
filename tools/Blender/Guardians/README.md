# 鬼市鬼兵与无面天王的 Blender 工程

对应《鸣狱》0.1.13。先看[实机与造型对照](../../../docs/鸣狱/06-鬼市鬼兵与无面天王.md)，需要调姿时再打开工程。开发机使用 Blender 4.5.18 LTS、Godot 4.7.2 .NET。游戏运行时不依赖 Blender。

## 先选要改的文件

- [可编辑工程](../../../art-source/ghost-market/)里每人一份 `.blend`。选中骨架，切到动作编辑器。文本编辑器中有中文「动作索引」，列出长度和标记。按 **F12** 看棚拍效果。
- [游戏资源](../../../MingYu/Art/Guardians/)里每人一份 `.glb`，旁边的 `.glb.import` 一同维护。拉取新副本时需要 Git LFS 还原模型和贴图。
- 本目录的 Python 脚本能重新生成六份工程。直接在 Blender 调过的文件请另存，确认修改后再决定是否将改动移入生成脚本。重新生成时不会合并手工修改。

| 角色标识 | 造型 | 独有动作 |
| --- | --- | --- |
| Blade、Pike、Caster | `garments.py`、`visages.py`、`armsmith.py` | `drill.py` 的横切、直刺和引符 |
| Elite | `captain.py` | `choreography.py` 的突刺和回扫 |
| Weaver | `opera.py` | `choreography.py` 的扇斩、换位和断弦 |
| King | `regalia.py`、`lotus.py` | `judgment.py` 的攻势、`dethroned.py` 的弹开、破势与倒地，`edict.py` 的 Rush、Verdict、Rain |

`forge.py` 提供几何构件与材质。共用的待机、步态和受击在 `patrol.py`、`recoil.py`。`specter.py` 负责骨骼与解算，`takes.py` 根据逐帧姿势烘焙 Action。`edict.py` 只在 `judgment.py` 的既有姿势之外新增半血招：Rush 是低位拧身蓄势后的斜撩横斩，Verdict 从 Follow 第 39 帧的收势惯性接起重斩，Rain 是竖剑定身、金轮外张的不可格挡施法。部分基础几何、四肢解算与导出设置复用 [Lion](../Lion/) 下的模块。

## 重建与复验

从仓库根目录运行。下面先在 `output/runtime-check/guardian-studio/` 生成测试文件。未指定角色时生成全员。加 `--render` 同时输出棚拍 PNG，`--test` 使用更低的预览采样。

```powershell
$blender = 'D:\coder\soft\blender\blender.exe'
& $blender -b --factory-startup -t 5 --python-exit-code 1 --python .\tools\Blender\Guardians\build_guard.py -- Elite Weaver --render
```

确认测试结果后可用 `--publish` 写回源文件和游戏 GLB。下例只替换天王。第二条命令重新打开六份已发布工程，检查蒙皮、动作、坐标和导出结构。第三条命令逐帧检查天王剑刃与衣甲和金轮的交叠。手动调过的骨骼姿势与脚本不同时，逐帧比对会报出差异。

```powershell
& $blender -b --factory-startup -t 5 --python-exit-code 1 --python .\tools\Blender\Guardians\build_guard.py -- King --publish
& $blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 --python .\tools\Blender\Guardians\audit.py
& $blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 --python .\tools\Blender\Guardians\blade_clearance.py
```

[剑刃检查](blade_clearance.py)在 Blender 里逐帧读取蒙皮后的模型，比较剑刃、衣甲、飘带和轮片的几何表面，跳过与手掌接触的握柄和护手。加入三段新招后天王有 29 段动作，共 2,113 帧；可传入暂存的 `King.blend` 路径在发布前预检，默认仍检查已发布工程。这个检查针对 Blender 烘焙动作。游戏中的过渡混合、运行时金轮旋转还需在 Godot 里看。

导出只选角色集合，排除摄影棚、相机与灯光。手动导出可以调用 [build_lion.py](../Lion/build_lion.py) 的 `export` 函数，传入以 `01` 开头的角色集合与目标路径。请保留活动顶点色 `Enamel`、UV 层 `Finish`、法线、骨架、权重和每个 Action 的完整时间范围。游戏材质读取顶点色和表面编号。棚拍材质只供检查。

## 时钟、挂点与判定

- **坐标**　Blender 本地 +Y 朝前、+Z 向上，导入后 Godot 本地 −Z 朝前、+Y 向上。根骨固定。角色世界位移、击飞抛线、转向与退场由战斗和表现层控制。
- **挂点**　`Grip_R`、`Grip_L` 为手掌，`Weapon` 指向武器尖端。戏师左手牵线，扇骨随右手。天王背后的 `Rotor` 与 `Ray00` 至 `Ray11` 保留独立骨骼。要改兵器长度，同时核对 `armsmith.py`、[GuardModel.cs](../../../MingYu/Art/GuardModel.cs) 的 `TipLength` 和引擎内的剑尖或枪尖。
- **动作**　从第 0 帧开始，60 帧每秒。可格挡近战的 `Release` 是红区结束，`Contact` 是实际命中，两者相隔 6 帧。引符和震地的前摇直接采样到 `Contact`。动画追随 [Enemies.cs](../../../MingYu/Combat/Enemies.cs) 的判定。不要用动画事件再次结算伤害。

| 角色与动作 | Release | Contact | 最后一帧 |
| --- | ---: | ---: | ---: |
| 刀鬼 Cut | 40 | 46 | 73 |
| 枪卫 Thrust | 56 | 62 | 89 |
| 投符鬼 Invoke | 57 | 67 | 95 |
| 统领 Thrust / Follow | 56 / 29 | 62 / 35 | 96 / 67 |
| 戏师 Cut / Exchange / Sever | 53 / 46 / 67 | 59 / 59 / 76 | 94 / 86 / 104 |
| 天王 Cleave / Double / LowCleave / LowDouble | 60 | 66 | 111 |
| 天王 Follow | 29 | 35 | 84 |
| 天王 Quake / LowQuake | 77 | 84 | 143 |
| 天王 Break / Buckle | 14 | 18 | 18 |
| 天王 Rush | 42 | 48 | 96 |
| 天王 Verdict | 54 | 60 | 126 |
| 天王 Rain | — | 92 | 180 |

[GuardMotion.cs](../../../MingYu/Art/GuardMotion.cs) 按前摇、武器飞行、命中与恢复时间选帧。[StageMotion.cs](../../../MingYu/Art/StageMotion.cs) 用戏台的实际进度决定手势和取消。[RoyalMotion.cs](../../../MingYu/Art/RoyalMotion.cs) 管理半血切换、金轮和起身。破势第 18 帧转为持续跪地，最后 19 帧起身。

**贴墙蓄力**　天王起手点的世界坐标 `Z < -3.7` 时，正劈、二连斩首刀和震地改用 `Low` 版本。正劈先把剑横在肩侧，震地时屈膝。使用 `Mob.Place` 锁定的起手点选动作，受到推力或镜头移动都不会中途换动作。回斩和所有命中帧共用原来的判定。

**半血后新招**　三段新动作全部由 `edict.py` 逐帧生成，根骨固定，没有 `Low` 变体。`Rush` 共 97 帧（1.600 s），从普通守势起手，收招回势；`Verdict` 共 127 帧（2.100 s），第 0 帧与 `Follow` 第 39 帧的骨骼姿态完全相同，收招回半血守势；`Rain` 共 181 帧（3.000 s），从半血守势竖剑、引轮、号令并缓慢收势。`Rain` 不可格挡，只有位于施法顶点的 `Contact` 标记，不写 `Release` 标记；`audit.py` 按 `Take.launch` 是否存在分别核对两种标记约定。

**取景**　[TempleFrame.cs](../../../MingYu/Art/TempleFrame.cs) 给天王对练设置固定机位，正式关按双方脚下位置给上沿留出空间。战斗系统沿用原来的 `FollowCamera.Center`。改动取景后运行 [TempleChecks](../../../MingYu/Tests/TempleChecks.cs)，核对固定场地、跟随、光标反投影、抬剑和退场。

**导入精度**　`.glb.import` 保留每秒 60 帧，关闭网格压缩、自动 LOD 和 `PATH:AnimationPlayer` 的 `optimizer/enabled`。曾经在直接加载 GLB 时剑尖稳定，预导入后跪地却有约 0.021 米漂移。保留动作关键帧后两条路径都回到约 0.00001 米。

**群战**　三名普通敌人各有 26 根骨骼，每顶点至多两份有效权重。运行时把索引与第二份权重放入 UV2，着色器按每人独立的矩阵变换原始顶点，角色间共享网格。超出约束时回退到 Godot 原生蒙皮并记录警告。统领、戏师与天王一直使用原生蒙皮。修改绑定后先跑两种加载测试，检查盔甲内侧、武器、投影和闪光。

## 在 Godot 里核对

先按[试玩指南](../../../docs/鸣狱/03-试玩与扩展指南.md)构建。在仓库根目录执行下面的 PowerShell 命令。常规构建已经执行直接加载的逻辑检查。新增模型或调整绑定后，建议再在工程副本中检查预导入路径。`--import` 会刷新所在工程的导入缓存。

```powershell
$engine = 'D:\coder\soft\godot\Godot_v4.7.2_mono_console.exe'
$captures = (New-Item -ItemType Directory -Path '.\output\runtime-check\guard-views' -Force).FullName
& $engine --headless --path .\MingYu --import
& $engine --headless --path .\MingYu --quit-after 3 -- --qa-check --qa-imported
& $engine --path .\MingYu --audio-driver Dummy --fixed-fps 60 -- --qa-guardians --qa-1080 $captures
& $engine --path .\MingYu --audio-driver Dummy --fixed-fps 60 -- --qa-duels --qa-1080 $captures
```

- `--qa-guardians` 输出 32 组检查镜头。需要比较预导入结果时，给另一个空目录，在目录参数前加 `--qa-imported`。最后一个参数是现存的绝对路径。
- `--qa-duels` 从 V 试炼和 B 对练进入，以正常输入连续接住统领和天王两种连击。检查武器挂点、出画、状态条遮挡和通关。其余回放按键见试玩指南。
- `--qa-load` 测真实帧时间。关闭垂直同步，不加 `--fixed-fps`，不同时录制或渲染。实际命令见[压力测试说明](../../../docs/鸣狱/06-鬼市鬼兵与无面天王.md)。
