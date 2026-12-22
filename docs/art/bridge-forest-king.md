# 森域之王画外音样件

## 当前版本

第二句加强版保留前 1.4 秒原采样和原字幕入点，将“这里”后的停顿缩短约 90 毫秒，强化“轮不到”的咬字与句尾“你”的下行重音。单独更新王声可将下文安装选项改为 `--king-only`。已试听组合预览，古龙文件哈希未变。

取用户提供的第一段普通话录音 0.84–4.25 秒，保留内部停顿。降噪、轻压缩和降调后加入低中频厚度、三次早期反射及衰减混响。28 秒起播，第二句字幕改在 29.45 秒切换，32 秒收尾。用户提供原声并要求用于本项目，原件留在用户录音目录，不随包分发。运行 [BridgePerformance.py](../../Tools/Audio/BridgePerformance.py)，依次传入王声、古龙的录音路径与 `--install`，需 NumPy 和含 rubberband 的 FFmpeg。沿用 GUID 和原始 PCM 预算。已独立试听并核对时长与格式，场景混音、字幕实机观感及多人演出待确认。

## 上一版神经语音

使用 KingOrder.wav 和 KingWarning.wav 两段干声。第一句短促，第二句在片段内 1.15 秒处接入，保留远处的反射和尾响。沿用 28 秒入口及 4 秒长度。沿用原 GUID，48 kHz 单声道 16 位 PCM。台词由用户提供，使用 [Kokoro ONNX](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX) 的 model_quantized.onnx 与 zm_yunjian 预设离线生成，仓库标注 Apache-2.0。音素表取自 [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) 的 config.json，合成脚本读取时命名为 vocab.json。模型和推理工具不随包发布。

用 Python、NumPy 和 FFmpeg 运行 [BridgeDialogue.py](../../Tools/Audio/BridgeDialogue.py) 从保留的干声重混两句。已试听独立对白，游戏混音及字幕同步待实机确认。下方旧脚本仅供追溯，运行会覆盖新版。

## 初版记录

2026-12-20，Codex 制作。吊桥第六阶段，每端一次、单路非空间化对白。复用现有短音效导入设置，48 kHz 单声道 16 位 PCM，4 秒预载，原始采样 384,000 字节。无角色模型、视距、材质或碰撞预算。

- [游戏版 WAV](../../Assets/_Project/Audio/SFX/SFX_BridgeForestKing.wav) 的 GUID 为 `af34d103df36470888e4a625e55d149b`。28.00–28.83 秒「退下。」29.20–31.56 秒「这里还轮不到你。」混响衰减至 32.00 秒。
- [第一句干声](../../Tools/Audio/BridgeSources/ForestKing1.wav)与[第二句干声](../../Tools/Audio/BridgeSources/ForestKing2.wav)采用用户提供的中文台词，首句合成时以感叹号提示命令语气。使用本机 [eSpeak NG](https://github.com/espeak-ng/espeak-ng) 的普通话男声 cmn+m3 和 espeakng-loader 0.2.4 离线合成，未克隆真人声音。3D Valley 免费库未找到匹配台词，未使用收费服务或非商用模型。
- eSpeak NG 采用 GPL，见 [GPLv3 第 2 节关于输出的说明](https://choosealicense.com/licenses/gpl-3.0/)。此处仅随游戏提供项目台词的共振峰合成音频，未嵌入工具代码或分发语音库，未发现该输出的非商用限制。若改为随包分发引擎或数据，需另行核对许可及源码交付要求。
- AI 辅助编写[母版脚本](../../Tools/Audio/BridgeForestKing.py)。在项目根目录用 Python 3、NumPy 和 PATH 中的 FFmpeg 运行 `python Tools/Audio/BridgeForestKing.py`，可从干声重制降调、均衡、时长和空间反射。仅在需要覆盖两句干声时加 `--synthesize`，此时另需 espeakng-loader。保留原有 .meta。

按用户要求未试听、回读或运行 Unity 验证，验收人待定。需复听「还」等多音字、男声威严感、神光冲击波下的清晰度，检查字幕、晚加入、打断与实机性能。若发音或情绪不符，用授权录音替换干声并重制。
