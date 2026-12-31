# ProjectMountain — 当前工程状态

> 项目文档 · SYNC-002 · 版本 V0.2 · 更新日期 2026-12-31
> 决策状态：记录实际工程状态与 A 的新技术选择；B 的设计确认及独立验收仍待反馈。

## 1. 已完成事项（开发者 A）

- Unity 基础工程初始化和 GitHub 上传。
- Codex 与 Unity 官方 CLI、MCP、Pipeline、Agent Plugin、Skills 实时联动验收，能读取场景、Hierarchy、GameObject、Console 和 Editor 状态。
- INFRA-001 工程规范六文件建立、Commit、Push、PR #1 创建。
- INFRA-002A 主动编译、Domain Reload、Play Mode 启动与停止。常规 recompile 返回 up_to_date，之后通过官方 CleanBuildCache 编译请求观察到 compiling=true，加载计数 1 增至 2，结束时 Console 为 0 Error / 0 Warning。Play Mode 期间帧计数增长，退出后恢复编辑状态，Git 工作区干净。
- INFRA-003A Git LFS 测试：独立分支，仅提交 1,048,576 字节静音 WAV 的 132 字节 Pointer；上传 1 个对象，独立临时仓库和空缓存下载后大小、SHA-256 完全一致。测试路径 Tests/LFS/roundtrip-silence.wav，SHA-256 3fee593c09bb667e4efc19ac02ea43c5770ede310e70c0eaa0bd4eecfe33d1d5。
- SYNC-001 七份项目文档及 AGENTS.md 同步规则已实际提交和推送至共享分支，提交为 313f6302ba3c2d0cdff1fd0922bab797237a603d，文档 PR 依赖 INFRA-001。

## 2. SYNC-002 实际 Git 核对（本次 Fetch 后、整理前）

| 分支 | 本地与 GitHub 远端 Commit |
| --- | --- |
| main | c3941b25787e32502dbff32dc61ee735d143268a |
| chore/development-workflow | e9fea512a3be5a65c952dafff1db5cafa650d317 |
| test/git-lfs-roundtrip | 0007240c093771db5d12131d77e6f283ff9e00ac |
| docs/project-design-sync | 313f6302ba3c2d0cdff1fd0922bab797237a603d |
| Ian（远端） | c3941b25787e32502dbff32dc61ee735d143268a |

- 本次 Fetch 发现远端 Ian 分支仍指向初始工程提交。共享文档分支在整理前与远端一致，未发现任何其他开发者在该分支新增提交，也未发现从 SYNC-001 之后影响本次文档的远端提交。此事实不能证明 B 已确认设计或完成验收。
- SYNC-001 提交尚未进入 main，也未查询到针对共享文档分支的 PR。因 PR #1 未合并，本次继续维护 docs/project-design-sync，保持 INFRA-001 依赖，暂缓创建文档 PR。SYNC-002 的最终提交及远端状态以 Git 实际历史、远端 refs 和执行报告为准。
- GitHub API 返回仓库可见性 Public。
- PR #1：[INFRA-001](https://github.com/Swordfinger/Project_Mountain/pull/1)，状态 Open，merged=false，mergeable=true，Review 记录为 0。等待 B 的实际审核和明确合并授权。
- SYNC-001 曾实时核实 Unity Editor 6000.7.1f1、Pipeline 1.2.0 可达，MCP 返回 ready、Play Mode 已停止、场景无修改，Console 0 Error / 0 Warning。SYNC-002 仅更新文档，未重复运行或测试 Unity。
- SYNC-001 核实 Unity CLI 1.4.0、Git LFS 3.6.1；Codex CLI 此前记录为 0.180.0，实际输出为 0.180.0-alpha.5.1，未自行统一或升级。其余版本与工程设置详见 [TDD.md](../Design/TDD.md)。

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

## 4. SYNC-002 技术决策与环境记录同步

- 开发者 A 已明确选择 TDD-001 至 TDD-006；本次新增 TDD-003 D + P3、TDD-004 D + M3 + I2、TDD-005 D + H4 + S3、TDD-006 D + P3 + S3。B 是否确认待实际反馈。技术细节见 [TDD.md](../Design/TDD.md) 和 [DECISION_LOG.md](DECISION_LOG.md)。
- TDD-003 的双投影摄像机原型、玩家控制、战斗、装备、属性、技能及新增 AI 生产要求均未建设或验收。具体 Camera 参数、默认投影及游戏数值尚未确认。
- 根据 INFRA-002A、INFRA-003A 的既有真实证据，已同步纠正 [DEVELOPMENT_SETUP.md](../DEVELOPMENT_SETUP.md) 中 A 的主动编译、Play Mode 与 1 MiB LFS 实际上传下载状态；B 的独立验收仍待报告。

## 5. 待办及风险

- B 的独立环境、GitHub/LFS 写入及下载校验和完整 PR 协作。
- PR #1 待审核及明确合并授权。
- Unity Pipeline 自动生成 Skill 的公开再分发许可仍未确认。测试 WAV 为自行生成的静音资源。
- TDD-003 最终投影及具体 Camera 参数待技术验证和双方决定；TDD-004 至 TDD-006 实现细节、数值及验收仍待完成；TDD-007 至 TDD-015 保持待决策。
- AI 生产工具、许可、成本及持续执行能力待评估。未来模型、订阅、模式能力不能从既有验收推定。
- 负责人已授权公开发布本次项目设计摘要。未获授权的剧情原稿、个人敏感信息、私人邀请链接、凭证和第三方内容不得提交。

下一步为双方审核 SYNC-002 文档并反馈已记录的技术选择，随后按新的明确授权继续 TDD-007。未获授权不启动新开发任务。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 整理 A 实际完成的 INFRA 验收、B 待验收项目、当前分支及 PR 依赖。 |
| V0.2 | 2026-12-31 | SYNC-002 实际 Fetch 确认共享分支、远端新增分支及 PR 依赖；新增 A 的技术选择与待验证状态，同步纠正环境验收记录。 |
