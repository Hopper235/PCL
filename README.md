# Plain Craft Launcher (PCL) Hopper235 个人修改版

PCL 原作者为 **龙腾猫跃**，协力开发者为 **HerobrineXia**。感谢原作者和上游贡献者。

[上游源码 Meloong-Git/PCL](https://github.com/Meloong-Git/PCL) · [PCL 官方下载](https://meloong.com/pcl) · [赞助原作者](https://meloong.com/afd/a/LTCat) · [本分支源码 Hopper235/PCL](https://github.com/Hopper235/PCL)

**这是 Hopper235 基于 PCL 独立制作的非官方个人修改版。** 本分支的代码改动、扩展、打包与发布均由个人维护，与 PCL 原作者及上游团队无关，未经其背书。

**[下载 r3.1 Windows 版](https://github.com/Hopper235/PCL/releases/tag/v2.100.0.0-hopper.3.1)** · [最新发布](https://github.com/Hopper235/PCL/releases/latest) · [Mod 收藏](#mod-收藏) · [液态玻璃外观](#液态玻璃外观) · [原版游戏与整合包](#原版游戏与整合包) · [Mod 版本回退](#mod-版本回退)

r3.1 使用[上游 PCL 2.100.0.0 正式版](https://github.com/Meloong-Git/PCL/tree/f03458974fde92a7615c0628c0e14e183c099b5d)的原始 EXE。个人扩展只提供 **Mod 收藏**和**液态玻璃外观**。原版游戏下载、整合包安装和 Mod 版本切换全部交给 PCL 官方实现。旧版的下载插件和 Mod 管理底栏「回退」按钮已移除。

## 安装与升级

1. 在 Release 页的 Assets 中下载 `PCL-Hopper235-2.100.0.0-r3.1-win.zip`。GitHub 自动生成的 Source code 仅含源码，仓库根目录的 `最新正式版.zip` 仅含上游正式版。
2. 在 Windows x64 上安装 [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) 或更新版本。退出 PCL，将压缩包**完整解压到新的可写目录**。本次更新更换了 PCL 主程序，请勿只替换 DLL，也不要复制旧 EXE、旧配置或 `plugins\VanillaDownload.dll`。
3. 要迁移 r3 的收藏，请将旧目录的 `PCL\ModFavorites.json` 复制到新目录相同位置。如果新目录已有收藏，先备份该文件，直接覆盖会替换现有收藏。首次使用无需创建文件。
4. 运行 `Plain Craft Launcher 2.exe`，选择原来的 Minecraft 文件夹即可继续使用已有实例。

微软登录、CurseForge、百宝箱、个性化设置与赞助解锁沿用官方正式版。运行发布包无需自己填写微软 Client ID 或 CurseForge API Key。发布包不含账号、个人设置、游戏文件或购买授权。

## Mod 收藏

在 **下载 → Mod** 点击条目最右侧的空心星标收藏，点击实心星标取消。搜索框旁的「我的收藏」按收藏时间从新到旧列出项目。点击条目正文仍进入 PCL 的版本详情页，星标旁的按钮仍由 PCL 负责下载、安装或更改版本。

- 输入名称、中文译名、项目短名或 ID 可自动搜索，按 Enter 立即搜索。可组合使用 MC 版本、加载器、标签和来源筛选，同一组可多选。
- 点击「返回在线搜索」恢复之前的关键词和筛选条件。若在收藏页更换了安装目标，则沿用新目标对应的 MC 版本和加载器。
- 收藏按平台和项目 ID 区分，保存在启动器目录下的 `PCL\ModFavorites.json`。本地搜索使用收藏时保存的信息。查看最新版本和下载文件需要联网。

## 液态玻璃外观

保留 PCL 的主题色、原有按钮位置和 Mod 自带图标。顶栏下方的面板会随窗口背后的颜色实时变化，上缘以直角贴合顶栏，底部保留圆角。列表与设置页采用更实的底色，便于阅读。**主题颜色和赞助解锁条件仍由原版 PCL 管理。**

建议在 Windows 11 的「设置 → 个性化 → 颜色」开启「透明效果」。已有自定义背景图会叠在玻璃上，可在 PCL 的个性化设置中调低图片不透明度。系统不支持模糊、关闭透明效果或启用高对比度时，窗口保留 PCL 的底色。

视觉参考 [rdev/liquid-glass-react](https://github.com/rdev/liquid-glass-react)。[窗口背景](HopperExtensions/Mods/WindowBackdrop.vb)使用 Windows 桌面合成器的实时模糊，[控件外观](HopperExtensions/Mods/GlassTheme.vb)使用 WPF 渐变和高光。扩展不添加背景贴图，也不截取或保存桌面画面。

## 原版游戏与整合包

请先在启动页选择「正版」，登录已购买 Minecraft 的账号。能否下载游戏、安装整合包由 PCL 按官方规则判断。若出现「需要登录正版账号后才能下载游戏」的提示，请按提示登录后重新进入下载页。

- 在 **下载 → 原版游戏** 选择 Minecraft 版本，按需选择 Forge、NeoForge、Fabric 等组件，确认实例名后点击「开始安装」。PCL 负责版本列表、下载源选择、文件校验和安装。
- 本地整合包可将未解压的 `.zip` 或 `.mrpack` 拖入 PCL 窗口，由原版识别并提示安装。无需安装额外的下载插件。

## Mod 版本回退

1. 退出游戏，备份存档、配置和 `mods`。进入 **下载 → Mod**，在「安装到」选择目标实例。也可通过 **版本设置 → Mod 管理 → 下载新 Mod** 进入，PCL 会带入当前实例和搜索词。
2. 找到目标 Mod，等待识别完成。点击右侧的 **「已安装」**，在「更改版本」中选择兼容的旧版本，核对前置依赖后确认。文件下载、校验和替换由官方安装器处理。
3. 若显示「已禁用」，需先启用该 Mod。若显示「更新」，在版本与加载器唯一时 PCL 可能直接安装最新版。要手选旧版，可先清除「MC 版本」筛选，再点「更新」并核对目标版本。实例禁止更新 Mod 时需先在版本设置中解除限制。

点击条目正文打开的详情页用于手动下载，**从详情页保存文件不会自动移除已安装版本**。更换 Mod 版本也不会恢复存档，请自行确认兼容性。

## 扩展与排查

[Gu-ZT/PCL-Harmony 1.0.2](https://github.com/Gu-ZT/PCL-Harmony/releases/tag/v1.0.2) 和 [Harmony](https://github.com/pardeike/Harmony) 提供运行时加载支持。[HopperExtensions](HopperExtensions/Entry.cs) 检查主程序版本并加载 HopperMods 中的[收藏界面](HopperExtensions/Mods/ModAddon.vb)、[收藏存储](HopperExtensions/Mods/ModFavorites.vb)和玻璃外观。扩展只适配 2.100.0.0，更换 EXE 后可能停用。

请将以下文件放在同一目录。可选的 `plugins` 目录只用于可信的第三方插件。

```text
Plain Craft Launcher 2.exe
Plain Craft Launcher 2.exe.config
0Harmony.dll
PclHarmony.dll
PclHarmony.Contract.dll
HopperExtensions.dll
HopperMods.dll
```

如果看不到星标或玻璃外观，请检查文件是否齐全，并在启动后的 `PclHarmony.log` 中查找 `Mod favorites ready` 和 `WPF theme ready`。第三方插件数为 0 属正常情况。排查问题时，可退出 PCL 后临时将 `Plain Craft Launcher 2.exe.config` 改名为 `Plain Craft Launcher 2.exe.config.bak`，再运行原版。恢复文件名即可重新启用扩展。

## 构建发布包

使用 Windows x64、.NET Framework 4.8 和支持 C# 13 的 .NET SDK。在 PowerShell 中执行以下命令。

```powershell
git clone --recurse-submodules https://github.com/Hopper235/PCL.git
Set-Location PCL
.\HopperExtensions\Package.ps1
```

[打包脚本](HopperExtensions/Package.ps1) 使用仓库里的上游原始 ZIP，缺失时从固定的上游提交获取，并下载指定版本的 PCL-Harmony。可用 `-OfficialZip` 和 `-HarmonyZip` 指定本地文件。脚本核对压缩包和主程序的 SHA-256，编译两个扩展 DLL，按清单生成 ZIP。上游 EXE 的 SHA-256 为 `790caa30a27912c3d09191c1739d93b9b97267685d77386c04f4393ea31befb4`。

直接编译上游公开的 `Plain Craft Launcher 2.vbproj` 会得到源码构建版，正式版中的部分服务配置和百宝箱功能未随源码提供。要复现此个人版，请使用上述打包脚本。脚本保留原始正式版 EXE，不读取或导出其中的凭据。

## 许可与致谢

本仓库保留上游的 [PCL 分发有限许可与存储库合理使用指南](LICENCE)。[MeloongCore](https://github.com/Meloong-Git/MeloongCore) 使用 Apache-2.0 许可。PCL-Harmony 与 Harmony 各自使用 MIT 许可，相关声明随发布包提供。Minecraft 及其商标归各自权利人所有。
