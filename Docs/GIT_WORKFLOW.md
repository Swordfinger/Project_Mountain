# Git 协作工作流

> 版本 V0.1（首次显式版本编号）· 更新日期 2026-12-31 · SYNC-003

Kevin（Windows）与 Ian（macOS ARM64）使用不同本地工程、独立任务分支及同一 GitHub Public 仓库。main 为共同集成基线，通过人工审核的 Pull Request 合并。双方路径、Shell 及权限配置可以不同，工程版本、Git LFS 规则及共享规范须保持兼容。

## 1. 开始任务

阅读 AGENTS.md、相关任务及设计文档，与另一位开发者协调模块和资源所有权。

~~~powershell
git status --short --branch
git branch -vv
git fetch origin
git ls-remote --heads origin
~~~

发现未提交改动、冲突、未完成 merge/rebase 或远端基线变化时，保留现有修改并协调。禁止擅自 reset、clean、stash 或强制覆盖他人工作。

确认工作区安全且任务允许同步后，从已确认的最新 main 创建独立分支：

~~~powershell
git switch main
git pull --ff-only origin main
git switch -c feat/task-name
~~~

分支可使用 feat/<任务>、fix/<任务>、chore/<任务> 或 docs/<任务>，每个分支聚焦一个任务。

共享设计文档同步任务应核对现有文档分支、依赖 PR 和远端新增工作。在 docs/project-design-sync 尚未合并且确认无冲突时，可按明确授权继续维护该分支；依赖 PR 未合并时暂缓创建针对 main 的文档 PR。不要覆盖或干扰另一位开发者的独立验收、灰盒地图和其他任务分支。

## 2. Unity 资源协作

- 版本管理包含 Assets、对应 Meta、ProjectSettings、Packages 及必要工程文档。
- 生成目录及本地自动生成的 Skill 遵循 .gitignore。
- 二进制大文件遵循 .gitattributes 的 Git LFS 规则。
- 跨平台 LFS 验收必须通过独立临时仓库、独立空白缓存、Pointer 及实际远端下载，并核对 Commit、大小和 SHA-256。仅在测试克隆中临时跳过 Smudge；结束后恢复相关进程环境。Windows 用 Get-FileHash -Algorithm SHA256，macOS 可用 shasum -a 256。
- Kevin 与 Ian 分别记录实际上传和独立下载结果。Mac → Windows 及 Windows → Mac 分开验收，保留测试分支供对方验证。1 MiB 样例不代表大规模资源传输已通过压力测试。
- 移动或重命名 Unity 资源时保留 Meta 和 GUID。检查新增、移动及删除的资源是否与 Meta 配对。
- 避免并行编辑同一 Scene、Prefab 或关键 ProjectSettings。确有需要时先划分各自范围并协调合并。
- 未公开策划、世界观、个人资料、凭证和机器专属配置保留在经授权的私有环境。

## 3. 验证与审阅

~~~powershell
git status --short
git diff --stat
git diff --check
git diff
git lfs status
~~~

同时逐个审阅未跟踪的新文件，普通 git diff 不包含它们。涉及代码的变更按影响范围进行编译、测试及必要的 Play Mode 验证并记录结果。

## 4. Commit、Push 与 PR

Agent 必须先获得各阶段明确授权。每次提交只包含本次授权的变更。

1. Commit 阶段选择性暂存文件，审阅 staged diff，使用清晰提交消息。
2. Push 阶段推送自己的任务分支，禁止强制推送。
3. Pull Request 以 main 为目标，说明任务范围、变更、验证结果、风险及未验证事项，由另一位开发者审阅。
4. 确认审核意见解决、PR 检查满足要求且获得明确合并授权后才可合并。

以下示例仅在相应阶段获授权后执行，其中 authorized-paths 替换为明确授权的实际文件列表。

~~~powershell
git add -- authorized-paths
git diff --cached
git commit -m "feat: describe task"
git push -u origin HEAD
~~~

两名开发者分别验证本人分支的写入权限及互相审阅的 PR 流程。

## 5. 合并后的同步

获授权的 PR 合并后，两人分别检查本机状态并在安全时同步 main。如果任务分支落后、出现冲突或需要改写历史，先协调。禁止强行推送或擅自覆盖他人修改。

## 6. 任务交付报告

交付报告包含当前分支、实际变更文件、验证结果、Diff 摘要、风险、未完成事项及等待授权的 Git 操作。仓库保护设置由开发者共同确定及维护。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| INFRA-001（原未编号） | 2026-12-31 | 建立 Git 分支、资源协作及授权审核流程。 |
| V0.1 | 2026-12-31 | SYNC-003 补充双平台环境、实际 Fetch、共享文档分支依赖和双向 LFS 独立验证要求；保护其他开发者的独立成果。 |
