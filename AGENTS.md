# AGENTS.md

本文件面向协作者与 AI Agent，规定 `Tyranor-Next-ShiinaRio` 的架构边界、上游补丁与同步规则、安全契约、验收标准与按改动范围检查流程。对话回复、代码注释和文档默认使用简体中文，代码标识符、命令行与 API 名保持英文原名。

相关文档：[README](README.md) · [游戏适配与排查指南](docs/porting-guide.md) · [宿主工程](engine/openshiina/host-apk/README.md) · [上游补丁](engine/openshiina/patches/README.md)

## 1. 仓库定位与边界

本仓库是 [Tyranor Next](https://github.com/SIRENA-Core/Tyranor-Next)（TYN）的 **ShiinaRio 引擎外置宿主**：将上游 [`kagaminehaku/OpenShiina`](https://github.com/kagaminehaku/OpenShiina) 包装为供 TYN 显式调用的 Android APK，并维护上游同步、游戏目录导出和构建工具。

| 内容 | 维护位置 |
| --- | --- |
| TYN 协议、路径校验、设置、EVB 汉化、存档迁移、`:game` 进程 | [`engine/openshiina/host-apk/`](engine/openshiina/host-apk/README.md) |
| 上游版本锁定与游戏目录清单 | `engine/openshiina/source-lock.json`、`engine/openshiina/games.json` |
| 必须由本仓库先行维护的上游改动 | [`engine/openshiina/patches/`](engine/openshiina/patches/README.md)（补丁队列，当前为空） |
| 脚本执行、绘制、音频、封包和游戏方案 | 上游 OpenShiina（不在本仓直接修改） |
| 扫描、游戏库、引擎设置界面、存档管理 | TYN 主仓库（本仓只读对照，不拷入主 App 源码） |

- **严禁拷入上游或 TYN 源码**：上游版本由 [`source-lock.json`](engine/openshiina/source-lock.json) 锁定；不维护桌面端或主机端发行版。
- **宿主技术栈**：宿主基于 .NET 10 for Android 和 Avalonia，原生引擎由上游 C++ 源码构建。
- **数据与敏感物红线**：不得提交游戏文件、存档、解包结果、签名密钥或本机个人路径。

## 2. 上游补丁与同步规则

### 补丁维护与导出

1. 优先使用宿主代码和上游公开 API。仅当两者无法满足需求，或上游存在致命缺陷时，才增加补丁。
2. 上游补丁须在外部工作区提交，再由 [`export-patches.py`](tools/openshiina/export-patches.py) 导出。**严禁手改** `*.patch`、`series` 或 `source-lock.json` 中对应的锁定与校验信息。
3. 不得针对单个测试游戏编写通用流程的特例。修改共用逻辑时保留其他游戏的原有行为。
4. `apply-patches.py`、`build-apk.py` 和 `sync-upstream.py` 默认会重置 `--source` 并清理未跟踪文件。不得将含未提交改动的开发目录传给它们。

### 同步上游与发布

- 使用 [`sync-upstream.py`](tools/openshiina/sync-upstream.py) 同步，不手改游戏目录。仅在[处理补丁冲突](engine/openshiina/patches/README.md#同步上游时的冲突)时按说明修改锁定提交。
- 每次发版都须同步上游。[发布工作流](.github/workflows/openshiina-host-release.yml)会调用 `sync-upstream.py --release-tag <tag>`，刷新 `games.json` 和 `source-lock.json`，通过测试和 APK 校验后回写 `main`。
- 发布会采用上游最新提交；需要固定版本时填写工作流的 `target_commit`。
- 正式版始终使用同一把签名密钥；调试签名的 APK 不得作为 Release 发布。

## 3. 宿主契约与安全边界

### Android 入口与进程

- `AndroidManifest.xml` 和编译后的 APK 不得包含 `android.intent.category.LAUNCHER`、`LEANBACK_LAUNCHER` 或 `android.intent.action.MAIN`。
- 唯一的外部入口是 `ShiinaRioLaunchActivity`（`exported="true"`、`launchMode="singleTask"`）。
- `TyranorShiinaRioActivity` 必须保持 `exported="false"` 和 `process=":game"`，其主题须继承 `Theme.AppCompat`。

### 输入、汉化与存档

- Intent 中的所有字段均视为不可信输入。`ShiinaRioRequest.TryParse` 必须校验协议版本、引擎标识和绝对路径，拒绝 `.`、`..` 和控制字符。
- `ShiinaRioSettings.Parse` 必须限制 JSON 体积、校验枚举，并钳制数值范围，如 `fsrSharpness` 为 `[0, 20]`。
- 不得更改 `ShiinaRioRequest.ComputeGameKey` 的公式 `SHA-256("<target>\n<canonicalDir>")`。旧存档依靠该值查找。
- EVB 解包不得执行或写出 DLL、EXE 等文件，须拒绝路径穿越并限制文件大小和数量。失败时按原版启动。
- 用户自行放入的 `translation/` 不得覆盖或清理。自动清理仅限 `.tyranor-evb-overlay.json` 记录的文件。
- 存档迁移不得覆盖目标文件、删除旧存档或恢复用户已删除的存档。失败时停止启动并允许重试。
- 数据根为 `<游戏根目录>/savedata/ShiinaRio/`。不得改动 `savedata/` 中 `ShiinaRio/` 以外的内容，那里是原版 PC 存档。
- `.migrated-savedata-v1` 是与 TYN 约定的迁移完成标记，须在全部迁移成功后最后写入，没有旧存档时也要写。

### 游戏目录与 TYN 契约

- [`games.json`](engine/openshiina/games.json) 由 [`export-catalog.py`](tools/openshiina/export-catalog.py) 生成，须与锁定上游的导出结果逐字节一致，并排除通用兜底方案。不得手改。
- 改动包名、Action、Extra、设置字段、存档位置或最低宿主版本时，须同步更新 [TYN](https://github.com/SIRENA-Core/Tyranor-Next) 的 `ShiinaRioExternalEngineModule` 和相关资源，并更新 [README 契约](README.md#与-tyranor-next-的约定)。

### 构建产物与编码

- `ArtifactsPath`、`BaseOutputPath`、`dev-debug.keystore` 等构建产物必须位于本仓库和上游工作区之外。构建后两处 `git status` 均应干净。
- 全仓库文本使用 UTF-8（无 BOM）和 LF 行尾；`*.patch` 在 `.gitattributes` 中保持 `-text`。

## 4. 兼容性与验收原则

适配、排查与验收实操步骤见 [`docs/porting-guide.md`](docs/porting-guide.md)。

### 验收要求

1. **确认游戏与环境版本**：先记录发行渠道、平台、游戏版本、汉化组与补丁版本、可执行文件哈希、宿主版本和上游提交，再修改代码。不同版本的结果分别记录。
2. **逐项对照同版本原版**：以同一版本的 Windows 原版为准，核对适用的界面、文字动画、交互热区、专属玩法、存档和冷重启读档。原版没有的组件标为「不适用」。
3. **核对中文汉化**：中文版须额外检查 `translation/` 来源、覆盖路径、编码、字体和图片。
4. **控制排查范围**：首次发现差异后先定位并复测。能用现有配置、脚本或日志确定原因时，不扩大逆向范围。
5. **真实流程与双布局验证**：从 TYN 扫描并启动才算完成接入验证，直接发送 Intent 仅用于排查；涉及界面或运行表现的改动须分别验证手机与平板两种布局。

### 判定词与适配等级

- 单项结论统一使用五词：**`一致`** / **`平台例外`**（Android 不适用项，须说明原因与影响） / **`缺陷`**（须附复现步骤） / **`未验证`**（注明待测范围） / **`不适用`**。
- 整体适配等级与 [`README.md`](README.md#支持的游戏) 保持完全一致：
  - **未验证**：缺少该版本在 Android 宿主上的运行与实测记录（上游声称或仅桌面端可用均属此类）。
  - **实验**：仅在 Android 宿主上验证了识别、资源加载、启动或进入标题画面。
  - **部分**：已在 Android 宿主上验证游戏内实际游玩流程，但仍有适用组件、路线、语言形态、机型或存读档未覆盖，或存在已知缺陷。
  - **完整**：在声明的发行版、语言与设备范围内，原版全部适用组件（UI、文字动画、热区与输入、专属玩法、音视频、存读档及冷重启恢复）均已逐项对照原版验证通过。
- 能启动、目录表收录和上游声称均不能证明「完整」。更换引擎、修改存档或同步上游后，旧记录保留原适用版本，未复测的新版须注明，不得倒改历史记录。

## 5. 仓库导航

- `engine/openshiina/source-lock.json`：上游固定提交与标签、补丁校验、宿主版本与目录路径锁定。
- `engine/openshiina/games.json`：由 `export-catalog.py` 导出的具名游戏方案与入口清单（打入 APK `assets/tyn/games.json`，不手改）。
- `engine/openshiina/patches/`：上游补丁队列与维护说明（见 [`patches/README.md`](engine/openshiina/patches/README.md)）。
- `engine/openshiina/host-apk/`：.NET 10 for Android 宿主工程、共享契约、资源与 xUnit 测试（见 [`host-apk/README.md`](engine/openshiina/host-apk/README.md)）。
- `tools/openshiina/`：Manifest 校验、上游与补丁校验、目录导出、同步上游、APK 构建及对应 `test-*.py` 测试脚本。
- `docs/`：游戏适配与排查指南（[`porting-guide.md`](docs/porting-guide.md)）与单作适配记录（[`nukitashi.md`](docs/nukitashi.md)）。
- `.github/workflows/`：`openshiina-host-tools.yml`（工具与单测 CI）、`openshiina-host-release.yml`（同步上游、构建校验与正式签名发布）、`openshiina-sync-upstream.yml`（手动创建上游同步 PR）。

## 6. 按改动范围检查与交付

以下命令均在仓库根目录运行，退出码均须为 `0`，未运行的检查须说明原因。

| 改动范围 | 必做检查 |
| --- | --- |
| 仅改文档 | 核对相对路径、标题锚点和示例参数，运行 `git diff --check` 与 `git diff --cached --check`，核对改动范围 |
| 清单、主题或启动入口 | 静态检查、宿主测试、APK 构建，并在设备上验证启动及手机/平板双布局 |
| 宿主 C# 代码 | 静态检查、宿主测试、APK 构建，验证受影响流程（涉及界面或运行表现时覆盖手机/平板双布局） |
| Python 工具 | 静态检查和受影响脚本的实际运行 |
| 补丁或上游版本 | 全部检查，并用至少一个已适配版本验证启动、存档、冷重启读档及手机/平板双布局 |
| 工作流 | 静态检查，核对触发条件、输入、权限和签名分支 |
| TYN 契约或识别 | 宿主测试，以及 TYN 端的对应测试和扫描启动验证 |

### 标准校验命令

**静态检查**

```bash
python tools/openshiina/check-host-manifest.py
python tools/openshiina/test-host-manifest.py
python tools/openshiina/test-upstream-integrity.py
python tools/openshiina/test-export-catalog.py
python tools/openshiina/test-sync-upstream.py
```

**宿主测试**（需要 .NET 10 SDK）

```bash
dotnet test engine/openshiina/host-apk/Tyranor.OpenShiina.Host.Tests/Tyranor.OpenShiina.Host.Tests.csproj -c Release
```

**上游与目录检查**（`<OpenShiinaDir>` 为可重置的外部克隆）

```bash
python tools/openshiina/verify-upstream.py --source <OpenShiinaDir>
python tools/openshiina/apply-patches.py --source <OpenShiinaDir>
python tools/openshiina/verify-upstream.py --source <OpenShiinaDir> --patched
python tools/openshiina/export-catalog.py --source <OpenShiinaDir> --check
```

**APK 构建**（同时执行 `aapt2`、`apksigner` 和资源检查）

```bash
python tools/openshiina/build-apk.py --dev --source <OpenShiinaDir> --build-root <OutDir>
```

### 文档与交付规则

- `README.md` 面向玩家，保留支持范围、使用方法和对外契约；适配与排查步骤写入[`docs/porting-guide.md`](docs/porting-guide.md)，单作实测证据写入 `docs/<游戏名>.md`。
- 当前上游版本引用 `source-lock.json`，避免多处重复填写；历史记录中的版本和提交保持原值。
- 游戏名称使用「中文 / 英文 / 日文」。没有可靠依据的名称、版本和测试结果须注明「未确认」或「未验证」，严格区分宿主实测、上游声称和代码推断。
- 提交信息使用 `类型(范围): 描述` 格式，类型使用英文小写，如 `feat`、`fix`、`docs`、`chore`。
- 交付时说明改动、依据、已运行的检查及结果、未验证项目和遗留风险。
- 除用户明确授权外，不得向远端 `git push`、创建 PR 或发布 Release。
