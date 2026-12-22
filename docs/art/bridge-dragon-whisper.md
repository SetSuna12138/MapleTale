# 吊桥古龙低语样件

## 当前版本

加强版将主声音高倍率从 0.78 调至 0.695，喉音倍率降至 0.47。混入原声高频辅音和项目已有的 SFX_BridgeDragonGrowl 低频，随台词包络起伏，响度目标为 −16 LUFS。仅更新古龙时将下文的安装选项改为 `--dragon-only`。已试听组合预览并确认森域之王文件哈希不变。

取用户提供的第二段普通话录音 0.94–2.92 秒，保留拖尾。降噪后叠加同一段表演的低频喉音与语音频谱塑形的气声，保留近场质感。32.4 秒起播，约 34.25 秒说完，34.8 秒前淡出。用户提供原声并要求用于本项目，原件留在用户录音目录，不随包分发。运行 [BridgePerformance.py](../../Tools/Audio/BridgePerformance.py)，依次传入王声、古龙的录音路径与 `--install`，需 NumPy 和含 rubberband 的 FFmpeg。沿用 GUID 和原始 PCM 预算。已独立试听并核对时长与格式，场景混音、字幕实机观感及多人演出待确认。

## 上一版神经语音

选用 DragonLow.wav，DragonAside.wav 为备选。主声降调，逐步增加跟随音节频谱的气声，取消原来的周期颤音。沿用 32.4 秒入口及 2.4 秒长度。沿用原 GUID，48 kHz 单声道 16 位 PCM。台词由用户提供，使用 [Kokoro ONNX](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX) 的 model_quantized.onnx 与 zm_yunjian 预设离线生成，仓库标注 Apache-2.0。音素表取自 [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) 的 config.json，合成脚本读取时命名为 vocab.json。模型和推理工具不随包发布。

用 Python、NumPy 和 FFmpeg 运行 [BridgeDialogue.py](../../Tools/Audio/BridgeDialogue.py) 从保留的干声重混两句。已试听独立对白，游戏混音及字幕同步待实机确认。下方旧脚本仅供追溯，运行会覆盖新版。

## 初版记录

2026-12-21，Codex 制作，吊桥第七阶段。每端单路主观对白，每次演出播放一次。沿用森域之王短音频设置，48 kHz 单声道 16 位 PCM 预载，2.4 秒原始采样合计 230,400 字节。视距、网格、材质、碰撞和 LOD 不适用。

- [游戏版 WAV](../../Assets/_Project/Audio/SFX/SFX_BridgeDragonWhisper.wav) 的 GUID 为 `f896589c11f444ecb8dc4a329e40d8e2`。32.40 秒起以短促吸气表现省略号，32.63–34.25 秒说「找到你了。」，尾响在 34.80 秒前淡出。
- [干声](../../Tools/Audio/BridgeSources/DragonWhisper.wav) 使用用户提供的台词和本机 eSpeak NG 普通话男声 cmn+m2，经 espeakng-loader 0.2.4 离线合成。未使用真人声纹、外部录音或付费服务。沿用[森域之王的工具与许可记录](bridge-forest-king.md)，仅游戏版音频随包，工具和语音库不入包。
- AI 辅助编写[母版脚本](../../Tools/Audio/BridgeDragonWhisper.py)。保留主声辅音，另叠加更低的喉音、按音节控制的气声和衰减反射。使用 Python 3、NumPy 和 PATH 中的 FFmpeg，运行 `python Tools/Audio/BridgeDragonWhisper.py` 从干声重制。需要重新合成并覆盖干声时安装上述加载器并加 `--synthesize`，重制保留原有 .meta。

按要求未试听、回读或运行 Unity 验证。待确认普通话发音、低语与王声的辨识度、退场音效下的清晰度、字幕同步、晚加入和实机性能。发音或表演不符时用获授权录音替换干声。验收人待定，样件尚未通过正式验收。
