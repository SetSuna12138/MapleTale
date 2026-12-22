# 森林环境音效样件

用于森林日夜、风动树叶、溪流、瀑布和吊桥。样件共 5 条交叉淡化循环和 3 个木响变体，共享 Ambience 组与项目音频池。纯声音不涉及视距、图形预算或碰撞。未试听或运行验证，接缝、环境层次、重复感、并发与内存待验收。鸟鸣若仍能听见合成器旋律则换用独立鸟鸣录音，水声如有重复感则换成长录音。

[离线母版](../../Tools/Audio/AmbienceAudio.py) 使用 Python、NumPy 和 FFmpeg，读取 [MP3 原件](../../Tools/Audio/AmbienceSources)，写入 [Audio/SFX](../../Assets/_Project/Audio/SFX) 的 SFX_Ambience 前缀文件。首版采用单声道 32 kHz 16 位 PCM，五条循环的 PCM 数据预计合计约 6.1 MiB。

| 名称 | 设计时长 | 处理 |
|---|---|---|
| Birds | 28 秒 | Birds and Wind 环境版本高通突出鸟鸣 |
| Leaves | 19 秒 | 风声叠加阵风调制的高频沙沙声 |
| Stream | 13 秒 | 两层水声错速交叠 |
| Waterfall | 16 秒 | 两层水声降调叠加宽频水雾与低频轰鸣 |
| Night | 24 秒 | 夜间蟋蟀录音 |
| Creak01–03 | 单次 | 三段木响降调并淡出 |

## 3D Valley 免费库来源

- [Birds_and_Wind_-_Ambient.mp3](https://static.3dvalley.com/ss/ss-birds-and-wind-ambient-birds-wind-and-synth.Birds_and_Wind_-_Ambient/Birds_and_Wind_-_Ambient.mp3) · "Birds, Wind and Synth (Ambient)", Spring Spring, CC0 1.0, via 3D Valley (https://3dvalley.com/music?asset=ss%3Ass-birds-and-wind-ambient-birds-wind-and-synth.Birds_and_Wind_-_Ambient)
- [wind2.mp3](https://static.3dvalley.com/oga/oga-ambience-loops.wind2/wind2.mp3) · "Wind 2" by Luke.RUSTLTD, OpenGameArt, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=oga%3Aoga-ambience-loops.wind2)
- [water_flowing.mp3](https://static.3dvalley.com/rd/rd-sfx-loops.water_flowing/water_flowing.mp3) · "Water Flowing Loop" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-sfx-loops.water_flowing)
- [loop_water_01.mp3](https://static.3dvalley.com/rd/rd-water.loop_water_01/loop_water_01.mp3) · "Water Loop 1" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-water.loop_water_01)
- [night-crickets-ambience-on-rural-property.mp3](https://static.3dvalley.com/om/om-owlishmedia-foley.night-crickets-ambience-on-rural-property/night-crickets-ambience-on-rural-property.mp3) · "Night Crickets", OwlishMedia, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=om%3Aom-owlishmedia-foley.night-crickets-ambience-on-rural-property)
- [creak3.mp3](https://static.3dvalley.com/kn/rpg-audio.creak3/creak3.mp3) · "Creak 3", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.creak3)
- [creak2.mp3](https://static.3dvalley.com/kn/rpg-audio.creak2/creak2.mp3) · "Creak 2", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.creak2)
- [creak1.mp3](https://static.3dvalley.com/kn/rpg-audio.creak1/creak1.mp3) · "Creak 1", Kenney, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=kn%3Arpg-audio.creak1)
