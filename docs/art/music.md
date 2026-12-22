# 背景音乐首版

用于 PC 端探索、战斗和吊桥剧情，按本地游戏状态选曲。纯音频无视距、几何或渲染预算项。复用 Music 混音组与音源池。

| 文件 | 用途 | 库标时长（秒） | 来源与许可 |
|---|---|---:|---|
| MUS_Hub.ogg | 主城 | 90 | "Town Music 1", Juhani Junkala, CC0 1.0, via 3D Valley (https://3dvalley.com/music?asset=jj%3Ajj-jrpg-2.Town1_-_Home_Town) |
| MUS_Forest.ogg | 巨树森林 | 192.052 | "Enter the Woods" by HalcyonicFalconX (Phyrnna), The Open Bundle, CC0 1.0, via 3D Valley (https://3dvalley.com/music?asset=ob%3Aob-halcyonic.Enter_the_Woods) |
| MUS_Combat.ogg | 普通战斗 | 113.548 | "Witch Battle Music", Juhani Junkala, CC0 1.0, via 3D Valley (https://3dvalley.com/music?asset=jj%3Ajj-jrpg-5.Action1_-_Encounter_With_The_Witches) |
| MUS_Boss.ogg | Boss 战 | 123.429 | "Epic Boss Battle Music", Juhani Junkala, CC0 1.0, via 3D Valley (https://3dvalley.com/music?asset=jj%3Ajj-boss-battle.Juhani_Junkala_-_Epic_Boss_Battle_Seamlessly_Looping) |
| MUS_Story.ogg | 古龙现身 | 44.629 | "Sinister Boss Appears", The Cynic Project, CC0 1.0, via 3D Valley (https://3dvalley.com/music?asset=cy%3Acy-sinister-boss-appears.Sinister_Boss_Appears) |

[原件及下载清单](../../Tools/Audio/MusicSources/tracks.json)保留 3D Valley 提供的曲目名、署名、原件地址、时长与响度。使用 [Music.py](../../Tools/Audio/Music.py) 和 FFmpeg 离线转为 44.1 kHz 双声道 Ogg Vorbis，导入按 Streaming 配置，关闭预载。依据库标响度将剧情曲调至约 −22 LUFS 给对白留空间，其他曲目目标约 −18 LUFS。以上为制作目标，未经实测。

普通战斗使用库标循环曲，Boss 曲按作者循环版本保留原时长。主城和森林曲首尾加短淡化以降低循环爆音风险。剧情曲长度覆盖约 40 秒演出。

按要求未试听、未运行 Unity 或验证脚本。循环接缝、曲风、对白可懂度、跨区淡化、流式延迟及 CPU / 内存占用待实机验收，未标记通过。
