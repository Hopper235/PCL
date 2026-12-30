# Plain Craft Launcher (PCL) Hopper235 个人修改版

PCL 原作者为 **龙腾猫跃**，协力开发者为 HerobrineXia。感谢原作者和所有上游贡献者。

[上游源码 Meloong-Git/PCL](https://github.com/Meloong-Git/PCL) · [PCL 官方下载](https://meloong.com/pcl) · [赞助原作者](https://meloong.com/afd/a/LTCat) · [本分支源码 Hopper235/PCL](https://github.com/Hopper235/PCL)

**这是 Hopper235 独立制作的非官方个人修改版。** 新增功能、插件组合、打包和发布均与原作者及上游团队无关，未经其背书。仅在本修改版中遇到的问题请反馈到[本分支 Issues](https://github.com/Hopper235/PCL/issues)。

**[下载最新 Windows 版](https://github.com/Hopper235/PCL/releases/latest)** · [液态玻璃外观](#液态玻璃外观) · [原版游戏与整合包](#原版游戏与整合包) · [Mod 收藏](#mod-收藏) · [Mod 版本回退](#mod-版本回退)

## 安装与升级

r3 使用[上游 2.99.2.0 正式版](https://github.com/Meloong-Git/PCL/tree/7076393d4d9b1181e6f0fc17b53dd076d308192d)原样提供的 EXE，运行时加载玻璃外观、下载、收藏和回退扩展。微软登录、CurseForge 请求和「更多 → 百宝箱」继续使用正式版实现。使用发布包无需自行申请或填写微软 Client ID 和 CurseForge API Key。

1. 在 [Release](https://github.com/Hopper235/PCL/releases/latest) 的 Assets 下下载 `PCL-Hopper235-2.99.2.0-r3-win.zip`。GitHub 自动生成的 Source code 是源码，仓库根目录的 `最新正式版.zip` 是上游原版，两者均不包含可直接运行的附加功能。
2. 在 Windows x64 上安装 [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) 或更高版本。退出 PCL，把 ZIP **完整解压到新的可写目录**，运行其中的 `Plain Craft Launcher 2.exe`。不要在压缩包内启动。
3. 在 PCL 中选择原来的 Minecraft 文件夹。游戏实例不必重装。使用原版游戏前请购买正版并登录有相应授权的账号，发布包不含游戏文件、账号或购买授权。

**已安装早期 r3** 的用户请重新下载同名压缩包。完全退出 PCL 后，只需用新版 `HopperMods.dll` 替换 EXE 同目录下的同名文件，即可使用随窗口背景变色的玻璃外观。

**从 r2 升级**时，完全退出 PCL，将 r3 压缩包中的 `HopperExtensions.dll` 和 `HopperMods.dll` 一起替换到旧版 EXE 所在目录即可。保留原有的 `PCL`、`plugins` 和游戏目录。若想恢复原外观，退出后换回 r2 的这两个 DLL。

**从 r1 升级或换目录安装**时，退出启动器后可将旧目录的 `PCL\ModFavorites.json` 复制到新目录相同位置。不要复制旧 EXE、配置和 `plugins\VanillaDownload.dll`，自 r2 起已内置下载扩展。首次使用时不需要手动创建收藏文件。

## 液态玻璃外观

r3 保留 PCL 顶栏和按钮的主题色、位置与操作方式。顶栏下方的玻璃面板会实时模糊窗口背后的桌面或其他窗口，移动 PCL 就能看到颜色变化。面板上缘以直角贴合顶栏，底部保留圆角。下载、管理和设置等页面的底色更厚，便于阅读列表和说明。**个性化设置、赞助解锁条件和已有解锁状态仍由原版 PCL 管理**。

建议在 Windows 11 的「设置 → 个性化 → 颜色」开启「透明效果」。如果 PCL 已有自定义背景图，图片会按原来的不透明度叠在玻璃上，可在 PCL 个性化设置中调低图片不透明度。关闭系统透明效果、启用高对比度、使用远程桌面或系统不支持模糊时，外观扩展会保留 PCL 原有底色。不同 Windows 版本的边角与模糊效果可能略有不同。

下载页和管理页均由 PCL 加载 Mod 项目自己的图标。项目尚未识别、未提供图标或加载失败时，仍使用原有占位图。

视觉参考 [rdev/liquid-glass-react](https://github.com/rdev/liquid-glass-react)。[窗口背景](VanillaDownload/Mods/WindowBackdrop.vb) 由 Windows 桌面合成器实时模糊，[控件外观](VanillaDownload/Mods/GlassTheme.vb) 使用 WPF 矢量渐变、亮边和跟随鼠标的高光。无需 React 或新贴图，扩展不截取或保存桌面画面。

## 原版游戏与整合包

在 **下载 → 原版游戏** 选择 Minecraft 版本，可按需选择 Forge、NeoForge、Fabric 等组件。确认实例名后点击「开始安装」。版本信息、客户端、支持库及资源由 PCL 原生任务下载和校验。

在 **设置 → 其他 → 下载** 可以分别设置「版本列表源」和「文件下载源」。版本列表沿用 PCL 的源选择和回退策略，来源包括 [Mojang 官方源](https://launchermeta.mojang.com/mc/game/version_manifest.json) 与 [BMCLAPI 镜像](https://bmclapi2.bangbang93.com/mc/game/version_manifest.json)。镜像同步有时会延迟。找不到新版本时可切换版本列表源并刷新。

**安装本地整合包**时，将未解压的 `.zip` 或 `.mrpack` 直接拖到 PCL 窗口，按提示确认。扩展只处理 PCL 已识别的 CurseForge、HMCL、MultiMC、MCBBS 和 Modrinth 清单。缺失清单、仅包含启动器或真正采用 RAR 格式的压缩包不适用。此扩展只接入本地拖放，在线整合包页面及「安装已有整合包」按钮沿用正式版行为。

## Mod 收藏

进入 **下载 → Mod**，点击条目右侧的空心星标收藏，再点实心星标取消。点击「我的收藏」可查看全部收藏，新收藏排在前面。**左键点击条目其他位置**仍打开原来的版本列表，选择版本后按常规方式下载。

- 在收藏页输入名称、中文译名、项目短名或 ID，按 Enter 或点击「搜索」。也能按来源、游戏版本、加载器和类型筛选。点击「返回在线搜索」恢复之前的搜索条件。
- 收藏按平台和项目 ID 区分。Modrinth 和 CurseForge 上的同名项目可分别收藏。
- 收藏保存在启动器目录下的 `PCL\ModFavorites.json`。列表和筛选使用收藏时保存的信息，获取最新版本及下载文件仍需联网。

## Mod 版本回退

1. 关闭游戏，备份存档、配置和 `mods`。在 **版本设置 → Mod 管理** 中左键选中一个 Mod，点击底栏的「回退」。多选时按钮隐藏。尚未识别出在线项目时，请等待联网识别完成。
2. 将打开与右键「详情」相同的版本选择页。核对「回退模式」提示中的原文件名、Minecraft 版本和加载器。**点击目标版本即开始下载并自动替换**。请自行确认依赖和存档兼容性。
3. 新文件下载到原文件所在目录的临时路径，按平台提供的大小和哈希校验，并检查压缩包。校验通过后才替换原件。不同名时先放入新文件再移除旧文件，已禁用的 Mod 保持禁用。取消下载、下载失败或目标与其他文件重名时保留原件。

仅从「回退」进入时会替换原件。普通右键详情、在线搜索、收藏和前置资源仍按原流程下载。回退不会同步调整依赖或恢复存档。

## 扩展和故障排查

| 组件 | 作用 |
| --- | --- |
| [Gu-ZT/PCL-Harmony 1.0.2](https://github.com/Gu-ZT/PCL-Harmony/releases/tag/v1.0.2) | 通过 EXE 同目录的配置加载 [Harmony](https://github.com/pardeike/Harmony) 和 PCL 依赖，继续支持 `plugins` 目录中的第三方插件。 |
| [HopperExtensions](VanillaDownload/Entry.cs) 和 [VanillaDownload 2.1](VanillaDownload/Plugin.cs) | 把原版页面接回 PCL 的 `DlClientListLoader`，将拖入且已识别的整合包交给内置安装器。沿用正式版的组件选择、安装提示、下载任务与校验。 |
| [HopperMods](VanillaDownload/Mods/ModAddon.vb) | 在正式版的 Mod 列表、管理栏和版本页附加控件和事件，与本分支源码共用[收藏存储](<Plain Craft Launcher 2/Modules/Resource/ModFavorites.vb>)及[回退逻辑](<Plain Craft Launcher 2/Modules/Resource/ModRollback.vb>)。 |

以下文件必须放在同一目录。自 r2 起通过应用程序依赖加载内置扩展，避免 r1 中带有 Windows 下载标记的插件被 `Assembly.LoadFrom` 拒绝。没有全局放宽远程程序集加载限制。

```text
Plain Craft Launcher 2.exe
Plain Craft Launcher 2.exe.config
0Harmony.dll
PclHarmony.dll
PclHarmony.Contract.dll
HopperExtensions.dll
HopperMods.dll
plugins/                       可选的第三方插件目录
```

- 首次启动后查看同目录下的 `PclHarmony.log`。成功加载时可见 `PCL DlClientListLoader`、`native drag-and-drop modpack handlers ready`、`Favorites and rollback ready` 和 `WPF theme ready`。仅使用内置扩展时，第三方插件数为 0 属正常现象。
- 仍提示关闭下载、没有星标或没有回退按钮时，请核对 EXE 版本和同目录文件。扩展适配 **2.99.2.0**，更换 EXE 或由上游自动更新后可能停用。请使用配套发布包，避免混用版本。
- 插件在启动器进程内运行，只应使用可信来源的 DLL。要排查插件问题，可退出 PCL 后临时将 `Plain Craft Launcher 2.exe.config` 改名为 `Plain Craft Launcher 2.exe.config.bak`，启动官方原版。恢复原文件名即可重新启用扩展。

## 构建发布包

使用 Windows x64、.NET Framework 4.8 和支持 C# 13 的 .NET SDK（已在 SDK 10 下验证）。在 PowerShell 中执行以下命令。

```powershell
git clone --recurse-submodules https://github.com/Hopper235/PCL.git
Set-Location PCL
.\VanillaDownload\Package.ps1
```

[打包脚本](VanillaDownload/Package.ps1) 使用仓库中的上游原始 ZIP，缺失时从固定上游提交获取，并下载固定版本的 PCL-Harmony。可通过 `-OfficialZip` 和 `-HarmonyZip` 指定已有的原始文件。脚本校验两个压缩包及 EXE 的 SHA-256，编译附加模块，再按文件清单生成 ZIP。官方 EXE 的 SHA-256 为 `8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985`。

直接编译公开的 `Plain Craft Launcher 2.vbproj` 可研究本分支源码改动。上游公开源码的 [ModSecret.vb](<Plain Craft Launcher 2/Modules/ModSecret.vb>) 只从环境变量读取微软和 CurseForge 配置，[百宝箱](<Plain Craft Launcher 2/Pages/PageOther/PageOtherTest.xaml>) 也是占位页。r1 使用了这个构建方式。为保留正式版功能，自 r2 起发布脚本直接使用原始正式版 EXE，不提取、复制或另行配置其内部凭据。

## 许可与致谢

本仓库保留上游的 [PCL 分发有限许可与存储库合理使用指南](LICENCE)。[MeloongCore](https://github.com/Meloong-Git/MeloongCore) 使用 Apache-2.0 许可。PCL-Harmony 与 Harmony 各自使用 MIT 许可，相关声明随发布包提供。Minecraft 及其商标归各自权利人所有。
