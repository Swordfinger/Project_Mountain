# 技术基线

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
