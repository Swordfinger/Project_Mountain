# ProjectMountain — 当前工程状态

> 项目文档 · SYNC-001 · 版本 V0.1 · 更新日期 2026-12-31
> 决策状态：见各节。此版本按项目负责人最终授权发布至 Public 仓库；双方仍需审核确认。

## 1. 已完成事项（开发者 A）

- Unity 基础工程初始化和 GitHub 上传。
- Codex 与 Unity 官方 CLI、MCP、Pipeline、Agent Plugin、Skills 实时联动验收，能读取场景、Hierarchy、GameObject、Console 和 Editor 状态。
- INFRA-001 工程规范六文件建立、Commit、Push、PR #1 创建。
- INFRA-002A 主动编译、Domain Reload、Play Mode 启动与停止。常规 recompile 返回 up_to_date，之后通过官方 CleanBuildCache 编译请求观察到 compiling=true，加载计数 1 增至 2，结束时 Console 为 0 Error / 0 Warning。Play Mode 期间帧计数增长，退出后恢复编辑状态，Git 工作区干净。
- INFRA-003A Git LFS 测试：独立分支，仅提交 1,048,576 字节静音 WAV 的 132 字节 Pointer；上传 1 个对象，独立临时仓库和空缓存下载后大小、SHA-256 完全一致。测试路径 Tests/LFS/roundtrip-silence.wav，SHA-256 3fee593c09bb667e4efc19ac02ea43c5770ede310e70c0eaa0bd4eecfe33d1d5。

## 2. SYNC-001 实时核对（整理前及本次分支建立时）

| 分支 | 本地与 GitHub 远端 Commit |
| --- | --- |
| main | c3941b25787e32502dbff32dc61ee735d143268a |
| chore/development-workflow | e9fea512a3be5a65c952dafff1db5cafa650d317 |
| test/git-lfs-roundtrip | 0007240c093771db5d12131d77e6f283ff9e00ac |

- 本次从已确认 INFRA-001 提交创建 docs/project-design-sync 分支，工作区在整理前干净。测试分支保留在原提交。文档分支在整理时尚未推送，负责人已授权随后提交、推送；由于 PR #1 未合并，文档 PR 暂缓。最终 Commit 与远端分支状态以 Git 实际历史、远端 refs 和本次执行报告为准。
- GitHub API 返回仓库可见性 Public。
- PR #1：[INFRA-001](https://github.com/Swordfinger/Project_Mountain/pull/1)，状态 Open，merged=false，mergeable=true，Review 记录为 0。等待 B 的实际审核和明确合并授权。
- Unity Editor 6000.7.1f1，Pipeline 1.2.0 可达。MCP 实时状态 ready，compiling=false，domainReloadInProgress=false，playMode=stopped，sceneDirty=false。Console 0 Error / 0 Warning。
- Unity CLI 1.4.0、Git LFS 3.6.1；Codex CLI 此前记录为 0.180.0，本次实际输出为 0.180.0-alpha.5.1，未自行统一或升级。其余版本与工程设置详见 [TDD.md](../Design/TDD.md)。

## 3. 双人独立验收表

| 项目 | 开发者 A | 开发者 B |
| --- | --- | --- |
| Git、Git LFS 安装与配置 | 已通过 | 未取得报告 |
| GitHub 读取及写入 | 已通过 | 未取得报告 |
| Unity 版本、工程基础同步 | 已通过 | 未取得报告 |
| Codex、Unity CLI、Agent Plugin、Skills | 实时联动已通过 | 未取得报告 |
| MCP、Pipeline、实时 Editor、Hierarchy 与 Console | 已通过 | 未取得报告 |
| 主动编译、Domain Reload、Play Mode | 已通过 | 未取得报告 |
| Git LFS 实际上传及下载 | 1 MiB 样例已通过 | 未取得报告 |
| 独立分支、Commit、Push、PR 创建 | A 已通过本人操作 | 未取得报告 |
| PR 审阅及合并协作 | 待完成 | 待完成 |
| 游戏功能开发、美术及工具链生产验收 | 尚未通过专项验收 | 未取得报告 |

没有真实证据表明 B 已完成验收；不能以 A 的记录代替 B。

## 4. 与公开环境文档的关系

公开 Docs/DEVELOPMENT_SETUP.md 仍记录 INFRA-001 时 A 的主动编译、Play Mode、LFS 实际传输待验收。本进度快照补充了后续 INFRA-002A、003A 的成功记录。本次仅新增项目设计、生产与管理文档，并补充 AGENTS.md 的强制文档读取规则。公开环境验收页未被改写，后续应以本进度记录及实际证据同步更新。

## 5. 待办及风险

- B 的独立环境、GitHub/LFS 写入及下载校验和完整 PR 协作。
- PR #1 待审核及明确合并授权。
- Unity Pipeline 自动生成 Skill 的公开再分发许可仍未确认。测试 WAV 为自行生成的静音资源。
- TDD-003 尚未决定，TDD-004 至 TDD-015 未完成，技术架构决策暂停。
- AI 生产工具、许可、成本及持续执行能力待评估。未来模型、订阅、模式能力不能从既有验收推定。
- 负责人已授权公开发布本次项目设计摘要。未获授权的剧情原稿、个人敏感信息、私人邀请链接、凭证和第三方内容不得提交。

下一步为双方确认 SYNC-001 文档与 TDD-003 决策。未获授权不启动新开发任务。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 整理 A 实际完成的 INFRA 验收、B 待验收项目、当前分支及 PR 依赖。 |
