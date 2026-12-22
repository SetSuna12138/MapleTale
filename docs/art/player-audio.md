# 玩家动作音效样件

2026-12-21，Codex 辅助制作。供 2–4 名玩家在自身和附近队友移动时使用。近场短音效，使用 Action 分组，复用 24 个共享声源。无网格、贴图、碰撞和 LOD。每类 01–04 四个变体，游戏版文件名为 [SFX_Player](../../Assets/_Project/Audio/SFX/) 加下表类别、两位序号及 .wav。

| 类别 | 设计时长（毫秒） | 峰值目标（dBFS） | 分层 |
|---|---:|---:|---|
| StepGrass | 330 | −11 | 草叶摩擦与软冲击 |
| StepDirt | 240 | −11 | 泥地与碎石截取起音，叠硬鞋底和草叶颗粒 |
| StepStone | 190 | −11 | 以混凝土脚步模拟石板，鞋跟、前掌错开 |
| StepWood | 290 | −11 | 木面录音和稍迟的低音共鸣 |
| Jump | 310 | −10 | 起蹬、衣料与上扬气流 |
| LandLight | 320 | −9 | 软冲击、第二只脚和衣料回落 |
| LandHeavy | 560 | −7 | 加深低频，双脚冲击错时，保留衣料尾音 |
| Dodge | 410 | −9 | 布料先动，跟随掠风和皮革摩擦 |
| Gear | 270 | −16 | 衣料、皮带或皮革，轻扣件声 |

跑步复用相应地表的四段脚步，节奏、音高和力度由播放端调整。泥地与石板为拟音，待实机确认与草地、木板的辨识度。

## 母版与来源

在项目根目录执行 `python -B Tools/Audio/PlayerAudio.py` 可重制。使用 Python 3.10 以上、NumPy、PATH 中的 FFmpeg。[制作脚本](../../Tools/Audio/PlayerAudio.py) 复用 BridgeAudio.py 的采样时钟与包络、UiAudio.py 的配件解码。经滤波、裁切、变速、错时叠加与低频合成后导出，初次生成复用心跳的 PCM 导入模板，重制时保留已有 GUID。复用[界面音效母版](ui-audio.md)中的 handleSmallLeather.ogg、beltHandle1.ogg、metalClick.ogg，许可和署名见原记录。

经 3D Valley MCP 免费库检索并下载以下 [22 个原件](../../Tools/Audio/PlayerSources/)，均为 CC0 1.0，库未标注素材包版本，无付费生成。保留平台署名记录。

- [swish-6.wav](https://static.3dvalley.com/ad/ad-artisticdude-rpg-sfx.swish-6/swish-6.wav) · "Swish 10", artisticdude, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=ad%3Aad-artisticdude-rpg-sfx.swish-6)
- [swish-8.wav](https://static.3dvalley.com/ad/ad-artisticdude-rpg-sfx.swish-8/swish-8.wav) · "Swish 12", artisticdude, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=ad%3Aad-artisticdude-rpg-sfx.swish-8)
- [Retro_FootStep_Gravel_01.wav](https://static.3dvalley.com/kb/kb-freesfx.Retro_FootStep_Gravel_01/Retro_FootStep_Gravel_01.wav) · "Retro Footstep Gravel", Kronbits, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kb%3Akb-freesfx.Retro_FootStep_Gravel_01)
- [Retro_FootStep_Mud_01.wav](https://static.3dvalley.com/kb/kb-freesfx.Retro_FootStep_Mud_01/Retro_FootStep_Mud_01.wav) · "Retro Footstep Mud", Kronbits, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kb%3Akb-freesfx.Retro_FootStep_Mud_01)
- [footstep_concrete_000.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_concrete_000/footstep_concrete_000.ogg) · "Footstep on Concrete 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_concrete_000)
- [footstep_concrete_001.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_concrete_001/footstep_concrete_001.ogg) · "Footstep on Concrete 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_concrete_001)
- [footstep_concrete_002.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_concrete_002/footstep_concrete_002.ogg) · "Footstep on Concrete 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_concrete_002)
- [footstep_concrete_003.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_concrete_003/footstep_concrete_003.ogg) · "Footstep on Concrete 4", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_concrete_003)
- [footstep_grass_000.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_grass_000/footstep_grass_000.ogg) · "Footstep on Grass 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_grass_000)
- [footstep_grass_001.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_grass_001/footstep_grass_001.ogg) · "Footstep on Grass 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_grass_001)
- [footstep_grass_002.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_grass_002/footstep_grass_002.ogg) · "Footstep on Grass 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_grass_002)
- [footstep_grass_003.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_grass_003/footstep_grass_003.ogg) · "Footstep on Grass 4", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_grass_003)
- [footstep_wood_000.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_wood_000/footstep_wood_000.ogg) · "Footstep on Wood 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_wood_000)
- [footstep_wood_001.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_wood_001/footstep_wood_001.ogg) · "Footstep on Wood 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_wood_001)
- [footstep_wood_002.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_wood_002/footstep_wood_002.ogg) · "Footstep on Wood 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_wood_002)
- [footstep_wood_003.ogg](https://static.3dvalley.com/kn/impact-sounds.footstep_wood_003/footstep_wood_003.ogg) · "Footstep on Wood 4", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.footstep_wood_003)
- [impactSoft_heavy_000.ogg](https://static.3dvalley.com/kn/impact-sounds.impactSoft_heavy_000/impactSoft_heavy_000.ogg) · "Soft Impact 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.impactSoft_heavy_000)
- [impactSoft_heavy_001.ogg](https://static.3dvalley.com/kn/impact-sounds.impactSoft_heavy_001/impactSoft_heavy_001.ogg) · "Soft Impact 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Aimpact-sounds.impactSoft_heavy_001)
- [cloth1.ogg](https://static.3dvalley.com/kn/rpg-audio.cloth1/cloth1.ogg) · "Cloth Rustle 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.cloth1)
- [cloth2.ogg](https://static.3dvalley.com/kn/rpg-audio.cloth2/cloth2.ogg) · "Cloth Rustle 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.cloth2)
- [cloth3.ogg](https://static.3dvalley.com/kn/rpg-audio.cloth3/cloth3.ogg) · "Cloth Rustle 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.cloth3)
- [cloth4.ogg](https://static.3dvalley.com/kn/rpg-audio.cloth4/cloth4.ogg) · "Cloth Rustle 4", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.cloth4)

## 预算与验收

按单声道 48 kHz、16 位 PCM 预载设计，合计 11.68 秒，原始采样预计 1,121,280 字节。按用户要求未试听、回读或运行验证。尚待复核代表样件及其余变体的节拍、尾音、地面切换、近远衰减和四人同时移动时的叠加峰值，确认对白可辨、装备声不过密、Action 静音生效，并在独立构建中对比声源占用、帧耗、GC 和实际内存。若泥地出现连续多步或材质难辨，调整切点与分层后复听。验收人待定，未正式通过。


接入阶段未执行验证或试听。后续重点检查四种表面交界、木吊桥、跑步切换、台阶误响、轻重落地阈值、空装备槽、演出暂停、四人同时移动、声源抢占、GC 与帧耗基线。
