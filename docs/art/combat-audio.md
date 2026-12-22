# 战斗音效样件

2026-12-21，首版，Codex 辅助编写离线混音脚本。面向 2–4 人近身战斗，优先区分挥空、普通命中与暴击，怪物攻击提示需在多人围攻时仍能听清。使用 Combat 组并共享项目 24 个声源。纯音频不涉及视距、网格、材质、骨架和碰撞。

游戏文件位于 [Audio/SFX](../../Assets/_Project/Audio/SFX/)，文件名由 SFX_Combat、下列类别、01–03 和 .wav 组成。按表格顺序排列，每类三个变体。时长与峰值是母版设计值。

| 类别 | 时长（毫秒） | 峰值（dBFS） | 声音设计 |
|---|---:|---:|---|
| Swing | 370 | −10 | 风切后接短刀锋 |
| Hit | 290 | −8 | 切击、钝击与短低频 |
| Critical | 590 | −6 | 降调重击与两层高频金属余响 |
| Spin | 690 | −8 | 先慢后快的两次扫风与刃声 |
| SlamWindup | 480 | −10 | 起跳时衣料带动气流 |
| SlamImpact | 970 | −6 | 落地重低音与错开的碎石回弹 |
| MonsterAttack | 560 | −9 | 兽吼后接扑击风声 |
| MonsterHurt | 360 | −12 | 短促高音，给命中声留空间 |
| MonsterDeath | 1140 | −9 | 叫声转低吼，随后身体落地 |
| PlayerHurt | 390 | −9 | 身体冲击与低通处理的人声 |
| PlayerDown | 1090 | −8 | 人声、衣料与分两次落地的冲击 |

## 来源与制作

在项目根目录执行 `python -B Tools/Audio/CombatAudio.py` 重制，使用 Python 3.10 以上、NumPy 和 PATH 中的 FFmpeg。[母版脚本](../../Tools/Audio/CombatAudio.py) 复用 BridgeAudio 的时钟与包络、PlayerAudio 的解码和[玩家动作原件](player-audio.md)中的 swish-6、swish-8、cloth1–3、impactSoft_heavy_000–001，许可和署名见原记录。滤波、裁去开头静音、变速、错时混合，合成低频后按目标峰值导出。首制使用心跳 PCM 导入模板，新建 GUID，重制保留已有 .meta。

下列 [18 个原件](../../Tools/Audio/CombatSources/) 由 3D Valley MCP 免费库提供，均为 CC0 1.0，平台未列包版本。无付费生成。原件链接及平台署名如下。

- [Slash.wav](https://static.3dvalley.com/px/px-ninja-sfx.Slash/Slash.wav) · "Slash Sound 1" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Slash)
- [Slash2.wav](https://static.3dvalley.com/px/px-ninja-sfx.Slash2/Slash2.wav) · "Slash Sound 2" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Slash2)
- [Slash5.wav](https://static.3dvalley.com/px/px-ninja-sfx.Slash5/Slash5.wav) · "Slash Sound 5" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Slash5)
- [Hit1.wav](https://static.3dvalley.com/px/px-ninja-sfx.Hit1/Hit1.wav) · "Hit 1" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Hit1)
- [Hit7.wav](https://static.3dvalley.com/px/px-ninja-sfx.Hit7/Hit7.wav) · "Hit 6" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Hit7)
- [Hit2.wav](https://static.3dvalley.com/px/px-ninja-sfx.Hit2/Hit2.wav) · "Hit 2" by Pixel-Boy and AAA, Ninja Adventure (Pixel-Boy and AAA), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=px%3Apx-ninja-sfx.Hit2)
- [bfh1_rock_breaking_03.ogg](https://static.3dvalley.com/rd/rd-breaking-hit.bfh1_rock_breaking_03/bfh1_rock_breaking_03.ogg) · "Rock Breaking 3" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-breaking-hit.bfh1_rock_breaking_03)
- [bfh1_rock_hit_01.ogg](https://static.3dvalley.com/rd/rd-breaking-hit.bfh1_rock_hit_01/bfh1_rock_hit_01.ogg) · "Rock Hit" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-breaking-hit.bfh1_rock_hit_01)
- [creature_monster_02.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_monster_02/creature_monster_02.ogg) · "Monster Sound 2" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_monster_02)
- [creature_roar_01.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_roar_01/creature_roar_01.ogg) · "Creature Roar 1" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_roar_01)
- [creature_monster_03.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_monster_03/creature_monster_03.ogg) · "Monster Sound 3" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_monster_03)
- [creature_monster_04.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_monster_04/creature_monster_04.ogg) · "Monster Sound 4" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_monster_04)
- [human_03.ogg](https://static.3dvalley.com/rd/rd-creature-2.human_03/human_03.ogg) · "Human Sound 3" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-creature-2.human_03)
- [creature_hurt_01.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_hurt_01/creature_hurt_01.ogg) · "Creature Hurt Sound 1" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_hurt_01)
- [human_02.ogg](https://static.3dvalley.com/rd/rd-creature-2.human_02/human_02.ogg) · "Human Sound 2" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-creature-2.human_02)
- [creature_hurt_02.ogg](https://static.3dvalley.com/rd/rd-rpg-sfx.creature_hurt_02/creature_hurt_02.ogg) · "Creature Hurt Sound 2" by rubberduck, rubberduck (OpenGameArt), CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=rd%3Ard-rpg-sfx.creature_hurt_02)
- [sword_clash_10.ogg](https://static.3dvalley.com/sn/sn-starninjas-swords.sword_clash_10/sword_clash_10.ogg) · "Sword Clash 2", StarNinjas, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=sn%3Asn-starninjas-swords.sword_clash_10)
- [sword_clash_1.ogg](https://static.3dvalley.com/sn/sn-starninjas-swords.sword_clash_1/sword_clash_1.ogg) · "Sword Clash 1", StarNinjas, CC0 1.0, via 3D Valley (https://3dvalley.com/sound-effects?asset=sn%3Asn-starninjas-swords.sword_clash_1)

## 预算与验收

单声道 48 kHz、16 位 PCM 预载，设计总时长 20.79 秒，预计原始采样 1,995,840 字节。按用户要求未试听、回读或运行验证，代表样件、全部变体和 Unity 引用均待验收。先听挥空、命中和暴击的辨识度，再核对环斩与砸地时机、受伤人声是否适合角色、怪物体型与叫声是否匹配。若人声有明显语义或与角色不符，应换源或移除人声层。

待实机复查主客机重复播放、多人围攻音量与抢占、远近衰减、Combat 静音、对白可辨性，以及独立构建内存、帧耗和战斗 GC 基线。验收人待定，未正式通过。
