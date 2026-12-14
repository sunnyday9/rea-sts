# REA Spire

独立编写、离线运行的 Windows 卡组构筑游戏，提供五名角色、三幕随机路线、
回合制战斗、奖励、商店、营地升级，以及卡牌、敌人、遗物和药水图鉴。
可在设置中随时切换简体中文与英文。

[下载 Windows 版本](https://github.com/sunnyday9/rea-sts/releases/latest)
· [English](README.md) · [操作说明](docs/release/PLAYER_GUIDE.md)

## 开始游玩

下载 `ReaSpire-v0.1.0-windows-x64.zip`，完整解压到可写文件夹，进入解压出的
游戏文件夹，双击 `Play.cmd`。请保留旁边的 `game/` 目录。
无需安装 Steam 或单独安装 .NET；运行时已随包提供。

开始远征时可选择五名角色。点击卡牌后选择目标；右键卡牌可查看完整说明。
`1`–`9` 选牌，`E` 结束回合，`D` 查看卡组，`L` 打开图鉴，`Esc` 取消目标选择
或暂停，`F11` 切换全屏。营地升级支持升级前后预览。
存档与设置位于 `game/userdata/`，更新前请备份。下载包不包含个人存档。

## 本次发布的范围

v0.1.0 是首个可玩发布版本。游戏逻辑、界面和程序绘制的美术均为独立实现。
构建和运行不依赖原版游戏、Steam 游戏目录、Godot、REA 或回收的程序集，
也不包含原版美术。REA 和保留的分析材料用于此前的研究；规格中的研究路径和
哈希不是构建依赖。本项目与原作开发者没有关联。

图鉴包含 484 个卡牌条目、51 件遗物和 18 种药水。新增四名角色的卡牌目录参考
研究时的 v0.111.0 快照。多人专用卡牌仅作图鉴参考，不进入单人游玩；不支持多人。
路线、敌人和美术包含自主设计内容，不宣称与原版完全一致。

发布检查包括 73 项引擎回归、28 项界面/存档检查、176 个双语渲染样例和独立包
运行检查。962 个源自研究的行为场景中，596 个已完整断言，366 个仍为部分验证，
已覆盖的断言均无失败；这不代表缺少 366 张卡牌。复杂组合仍可能存在差异。
根据项目所有者的决定，完整角色通关测试和平衡性测试不作为本次可玩版本的
发布门槛。详见[待完善项目](docs/fidelity-remediation.md)。

## 从源码构建

在 Windows x64 上安装 PowerShell 7 和 `global.json` 指定的 .NET SDK：

```powershell
./scripts/build.ps1 -DotnetPath dotnet
./Play.cmd
./scripts/ci.ps1 -DotnetPath dotnet
./scripts/package-candidate.ps1 -DotnetPath dotnet
```

分支推送和拉取请求自动运行 CI。版本标签会先完成检查，再发布 ZIP、操作说明、
SHA-256 校验文件和验证报告；检查失败不会发布。参见
[构建说明](docs/release/BUILDING.md)和[发布流程](docs/release/RELEASE_PROCESS.md)。
独立实现采用仓库中的 [MIT 许可证](LICENSE)；下载包附带微软运行时的许可声明。
