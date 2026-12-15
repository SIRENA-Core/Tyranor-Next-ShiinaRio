# 拔作岛适配记录

[README 的支持范围](../README.md#支持的游戏) · [适配指南](porting-guide.md) · [宿主工程说明](../engine/openshiina/host-apk/README.md)

本文记录拔作岛 / NUKITASHI / 抜きゲーみたいな島に住んでる貧乳はどうすりゃいいですか？ 在宿主上的实测结果。测试于 2026-11-25 完成，对象是 v0.1.0 之后、v0.1.1 发布前的开发构建，使用上游 v0.8.7 的 C# 引擎。**v0.1.3 已更换为原生 C++ 引擎，尚无本游戏的复测记录。**

适配等级为**部分**，仅适用于上述构建和[已验证项目](#已验证项目)。

## 测试版本

| 项 | 值 |
| --- | --- |
| 原版 | Qruppo，Windows PC 日文版，标题画面显示 `VER.1.0.2` |
| 引擎 | `RIO.INI` 标注 ShiinaRio v2.50，画面 1600×900 |
| 方案 | `Nukige Mitai na Shima ni Sunderu`，入口 `NUKITASHI.exe` |
| 汉化 | 善雅鸽汉化组，简体中文，构建日期 20201017，标题《住在下体升级岛上的贫乳该如何是好？》 |
| 汉化 EXE | `NUKITASHI_CHS_20201017.EXE`，17,383,424 字节，SHA-256 前缀 `f2bc9ed`（原记录未保留完整值） |
| 环境 | MuMu 模拟器，Android 15，x86_64。未测试真机 |
| 启动方式 | 使用显式 Intent 直接启动，未经过 TYN 扫描 |

游戏根目录包含 `NUKITASHI.exe`、`RIO.INI` 和 10 个 `NUKITASHI_*.WAR`（D、E1、E2、G1、G2、M、S、T、U1、V）。`RIO.INI` 指定从 `NUKITASHI_S.WAR` 中的 `start.scn` 启动。视频位于 `a/`，原版存档位于 `savedata/`。

Steam 版的主程序同样名为 `NUKITASHI.exe`，但使用 Artemis 引擎，目录中是 `NUKITASHI.pfs`，没有 `.WAR` 封包。它不属于本宿主的适配范围。

## 汉化资源

汉化 EXE 使用 Enigma Virtual Box 打包，内含 137 个文件。宿主跳过 `RioShiinaPatch.dll`，将其余 136 个文件解包到 `translation/`：

| 类型 | 数量 | 示例 |
| --- | --- | --- |
| 剧本 TXT | 132 | `p/01_C_00.TXT` |
| S25 图片 | 3 | `d/ATTENTION.s25`、`d/TITLE.s25`、`d/TITLE2.s25` |
| 字体 | 1 | `ROUNDED-X-MGENPLUS-1M.ttf` |

该补丁把中文字符映射到 Shift-JIS 码位，再用自带字体的替换字形显示中文。剧本和字体须配套使用，只替换其中一项会显示错字。

## 已验证项目

| 项目 | 结果 |
| --- | --- |
| 首次解包 | `status=Extracted, files=136, elapsedMs=1368` |
| 再次启动 | `status=CacheHit, files=136, elapsedMs=90` |
| 标题和剧情 | 显示中文标题，可开始新游戏，序章连续阅读 20 余句 |
| 界面 | Menu 可隐藏和恢复界面，Log 可打开履历并返回 |
| 运行状态 | 约 60 fps，音频轨道处于活动状态 |
| 退出 | 使用 Exit 后 `:game` 进程结束 |
| 宿主边界 | 无桌面图标，权限引导正常，含 `..` 的路径被拒绝，设置和数据按游戏隔离 |

音频仅确认了播放轨道状态，未与原版比较音量、循环和同步。

## 未验证项目

- 游戏内存档、快速存读、退出后重启读档和原版 `savedata/` 导入
- v0.1.3 的原生引擎、旧存档迁移、刘海屏布局和 GPU 渲染
- 设置、选项分支、片头片尾视频、鉴赏和完整路线
- 剧情触发的专属界面和玩法
- 与 Windows 原版逐项比较文字动画、转场、立绘和交互热区
- TYN 扫描、入库、启动和返回的完整流程
- arm64 真机，以及手机和平板布局

## 已修复的问题

首次启动时出现以下异常：

```text
IllegalStateException: You need to use a Theme.AppCompat theme
```

`TyranorShiinaRioActivity` 继承 AppCompat Activity，清单却使用了其他主题。[提交 6f67ae2](https://github.com/SIRENA-Core/Tyranor-Next-ShiinaRio/commit/6f67ae2a8a3b4fb35a1af0cbdf458e016ba2abb5) 新增以 `Theme.AppCompat.NoActionBar` 为父主题的 `TyranorShiinaRioTheme`，并在 `check-host-manifest.py` 中加入对应检查。同一提交加入了 EVB 汉化解包。两项改动随 v0.1.1 发布。

## 上游结论

上游[兼容性列表](https://github.com/kagaminehaku/OpenShiina/blob/c7338524143a2bbfece590040d061dc5964f5d17/docs/compatibility.md)将本作日文版及续作标为可通关。该结论来自上游测试，未包含上述汉化补丁，也不计入本宿主的适配等级。

## 复测顺序

1. 使用当前 Release，按[指南第 4 节](porting-guide.md#4-构建宿主并在-tyn-中验收)从 TYN 扫描并启动。
2. 核对中文标题、序章文字和字体，再测试存档、退出和重启读档。
3. 依次检查设置、选项、视频和鉴赏。
4. 将结果填入[验收证据清单](porting-guide.md#6-验收证据清单)，更新本文和 README。
