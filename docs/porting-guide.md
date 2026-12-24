# ShiinaRio 游戏适配与排查指南

[README 支持范围](../README.md#支持的游戏) · [仓库规范](../AGENTS.md#4-兼容性与验收原则) · [宿主工程说明](../engine/openshiina/host-apk/README.md) · [补丁维护](../engine/openshiina/patches/README.md) · [拔作岛适配记录](nukitashi.md)

## 按改动选择步骤

先确认游戏版本，用最少的操作复现问题，再从下表选择步骤。涉及多类改动时合并检查项，共用同一份 APK 和验收记录。

| 改动类型 | 必做步骤 | 可省略的工作 |
| --- | --- | --- |
| 验证目录表已有的新游戏 | 第 1、2、4 节，按第 6 节填写完整验收记录 | 无需修改宿主、补丁或重新构建，可直接使用当前 Release |
| 增加目录表没有的游戏 | 第 1、2 节确认缺少方案，按第 3 节向上游提交或同步上游，再执行第 4 节 | 不要手改 `games.json` |
| 修正识别结果 | 第 2 节，在第 4 节扫描目标目录和易混淆目录 | 未改动运行代码时，无需重测全部剧情 |
| 修正汉化加载 | 第 1、2 节，运行第 3 节宿主单元测试，在第 4 节检查首次解包、再次启动和中文显示 | 仅替换 `translation/` 中的文件时无需重新构建 |
| 修正存档或迁移 | 运行第 3 节存档迁移测试，在第 4 节完成存档、冷重启读档和升级检查 | 与界面无关时无需逐帧对照动画 |
| 局部修复宿主 | 第 3 节的宿主检查，第 4 节构建并验证受影响流程 | 未改上游时无需导出补丁 |
| 修改引擎行为 | 第 1 至 4 节，含补丁导出和工作区校验 | 未涉及的作品专属功能可不重测，但须注明范围 |
| 同步上游 | 第 3 节的同步步骤，再用至少一个已适配版本执行第 4 节 | 无 |

各类改动均须执行[`AGENTS.md`](../AGENTS.md#6-按改动范围检查与交付)中对应范围的检查。局部验证只能说明本次改动的效果，不能据此提高整部游戏的适配等级。

## 1. 确认游戏版本与原版表现

记录以下信息，原版和汉化版分别填写：

- 发行渠道、平台、版本号和语言
- 汉化组、补丁版本和补丁形式
- 主程序和汉化 EXE 的文件名、大小、SHA-256
- `RIO.INI` 中的引擎版本、启动脚本和封包名

在 Windows PowerShell 中计算哈希：

```powershell
Get-FileHash -Algorithm SHA256 "<游戏目录>\NUKITASHI.exe"
Get-FileHash -Algorithm SHA256 "<游戏目录>\NUKITASHI_CHS_20201017.EXE"
```

查不到版本号时保留哈希，不要推断。仅凭主程序名不能确认版本。例如，拔作岛的 Windows 日文版和 Steam 版都使用 `NUKITASHI.exe`，前者有 `.WAR` 封包，后者使用 Artemis 引擎。

在 Windows 上运行同一版本，使用相同的设置、存档和操作顺序，按[验收要求](../AGENTS.md#验收要求)记录适用项目：

- **界面**：标题、对话框、系统菜单、设置、存读档、履历、确认框和鉴赏
- **文字与动画**：字体、换行、逐字显示、注音、转场、立绘和动画起止时机
- **交互热区**：按钮内外和边缘、焦点、禁用状态、长按、滚轮和返回
- **专属玩法**：地图、小游戏、剧情界面和路线条件
- **状态**：选项结果、解锁项、存档、退出后冷重启读档

本作没有的组件标为「不适用」，不要把其他 ShiinaRio 游戏的功能列为缺陷。以中文版为适配目标时，用原版核对行为，用汉化版核对文字和图片。游戏文件、解包结果和存档仅保存在本地，不得提交。

## 2. 检查识别、汉化与修改层次

### 识别入口

识别分为两步：

1. **TYN 判断引擎**：游戏根目录须同时包含 `RIO.INI` 和至少一个有效的 WARC 1.0–1.7 封包。扫描不查找子目录中的封包。
2. **宿主匹配方案**：TYN 从已安装宿主的 `tyn/games.json` 查找 `.exe` 或 `.war` 文件名，并通过 `LAUNCH_TARGET` 传递。宿主无法从目标名得到方案时，由上游的 `SchemeDetector` 检查目录。

以拔作岛为例，`NUKITASHI.exe` 应匹配 `Nukige Mitai na Shima ni Sunderu`：

```bash
grep -n -i "nukitashi" engine/openshiina/games.json
```

`games.json` 使用小写文件名。若没有结果，先确认是否为汉化版改名，再检查原版主程序名。`ShiinaRio v2.34 and older` 和 `ShiinaRio v2.36-2.38` 是上游的通用兜底方案，已从静态目录排除，不能作为识别结果加入。

只有 `<主程序名>.INI`、没有 `RIO.INI` 的较早版本可能受上游支持，但 TYN 当前无法识别。解决该问题需要修改 TYN，不能靠编辑 `games.json` 绕过。

### 汉化来源和覆盖顺序

按下列顺序检查，不要同时更换多个文件：

1. **查看 `translation/`**：有文件但没有 `.tyranor-evb-overlay.json` 时，宿主将其视为用户自行放入的翻译，不再处理汉化 EXE。有该标记时，其中的托管文件由宿主维护。
2. **查看汉化 EXE**：宿主仅检查游戏根目录中的 `.exe`，目标文件须包含 `.enigma1` 节。存在多个候选时，依次考虑 TYN 指定的目标、文件名中的中文标记、修改时间和文件名。
3. **核对相对路径**：引擎先查找 `translation/<请求的相对路径>`，再查找 `translation/<文件名>`，最后读取 `.WAR` 封包。
4. **核对编码和字体**：原生引擎可根据剧本识别 Big5 和 GBK，其他剧本按 Shift-JIS 读取。使用自定义码位的补丁必须配套使用其字体。

### 示例：拔作岛单文件汉化

前置条件：已安装宿主，游戏根目录包含 `NUKITASHI_CHS_20201017.EXE`，`translation/` 不存在或为空。`<serial>` 为已核对的测试设备。

```bash
adb -s <serial> logcat -c
# 从 TYN 启动游戏，进入标题后执行
adb -s <serial> logcat -d -s TyranorShiinaRio
```

2026-11-25 的开发构建输出如下（节选），耗时随设备变化：

```text
status=Extracted, exe=NUKITASHI_CHS_20201017.EXE, files=136, elapsedMs=1368
status=CacheHit, exe=NUKITASHI_CHS_20201017.EXE, files=136, elapsedMs=90
```

第一行对应首次启动，第二行对应退出后再次启动。随后检查：

- `translation/p/` 中有剧本，`translation/d/TITLE.s25` 和字体文件存在
- `RioShiinaPatch.dll` 未被解包
- 标题图片和序章均显示中文，没有错字或缺字

`status` 的含义：

| 状态 | 含义与下一步 |
| --- | --- |
| `Extracted` | 已重新解包。若仍为日文，检查路径、剧本编码和字体 |
| `CacheHit` | 源 EXE 和托管文件未变化，直接复用 |
| `PreservedUserTranslation` | `translation/` 中已有用户文件。备份并移走后才能自动解包 |
| `NoEvbPatch` | 未找到 EVB 汉化 EXE。检查位置、文件名和打包方式 |
| `Cleaned` | 汉化 EXE 已移除，宿主清理了先前解包的文件 |
| `Failed` | 解包失败，按原版继续启动。根据日志中的 `error` 检查文件是否完整或超出限制 |

依赖 DLL Hook 的功能、非 EVB 打包格式不在自动处理范围内。确认原因后应记录为限制，不要在宿主中执行补丁 DLL。

### 区分修改层次

动手前先判断问题落在哪一层，避免改错位置：

| 层次 | 所在位置 | 负责内容 | 修改原则 |
| --- | --- | --- | --- |
| 宿主工程 | `engine/openshiina/host-apk/` | 启动参数、设置、EVB 解包、存档位置与迁移、Android 生命周期 | 优先在宿主解决平台与桥接问题，不写单游戏特例 |
| 上游引擎与补丁 | 锁定上游 / [`engine/openshiina/patches/`](../engine/openshiina/patches/README.md) | 引擎脚本、绘制、封包、编码和新游戏方案 | 优先提交上游；必须先行修复时以补丁队列维护 |
| TYN 识别与入口 | TYN 仓库的 ShiinaRio 模块 | 扫描条件、游戏列表、存档管理界面 | 同步变更契约时联动主仓库，不靠手改 `games.json` 绕过 |

- **宿主修复示例**：拔作岛首次启动曾因 Activity 主题不符合 AppCompat 要求而崩溃。异常已指向宿主，且发生在引擎打开游戏之前，所以只修改 `AndroidManifest.xml` 和 `styles.xml`，并在 `check-host-manifest.py` 中加入检查，无需修改 OpenShiina。见[修复记录](nukitashi.md#已修复的问题)。
- **新增游戏方案**：游戏密钥和方案由上游 `Formats.Json` 维护。在单独的上游克隆中参照其 `docs/adding-a-game.md` 完成方案和封包检查，合入上游后同步。不要手改由脚本生成的 `games.json`。

## 3. 修改、检查与同步上游

以下命令均从本仓库根目录在 Bash 中运行（Windows 可使用 Git Bash）。工具版本见[宿主工程说明](../engine/openshiina/host-apk/README.md#构建调试-apk)。

```bash
SOURCE=../openshiina-src
BUILD=../openshiina-build
REV=$(python -c "import json; print(json.load(open('engine/openshiina/source-lock.json', encoding='utf-8'))['upstream']['commit'])")
git -c core.autocrlf=false clone https://github.com/kagaminehaku/OpenShiina.git "$SOURCE"
git -C "$SOURCE" checkout --detach "$REV"
python tools/openshiina/verify-upstream.py --source "$SOURCE"
```

预期最后一条命令退出码为 `0`，且没有上游改动。

> `apply-patches.py`、`build-apk.py` 和 `sync-upstream.py` 默认会重置 `--source` 并清理其中未跟踪的文件。`SOURCE` 只用于构建。引擎开发请使用另一份克隆，并先提交改动。

### 运行检查

先运行与改动有关的测试。例如，只调试存档迁移时：

```bash
dotnet test engine/openshiina/host-apk/Tyranor.OpenShiina.Host.Tests/Tyranor.OpenShiina.Host.Tests.csproj \
  -c Release --filter FullyQualifiedName~ShiinaRioSaveMigrationTests
```

提交前按[检查表](../AGENTS.md#6-按改动范围检查与交付)运行完整检查。测试失败时停止构建，先处理第一处失败。

### 同步上游

先预览，再更新本仓库中的锁定信息和目录。`--dry-run` 不写入本仓库，但仍会重置 `$SOURCE`：

```bash
python tools/openshiina/sync-upstream.py --source "$SOURCE" --dry-run
python tools/openshiina/sync-upstream.py --source "$SOURCE"
git diff -- engine/openshiina/source-lock.json engine/openshiina/games.json
```

需要固定版本时，两条同步命令均添加 `--target-commit <提交>`。检查上游变更记录中涉及原生引擎、编码、存档、触控和 Android 的内容，将其列入复测范围。补丁冲突、方案减少或入口映射异常变化时停止同步，查明原因后再继续。同步成功后，按上文运行检查并进入第 4 节构建和验收。

v0.1.3 就属于需要重新验证运行流程的更新：引擎由 C# 改为原生 C++，存档位置也已变化。旧版的拔作岛实测只能作为对照，不能证明新版可用。

## 4. 构建宿主并在 TYN 中验收

### 构建调试 APK

```bash
python tools/openshiina/build-apk.py --dev --source "$SOURCE" --build-root "$BUILD"
```

预期脚本完成清单、签名、目录资源和两种 ABI 原生库的检查，并在 `$BUILD/publish/` 输出 `*-Signed.apk`。

调试签名与正式签名不同，不能覆盖正式宿主。出现签名冲突时**停止安装**，改用没有正式宿主的测试设备。不要为安装调试版而卸载用户的宿主，v0.1.2 及更早版本的存档可能随之删除。

### 在 TYN 中扫描、启动与验收

1. **TYN 扫描与启动**：安装 APK，在 TYN 中添加目标目录并扫描，记录识别出的引擎和启动目标。修改识别规则时，同时扫描一个其他引擎或易混淆的目录（例如 Steam 版拔作岛），确认未被误识别。从扫描结果启动，首次启动时授予「所有文件访问权限」，确认进入标题和游戏。
2. **手机与平板双布局验证**：在 MuMu 模拟器（或指定设备）上分别检查手机和平板两种布局（单实例测试时临时调整 `wm size` / `wm density`，测完务必执行 `wm size reset` 与 `wm density reset` 复原），分别留证确认画面缩放、黑边、刘海屏避让、右侧栏与触控热区无偏移。
3. **逐项对照原版**：按第 1 节记录逐项对照；先检查与改动有关的界面和操作，再检查其返回流程。涉及 GPU 时，分别测试 `Gpu` 和 `Cpu`，并从 `engine.log` 确认实际渲染方式。
4. **存档与冷重启读档**：在剧情中通过游戏菜单存档。完全退出，确认 `:game` 进程已结束，再从 TYN 启动并读取同一存档，核对剧情位置、画面、音乐和选项状态。
5. **旧档迁移与移动目录**：涉及迁移时，先用旧版创建存档，再覆盖安装新版，在原路径启动并读档；随后退出，将整个游戏目录移动到新位置，重新扫描并再次读档。

直接发送 Intent 只能用于区分 TYN 扫描问题和宿主启动问题，**不能替代从 TYN 扫描卡片启动的验收**：

```bash
adb -s <serial> shell am start \
  -n com.tyranor.next.shiinario/.ShiinaRioLaunchActivity \
  -a com.tyranor.next.action.LAUNCH_SHIINARIO \
  --ei com.tyranor.next.extra.PROTOCOL_VERSION 1 \
  --es com.tyranor.next.extra.ENGINE shiinario \
  --es com.tyranor.next.extra.GAME_DIR /storage/emulated/0/Games/NUKITASHI \
  --es com.tyranor.next.extra.LAUNCH_TARGET NUKITASHI.exe
```

示例路径不含空格。预期进入游戏，或显示包含具体原因的错误窗口。

## 5. 常见问题定位顺序与停止条件

按表从左到右逐项排查，找到第一处差异后先修正并复测。

| 现象 | 依次检查 |
| --- | --- |
| 扫描未识别 | 所选目录是否为根目录，`RIO.INI` 和 `.war` 是否同级，封包文件头是否有效，TYN 版本 |
| 识别为其他游戏或方案 | `LAUNCH_TARGET`、`games.json` 中的入口、改名后的 EXE、目录中混入的其他封包 |
| 宿主提示参数无效 | Action、协议版本、引擎标识、绝对路径、目标名和设置 JSON |
| 启动前报目录错误 | 文件权限、目录可写性、剩余空间、旧存档路径、符号链接 |
| 进入游戏前崩溃 | logcat 中首个异常、宿主清单和主题、`startup.log`、`crash.log` |
| 方案正确但无法打开 | 封包是否完整、上游是否支持该版本、`engine.log` 中首个失败项 |
| 汉化未生效 | 日志中的 `status`、`translation/` 来源、相对路径、编码、字体、DLL 依赖 |
| 触控位置偏移 | 中心和四角的点击位置、黑边、缩放滤镜、刘海区域；仅单个按钮异常时再查脚本热区 |
| 画面异常 | `engine.log` 中的实际渲染方式，切换 CPU 后的结果，原版同一帧 |
| 重启后无法读档 | `savedata/ShiinaRio/.migrated-savedata-v1` 是否存在、`scn/<方案目录名>/` 是否变化、存档是否写入、原路径下的旧档、TYN 是否已释放存档 |

`startup.log` 位于 `savedata/ShiinaRio/`，`engine.log` 和 `crash.log` 位于 `savedata/ShiinaRio/scn/<方案目录名>/`。v0.1.3 和 v0.1.4 的对应目录为 `.tyranor/openshiina/`。

### 停止条件

- 目标问题消失，受影响流程和规定检查均通过后，停止扩大排查范围。
- 缺少游戏、汉化版本或设备时停止相关测试，记为「未验证」，写明缺少的条件。
- 操作可能覆盖或删除已有存档时停止，先备份并确认恢复方法。
- 游戏并非 ShiinaRio，或依赖宿主无法执行的 DLL 时，记录依据并停止适配。
- 同一原因连续失败两次时停止重试，整理首个错误、已试方法和下一步选择。

## 6. 验收证据清单

每个游戏版本和环境填写一份。较长的记录保存为 `docs/<游戏名>.md`，README 只保留结论和链接。格式可参照[拔作岛适配记录](nukitashi.md)。

```markdown
### 版本与环境
- 作品名（中文 / 英文 / 日文）：
- 发行版、平台、版本：
- 汉化组、补丁版本：
- EXE 文件名、大小、SHA-256：
- 宿主版本、提交，上游提交：
- TYN 版本，设备、系统、ABI：
- 手机／平板布局尺寸、输入方式、渲染方式：

### 识别与汉化
- 扫描目录、识别结果、LAUNCH_TARGET：
- 易混淆目录及结果：
- 汉化 status、文件数、再次启动的 status：

### 逐项对照
| 组件与操作 | 原版表现与复现步骤 | 宿主结果与证据 | 结论与影响 |
| --- | --- | --- | --- |
| 标题与系统界面 | | | |
| 文字与动画 | | | |
| 交互热区与返回 | | | |
| 选项与路线 | | | |
| 视频与音频 | | | |
| 专属玩法 | | | |
| 鉴赏与解锁 | | | |
| 存档与冷重启读档 | | | |
| 旧档迁移与移动目录 | | | |

### 回归与结论
- 本次运行的检查及结果：
- 适配等级与适用范围：
- 已知限制、未验证项目及原因：
```

单项结论统一使用「一致」「平台例外」「缺陷」「未验证」或「不适用」。整体适配等级按 [README 的定义](../README.md#支持的游戏)填写。
