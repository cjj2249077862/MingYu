# 铜狮镇卫的 Blender 工作文件

使用 Blender 4.5 LTS，项目验证版本为 4.5.18。角色的生成过程只依赖 Blender 自带的 Python、`bpy` 和 `mathutils`。日常启动《鸣狱》时，Godot 直接读取已经导出的 GLB。

## 查看已有资产

打开 [BronzeLion.blend](../../../art-source/bronze-lion/BronzeLion.blend)。在布局工作区选中 `Warden`，切换下方动作编辑器的动作，按空格播放。帧率为 60，起始帧为 0。每段动作末帧可在 Blender 文本编辑器的「铜狮镇卫 · 动作索引」查看。F12 渲染检查灯光下的角色。灯光、地面和相机都在单独的集合里，不进入游戏文件。

朝向约定为 Blender 的 +Y 向前、+X 为角色右侧、+Z 向上。转成 glTF 后，Godot 中的 -Z 向前。根骨留在原点，身体重心放在 `Hips` 上。实际位移由战斗系统控制，腾空高度来自 `AttackPose.Jump`。攻击伤害只由战斗系统判定。

- 换衣甲和脸部结构可从 `portrait.py`、`harness.py`、`lion.py`、`limbs.py` 入手。网格创建、颜色与分组权重在 `geometry.py`。
- 骨架及静止关节位置在 `skeleton.py`。手脚目标、两段肢体求解、护肩、巾尾和甲片在 `posing.py`。
- 循环姿势和移动在 `movement.py`。战斗动作在 `strikes.py`。帧数及接触标记在 `actions.py`。
- `studio.py` 设置检查用的视图、相机、地面和灯光。`verify_asset.py` 核对导出的关节、顶点属性、动作名和时长。

## 从脚本重新生成

从仓库根目录运行下列 PowerShell 命令。第一条创建预览，写入 `output/runtime-check/lion-studio/`，其中包含可打开的 Blender 源文件、游戏模型和 `model.png`。

```powershell
$blender = 'D:\coder\soft\blender\blender.exe'
& $blender -b --factory-startup --python-exit-code 1 --python .\tools\Blender\Lion\build_lion.py -- --render
```

要用脚本结果更新项目资产，再执行下面这条命令。它会覆盖 `art-source/bronze-lion/BronzeLion.blend` 和 `MingYu/Art/Lion/BronzeLion.glb`。如果在 Blender 里手工调整过模型或动作，先另存工作文件，避免脚本重新生成时丢失修改。

```powershell
& $blender -b --factory-startup --python-exit-code 1 --python .\tools\Blender\Lion\build_lion.py -- --publish --render
& .\tools\Build.ps1
```

GLB 自带顶点色 `Enamel`。UV 的横坐标编码表面类别，-11 到 -15 依次表示铁甲、皮肤、发髻、铜饰和丝织物。游戏里的外观由 `MingYu/Art/Market/LanternNight.gdshader` 处理。导出时需带上顶点色、法线、UV、蒙皮、两只手的定位骨和全部动作，保留 `BronzeLion.glb.import` 的 60 帧采样。降到 30 帧会漏掉反击的第 9 帧。运行时锁链和钟由 `BronzeBell.cs` 连接到手上的定位点。

## 实机检查

构建脚本会调用 `LionChecks` 验证加载、受击停顿、转向与移动格挡。需要近景时，可从仓库根目录运行以下命令，指定单独的输出目录。该模式暂时隐藏 HUD 并切到角色检查镜头。常规试玩保留原来的视角和界面。

```powershell
$out = New-Item -ItemType Directory -Force -Path .\output\runtime-check\lion-study
& 'D:\coder\soft\godot\Godot_v4.7.2_mono_console.exe' --path .\MingYu --resolution 1280x720 --windowed --audio-driver Dummy --fixed-fps 60 -- --qa-lion $out.FullName
```

游戏内实拍和接触帧对照见[铜狮镇卫](../../../docs/鸣狱/05-铜狮镇卫.md)。
