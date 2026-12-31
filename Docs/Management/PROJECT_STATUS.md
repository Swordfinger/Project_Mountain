# ProjectMountain — 当前工程状态

> 项目文档 · SYNC-003 · 版本 V0.3 · 更新日期 2026-12-31
> 决策状态：记录 Kevin 的技术选择、Ian 的实际报告与独立工程验收证据；Ian 设计确认待反馈。

## 1. 已完成事项（开发者 A：Kevin，Windows）

- Unity 基础工程初始化和 GitHub 上传。
- Codex 与 Unity 官方 CLI、MCP、Pipeline、Agent Plugin、Skills 实时联动验收，能读取场景、Hierarchy、GameObject、Console 和 Editor 状态。
- INFRA-001 工程规范六文件建立、Commit、Push、PR #1 创建。
- INFRA-002A 主动编译、Domain Reload、Play Mode 启动与停止。常规 recompile 返回 up_to_date，之后通过官方 CleanBuildCache 编译请求观察到 compiling=true，加载计数 1 增至 2，结束时 Console 为 0 Error / 0 Warning。Play Mode 期间帧计数增长，退出后恢复编辑状态，Git 工作区干净。
- INFRA-003A Git LFS 测试：独立分支，仅提交 1,048,576 字节静音 WAV 的 132 字节 Pointer；上传 1 个对象，独立临时仓库和空缓存下载后大小、SHA-256 完全一致。测试路径 Tests/LFS/roundtrip-silence.wav，SHA-256 3fee593c09bb667e4efc19ac02ea43c5770ede310e70c0eaa0bd4eecfe33d1d5。
- SYNC-001 七份项目文档及 AGENTS.md 同步规则已实际提交和推送至共享分支，提交为 313f6302ba3c2d0cdff1fd0922bab797237a603d，文档 PR 依赖 INFRA-001。
- SYNC-002 技术设计文档已提交并推送至共享分支，提交为 494ef5bd8880e51933794bdba612b7ce06860171。
- STEP B06.10.7 已通过 Mac → GitHub → Windows 的实际 LFS 下载，两次独立临时仓库均验证 Commit、文件大小与 SHA-256 一致，详细记录见下文。

## 2. SYNC-003 实际 Git 核对（本次 Fetch 后、整理前）

| 分支 | GitHub 远端 Commit |
| --- | --- |
| main | c3941b25787e32502dbff32dc61ee735d143268a |
| chore/development-workflow | e9fea512a3be5a65c952dafff1db5cafa650d317 |
| test/git-lfs-roundtrip | 0007240c093771db5d12131d77e6f283ff9e00ac |
| docs/project-design-sync | 494ef5bd8880e51933794bdba612b7ce06860171 |
| Ian（远端） | c3941b25787e32502dbff32dc61ee735d143268a |
| test/ian-lfs-roundtrip | e5d4ec4b6873739752e75873897458fb957dad6e |

- 本次实际 Fetch 新取得 Ian 的 test/ian-lfs-roundtrip 测试分支，其新增提交仅包含 Tests/LFS/ian-roundtrip-silence.wav 的 LFS Pointer。远端 Ian 分支仍指向初始工程提交；所查远端分支未见已提交的 Ian 验收文档或地图原型，不能据此推定其本地没有工作成果。
- 共享文档分支在整理前干净且与远端一致，未发现 Ian 在该分支新增提交。SYNC-002 提交尚未进入 main，未查到共享文档分支 PR；GitHub 查询仅发现 INFRA-001 PR #1。因 PR #1 未合并，本次继续维护共享文档分支并暂缓创建文档 PR。SYNC-003 最终提交以 Git 实际历史与执行报告为准。
- GitHub API 返回仓库可见性 Public。
- PR #1：[INFRA-001](https://github.com/Swordfinger/Project_Mountain/pull/1)，状态 Open，merged=false，mergeable=true，Review 记录为 0。等待 B 的实际审核和明确合并授权。
- SYNC-001 曾实时核实 Unity Editor 6000.7.1f1、Pipeline 1.2.0 可达、MCP 为 ready，Play Mode 已停止、场景无修改、Console 0 Error / 0 Warning。SYNC-003 只读取版本和项目文件，未重复运行或测试 Unity。
- SYNC-003 核对 Kevin 的 Unity Editor 6000.7.1f1、URP 17.7.0、Input System 6.7.0、Pipeline 1.2.0、Unity CLI 1.4.0、Codex CLI 0.180.0-alpha.5.1、Git 2.50.0.windows.1、Git LFS 3.6.1 与既有记录一致。Ian 的具体工具版本待本人完整报告。详见 [技术基线](../TECH_STACK.md)。

## 3. 双人独立验收表

| 项目 | Kevin（A，Windows） | Ian（B，macOS ARM64） |
| --- | --- | --- |
| Git、Git LFS 安装与配置 | 已通过 | LFS 上传成功有远端证据，具体版本与配置报告待补 |
| GitHub 读取及写入 | 已通过 | GitHub 已报告完成；写入由远端测试提交核实 |
| Unity 版本、工程基础同步 | 已通过 | Unity 环境已报告完成，具体版本及同步核对待完整报告 |
| Codex、Unity CLI、Agent Plugin、Skills | 实时联动已通过 | Codex 已报告完成，其他工具及版本待详细报告 |
| MCP、Pipeline、实时 Editor、Hierarchy 与 Console | 已通过 | MCP 已报告完成，Pipeline、Hierarchy 与 Console 详细结果待报告 |
| 主动编译、Domain Reload、Play Mode | 已通过 | 未取得完整验收证据 |
| Git LFS 实际上传及下载 | 1 MiB 样例及 Ian 文件下载均通过 | 1 MiB 样例上传成功，Windows → Mac 下载待证据 |
| 独立分支、Commit、Push、PR 创建 | 本人分支、Commit、Push、PR 创建已通过 | 远端测试分支、Commit、Push 已核实，PR 创建待证据 |
| PR 审阅及合并协作 | 待完成 | 待完成 |
| 游戏功能开发、美术及工具链生产验收 | 尚未通过专项验收 | 未见远端地图原型或验收文档；本地进展待报告 |

Ian 的已报告项目来自 SYNC-003 收到的 Mac 端 Unity、Codex、MCP、GitHub 及 LFS 上传完成报告；只有远端分支、提交、Pointer 和 Kevin 的独立下载已在本次核实或具有可追溯的实际测试结果。不得由该报告推定具体工具版本、其他测试或设计确认。

## 4. 跨平台 LFS 验收记录（STEP B06.10.7）

| 方向 | 状态 | 证据 |
| --- | --- | --- |
| Ian Mac → GitHub → Kevin Windows | PASS | Ian 远端测试提交、Kevin 两次独立远端下载及哈希验证一致 |
| Kevin Windows → GitHub → Ian Mac | 待验收 | Kevin 的上传已通过 INFRA-003A；Ian 的实际下载结果尚未取得 |

Mac → Windows 实际样例：

- 分支：test/ian-lfs-roundtrip。
- Commit：e5d4ec4b6873739752e75873897458fb957dad6e。
- 文件：Tests/LFS/ian-roundtrip-silence.wav。
- 实际大小：1048576 bytes；SHA-256：1dfa1743763a592b27a3be188a589704dc7ed121fff17676bb9916894d8d469c。
- SYNC-003 实际 Fetch 确认指定提交存在，Git 中保存 132 字节的 LFS Pointer，OID 与大小与上述记录一致。
- Kevin 在 STEP B06.10.7 使用两个独立临时仓库与各自空白 LFS 缓存完成远端下载，两次下载大小及 SHA-256 完全一致。首次临时 Smudge 环境变量恢复断言异常，使用全新仓库复验后恢复成功。正式 Unity 工程、HEAD、工作区及分支引用均未改变。
- STEP B06.10.7 的 Windows 环境为 Windows 11 Pro 64-bit、PowerShell 7.7.0、Git 2.50.0.windows.1、Git LFS 3.6.1。本次 SYNC-003 重新核对 PowerShell、Git 及 LFS 版本一致；不代表此前所有 PowerShell 5.1 环境均已替换。

现有 1 MiB 上传及下载通过不代表大规模资源压力测试完成。

## 5. SYNC-003 技术决策与环境记录同步

- Kevin 已明确选择 TDD-001 至 TDD-010；本次新增 TDD-007 D + G4 + R3、TDD-008 D + P3 + N3 + L3、TDD-009 D + T3 + E4 + F4、TDD-010 D + C4 + Q3。Ian 确认待实际反馈。技术细节见 [TDD.md](../Design/TDD.md) 与 [DECISION_LOG.md](DECISION_LOG.md)。
- 摄像机、玩家控制、战斗、装备、地图场景加载、NPC AI、时间与事件、剧情任务等正式系统及生产工具链专项验收均尚未完成。本次仅同步文档。
- [环境验收](../DEVELOPMENT_SETUP.md) 已纠正双平台描述并更新 Ian 报告及跨平台 LFS 证据；Kevin Windows 与 Ian macOS ARM64 保持一致的工程版本及共享规范，机器路径与 Shell 可以不同。

## 6. 待办及风险

- Ian 的具体工具版本、主动编译、Domain Reload、Play Mode、Windows → Mac 反向下载、其他详细环境验收与完整 PR 协作结果待报告。
- PR #1 待审核及明确合并授权。
- Unity Pipeline 自动生成 Skill 的公开再分发许可仍未确认。测试 WAV 为自行生成的静音资源。
- TDD-003 最终投影及 Camera 参数待技术验证和双方决定；TDD-004 至 TDD-010 实现细节、数值及验收待完成；TDD-011 至 TDD-015 保持待决策。
- AI 生产工具、许可、成本及持续执行能力待评估。未来模型、订阅、模式能力不能从既有验收推定。
- 负责人已授权公开发布本次项目设计摘要。未获授权的剧情原稿、个人敏感信息、私人邀请链接、凭证和第三方内容不得提交。

下一步为双方审核 SYNC-003 文档并反馈已记录的技术选择，随后按新的明确授权继续 TDD-011。未获授权不启动新开发任务。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| V0.1 | 2026-12-31 | 整理 A 实际完成的 INFRA 验收、B 待验收项目、当前分支及 PR 依赖。 |
| V0.2 | 2026-12-31 | SYNC-002 实际 Fetch 确认共享分支、远端新增分支及 PR 依赖；新增 A 的技术选择与待验证状态，同步纠正环境验收记录。 |
| V0.3 | 2026-12-31 | SYNC-003 核实 Ian LFS 远端提交及 PR 状态，记录跨平台验证及 Ian 报告，更新 Kevin 的 TDD-007 至 TDD-010 选择。 |
