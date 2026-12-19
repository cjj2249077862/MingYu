# 《鸣狱》当前版本

[路线图](ROADMAP.md) · [更新日志](CHANGELOG.md) · [版本管理规则](docs/鸣狱/版本规划/版本管理规则.md) · [试玩与扩展指南](docs/鸣狱/03-试玩与扩展指南.md)

**2026-12-19 本机　《鸣狱》v0.4.4-dev.2 · 天王觉醒 — 朱砂出招**

| 项目 | 当前记录 |
| --- | --- |
| 本机入口 | 根目录 `鸣狱.exe` 调用 `MingYu/` 工程。[实机标题为 0.4.4-dev.2](docs/鸣狱/实机/0.4.4-dev.2/title.png)，仅本机更新 |
| 本机自动验证 | 构建零警告、零错误，472 项通过。五条无 F 路线、1080p 八房流程、对练、突斩、出招分帧、预警重叠和夜行通过。独立副本另跑 472 项、出招、突斩和八房流程通过 |
| 最新 Windows x64 试玩包 | `output/playtest/MingYu-0.4.2-Win64.zip`，89,318,120 字节，12 月 19 日 16:04 生成 |
| 包内自动验证 | 已有隔离验证日志显示 393 项通过、0 项失败，五条无 F 八房路线均通关。检查、标题、流程、战斗、流派、鬼市、地图、破坏物八组均通过 |
| 待真人复测 | 横扫两侧、二连击接刀、贴身群战的可读性和帧率。0.4.3 街巷与 0.4.2 包的反馈分开记录。见[0.4 验收单](docs/鸣狱/版本规划/0.4-天王觉醒.md) |
| 源码追溯 | 0.4.4-dev.2 对应提交 `c9ac2dc`，已推送至 `origin/main`；出招独立验证基于 `6523c21` 加本批工程文件。0.4.4-dev.1 对应 `d41a2c3`。0.4.3 对应提交 `8baa149` 与标签 `v0.4.3`。0.4.2 发布快照 378 个文件，暂无对应提交和标签 |
| 下一阶段 | [v0.5.0 · 万法归钟](docs/鸣狱/版本规划/0.5-万法归钟.md)，规划已确认，首批目标为钟印分类和首房奖励 |

## 收到试玩反馈时先核对

- **0.4.4-dev.2 本机** 刀光跟随武器，突刺沿枪路贯出，连击分段收锋，震地、投符和断弦接续原预警。[出招实机与短测](docs/鸣狱/版本规划/0.4-天王觉醒.md)。
- **0.4.4-dev.1** 新增朱砂弧、双线枪路、裂纹阵、无框刀印与剑闪。[四张预警对照](docs/鸣狱/实机/0.4.4-dev.1/)。
- **0.4.3** 十张图各有普通和精英两条路线，各 4–6 波，有街边陈设、侧翼来敌、波次和波间引导。未导出新包。
- **0.4.2** 取消 6.4 米守位圈，后续怪群等主角推进才出现，落场立即接敌。普通房 20–32 人，精英房 22–30 人。
- **0.4.1 ZIP** 已有无字刀印、双响铜音和 R 吸拢，仍有守位圈。普通房 15–24 人，精英房 16–24 人。旧记录里同日 15:43 后的本机修订随 0.4.2 首次打包。
- **0.4.0 ZIP** 已有觉醒天王，仍有独立 Q、旧 R 和文字连击提示。

按实际试玩版本归档。已生成 ZIP 只表示本地有成品，是否发给玩家、手感是否通过要单独记录。

## 核对依据

以下是本地归档路径，随仓库检出时可能不存在。

| 项目 | 值 |
| --- | --- |
| 0.4.4-dev.2 本机 | `output/runtime-check/` 下的 `strike44-verified.log`、`strike44-verified-{impacts,king-rush}`、`strike44-final-{duels,warnings,night,tour}`、`strike44-quick-load` 各目录的 `stdout.log`。独立验证见 `strike44-source-check.log`、`strike44-source-{impacts,king-rush,tour}` 与 `strike44-source/strike-files.txt` |
| 0.4.4-dev.1 本机 | `output/runtime-check/` 下的 `warning44-verified.log`、`warning44-capture-build.log`，以及 `warning44-final-duels`、`warning44-final-tour`、`warning44-final-king-rush`、`warning44-proof-warnings` 各目录的 `stdout.log` |
| 0.4.3 本机工程清单 | `output/runtime-check/map43-local/snapshot.sha256`，清单 SHA-256 为 `CB5F40CCC0F823F448566D90AA870DA0BA1B709D606C1EC9880405DEF4CF454F` |
| Git 追溯 | `main` 提交 `8baa1499016d562f7e07b5d02cf1b8f9c2cfce9d`（`v0.4.3` 附注标签）已推送至 `origin` |
| 0.4.3 验证记录 | `output/runtime-check/map43-build-final.log`、`map43-x18.log`、`map43-tourFinal/stdout.log`、`map43-streetsFinal/stdout.log`、`launcher.log` |
| 0.4.2 ZIP SHA-256 | `44FC2A37BEF2F7EC0F15DCD0DB333D8C273C48143DCD17C517A951CE61F7D667` |
| 0.4.2 源码清单 | `output/runtime-check/release-cache/release-042-1605/snapshot.sha256` |
| 0.4.2 构建、打包、验证记录 | `output/runtime-check/release042-build.log`、`release042-package.log`、`release042-verify.log`（同目录） |
| 0.4.2 隔离运行明细 | `output/runtime-check/portable-f83b476cc9ca/checks.log`、同目录 `tour.log` |

下次变更时分别更新本机版、最新 ZIP、对应提交或快照、验证结果和下一目标。此页为人工维护的状态记录，当前程序和打包脚本尚未自动从这里读取版本号。
