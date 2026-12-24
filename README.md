# Tyranor Next · ShiinaRio

[Tyranor Next](https://github.com/SIRENA-Core/Tyranor-Next)（TYN）的 **ShiinaRio（椎名里緒）引擎外置宿主**：独立的 Android APK，由 TYN 通过 Intent 显式启动，运行基于 ShiinaRio 引擎的视觉小说。

引擎核心来自开源项目 [kagaminehaku/OpenShiina](https://github.com/kagaminehaku/OpenShiina)（GPL-3.0-or-later）。构建输入 = 锁定的上游提交 + 补丁队列（[`engine/openshiina/patches/`](engine/openshiina/patches/README.md)，当前为空）+ 宿主工程（[`engine/openshiina/host-apk/`](engine/openshiina/host-apk/README.md)）。

| 项 | 说明 |
| --- | --- |
| 下载 | [`Tyranor-Next-ShiinaRio.apk`](https://github.com/SIRENA-Core/Tyranor-Next-ShiinaRio/releases/latest/download/Tyranor-Next-ShiinaRio.apk)（固定地址），历史版本见 [Releases](https://github.com/SIRENA-Core/Tyranor-Next-ShiinaRio/releases) |
| 系统要求 | Android 11（API 30）及以上，`arm64-v8a` 或 `x86_64` |
| 上游版本 | 以 [`source-lock.json`](engine/openshiina/source-lock.json) 的 `upstream.commit` 为准，`upstream.tag` 为该提交最近的标签 |
| 变更记录 | 各版本说明见 [Releases](https://github.com/SIRENA-Core/Tyranor-Next-ShiinaRio/releases)，仓库初始化记录见 [`CHANGELOG.md`](CHANGELOG.md) |

玩家可只看[安装与启动](#安装与启动)到[常见问题](#常见问题)。协作者与开发者请先读[仓库规范](AGENTS.md)和[游戏适配与排查指南](docs/porting-guide.md)。

## 安装与启动

1. 下载并安装宿主 APK。宿主**没有桌面图标**，安装后必须从 TYN 启动。已装旧版时直接覆盖安装，**不要先卸载**，原因见[从旧版升级](#从旧版升级)。
2. 将合法取得的完整 Windows PC 版游戏放到共享存储，保持原有目录结构。
3. 在 TYN 中添加游戏目录并扫描，点击识别出的 ShiinaRio 游戏启动。
4. 首次启动时，按提示授予「所有文件访问权限」，返回后继续启动。

### 游戏目录要求

TYN 要求以下两项**同时位于游戏根目录**，文件名不区分大小写：

- `RIO.INI`
- 至少一个有效的 `.war` 封包（文件头为 WARC 1.0–1.7）

以拔作岛为例：

```text
NUKITASHI/
├── NUKITASHI.exe
├── NUKITASHI_CHS_20201017.EXE   # 可选，单文件汉化补丁
├── RIO.INI
├── NUKITASHI_S.WAR              # 及其余 NUKITASHI_*.WAR
├── a/                           # 视频
├── translation/                 # 可选，汉化覆盖文件，由宿主解包生成或自行放入
└── savedata/                    # 原版 PC 存档目录，没有时由宿主创建
    └── ShiinaRio/               # 宿主生成的设置、日志和存档
```

`.exe` 仅用于确定游戏方案和读取汉化资源，宿主不会运行 Windows 程序。

### 触控操作

| 操作 | 作用 |
| --- | --- |
| 轻点 | 左键单击 |
| 按住约 0.3 秒、拖动 | 按住左键、拖拽 |
| 双指上下滑动 | 滚轮，可打开文本履历 |
| 系统返回 | 右键 |
| 右侧栏 | Menu、Auto、Skip（按住）、Log、Aa（译文字号）、Exit，可折叠 |

## 中文支持

宿主不附带汉化，也没有联网权限，无法下载上游播放器的共享翻译。可使用以下两类汉化资源：

- **单文件汉化 EXE**：使用 Enigma Virtual Box（EVB）打包的补丁可直接放在游戏根目录。宿主启动时自动将其中的剧本、图片和字体解包到 `translation/`，后续启动复用已解包的文件。
- **散装汉化文件**：将文件放入 `translation/`。只要该目录已有内容且不是宿主解包生成的，宿主就不会改动它，也不再解包汉化 EXE。

### 覆盖顺序

引擎读取封包文件时，按以下顺序使用第一个找到的文件：

1. `translation/` 下与脚本请求路径完全一致的文件
2. `translation/` 下的同名文件
3. 游戏原有的 `.WAR` 封包，顺序由脚本决定

散落在游戏根目录的 TXT、S25 或 TTF 不会覆盖封包内容。修改 `translation/` 后须退出并重新启动游戏。

### 限制

- 宿主不运行补丁中的 DLL，依赖 DLL Hook 的功能不会生效。
- 同时存在多个汉化 EXE 时，优先使用 TYN 指定的文件，其次依据文件名中的中文标记、修改时间选择。建议只保留一个。
- 解包失败时按原版启动，并将原因写入系统日志。出现日文界面时，先查看[常见问题](#常见问题)。
- 宿主 v0.1.3 的上游引擎可识别 Big5 和 GBK 编码的剧本。本仓库尚无这两类汉化版的实测记录。

## 存档

存档位于游戏目录内，移动或备份游戏时请包含 `savedata/ShiinaRio/`：

```text
<游戏根目录>/savedata/ShiinaRio/scn/<方案目录名>/
```

方案目录名由引擎的游戏方案决定，其中的非法字符会替换为 `_`。`savedata/` 中 `ShiinaRio/` 以外的内容是原版 PC 存档，宿主不会改动，也不会自动导入，兼容性未验证。`ShiinaRio/` 中以 `.migrated-` 开头的文件是迁移标记，请勿删除。

TYN 的「存档管理」可管理上述存档，但需要**更新到支持 `savedata/ShiinaRio/` 的版本**。旧版 TYN 仍会显示 `.tyranor` 中的旧存档，在那里做的修改不会影响游戏。操作前须完全退出游戏，并在「存档管理」中确认已退出。ZIP 须保留方案目录这一层，直接打包的散落存档文件不能恢复。

### 从旧版升级

请先更新 TYN，再覆盖安装新版宿主。首次从 TYN 启动游戏时，宿主自动把旧存档复制到新目录：

| 旧宿主版本 | 旧存档位置 |
| --- | --- |
| v0.1.3、v0.1.4 | `<游戏根目录>/.tyranor/openshiina/scn/`（隐藏目录） |
| v0.1.2 及更早 | 宿主的应用目录 |

两处都有存档时以 `.tyranor` 中的为准。迁移只复制缺失的文件，不覆盖新存档，也不删除旧存档。旧的 `.tyranor/openshiina/` 保留作备份，之后不再更新，确认新目录读档正常后可自行删除。游戏目录不可写或复制失败时，宿主会提示错误并停止启动，处理后可重试。

v0.1.2 及更早版本将存档保存在宿主的应用目录中，**卸载宿主会一并删除旧存档**。从这些版本升级时按以下顺序操作：

1. 直接覆盖安装新版宿主，不要先卸载旧版。
2. **保持游戏目录位置不变**，从 TYN 启动一次，确认能读取旧档。
3. 完全退出后，再移动或备份游戏目录。移动后在 TYN 中重新扫描。

旧存档按游戏路径查找。升级前已移动过目录时，先移回原路径再启动。每个游戏路径成功导入一次后不再重复导入。

## 支持的游戏

可识别、可启动和已适配是不同结论。下表结论仅适用于列出的游戏版本、宿主版本和实测范围，严格区分**宿主实测**与**上游声称**：

- **未验证**：缺少该版本在 Android 宿主上的运行与实测记录（上游声称或仅桌面端可用均属此类）。
- **实验**：仅在 Android 宿主上验证了识别、资源加载、启动或进入标题画面。
- **部分**：已在 Android 宿主上验证游戏内实际游玩流程，但仍有适用组件、路线、语言形态、机型或存读档未覆盖，或存在已知缺陷。
- **完整**：在声明的发行版、语言与设备范围内，原版全部适用组件（UI、文字动画、热区与输入、专属玩法、音视频、存读档及冷重启恢复）均已逐项对照原版验证通过。

### 宿主实测

| 作品（中文 / 英文 / 日文）与实测版本 | 配置 / 方案标识 | 宿主实测等级 | 已验证范围 | 已知限制与未测项目 |
| --- | --- | --- | --- | --- |
| 拔作岛 / NUKITASHI / 抜きゲーみたいな島に住んでる貧乳はどうすりゃいいですか？<br>Windows PC 日文版 1.02＋善雅鸽汉化组简体中文补丁 20201017 | `Nukige Mitai na Shima ni Sunderu` | **部分**（限 v0.1.1 发布前开发构建） | 在 MuMu 模拟器（Android 15，`x86_64`）上验证了汉化解包与复用、中文标题、新游戏、序章连续对话、菜单隐藏与恢复、文本履历和退出。 | 自 v0.1.3 起使用原生 C++ 引擎，**v0.1.4 尚未复测**。未测试存档与重启读档、设置、选项分支、视频、鉴赏、专属玩法、完整路线、TYN 扫描全流程和真机。详见[拔作岛适配记录](docs/nukitashi.md)。 |
| 拔作岛 / NUKITASHI（Steam 版） | 无（Artemis 引擎） | **不适用** | 已检查的 Steam 版使用 Artemis 引擎（`NUKITASHI.pfs`），目录中不含 `RIO.INI` 和 `.WAR` 封包。 | 请勿因主程序同样名为 `NUKITASHI.exe` 而将其视为本宿主支持的版本。 |
| [`games.json`](engine/openshiina/games.json) 中的其他方案 | 其余 164 个具名方案 | **未验证** | 未找到 Android 宿主运行记录。 | 中文、英文、日文作品名未逐一核实，因此不在此列出。 |

### 上游声称

上游的[兼容性列表](https://github.com/kagaminehaku/OpenShiina/blob/c7338524143a2bbfece590040d061dc5964f5d17/docs/compatibility.md)记录了 164 部作品可通关，包含拔作岛及其续作的日文版。该结论来自上游测试，不代表本宿主、Android 触控或中文补丁已经验证。

[`games.json`](engine/openshiina/games.json) 收录 165 个具名方案和 173 个文件入口，供 TYN 匹配游戏。收录仅表示有对应的解包方案。

## 常见问题

| 现象 | 处理方法 |
| --- | --- |
| 安装后桌面找不到图标 | 预期行为。宿主没有桌面启动入口，请从 Tyranor Next 扫描并启动游戏。 |
| TYN 扫描不到游戏 | 确认添加的是游戏根目录，且 `RIO.INI` 和 `.war` 直接位于其中。部分较早的游戏使用 `<主程序名>.INI`，TYN 目前无法识别。没有 `.war` 的游戏可能使用其他引擎。 |
| TYN 提示模块版本过旧 | 从上方固定地址下载最新 APK 并覆盖安装。 |
| 提示启动参数无效 | 更新 TYN 和宿主，重新扫描游戏后再启动。 |
| 提示无法打开游戏目录 | 检查「所有文件访问权限」、剩余空间和目录是否可写，再确认游戏文件完整。 |
| 放入汉化补丁后仍为日文 | 确认补丁 EXE 位于游戏根目录。若 `translation/` 中有旧的手动文件，备份后移走再启动。非 EVB 补丁须自行取出资源，依赖 DLL 的补丁可能不受支持。 |
| 升级后没有旧存档 | 从 v0.1.2 或更早版本升级时，将游戏移回升级前的路径再启动。不要卸载宿主或清除其数据。 |
| 「存档管理」与游戏内存档不一致 | 将 TYN 更新到支持 `savedata/ShiinaRio/` 的版本。 |
| 升级后从最近任务打开游戏会直接退出 | 预期行为，用于避免继续写入旧目录。请从 TYN 重新启动。 |
| 移动游戏后没有存档 | 确认 `savedata/ShiinaRio/` 已随游戏一起移动。尚未用新版宿主启动过的游戏，还须包含隐藏目录 `.tyranor`。 |
| 画面异常或卡顿 | 在 TYN 的 ShiinaRio 引擎设置中将渲染器切换为 CPU，再比较结果。 |

反馈问题时，请提供宿主与 TYN 版本、设备型号与 Android 版本、游戏和汉化版本、复现步骤，以及 `savedata/ShiinaRio/` 中的 `startup.log` 和对应存档目录中的 `engine.log`、`crash.log`（如有）。请勿上传游戏文件。

## 与 Tyranor Next 的约定

宿主仅供 TYN 显式启动，游戏在独立的 `:game` 进程中运行。契约定义见 [`ShiinaRioContract.cs`](engine/openshiina/host-apk/Tyranor.OpenShiina.Host/Shared/ShiinaRioContract.cs)，处理流程见[宿主工程说明](engine/openshiina/host-apk/README.md)。

### 基础组件与版本门槛

| 项 | 约定值 / 说明 |
| --- | --- |
| 包名 | `com.tyranor.next.shiinario` |
| 启动 Activity（`exported=true`） | `com.tyranor.next.shiinario.ShiinaRioLaunchActivity`（`singleTask`，无 `MAIN`/`LAUNCHER`） |
| 运行 Activity（`exported=false`） | `com.tyranor.next.shiinario.TyranorShiinaRioActivity`（`process=":game"`） |
| Intent Action | `com.tyranor.next.action.LAUNCH_SHIINARIO` |
| 最低宿主版本 | 当前 TYN 要求 `versionCode` ≥ 4（v0.1.3） |
| 数据根 | `<游戏根目录>/savedata/ShiinaRio/`，存档位于其中的 `scn/<方案目录名>/` |
| 迁移完成标记 | 数据根中的普通文件 `.migrated-savedata-v1`，新游戏也会写入。该文件存在时新目录生效，否则 TYN 使用 `.tyranor/openshiina/` |
| 识别清单 | APK 资产 `tyn/games.json`，与仓库中的 [`games.json`](engine/openshiina/games.json) 逐字节一致 |

### 启动 Extra 字段

以下键均以 `com.tyranor.next.extra.` 为前缀：

| Extra | 类型 | 说明 |
| --- | --- | --- |
| `PROTOCOL_VERSION` | int | 必填，固定为 `1` |
| `ENGINE` | string | 必填，固定为 `shiinario` |
| `GAME_DIR` | string | 必填，游戏根目录的绝对路径，拒绝 `.`、`..` 和控制字符 |
| `LAUNCH_TARGET` | string | 可选，`.exe`／`.war` 文件名或方案名，最长 256 字符，不含路径分隔符 |
| `GAME_KEY` | string | 可选，16–64 位小写十六进制。宿主校验格式，缺省时自行计算。当前 TYN 不传入 |
| `GAME_ID`、`GAME_NAME` | string | 可选，TYN 侧的游戏标识和名称 |
| `SETTINGS_JSON` | string | 可选，见下表，最长 65536 字符 |
| `LOCALE` | string | 可选，主程序语言，如 `zh-CN`、`ja`、`en` |

`GAME_KEY` 的计算方式为 `SHA-256("<方案名或启动目标>\n<规范化游戏目录>")`，输出 64 位小写十六进制。该公式用于查找旧存档，不得更改。

### 用户设置（`SETTINGS_JSON`）

宿主每次启动时将下列设置原子写入 `savedata/ShiinaRio/settings.json`。未知枚举值使用默认值，超出范围的数值会被钳制。

| 字段 | 可选值 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `renderer` | `Gpu`／`Cpu` | `Gpu` | 请求 Vulkan 加速或使用 CPU，实际结果见 `engine.log` |
| `scaling` | `Sharp`／`WholeNumbers`／`Smooth`／`Nearest`／`Fsr`／`Anime4K` | `Sharp` | 画面缩放滤镜 |
| `fsrSharpness` | 整数 `0..20` | `8` | FSR 锐化强度 |
| `framePacing` | `Game`／`Display` | `Game` | 帧节奏跟随游戏或显示刷新率 |
| `fileCache` | `Auto`／`Potato`／`Low`／`Medium`／`High`／`Max` | `Auto` | 封包文件缓存上限 |
| `translateX86` | bool | `true` | 仅为兼容旧设置保留，当前原生引擎不读取 |
| `pauseInBackground` | bool | `true` | 切至后台时暂停 |
| `gameController` | bool | `true` | 启用手柄与触控输入 |
| `showFrameRate` | bool | `false` | 显示帧率 |
| `theme` | `Shiina`／`Parchment`／`Graphite`／`White`／`System` | `Shiina` | 播放器主题 |
| `language` | 空／`zh-CN`／`ja`／`en` | 空 | 播放器语言，留空时跟随 `LOCALE`。上游播放器并未提供全部语言的界面文本 |

## 仓库边界与开发入口

本仓库采用**上游固定提交 + 可选补丁队列 + Android 宿主包装**架构：不拷入上游 OpenShiina 或 TYN 源码，引擎核心通过 [`source-lock.json`](engine/openshiina/source-lock.json) 锁定提交引入；宿主 C# 工程、工具脚本与文档在本仓库直接维护。完整开发规范、适配流程与专题入口如下：

- [仓库规范（`AGENTS.md`）](AGENTS.md)：仓库边界、上游补丁与同步规则、宿主契约与安全边界、验收标准与按改动范围检查表。
- [游戏适配与排查指南（`docs/porting-guide.md`）](docs/porting-guide.md)：版本核对、识别与 EVB 汉化排查、构建、TYN 验收流程与证据清单。
- [宿主工程说明](engine/openshiina/host-apk/README.md) · [上游补丁说明](engine/openshiina/patches/README.md)
- 单作记录：[拔作岛适配记录](docs/nukitashi.md)

## 构建与发布

- **本地构建**：前置条件和完整命令见[宿主工程说明](engine/openshiina/host-apk/README.md#构建调试-apk)与[适配指南](docs/porting-guide.md#4-构建宿主并在-tyn-中验收)。
- **发布**：推送 `v*` 标签，或在 [Build OpenShiina Host APK](.github/workflows/openshiina-host-release.yml) 工作流中填写 `release_tag`。流程会同步上游、运行测试、构建并校验 APK，再回写 `main` 和发布 Release。`target_commit` 可指定上游提交，留空则使用上游 `master` 的最新提交。
- **仅验证构建**：手动运行同一工作流并将 `release_tag` 留空。
- **单独同步上游**：手动运行 [openshiina-sync-upstream](.github/workflows/openshiina-sync-upstream.yml)，由工作流创建同步 PR。

## 许可

本仓库采用 [GPL-3.0](LICENSE)，上游 OpenShiina 采用 GPL-3.0-or-later。第三方组件和对应源码的获取方式见 [`NOTICE.md`](NOTICE.md)。分发 APK 时须同时提供对应版本的上游提交、本仓库源码和构建说明。
