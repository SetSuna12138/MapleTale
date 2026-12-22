# 天气音效样件

2026-12-21。供 2–4 人探索时的本地环境混音使用，与其他声音共用 24 路池。纯音频无模型、视距或渲染预算。场景应限制相邻材质的同时播放数量，给对白和战斗反馈留出空间。

[原件](../../Tools/Audio/WeatherSources)由 3D Valley 免费音效库获取。[离线脚本](../../Tools/Audio/WeatherAudio.py)使用 Python、NumPy 和 FFmpeg，在 [Audio/SFX](../../Assets/_Project/Audio/SFX) 生成 SFX_Weather 系列单声道 32 kHz 16 位 PCM。Codex 辅助编写加工脚本，采用固定随机种子。已有同名 meta 保持原 GUID。

| 文件后缀 | 设计时长 | 处理 |
|---|---|---|
| LightRain、HeavyRain | 各 13 秒 | rain、loop_rain 经错速交叠和滤波噪声混合，首尾 2 秒交叉淡化 |
| Grass、Dirt、Stone、Wood | 各 9 秒 | 在 rain 上合成草叶高频碎响、泥地闷响、石面清脆短响、木板空腔共鸣，首尾 1 秒交叉淡化 |
| Thunder01–03 | 约 4–6 秒 | 按下表三个雷声顺序降调并加入延时尾音 |
| Gust01–02 | 5、6 秒 | wind3、wind4 截取后叠加宽带风噪并塑造起落包络 |

## 来源与授权

- "Rain Sound" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-sfx-loops.rain)
- "Rain Sound" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-water.loop_rain)
- "Thunder" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-100-sfx-2.sfx100v2_thunder_01)
- "Cinematic thunderclap big", Wyzowl, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=wz%3Awz-sfx-kit.cinematic-thunder-big)
- "Cinematic thunderclap massive", Wyzowl, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=wz%3Awz-sfx-kit.cinematic-thunder-massive)
- "Wind 3" by Luke.RUSTLTD, OpenGameArt, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=oga%3Aoga-ambience-loops.wind3)
- "Wind 4" by Luke.RUSTLTD, OpenGameArt, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=oga%3Aoga-ambience-loops.wind4)

## 验收记录

样件待验收。按要求未试听、未运行 Unity 或验证脚本。接缝、材质辨识度、雷声峰值与对白遮蔽、同屏混音和 CPU、内存预算均待实机确认。若合成雨点难以区分，应替换为相应材质的近距离雨滴录音。
