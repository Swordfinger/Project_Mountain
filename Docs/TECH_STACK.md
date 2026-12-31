# 技术基线

> 版本 V0.1（首次显式版本编号）· 更新日期 2026-12-31 · SYNC-003

## 产品与平台

| 项目 | 已确定基线 |
| --- | --- |
| 名称 | 创界山 / ProjectMountain |
| 类型 | HD-2D 探索剧情动作 RPG |
| 渲染方式 | 二维角色与三维环境结合 |
| 战斗方式 | 实时动作战斗 |
| 角色成长 | 固定主角，无固定职业，通过装备形成不同流派 |
| 发布平台 | Windows PC / Steam |
| 联机范围 | 单机优先，联机暂不开发 |

未确定的玩法、世界观与实现架构由开发者共同确认。

## 版本基线

| 组件 | 版本或设置 |
| --- | --- |
| Unity Editor | 6000.7.1f1 |
| Universal 3D / URP | 17.7.0 |
| Input System | 6.7.0 |
| Unity Pipeline | 1.2.0 |
| Unity CLI | 1.4.0 |
| Unity Agent Plugin | 0.1.12-beta |
| Git LFS | 3.6.1 |
| Asset Serialization | Force Text |
| Version Control | Visible Meta Files |
| GitHub | [Swordfinger/Project_Mountain](https://github.com/Swordfinger/Project_Mountain)（Public） |

Editor 版本以 ProjectSettings/ProjectVersion.txt 为核对依据，Package 版本以 Packages/manifest.json 和 Packages/packages-lock.json 为依据。工具版本以各开发者本机实际输出为准。

## 双平台开发环境

| 项目 | Kevin（A） | Ian（B） |
| --- | --- | --- |
| 本地平台 | Windows 11 Pro 64-bit（STEP B06.10.7 实测） | macOS ARM64（已提供平台信息） |
| Shell | PowerShell 7.7.0（STEP B06.10.7 实测） | Mac 终端，具体 Shell 版本待报告 |
| Git | 2.50.0.windows.1 | 具体版本待报告 |
| Git LFS | 3.6.1 | 上传通过，具体版本待报告 |
| Unity Editor / CLI | 6000.7.1f1 / 1.4.0（Kevin 实测） | 已报告 Unity 环境完成；具体版本待报告 |
| Codex CLI | 0.180.0-alpha.5.1（Kevin 实测） | Codex 已报告完成；具体版本待报告 |

PowerShell 7.7.0 是 STEP B06.10.7 的实际版本，不代表此前所有 PowerShell 5.1 环境均已替换。SYNC-003 重新核对 Kevin 本机 PowerShell、Git、LFS、Unity CLI、Codex CLI 及工程 Unity/Package 版本，均与既有记录一致，未自行升级。

两个开发环境的安装路径、Shell、权限配置及本地工具版本可以不同；Unity Editor、项目依赖版本、Git LFS 规则及共享工程规范需保持兼容。当前发布目标仍为 Windows PC / Steam。

Mac → Windows 的 1 MiB LFS 样例已通过 STEP B06.10.7；Windows → Mac 的下载待 Ian 实际验收，更大规模资源压力测试尚未完成。具体工程状态见 [PROJECT_STATUS.md](Management/PROJECT_STATUS.md)。

## 工具职责

- Codex 按仓库规范执行授权任务。
- Unity CLI 用于发现与操作本地 Editor。
- Unity MCP 提供 Codex 与本地 Editor 的工具接口。
- Unity Agent Plugin 提供 Unity 集成入口与 Skills 发现能力。
- Unity Pipeline 提供运行中 Editor 的实时通信、状态、编译及测试功能。
- Skills 提供与工具和工作流对应的操作指引。
- Git、Git LFS 负责源代码、Unity 资源及大文件版本管理。

## 变更原则

Unity 版本、渲染管线、Input System、第三方依赖及锁定版本的变更须经明确批准。批准后另立任务，由两名开发者验证兼容性、编译及相关测试，并更新本基线与验收记录。

## 文档变更记录

| 版本 | 更新日期 | 内容 |
| --- | --- | --- |
| INFRA-001（原未编号） | 2026-12-31 | 建立工程技术基线。 |
| V0.1 | 2026-12-31 | SYNC-003 记录 Kevin Windows 与 Ian macOS ARM64 的工具情况、共享版本兼容性及跨平台传输待验证事项；未更改基线版本。 |
