# 鸣狱 · 鬼市可破坏木质道具（FieldProps）

对应《鸣狱》0.1.13。两个独立静态模型以 Blender 4.5.18 LTS 后台程序化生成，面向鬼市夜市的暖金、朱红、深蓝木色与常见 50° 半俯视机位。只制作可破坏木质场景道具，不包含游戏接入代码。

![木箱与酒桶棚拍预览](../../../output/runtime-check/field-props/props-preview.png)

## 交付物

| 用途 | 路径（相对仓库根目录） |
| --- | --- |
| 可编辑源工程 | [art-source/field-props/WoodProps.blend](../../../art-source/field-props/WoodProps.blend) |
| 木箱运行资产 | [MingYu/Art/FieldProps/Crate.glb](../../../MingYu/Art/FieldProps/Crate.glb) |
| 木桶运行资产 | [MingYu/Art/FieldProps/Barrel.glb](../../../MingYu/Art/FieldProps/Barrel.glb) |
| 打包进源工程的木纹底图 | [art-source/field-props/textures/](../../../art-source/field-props/textures/)（4 张 512×512 PNG） |
| 双件棚拍预览（3:2，1800×1200） | [output/runtime-check/field-props/props-preview.png](../../../output/runtime-check/field-props/props-preview.png) |
| 木箱单独预览（1:1，1200×1200） | [output/runtime-check/field-props/crate-preview.png](../../../output/runtime-check/field-props/crate-preview.png) |
| 木桶单独预览（1:1，1200×1200） | [output/runtime-check/field-props/barrel-preview.png](../../../output/runtime-check/field-props/barrel-preview.png) |
| 构建与自检日志 | [output/runtime-check/field-props/build.log](../../../output/runtime-check/field-props/build.log) |
| 机器可读验证记录 | [output/runtime-check/field-props/verification.json](../../../output/runtime-check/field-props/verification.json) |

## 造型与风格

- **Crate · 封货箱**：整体是敦实的方形货箱：底部两根厚滑木抬出一道暗缝，深胡桃木框架、错落且厚度/外凸略不同的粗木板、四根角柱与顶部冠框围住四块不等宽箱盖板。四角为深蓝黑铁包角：外侧竖向 L 形折甲、顶部倒角护角和做旧黄铜大铆钉。箱盖中央压一条朱红漆封条，沿前沿垂下作燕尾状；金线勾边并压印醒目的「封」字。正面中央是朱红菱形徽牌、黄铜方孔钱锁与四枚金色菱形星钉，靛蓝方孔呼应夜市深蓝。识别点是「封条 + 钱锁徽章 + 铁角」。正面徽章尺寸较大，半俯视也能看清。
- **Barrel · 酒桶**：十六块带中脊的厚木桶板（gabled staves）拼出鼓起再收口的桶形，板块之间有真实窄缝；胡桃、雪松、赭木、红木色错落。五道桶箍上四下交替：深蓝黑铁脚箍/中箍，三道做旧黄铜箍（下、上、冠）。铁箍上装六面黄铜圆钉，黄铜箍上装深铁小钉。顶部为沿圆形裁切的五块不等宽桶盖板，冠箍之上露出木质桶唇。正面悬挂八角形朱红漆牌：做旧黄铜外框、朱红内牌与金色「酒」字。桶盖中心是朱红漆圆章 + 黄铜托环 + 五瓣金梅（花心为黄铜圆钉）。识别点是「鼓腹木桶 + 金梅圆章 + 酒字漆牌」，与木箱同材质家族但轮廓和主色节奏明显不同。

两件资产都只使用几何倒角和 PBR 材质表达体积：没有贴图面片、骨骼、动画或游戏脚本。

## 技术规格（由独立进程重读磁盘后实测）

| 项目 | Crate.glb | Barrel.glb |
| --- | --- | --- |
| 三角面 / 顶点（GLB 重导入）\* | 2,994 / 6,190 | 2,828 / 5,211 |
| Blender 本地包围盒 X×Y×Z（米） | 1.2160 × 1.2160 × 1.1073 | 1.0641 × 1.0773 × 1.2505 |
| Godot / glTF Y-up 宽×高×深（米） | 1.2160 × 1.1073 × 1.2160 | 1.0641 × 1.2505 × 1.0773 |
| 轴心与落地 | XY 包围中心 (0,0)，底 Z=0；导出后底 Y=0 | 同左 |
| 材质数 / glTF primitives | 10 / 10 | 9 / 9 |
| 内嵌底图 | 4 张 512×512 PNG | 4 张 512×512 PNG |
| GLB 字节数 | 1,483,140 | 1,449,912 |
| 导出耗时（含节点合并） | 276.4 ms | 50.5 ms |
| SHA-256 | 见下方验证摘要与日志 | 同左 |

\* 导入后的顶点数含硬边/UV 接缝拆分；`.blend` 源网格顶点数为木箱 1,886、木桶 1,873（未拆分）。两者三角面数完全一致。

**朝向**：Blender 中 +X 向右、+Y 向后、+Z 向上；两件资产的主装饰面（木箱钱锁/封条、酒桶「酒」字牌）朝向 **Blender −Y**。glTF 2.0 导出为 Y-up，映射为 `(x, z, −y)`；因此在 Godot 中 +Y 向上，底在 Y=0，主装饰面朝 **+Z**，+X 为右侧。导出节点是单个无变换矩阵的网格节点 `Crate` / `Barrel`，所有几何都直接烘焙在顶点中，应用网格后无未烘焙变换。

### 源工程结构

[WoodProps.blend](../../../art-source/field-props/WoodProps.blend) 保持两个资产各自位于原点、底部 Z=0，便于单独编辑或重新导出。场景根下只有两个资产集合，共 12 个网格对象，无摄影棚对象、无字体数据块、无外部库链接：

- `ASSET_Crate`：`Crate_Woodwork`（1,508 tris）、`Crate_Ironwork`（368）、`Crate_Brasswork`（538）、`Crate_Vermilion`（104）、`Crate_Lettering`（432）、`Crate_Inlay`（44）。
- `ASSET_Barrel`：`Barrel_Staves`（796）、`Barrel_Ironwork`（480）、`Barrel_Brasswork`（754）、`Barrel_LidWood`（280）、`Barrel_Vermilion`（154）、`Barrel_Lettering`（364）。

对象按木作、铁件、黄铜件、朱漆、金绘字/金饰分组，材质槽保持独立；在 Blender 里可切换集合可见性分别编辑。场景单位公制、比例 1.0。**源工程不内嵌灯光/相机/地面**；棚拍布景只在导出与保存源文件之后由脚本在内存中临时搭建，不会污染游戏资产。

## 材质、贴图与依赖

- **木纹底图**（sRGB，512×512，无缝平铺，确定性 numpy/FFT 程序生成）：`Wood_Walnut` 深胡桃框料、`Wood_Cedar` 雪松琥珀、`Wood_Ochre` 赭金木、`Wood_Rose` 红木/花梨色。木板的 UV 以米制投影：U 沿木纹方向、V 沿横纹，逐块偏移；桶板使用随形展开，使木纹沿桶身高向流动。木纹 PNG 同时写入 `art-source/field-props/textures/`、**打包进 .blend**，并由 Blender 的 glTF 导出器**嵌入每个 GLB 的 BIN 块**。游戏运行时不需要外部纹理文件，也没有任何 `images[].uri`。
- **纯 PBR 表面**（Principled BSDF → glTF metallic/roughness）：`Iron_Blued` 深蓝黑铁（metallic 0.70 / roughness 0.36）；`Brass_Aged` 做旧黄铜（0.68 / 0.31）；`Gold_Ink` 金箔字与星钉（0.10 / 0.30，刻意保留较多漫反射，暗场仍清晰可读）；`Vermilion_Seal` 朱红漆（0 / 0.36）；`Indigo_Enamel` 靛蓝珐琅嵌片（0.20 / 0.25）；`Core_Shadow` 板缝后的深色内芯（0 / 0.84）。
- **单面渲染**：所有材质 `doubleSided=false`，避免无谓双面开销。
- **字形**：`封`、`酒` 是构建时从本机 `C:/Windows/Fonts/simhei.ttf` 与 `simkai.ttf` 取出轮廓、加粗并挤出成的网格（分别 264 / 304 tris）。字体数据块在保存前全部移除；GLB 与 .blend 只带网格，不含 TTF，也不依赖运行环境字体。重建时需要 Windows 自带这两种字体。
- **成本**：木纹底图仅 baseColor；没有法线/金属度/粗糙度贴图，不引入 glTF 扩展、Draco 压缩或 KTX，两个文件均为标准 glTF 2.0，`extensionsUsed` 为空，便于 Godot 4.7 直接导入。

## 重建、预览与自检

从仓库根目录运行（约数分钟，主要是 Cycles CPU 渲染）：

```powershell
$blender = 'D:\coder\soft\blender\blender.exe'
& $blender -b --factory-startup -t 12 --python-exit-code 1 `
  --python .\tools\Blender\FieldProps\build_props.py
```

一条命令会依次：烘焙/打包 4 张木纹 → 生成两组可编辑部件 → 合并临时副本导出两份 GLB → 保存压缩的源 `.blend` → 组建临时摄影棚渲染三张 PNG → 启动**全新的 Blender 子进程**运行 `audit_props.py`，重读磁盘上的 GLB 和源工程并写日志/JSON。脚本只写 `tools/Blender/FieldProps/`（源代码）、`art-source/field-props/`、`MingYu/Art/FieldProps/` 与 `output/runtime-check/field-props/` 四个目录。

快速只重建模型/GLB（不覆盖预览，不运行审计）：

```powershell
& $blender -b --factory-startup -t 6 --python-exit-code 1 `
  --python .\tools\Blender\FieldProps\build_props.py -- --no-render --no-audit
```

只重新审计现有成品（默认追加到 `build.log` 并写 `verification.json`）：

```powershell
& $blender -b --factory-startup --disable-autoexec -t 4 --python-exit-code 1 `
  --python .\tools\Blender\FieldProps\audit_props.py
```

最终请用不带 `--no-render --no-audit` 的完整运行；`--draft` 只用于迭代期低采样快速预览，会覆盖 PNG 为小尺寸草稿。

### 自检覆盖

`audit_props.py` 不读取构建进程内存，而是：

1. 解析两个 GLB 的 JSON/BIN 块，确认 glTF 2.0、单一节点名 `Crate`/`Barrel`、材质名单与 metallic/roughness 范围、单面标志、仅 4 张内嵌 PNG（读取原始 PNG 签名/尺寸并算哈希），无动画、蒙皮、相机、外部 URI、扩展。
2. 解码 POSITION、NORMAL、TEXCOORD、索引缓冲重新统计三角面与真实包围盒；确认索引不越界、无 NaN、XY 居中、底 Y=0。
3. 在空的 Blender 场景中分别重新导入两个 GLB：检查节点与网格名、恒等变换、三角面与顶点/UV/角法线有效、无退化三角形、材质槽齐全、Principled 节点与木纹贴图实际连接并加载为 512²。
4. 重新打开 `.blend`：检查场景根集合仅两个 `ASSET_*`、六个清晰命名子对象及各自面数、合计面数与包围盒、轴心、材质槽、单面标志、4 张图已 packed、无字体/外部库/骨架/动画。
5. 检查三张预览是真正的 8-bit RGB PNG、分辨率正确、非空且像素有正常对比度，并记录哈希。

### 最终 SHA-256 与耗时

最终完整构建实测（Blender 4.5.18 LTS，Windows，Cycles CPU，72 samples + OpenImageDenoise；完整证据见 [build.log](../../../output/runtime-check/field-props/build.log) 与 [verification.json](../../../output/runtime-check/field-props/verification.json)）：

| 文件 | 大小（bytes） | SHA-256 |
| --- | ---: | --- |
| `MingYu/Art/FieldProps/Crate.glb` | 1,483,140 | `ea4780b6ca6d8842133887800ff7c54edd779057188f2ea3bcf329b9da04bd10` |
| `MingYu/Art/FieldProps/Barrel.glb` | 1,449,912 | `bdc4a5977a38e8643ca3fdcfdb407fec30c1008f954958a72af78f5e34bf83b6` |
| `art-source/field-props/WoodProps.blend` | 1,461,759 | `b3a35170e343d2fb8e3a5a44fd744aa7e554371154b4dec5ae036d66227bd58f` |
| `output/runtime-check/field-props/props-preview.png` | 2,168,238 | `7052486548eff7325e5713c20c58b7ff2f42592035f5a02e523340ce259a1fd8` |
| `output/runtime-check/field-props/crate-preview.png` | 1,596,267 | `9ba6ebdf48918f3b4055289a67489220393a8a281bdd1bae8276016c6f8732be` |
| `output/runtime-check/field-props/barrel-preview.png` | 1,388,801 | `bcd56e6cd8a0d27c9128b608ca300e8cccb47c4e4527620cab42a54952d1071d` |

- 导出耗时（选中临时合并后的单网格并写 GLB，含字节统计开销）：木箱 **276.4 ms**，木桶 **50.5 ms**。建模、烘焙/打包木纹、两次导出与保存源工程合计 **1.32 s**。
- 棚拍：`props-preview.png`（1800×1200，3:2）**90.82 s**；`crate-preview.png`（1200×1200）**57.72 s**；`barrel-preview.png`（1200×1200）**60.65 s**。三张合计 **209.22 s**；含审计的完整构建总耗时 **212.55 s**。
- 独立 Blender 进程重新加载并验证：**PASS**。两份 GLB 均为 glTF 2.0、单节点、无外部 URI/扩展/动画/骨骼/相机，所有材质单面；重导入三角面分别 **2,994 / 2,828**（均在 500–3000 目标区间内）、材质 **10 / 9**、内嵌 512×512 PNG 各 4 张，无退化三角形（最小三角面积分别 1.245×10⁻⁶ / 4.164×10⁻⁷ m²）。源 `.blend` 12 个网格对象面数逐一与审计期望相符、4 张贴图已 packed、字体数据块 0、外部库 0。三张预览均为真实 8-bit RGB PNG，分辨率与非空对比检查通过。
- 棚拍用光（仅渲染，不进入资产）：暖白丝绸主光 `#FFE4C4`（左侧上前方大面积光）、冷蓝天光补光 `#7FA9FF`（右前）、琥珀暖色轮廓光 `#FFAE50`（后右上方，仅照道具）+ 极弱暖色反弹光 `#FF9E58`；深靛蓝渐变暗场与薄雾纹理台面，AgX Punchy。棚拍机位约 41° 俯角，略低于游戏 50°，以便同一张图里兼看顶面封记和金梅圆章与正面钱锁、酒字牌。

## 已知边界

- 无未完成的核心要求；未接入或改动任何游戏 C#/场景/配置/文档/`.memory`，未执行 `git add` 或提交。Godot 侧的实际导入、碰撞/破坏挂接与实机夜景观感由主 Agent 集成时验证。
- 当前预览为 Cycles CPU 渲染；棚拍背景、相机、灯光不随 GLB 导出，游戏运行时使用自身夜景灯光。金属材质（尤其黄铜）在 Godot 的暗夜环境中建议保留环境反射或适当补光以呈现与现代棚拍相近的高光；材质均为标准 Principled → glTF metallic/roughness，无自定义着色器。
- 重建时的「封」「酒」字形依赖本机 Windows 字体（SimHei / KaiTi）；已导出成品无此依赖。木纹贴图在 `.blend` 与 GLB 内均已内嵌，`art-source/field-props/textures/` 的外部 PNG 仅作可编辑参考，删除也不影响运行资产。
