# Plain Craft Launcher (PCL) Hopper235 个人修改版

**原作者为龙腾猫跃，协力开发者为 HerobrineXia。** 感谢原作者和所有上游贡献者。

[上游源码 Meloong-Git/PCL](https://github.com/Meloong-Git/PCL) · [PCL 官方下载](https://meloong.com/pcl) · [赞助原作者](https://meloong.com/afd/a/LTCat)

本项目由 [Hopper235](https://github.com/Hopper235/PCL) 基于 [PCL 2.99.2.0 公开源码](https://github.com/Meloong-Git/PCL/tree/7076393d4d9b1181e6f0fc17b53dd076d308192d) 独立修改、编译和发布。**这是非官方的个人修改版。** 原作者及上游团队未参与本分支的修改和发布，也未为本分支背书。新增功能、插件组合、发布包和相关问题由本分支维护，与原作者及上游团队无关。请勿向上游提交仅在本修改版中出现的问题。

## 下载和安装

1. 打开 [本分支的最新 Release](https://github.com/Hopper235/PCL/releases/latest)，在 Assets 中下载 `PCL-Hopper235-…-win.zip`。GitHub 自动生成的 Source code 和仓库根目录的 `最新正式版.zip` 都不包含本修改版的完整安装文件。
2. 准备 Windows x64 和 [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) 或更高版本。退出已运行的 PCL，把压缩包**完整解压到单独的可写目录**，运行 `Plain Craft Launcher 2.exe`。不要直接在压缩包里启动。
3. 在启动器中选择自己的 Minecraft 文件夹。修改已有实例前，先备份存档、配置和 `mods` 文件夹。更新本修改版时，请保留 `PCL\ModFavorites.json`。

> 此版本基于上游公开源码，未附带微软登录 Client ID 或 CurseForge API Key。Mod 搜索可直接选择 **Modrinth**。需要使用对应服务时，请自行申请并在启动前设置环境变量 `PCL_MS_CLIENT_ID` 和 `PCL_CURSEFORGE_API_KEY`。请勿将密钥提交到仓库。启动器没有附带 Minecraft 游戏文件、账号或购买授权，请购买并使用正版游戏。

## Mod 收藏

进入 **下载 → Mod**，点击条目最右侧的空心星标收藏，再点实心星标即可取消。左键点击条目其他位置仍然打开原来的版本列表，选择版本后按原流程保存。

- 点击 **我的收藏** 查看全部收藏，新收藏排在前面。输入名称、中文译名、项目短名或 ID，按 Enter 或点击「搜索」。也能按来源、游戏版本、加载器和类型筛选。
- 点击 **返回在线搜索** 恢复进入收藏前的筛选条件。收藏按平台与项目 ID 区分，同名的 Modrinth 和 CurseForge 项目可以分别保存。
- 收藏记录保存在启动器目录下的 `PCL\ModFavorites.json`。列表和筛选使用收藏时的项目信息，不依赖在线搜索。获取可下载版本和文件仍需联网。跨电脑迁移时，退出启动器后复制该文件即可。

## Mod 版本回退

1. 进入 **版本设置 → Mod 管理**，左键选中一个 Mod，点击底栏的 **回退**。多选时隐藏此按钮。尚未识别到在线项目时，请检查网络和平台设置，等待识别后再试。
2. 在与右键「详情」相同的版本列表中，核对页面提示的原文件名、Minecraft 版本和加载器，点击需要的历史版本。版本列表允许手动选择，请自行确认兼容性。
3. 启动器在原文件所在目录暂存下载，按平台提供的大小和哈希校验文件，检查压缩包后再替换原件。已禁用的 Mod 保持禁用。同名时直接替换，异名时先放入新文件再移除旧文件。下载失败、取消下载或目标与其他文件重名时保留原件。

**只有从「回退」进入才会替换原文件。** 普通右键详情、在线搜索、收藏和前置资源仍按常规方式下载。回退不会自动调整依赖或恢复存档，请先关闭游戏并备份。

## 原版游戏与拖入整合包

在 **下载 → 原版游戏** 选择 Minecraft 版本，按原界面选择可选组件、填写实例名并开始安装。在 **设置 → 其他 → 下载** 可分别调整「版本列表源」和「文件下载源」。启动器沿用 PCL 的源选择与回退策略，版本列表来自 [Mojang 官方源](https://launchermeta.mojang.com/mc/game/version_manifest.json) 或 [BMCLAPI 镜像源](https://bmclapi2.bangbang93.com/mc/game/version_manifest.json)。镜像同步可能有延迟。

安装本地整合包时，将未经解压的 `.zip` 或 `.mrpack` 文件拖入 PCL 窗口，按提示确认。支持 PCL 可识别的 CurseForge、HMCL、MultiMC、MCBBS 和 Modrinth 清单。缺失清单、仅包含启动器的压缩包以及真正的 RAR 压缩格式无法通过此方式安装。CurseForge 整合包可能需要自己的 API Key。

### 插件如何工作

| 组件 | 用途 |
| --- | --- |
| [Gu-ZT/PCL-Harmony 1.0.2](https://github.com/Gu-ZT/PCL-Harmony/releases/tag/v1.0.2) | 通过 EXE 同目录的配置启动插件加载器，扫描 `plugins` 目录。底层使用 [Harmony 2.4.2](https://github.com/pardeike/Harmony)。 |
| [VanillaDownload 2.1](VanillaDownload/Plugin.cs) | 将原版页面接回 PCL 的 `DlClientListLoader`，把拖入且已识别的整合包交给 PCL 内置安装器。保留原有版本列表、组件选择、确认界面、下载任务和文件校验。 |
| [本分支的 PCL 源码](https://github.com/Hopper235/PCL) | 实现收藏和回退，并保留编译时可能被移除的整合包处理分支。两项 Mod 功能可独立于插件使用。 |

解压后的关键文件应保持以下相对位置。

```text
Plain Craft Launcher 2.exe
Plain Craft Launcher 2.exe.config
0Harmony.dll
PclHarmony.dll
PclHarmony.Contract.dll
plugins/
└── VanillaDownload.dll
```

- **三个核心 DLL 必须和 EXE 放在一起。** 只有功能插件放进 `plugins`。仅安装加载器无法恢复原版下载。插件会在启动器进程内运行，请只使用可信来源的 DLL。
- 启动异常或仍提示下载关闭时，检查上述目录结构及 `PclHarmony.log`。正常加载时应看到 `VanillaDownload`、`PCL DlClientListLoader` 和 `native drag-and-drop modpack handlers ready`。
- 仅需停用下载插件时，退出 PCL，将 `VanillaDownload.dll` 移出 `plugins` 后重启。插件依赖特定版本的内部实现，请勿混用其他版本的 EXE、配置或加载器。

## 从源码构建

使用 Windows、Visual Studio 的 .NET 桌面开发工具、.NET Framework 4.8 目标包和支持 C# 13 的 .NET SDK。在 Developer PowerShell 中运行以下命令。

```powershell
git clone --recurse-submodules https://github.com/Hopper235/PCL.git
Set-Location PCL
dotnet restore PCLCS/PCLCS.csproj
msbuild "Plain Craft Launcher 2/Plain Craft Launcher 2.vbproj" -p:Configuration=Release
.\VanillaDownload\Package.ps1
```

[打包脚本](VanillaDownload/Package.ps1) 会下载固定版本的 PCL-Harmony，核对 SHA-256，编译插件并生成发布 ZIP。也可通过 `-HarmonyZip` 指定已下载的原始 `PCL-Harmony.zip`。单独构建的 EXE 不包含插件。

## 许可与致谢

本仓库保留上游的 [PCL 分发有限许可与存储库合理使用指南](LICENCE)。[MeloongCore](https://github.com/Meloong-Git/MeloongCore) 使用 Apache-2.0 许可。PCL-Harmony 与 Harmony 各自使用 MIT 许可，相关声明随发布包提供。Minecraft 及其商标归各自权利人所有。
