# 双人开发环境与验收

> 版本 V0.2 · 更新日期 2026-12-31 · SYNC-003

开发者 A 为 Kevin（Windows），开发者 B 为 Ian（macOS ARM64）。两人分别持有独立本地工程、经授权的 GitHub 权限和 Codex 环境。每人独立验收，记录实际版本、命令、结果和阻碍；未执行或未通过的项目保留待验收。

Windows 和 macOS 的安装路径、Shell 命令、权限配置及本地工具环境可以不同；项目 Unity 版本、依赖版本、Git LFS 规则及共享工程规范应保持兼容。

## 1. Git 与工程同步

- 安装 Git 及 Git LFS 3.6.1，使用 git --version 和 git lfs version 验证。
- 通过各自的 GitHub 授权方式登录，凭证仅保存在本机授权的凭证管理工具中。
- 首次获取工程时执行以下命令。已有独立工程时，按 Git 工作流安全同步。

~~~powershell
git lfs install
git clone https://github.com/Swordfinger/Project_Mountain.git
Set-Location Project_Mountain
git lfs pull
git status --short --branch
git lfs ls-files
~~~

macOS 可使用终端执行 Git 和 Git LFS 命令，首次 Clone 后通过 cd Project_Mountain 进入工程目录；安装或配置动作须取得相应授权。核对远端 main、LFS 文件和工作区。实际写权限须经授权 Push 验证，PR 协作另行验收；公开仓库可读取不代表有写权限。

## 2. Unity Editor

- 通过 Unity Hub 安装与本机平台兼容的 Unity Editor 6000.7.1f1 及任务所需的开发模块，打开自己的工程并等待导入。当前发布目标仍为 Windows PC / Steam。
- 核对 ProjectSettings/ProjectVersion.txt、Package Manager、Asset Serialization 与 Version Control 设置，确保符合[技术基线](TECH_STACK.md)。
- 差异须记录并协调处理，禁止自行升级或修改依赖及 ProjectSettings。

## 3. Codex 与 Unity 官方工具

安装并登录本地 Codex，打开自己的工程根目录，确认沙箱与审批机制启用。通过 Unity 官方发布渠道安装 Unity CLI 1.4.0。

~~~powershell
Get-Location
Get-Command unity
unity --version
~~~

macOS 版本与路径检查可使用：

~~~bash
pwd
command -v unity
unity --version
git --version
git lfs version
~~~

记录各自实际 Codex、CLI、Plugin、Skills 版本。工具路径不同不影响共享工程规范；未经授权不得更改安全或权限配置。

安装和配置须取得相应授权。通过 Unity 官方 Agent Plugin 来源安装 0.1.12-beta，记录实际版本及启用状态。先查看本地工具支持的安装和配置方式：

~~~powershell
unity setup codex --dry-run
unity skill install codex --help
unity mcp configure --help
~~~

经批准后，可按当前版本官方说明使用 unity setup codex 配置 Unity Agent Plugin 与 Skills，或使用 Codex 插件安装入口。若安装只成功部署 Skills，仍需验证 Plugin 本身。

在工程根目录通过官方工具安装或重新生成项目 Pipeline Skill：

~~~powershell
unity skill install codex --local --skill unity-pipeline
unity command editor skill_info
~~~

.agents/skills/unity-pipeline/ 是生成目录，公开再分发许可尚未确认，因此不提交。经授权可使用 unity skill install codex 安装个人 Skills。启动或重启 Codex 会话后，确认 unity:using-unity、unity-pipeline 等 Skills 可发现及读取。

已通过 Unity CLI 1.4.0 的实际 skill install --help 核实 codex 客户端、--local 项目级安装参数及 --skill <name> 参数。必要时先使用 --dry-run 预览，避免覆盖现有 Skill。

### MCP 配置

优先使用官方 Agent Plugin 提供的 MCP 集成，核对客户端工具列表。确需独立注册时先使用 unity mcp configure 的帮助及 dry-run 预览。该配置可能影响网络沙箱策略，必须先核查影响并取得明确授权。优先采用现有插件及必要的单次审批，禁止擅自关闭沙箱、降低安全设置或提交私有配置。

## 4. CLI 与 MCP 实时通信验收

在自己的工程目录运行下面命令，并核对返回的工程路径均指向本人本地工程。存在多个 Editor 时使用工程路径动态定位目标。

~~~powershell
unity pipeline editors --json
unity status
unity command editor status
unity command
unity command scene list_open
unity command scene get_hierarchy --include-components true
unity command console status
unity command editor skill_info
~~~

从实时 Hierarchy 选择一个已有 GameObject，通过 unity command gameobject find 查询其名称、Instance ID 和 Hierarchy Path。

通过 Codex 的实际 MCP 工具再执行 Editor Status 和场景或 Hierarchy 查询（例如 editor.status、scene.get_hierarchy，以实际工具名为准），记录结果并与 CLI 核对。

通过标准：

- Pipeline Server 可达，Editor 为 ready，未处于 Safe Mode。
- CLI、MCP 均返回正确工程的实时场景及状态，Hierarchy 和 GameObject 可读取。
- Console 返回 Error、Warning 和编译状态，Error 为 0，Warning 记录并判断影响。
- Agent Plugin 已启用，相关 Skills 可发现及读取。

禁止用磁盘 YAML 推断实时状态。PATH 或沙箱阻碍应记录并通过必要的单次审批恢复。

开发者 A 的 Windows 默认沙箱曾限制本地 PowerShell 命令执行、Unity CLI 的 PATH 解析及本地 Editor 通信。当前已通过 Unity MCP 和必要的单次权限审批完成实际操作。继续使用现有沙箱和审批机制，不改变安全配置。

## 5. 编译与 Play Mode 验收

在独立分支和安全工作区中，确认目标 Editor、无待保存场景且已取得相关授权后执行：

~~~powershell
unity command script recompile --wait
unity command console status
unity command editor status
unity command editor.playmode start
unity command editor status
unity command console status
unity command editor.playmode stop
unity command editor status
unity command console status
~~~

要求编译成功、可以进入和退出 Play Mode、Console 无 Error，最终处于停止状态。记录 Warning 和异常。有相关测试时执行并记录结果。受阻或未经授权时保留为待验收。

## 6. 独立分支与 Pull Request 验收

A、B 分别创建自己的验收分支，使用双方确认的公开无敏感信息的测试变更。按 [Git 工作流](GIT_WORKFLOW.md) 验证 Diff，经各阶段授权后执行 Commit、Push、建立 PR，并由另一位开发者审阅，验证读写与协作流程。合并需要人工明确授权。

## 7. 独立验收记录

每个单元格在本人实际完成后才能更新通过状态。证据应去除个人路径、凭证、端口和 PID 等机器专属信息。

| 验收项 | Kevin（Windows） | Ian（macOS ARM64） |
| --- | --- | --- |
| Git、Git LFS 安装与本地配置 | 已通过 | LFS 上传成功；具体版本及本地配置待完整报告 |
| GitHub 读取及写入权限 | 已通过；写权限经首次 Push 验证 | 已报告完成；远端测试分支可核实写入 |
| Git LFS 文件实际上传及下载 | INFRA-003A 及 STEP B06.10.7 的 1 MiB 样例通过；更大规模待验证 | 上传已通过；Windows → Mac 实际下载待验收 |
| Unity Editor 版本与基础工程同步 | 已通过 | Unity 环境已报告完成；具体版本及同步核对待报告 |
| Codex 本地环境 | 实时联动已通过 | 已报告完成；具体版本待报告 |
| Unity CLI、Agent Plugin | 实时联动已通过 | 待详细报告 |
| Unity Skills 安装及发现 | 实时联动已通过 | 待详细报告 |
| MCP 配置、Pipeline 通信 | 实时联动已通过 | MCP 已报告完成；Pipeline 详细结果待报告 |
| CLI、MCP 实时查询 | 实时联动已通过 | 待详细报告 |
| Hierarchy、GameObject、Console | 实时联动已通过 | 待详细报告 |
| 主动编译、Domain Reload 及 Play Mode | 已通过 INFRA-002A | 待完整验收证据 |
| 独立分支、Pull Request | 本人分支写入及 PR 创建已通过；完整双人流程待验收 | 远端测试分支及 Push 已核实；PR 创建与审核待验收 |

Kevin 已完成 Git 与 Git LFS 本地配置、GitHub 读写、Unity 版本及基础工程同步，并通过 CLI、MCP、Pipeline、Plugin、Skills 和实时 Editor 查询验收。

- INFRA-002A 实际观察到脚本编译、Domain Reload、Play Mode 启动及停止；程序集加载计数从 1 增为 2，运行中帧计数增加，测试结束 Console 0 Error / 0 Warning，工作区干净。
- INFRA-003A 在独立测试分支实际上传 1 MiB 静音 WAV，经独立临时仓库和空 LFS 缓存下载，文件大小与 SHA-256 完全一致。
- STEP B06.10.7 下载 Ian 的 Mac 上传资源：test/ian-lfs-roundtrip，Commit e5d4ec4b6873739752e75873897458fb957dad6e；Kevin 两次使用独立临时仓库及空白缓存，从远端获取 Tests/LFS/ian-roundtrip-silence.wav，实际均为 1048576 bytes，SHA-256 均为 1dfa1743763a592b27a3be188a589704dc7ed121fff17676bb9916894d8d469c。PASS，正式工程、HEAD、工作区和分支引用未被修改。首次临时环境变量恢复断言异常，在全新仓库中复验后恢复成功。
- STEP B06.10.7 实际环境为 Windows 11 Pro 64-bit、PowerShell 7.7.0、Git 2.50.0.windows.1、Git LFS 3.6.1。该 PowerShell 版本仅代表该次测试的实际环境，不代表此前所有 PowerShell 5.1 环境均已替换。

已收到 Ian 关于 Mac 端 Unity、Codex、MCP、GitHub 和 Git LFS 上传测试完成的报告。SYNC-003 已核实 Ian 测试分支、提交及 Pointer；具体版本、主动编译、Play Mode、Windows → Mac 反向下载及 PR 审核必须依据 Ian 最新完整报告或其他实际证据确认。

### Windows → Mac 反向下载（待验收）

Ian 可在独立临时仓库使用空白 LFS 缓存验证 Kevin 的已上传样例。以下为 macOS 终端示例，正式工程保持原状：

~~~bash
test_root=$(mktemp -d)
cache="$test_root/lfs-cache"
mkdir "$cache"
GIT_LFS_SKIP_SMUDGE=1 git -c "lfs.storage=$cache" clone --depth 1 --single-branch --branch test/git-lfs-roundtrip https://github.com/Swordfinger/Project_Mountain.git "$test_root/repo"
cd "$test_root/repo"
git rev-parse HEAD
git show HEAD:Tests/LFS/roundtrip-silence.wav
find "$cache" -type f
git -c "lfs.storage=$cache" lfs fetch --include=Tests/LFS/roundtrip-silence.wav --exclude= origin test/git-lfs-roundtrip
git -c "lfs.storage=$cache" lfs checkout Tests/LFS/roundtrip-silence.wav
wc -c < Tests/LFS/roundtrip-silence.wav
shasum -a 256 Tests/LFS/roundtrip-silence.wav
~~~

预期 Commit 0007240c093771db5d12131d77e6f283ff9e00ac，文件大小 1048576 bytes，SHA-256 3fee593c09bb667e4efc19ac02ea43c5770ede310e70c0eaa0bd4eecfe33d1d5。克隆后缓存应仍为空，下载前文件应为 LFS Pointer。Smudge 变量仅对 Clone 命令生效。任一步失败应停止相关操作、保存证据并报告。

实际结果见 [项目状态](Management/PROJECT_STATUS.md)。1 MiB 测试不代表大规模资源压力测试完成，双人独立验收及完整 PR 协作仍待完成。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| INFRA-001（原未编号） | 2026-12-31 | 建立开发环境与双人独立验收规范。 |
| V0.1 | 2026-12-31 | SYNC-002 依据 INFRA-002A 和 INFRA-003A 的实际证据纠正 A 的验收状态；B 仍待独立验收。 |
| V0.2 | 2026-12-31 | SYNC-003 纠正 Kevin Windows / Ian macOS ARM64 环境描述，记录已取得的 Ian 报告、STEP B06.10.7 实际证据与待验证反向下载。 |
