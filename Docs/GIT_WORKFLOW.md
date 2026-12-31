# Git 协作工作流

两名开发者使用不同本地工程、独立任务分支及同一 GitHub Public 仓库。main 为共同集成基线，通过人工审核的 Pull Request 合并。

## 1. 开始任务

阅读 AGENTS.md、相关任务及设计文档，与另一位开发者协调模块和资源所有权。

~~~powershell
git status --short --branch
git branch -vv
git ls-remote --heads origin main
~~~

发现未提交改动、冲突、未完成 merge/rebase 或远端基线变化时，保留现有修改并协调。禁止擅自 reset、clean、stash 或强制覆盖他人工作。

确认工作区安全且任务允许同步后，从已确认的最新 main 创建独立分支：

~~~powershell
git switch main
git pull --ff-only origin main
git switch -c feat/task-name
~~~

分支可使用 feat/<任务>、fix/<任务>、chore/<任务> 或 docs/<任务>，每个分支聚焦一个任务。

## 2. Unity 资源协作

- 版本管理包含 Assets、对应 Meta、ProjectSettings、Packages 及必要工程文档。
- 生成目录及本地自动生成的 Skill 遵循 .gitignore。
- 二进制大文件遵循 .gitattributes 的 Git LFS 规则。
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
