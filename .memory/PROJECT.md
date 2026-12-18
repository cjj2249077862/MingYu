# 项目背景

项目根目录为 `D:\codex_work\game`。《鸣狱》是一款面向 Windows PC 的单机 3D 风格化半俯视动作 Roguelite。以链钟横扫、群体清场、格挡反击和房间式闯关为核心。

游戏策划案、首月开发计划、试玩指南与实机对照位于 `docs/鸣狱/`。本机可玩原型使用项目根目录启动器，供朋友试玩的 Windows x64 免安装 ZIP 单独导出到 `output/playtest/`。工程在 `MingYu/`，使用 Godot 4.7.2 .NET 和 C#。从 0.1.9 起，主角铜狮镇卫使用 Blender 绑定和制作动作，工程通过 GLB 加载角色。源文件在 `art-source/bronze-lion/`，生成工具在 `tools/Blender/Lion/`。从 0.1.10 到 0.1.13，刀鬼、枪卫、投符鬼、巡街统领、傀儡戏师与无面天王也改用 Blender 制作模型、骨骼和动画，源文件在 `art-source/ghost-market/`，制作工具在 `tools/Blender/Guardians/`，运行资源在 `MingYu/Art/Guardians/`。链钟、招魂灯塔和场景保持程序化三维造型、生成贴图、实时材质与动态阴影。后续根据实际游玩反馈调整战斗、节奏与表现。
