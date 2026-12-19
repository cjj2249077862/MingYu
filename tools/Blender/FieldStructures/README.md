# 《鸣狱》野场石质阻挡：程序化建模与导出

本目录生成两件可独立摆进鬼市夜场的静态阻挡资产：**镇灯青石柱 `StonePillar`** 与
**铜脊青石影壁 `StoneWall`**。风格为低多边形东方志怪：冷灰青石、层叠压顶、
旧铜与鎏金包边、朱砂/暗红漆饰；石柱自带暖色灯窗。开发机为 Blender 4.5.18 LTS，
全部资产由 Blender Python 从零生成，不依赖外部贴图、其他项目的脚本或手工下载素材。

## 交付位置

| 内容 | 路径（相对仓库根目录） |
| --- | --- |
| 游戏运行模型 | `MingYu/Art/FieldStructures/StonePillar.glb`、`MingYu/Art/FieldStructures/StoneWall.glb` |
| 可编辑源工程 | `art-source/field-structures/FieldStructures.blend` |
| 生成、棚拍、复验脚本 | `tools/Blender/FieldStructures/` |
| 夜拍同框图 | `output/runtime-check/field-structures/structures-preview.png` |
| 构建与复验证据 | `output/runtime-check/field-structures/build.log`、`verification.json`、`godot-smoke.log` |

两张 GLB 均为单节点、单网格、静态三角面，无骨骼、动画、相机、灯光或外部 URI。
材质为共享的 Principled BSDF 纯 PBR 系数；只有灯窗带自发光，并使用
`KHR_materials_emissive_strength` 扩展。无任何贴图文件需要随包携带。

## 两件资产

### StonePillar · 镇灯青石柱

- **尺度与坐标**　底面中心在原点，Blender +Z 向上；底部 `z=0`。总高 **2.470 m**，
  石座最大外接圆半径 **0.70 m**，实际 X/Y 包围盒各 **1.2934 m**（半宽 0.6467 m）。
- **碰撞建议**　按任务约定使用半径 **0.62 m** 的平面圆。石座内切圆半径 0.647 m、
  八角尖端 0.70 m，因此视觉底座会比 0.62 m 碰撞圆略肥一圈；若希望完全贴合外轮廓，
  可改用 0.65–0.70 m。碰撞半径等数据也写入了 GLB 节点的 `extras`。
- **三角面 / 材质**　**2,928 tris / 11 种材质**（含 2 种暖色灯窗自发光）。
- **造型**　八角两级青石柱础与倒角、旧铜嵌金脚环、抹角方柱身、四向暗红漆嵌铜钟纹
  题牌（凸起鎏金钟、朱砂芯、鎏金珠钉）、莲瓣式石柱帽、青铜灯托、八面琥珀灯身、
  八根青铜立柱与暗铜斜格栅、外挑八角瓦檐压顶（石质瓦肋、金边、鎏金瓦钉）、
  金珠与朱砂焰顶。四向纹饰一致，按 90° 倍数转向均成立。
- **游戏读感**　粗石础、厚柱身、亮暖灯窗与外挑重檐在上半屏也易读成实心灯柱。

### StoneWall · 铜脊青石影壁段

- **尺度与坐标**　占地中心在原点，底面 `z=0`，长轴沿本地 X，Blender +Z 向上。
  **4.000 × 0.850 × 1.671 m**（宽 X × 厚 Y × 高 Z），GLB 中 Y 轴为上方向。
- **碰撞建议**　矩形 `4.0 × 0.85 m`，中心在原点，覆盖完整占地。数据写入节点 `extras`。
- **三角面 / 材质**　**3,532 tris / 9 种材质**。
- **造型**　通长深蓝灰石底座与收窄的蓝石第二层台基；四层共 15 块错缝倒角青石
  砌块，背后有凹入深色实心芯；两端石质壁柱配旧铜包箍、鎏金珠钉；正反两面各一枚
  十六边形石莲外框、青铜圈、金线与暗红漆底鎏金钟徽；上承通长檐口石板、旧铜嵌金
  檐线、双坡石压顶、每坡 11 根五边形浅青石瓦肋、鎏金瓦当式圆钉、通长石脊嵌金冠线、
  六枚金钉与五瓣金/朱砂火焰宝珠。
- **接续**　压顶、屋脊、底座和檐线的端截面在 `x=±2.0` 处齐平；沿本地 X 以 4.0 m
  间距连续摆放，端柱两两相邻并形成每 4 m 一组的节律，屋脊金线视觉上连续不断。
  正反面的钟徽与两端做法一致，整段可旋转 180° 使用。

## 重新生成

在仓库根目录执行。普通运行会重建网格、导出两份 GLB、保存源 `.blend`，并用 Cycles
渲染最终预览；默认优先 CUDA，无 NVIDIA 显卡时自动回退 CPU。

```powershell
$blender = 'D:\coder\soft\blender\blender.exe'
& $blender -b --factory-startup --disable-autoexec -t 12 --python-exit-code 1 `
    --python .\tools\Blender\FieldStructures\build_structures.py
```

可选参数写在 `--` 之后：

- `-- --draft`：半分辨率、28 采样草稿，写到 `draft-preview.png`，不覆盖正式预览。
- `-- --no-render`：只重建两份 GLB 与 `.blend`。
- `-- --cpu`：强制用 CPU 运行 Cycles。

脚本只写本任务约定的四个目录；所有输出路径均从脚本位置推导，不读取或修改游戏代码、
配置、记忆、试玩资源或其他 Agent 的目录。脚本设置 `dont_write_bytecode`，不会产生
工具目录缓存。

## 从磁盘复验

在另一个全新的 Blender 进程里运行：

```powershell
& $blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 `
    --python .\tools\Blender\FieldStructures\verify_assets.py
```

它只读并检查：

1. **源工程**　不加载脚本重开保存后的 `.blend`，核对两个独立集合/对象、对象位于原点、
   材质槽、材质名、顶点数、三角面数、局部包围盒与 `z_min=0`；用 BMesh 检查闭合流形、
   边法线一致、无退化三角与正体积；确认没有骨架、Action 或外部库链接。
2. **GLB 二进制**　逐块解析 GLB JSON/BIN、校验长度、节点/网格/索引范围与逐顶点法线
   单位长；从 BIN 解出实际 POSITION 数据重新求包围盒，与 accessor 的 min/max、源工程
   及设计尺寸交叉核对；核对每个 primitive 有合法 PBR 材质且没有图片、纹理或 URI。
3. **Blender 回读**　每份 GLB 在清空场景后重新导入，比较对象名、三角面、材质数和
   局部包围尺寸。
4. **PNG 预览**　核对 PNG 签名/结束块、1800×1200、8-bit RGB 与 3:2 比例。

结果写到 `output/runtime-check/field-structures/verification.json`；其中包含最终
SHA-256、三角面数、材质数与材质参数、包围盒、拓扑统计及 Godot 回读摘要。

另外，本次还用独立的临时 Godot 4.7.2 工程导入两份 GLB，在 SceneTree 中实例化并检查
网格节点、三角面、材质/自发光数量与 Y-up 包围盒；摘要保存在 `godot-smoke-result.json`
并并入 `verification.json` / `godot-smoke.log`，不写入正式游戏工程。构建完成后可用
`Get-FileHash <glb> -Algorithm SHA256` 复核 `verification.json` 中的哈希。

## 源码结构

| 文件 | 职责 |
| --- | --- |
| `build_structures.py` | 命令行入口：装配两件资产、导出 GLB、建立棚拍、保存源工程、渲染 PNG |
| `materials.py` | 唯一的共享 PBR 材质表（sRGB → 线性转换；金属/粗糙度/灯窗自发光） |
| `forge.py` | `Builder` 与低模构件：多边形放样、倒角盒、棱柱、圆环、挤出剖面；最终法线重算、三角化与流形断言 |
| `motifs.py` | 两件资产共用的钟形鎏金徽与菱形珠钉 |
| `pillar.py` | 石柱全部几何：柱础、柱身、四向题牌、灯托/灯格/灯身、屋檐与宝顶 |
| `wall.py` | 影壁全部几何：台基、错缝砌块、端柱、钟徽、压顶瓦肋、屋脊与火焰宝珠 |
| `studio.py` | 仅存在于 `.blend` 的深夜棚拍：共享网格的预览实例、无缝弧幕、冷蓝主光/补光、暖金轮廓与顶光、灯窗点光、相机、Cycles、轻微 bloom |
| `verify_assets.py` | 独立的源工程/GLB/重导入/预览图磁盘复验与 JSON 报告 |

## 打开源工程

`art-source/field-structures/FieldStructures.blend` 中：

- `01 StonePillar` 与 `02 StoneWall` 各含一份位于原点的正式资产 `StonePillar` /
  `StoneWall`，默认在视口与渲染中隐藏，以免两件在原点重叠。需要直接编辑时点开对应
  集合的眼睛并选中对象；其变换均为原点、旋转 0、缩放 1，可直接编辑材质或网格。
- `03 Night Studio` 内的 `Preview_StonePillar` / `Preview_StoneWall` 是与正式资产
  共享网格数据的棚拍实例（已移到画面左右位置；影壁绕 Z 转了 -7° 作构图），另有
  弧幕、灯光、相机。选中 `Studio_Camera` 按 **F12** 可重渲 1800×1200 同框图。
- 文本数据块 `README FieldStructures` 内有中文快速说明。源文件已压缩保存，无自动脚本。

## 设计边界

- GLB 是面朝上（Y-up）的 glTF 2.0；回到 Blender 时 Y-up 会换算成 Z-up。影壁在 Godot
  中长轴仍为本地 X，高度在 Y，厚度在 Z；石柱为底面中心原点。
- 静态道具未制作 LOD、碰撞网格节点或 Godot 专用资源；碰撞尺寸按主任务约定写在
  节点 `extras` 与本文档中，由地图/碰撞层接入。
- 预览里的弧幕、灯光、bloom 与相机仅服务棚拍，不属于 GLB，也不会在游戏中生成节点。
  石柱发光灯窗使用两份自发光颜色材质，真实点光源与 bloom 由项目渲染层按需添加。
