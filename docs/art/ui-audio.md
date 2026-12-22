# 界面与物品音效样件

2026-12-21，Codex 制作。客户端本地的 2D 单次操作反馈，每个事件使用一个片段，复用统一音频服务的 24 个共享声源。无空间衰减、模型、贴图、碰撞和 LOD。游戏版放在 [Audio/SFX](../../Assets/_Project/Audio/SFX/)，以 SFX_UI 加下表名称命名，保留同名 .wav.meta。

| 名称 | 时长（毫秒） | 设计 |
|---|---|---|
| Click、Hover | 85、55 | 按下时短敲，悬停时轻触玻璃 |
| Confirm、Cancel | 285、185 | 确认上行五度，取消下降 |
| WindowOpen、WindowClose | 225、180 | 气流展开与收拢，尾部用不同音高落点 |
| Tab、Error | 105、260 | 轻翻页，错误时两次低音短敲 |
| BackpackOpen、ItemMove | 395、160 | 皮带与皮包摩擦，物品落位时轻敲 |
| Equip、Unequip | 410、365 | 先拉皮带再合扣，卸下时先松扣再收起 |
| MapOpen、MapPin | 380、320 | 两折纸页展开，落点配玻璃短响 |

## 母版与许可

经 3D Valley MCP 免费库检索并下载以下七份 CC0 1.0 [原件](../../Tools/Audio/UiSources/)。无需强制署名，保留平台提供的作者记录。未使用付费生成。库未标注素材包版本。

- [handleSmallLeather.ogg](https://static.3dvalley.com/kn/rpg-audio.handleSmallLeather/handleSmallLeather.ogg) · "Small Leather Handled 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.handleSmallLeather)
- [beltHandle1.ogg](https://static.3dvalley.com/kn/rpg-audio.beltHandle1/beltHandle1.ogg) · "Belt Handle 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.beltHandle1)
- [bookFlip3.ogg](https://static.3dvalley.com/kn/rpg-audio.bookFlip3/bookFlip3.ogg) · "Book Page Flip 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.bookFlip3)
- [metalClick.ogg](https://static.3dvalley.com/kn/rpg-audio.metalClick/metalClick.ogg) · "Metal Click", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.metalClick)
- [click_005.ogg](https://static.3dvalley.com/kn/interface-sounds.click_005/click_005.ogg) · "Button Click 5", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Ainterface-sounds.click_005)
- [glass_003.ogg](https://static.3dvalley.com/kn/interface-sounds.glass_003/glass_003.ogg) · "Glass Click 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Ainterface-sounds.glass_003)
- [swish-7.wav](https://static.3dvalley.com/ad/ad-artisticdude-rpg-sfx.swish-7/swish-7.wav) · "Swish 11", artisticdude, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=ad%3Aad-artisticdude-rpg-sfx.swish-7)

AI 辅助编写[离线制作脚本](../../Tools/Audio/UiAudio.py)。在项目根目录使用 Python 3.10 以上、NumPy 和 PATH 内的 FFmpeg 执行 `python Tools/Audio/UiAudio.py`。脚本复用 BridgeAudio.py 的采样率和包络函数，经滤波、变速、错时叠加与合成泛音后导出。初次生成沿用心跳声的 PCM 导入模板，重制保留已有 GUID。

## 预算与验收

按单声道 48 kHz、16 位 PCM 预载设计，合计 3410 毫秒，原始采样 327360 字节。目标峰值为悬停 −17 dBFS，其他操作 −12 至 −8 dBFS。实际内存与叠加峰值待测。

按用户要求未试听、回读或运行验证。需复核导入、场景引用、音量滑杆、连续划过格子时的密度、重复触发与对白遮蔽，并对比独立构建帧耗及内存。若高频操作刺耳或叠加失真，调整母版增益与包络后复听。验收人待定，保留样件状态。
