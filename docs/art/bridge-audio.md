# 吊桥演出音效样件

2026-12-20，Codex 制作。用于进入巨树森林前的吊桥演出。每个客户端各播放一份，均为单次播放。心跳可由演出按节拍重复触发。玩家视距、网格、贴图、骨架和碰撞不适用于音频。

## 第七阶段收尾音效

| 资产 | 演出秒数 | 加工与同步 |
|---|---|---|
| [SFX_BridgeDragonRetreat.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeDragonRetreat.wav) | 34.6–38.8 | 变速呼啸叠加低频滑音和延迟回响，后半段淡出 |
| [SFX_BridgeGoldenLeaves.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeGoldenLeaves.wav) | 36.4–40 | 风声叠加五次叶片翻动声及清亮泛音，末尾渐弱 |

通过 3D Valley 免费库取得两份 CC0 1.0 [原件](../../Tools/Audio/BridgeSources/)，未使用付费生成。

- [whoosh-slow-hard.wav](https://static.3dvalley.com/wz/wz-sfx-kit.whoosh-slow-hard/whoosh-slow-hard.wav) · "Whoosh slow and hard", Wyzowl, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=wz%3Awz-sfx-kit.whoosh-slow-hard)
- [Wind.wav](https://static.3dvalley.com/px/px-ninja-sfx.Wind/Wind.wav) · "Wind Sound 1" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Wind)

Codex 编写[离线母版脚本](../../Tools/Audio/BridgeRetreatAudio.py)。在项目根目录用 Python 3、NumPy 和 PATH 中的 FFmpeg 执行 `python Tools/Audio/BridgeRetreatAudio.py` 可重制两段，保留同名 .meta。沿用 48 kHz 单声道 PCM 16 位预载设置，目标峰值各 −4 dBFS，原始采样共 748,800 字节，两段最多同时播放各一份。按用户要求未回读、试听或运行验证。待验收项目包括导入、低语尾音与下坠声衔接、金叶和环境风过渡、晚加入、打断及实机性能。

## 第六阶段制作单

| 资产 | 演出秒数 | 加工与同步 |
|---|---|---|
| [SFX_BridgeTreeBurst.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeTreeBurst.wav) | 26–27.95 | 双层降调闪烁声叠加五度与八度泛音，气流渐强至冲击波抵达 |
| [SFX_BridgeShockwave.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeShockwave.wav) | 27.25–28 | 快速风声分层降调，叠加下滑的低频重击，尾声淡出给森域之王的对白让位 |

两段沿用第五阶段的 48 kHz、16 位、单声道 PCM 预载设置，目标峰值各 −4 dBFS，合计原始采样 259,200 字节。每个客户端最多叠加两段。通过 3D Valley 免费库下载 [Wyzowl SFX Kit](https://github.com/wyzowl/sfx-kit) 的两份 CC0 1.0 [原件](../../Tools/Audio/BridgeSources/)，未使用付费生成。

- [shimmer-medium-sparkle.wav](https://static.3dvalley.com/wz/wz-sfx-kit.shimmer-medium-sparkle/shimmer-medium-sparkle.wav) · "Shimmer medium sparkle", Wyzowl, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=wz%3Awz-sfx-kit.shimmer-medium-sparkle)
- [whoosh-fast-hard.wav](https://static.3dvalley.com/wz/wz-sfx-kit.whoosh-fast-hard/whoosh-fast-hard.wav) · "Whoosh fast and hard", Wyzowl, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=wz%3Awz-sfx-kit.whoosh-fast-hard)

Codex 编写[离线母版脚本](../../Tools/Audio/BridgeTreeAudio.py)，复用第四、五阶段的音频函数。在项目根目录用 Python 3、NumPy 和 PATH 中的 FFmpeg 执行 `python Tools/Audio/BridgeTreeAudio.py` 可重制以上两段 WAV，保留同名 .meta。按用户要求未回读、试听或运行验证。两段均为待验收样件，需复核导入设置、冲击与画面同步、混音余量、对白起音、晚加入与打断收尾及实机性能。

## 第五阶段制作单

三段短音效沿用心跳样件的 48 kHz 单声道 PCM 16 位预载设置，合计原始采样 1,440,000 字节。三段之间最多同时播放两段。保留叠加心跳、呼吸及后续对白的混音余量。

| 资产 | 演出秒数 | 加工与同步 |
|---|---|---|
| [SFX_BridgeDragonGrowl.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeDragonGrowl.wav) | 14–19 | 两次降调兽吼叠加不规则喉颤，桥震时转弱 |
| [SFX_BridgeShake.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeShake.wav) | 17.5–21.5 | 木板撞击和吱响错拍回弹，合成低频桥震与绳索受力声 |
| [SFX_BridgeDragonCharge.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeDragonCharge.wav) | 20–26 | 倒放降调充能声，加入加速脉动及气流，末尾快速收声 |

通过 3D Valley 免费库下载下列 CC0 1.0 [原件](../../Tools/Audio/BridgeSources/)，未调用付费生成。由 Codex 编写[离线母版脚本](../../Tools/Audio/BridgeThreatAudio.py)，用 Python 3、NumPy 和 PATH 中的 FFmpeg 执行 `python Tools/Audio/BridgeThreatAudio.py`，仅重制以上三段 WAV。GUID 随同名 .meta 保留。

- [creak2.ogg](https://static.3dvalley.com/kn/rpg-audio.creak2/creak2.ogg) · "Creak 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.creak2)
- [wood_misc_03.ogg](https://static.3dvalley.com/rd/rd-metal-wood.wood_misc_03/wood_misc_03.ogg) · "Misc Wood Sound 3" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-metal-wood.wood_misc_03)
- [creature_roar_03.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_roar_03/creature_roar_03.ogg) · "Creature Roar 3" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_roar_03)
- [chargestart.wav](https://static.3dvalley.com/oga/oga-ambience-loops.chargestart/chargestart.wav) · "Electric Charge Start" by faxcorp, OpenGameArt, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=oga%3Aoga-ambience-loops.chargestart)

按用户要求未运行验证，三段均为待验收样件。需复听桥震是否盖住龙声、蓄力收尾是否给神光留出空间，检查晚加入、打断、导入参数与实机性能。若声音失真或节拍偏移，调整母版与混音后复听。

## 初版心跳与呼吸

| 资产 | 时长 | 同步参考 |
|---|---|---|
| [SFX_BridgeHeartbeat.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeHeartbeat.wav) | 0.72 秒 | 主观心跳。第一拍从 0.008 秒开始，第二拍从 0.253 秒开始，尾音淡出 |
| [SFX_BridgeDragonBreath.wav](../../Assets/_Project/Audio/SFX/SFX_BridgeDragonBreath.wav) | 5.60 秒 | 古龙逼近。0–2.15 秒吸气，2.35 秒起低沉呼气，随气流减弱降低音高 |

## 来源和重制

Codex 为本项目编写[合成脚本](../../Tools/Audio/BridgeAudio.py)。第四阶段制作时尚未接入 3D Valley。两段声音完全由正弦波、固定种子噪声、频谱滤波和包络合成，无第三方录音、模型音色或外部采样，无外部音源署名要求。AI 用于编写脚本，生成 WAV 不调用在线服务。

在项目根目录用 Python 3 和 NumPy 2.3.5 执行 `python Tools/Audio/BridgeAudio.py` 可覆盖生成这两段 WAV。随机种子、频段、增益和时序均保存在脚本中。保留同名 .meta 和 GUID，调整节奏后同步检查演出触发时间。

## 预算和验收

两段均按 48 kHz、单声道、16 位 PCM 导出，目标采样峰值 −4 dBFS，合计原始采样 606,720 字节。Unity 预设为 PCM、加载时解压并预载，实际内存开销待测。NumPy 仅用于离线制作。

按用户要求未运行验证。尚未回读、试听或检查 Unity 导入和场景引用。需在吊桥机位检查低频辨识度、混音余量、呼吸和镜头同步、晚加入与中断后的声音收尾，并对比多人实机与独立构建性能。若出现削波、掩盖对白或节奏不符，调低混音或修改母版重制后复听。验收人待定，保留样件状态。


第六阶段 28 秒接入[森域之王画外音](bridge-forest-king.md)。独立声道和两句字幕按演出秒数定位。


第七阶段中文语音另见[古龙低语记录](bridge-dragon-whisper.md)。退场呼啸使用 80% 空间混合，线性衰减 8–40 米，关闭多普勒。
