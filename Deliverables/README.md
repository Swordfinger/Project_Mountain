# 创界山 · 村庄与演武场原型

本分支保存 Ian 的独立 Unity 原型。运行工程使用 Unity 6000.7.1f1 和 URP 17.7.0。使用 Git LFS 获取音频和两个 ZIP。若文件只有一百多字节，请在仓库根目录执行 `git lfs pull`，然后在本目录用 `shasum -a 256 -c SHA256.txt` 核对文件。

## 试玩

解压 **Mountain-Summit-macOS.zip**，在 Apple Silicon Mac 上打开 Mountain Summit.app。此测试包使用本地临时签名，未进行 Apple 公证。也可以直接在 Unity 中打开 `Assets/MapPrototype/Arsenal/Scenes/CombatTestArena.unity` 并进入 Play Mode。

用 WASD 移动，Shift 奔跑，空格闪避，左键攻击，E 互动。按 R 打开装备轮盘，装备法杖后用鼠标瞄准并按 G 释放奥术贯流。按 Esc 可切换村庄和演武场，切换会重置当前场景的临时进度。

## 验收与构建

解压 **Mountain-QA.zip** 后用浏览器打开 **QA/Review.html**，保留同目录的图片、视频和测试数据。最终回归请看 Acceptance.log，编辑器状态请看 Delivered.log。Release.log 含早期洞穴检查结果。跳过的样本未计入通过数。

验收记录来自原型工程。发布副本移除了个人路径和 Unity 云关联信息，macOS 包重新做了本地签名并验证启动和退出。校验文件对应发布副本。制作 macOS 版本时依次选择演武场和 `Assets/MapPrototype/Wayfarer/Village_Wayfarer.unity`，项目默认 Build Settings 仍指向样例场景。
