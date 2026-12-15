# AGENTS.md

本文件是 `Tyranor-Next-ShiinaRio` 的开发规范，适用于协作者和 AI Agent。对话回复、代码注释和文档默认使用简体中文，技术标识与 API 名保留原文。

相关文档：[README](README.md) · [适配指南](docs/porting-guide.md) · [宿主工程](engine/openshiina/host-apk/README.md) · [上游补丁](engine/openshiina/patches/README.md)

## 1. 仓库边界

本仓库将上游 [`kagaminehaku/OpenShiina`](https://github.com/kagaminehaku/OpenShiina) 包装为供 Tyranor Next（TYN）显式调用的 Android 宿主，并维护上游同步、游戏目录导出和构建工具。

| 内容 | 维护位置 |
| --- | --- |
| TYN 协议、路径校验、设置、EVB 汉化、存档迁移、`:game` 进程 | [`engine/openshiina/host-apk/`](engine/openshiina/host-apk/README.md) |
| 脚本执行、绘制、音频、封包和游戏方案 | 上游 OpenShiina |
| 必须由本仓库先行维护的上游改动 | [`engine/openshiina/patches/`](engine/openshiina/patches/README.md) |
| 扫描、游戏库、引擎设置界面、存档管理 | TYN 主仓库 |

- 不得将上游源码复制进本仓库。上游版本由 [`source-lock.json`](engine/openshiina/source-lock.json) 锁定。
- 不在本仓库复制 TYN 源码，不维护桌面端或主机端发行版。
- 宿主基于 .NET for Android 和 Avalonia，原生引擎由上游 C++ 源码构建。
- 不得提交游戏文件、存档、解包结果、签名密钥或本机路径。

## 2. 改动规则

### 宿主与补丁

1. 优先使用宿主代码和上游公开 API。仅当两者无法满足需求，或上游存在致命缺陷时，才增加补丁。
2. 上游补丁须在外部工作区提交，再由 [`export-patches.py`](tools/openshiina/export-patches.py) 导出。不得手改补丁、`series` 或对应的锁定信息。
3. 不得针对单个测试游戏编写通用流程的特例。修改共用逻辑时保留其他游戏的原有行为。

### Android 入口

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

### 游戏目录与 TYN 契约

- [`games.json`](engine/openshiina/games.json) 由 [`export-catalog.py`](tools/openshiina/export-catalog.py) 生成，须与锁定上游的导出结果字节一致，并排除通用兜底方案。不得手改。
- 改动包名、Action、Extra、设置字段、存档位置或最低宿主版本时，须同步更新 [TYN](https://github.com/Weiss-UltimateSavior/Tyranor-Next) 的 `ShiinaRioExternalEngineModule` 和相关资源，并更新 [README 契约](README.md#与-tyranor-next-的约定)。

### 构建与文件

- `ArtifactsPath`、`BaseOutputPath`、`dev-debug.keystore` 等构建产物必须位于本仓库和上游工作区之外。构建后两处 `git status` 均应干净。
- 文本使用 UTF-8（无 BOM）和 LF。`*.patch` 在 `.gitattributes` 中保持 `-text`。
- `apply-patches.py`、`build-apk.py` 和 `sync-upstream.py` 默认会重置 `--source`。不得将含未提交改动的开发目录传给它们。

## 3. 兼容性工作

按[适配指南](docs/porting-guide.md)选择步骤，并遵守以下要求：

- 先记录游戏、汉化、宿主和上游版本，再修改代码。不同版本的结果分别记录。
- 以同一版本的 Windows 原版为准，核对适用的界面、文字动画、交互热区、专属玩法、存档和重启读档。没有的组件标为“不适用”。
- 中文版还须检查 `translation/` 来源、覆盖路径、编码、字体和图片。
- 首次发现差异后先定位并复测。能用现有配置、脚本或日志确定原因时，不扩大逆向范围。
- 从 TYN 扫描并启动才算完成接入验证。直接发送 Intent 仅用于排查。
- 适配等级使用[README 定义](README.md#支持的游戏)。能启动、目录表收录和上游声称均不能证明“完整”。
- 更换引擎、修改存档或同步上游后，旧记录仍保留原适用版本。未复测的新版须注明。

## 4. 按改动范围检查

从仓库根目录运行。列出的命令均应返回 `0`，未运行的检查须说明原因。

| 改动 | 必做检查 |
| --- | --- |
| 仅文档 | 检查链接、锚点和命令参数，运行 `git diff --check`，核对改动范围 |
| 清单、主题或启动入口 | 静态检查、宿主测试、APK 构建，验证启动 |
| 宿主 C# 代码 | 静态检查、宿主测试、APK 构建，验证受影响流程 |
| Python 工具 | 静态检查和受影响脚本的实际运行 |
| 补丁或上游版本 | 全部检查，并用至少一个已适配版本验证启动、存档和重启读档 |
| 工作流 | 静态检查，核对触发条件、输入、权限和签名分支 |
| TYN 契约或识别 | 宿主测试，以及 TYN 端的对应测试和扫描启动验证 |

**静态检查**

```bash
python tools/openshiina/check-host-manifest.py
python tools/openshiina/test-host-manifest.py
python tools/openshiina/test-upstream-integrity.py
python tools/openshiina/test-export-catalog.py
python tools/openshiina/test-sync-upstream.py
```

**宿主测试**，需要 .NET 10 SDK：

```bash
dotnet test engine/openshiina/host-apk/Tyranor.OpenShiina.Host.Tests/Tyranor.OpenShiina.Host.Tests.csproj -c Release
```

**上游与目录检查**，`<OpenShiinaDir>` 为可重置的外部克隆：

```bash
python tools/openshiina/verify-upstream.py --source <OpenShiinaDir>
python tools/openshiina/apply-patches.py --source <OpenShiinaDir>
python tools/openshiina/verify-upstream.py --source <OpenShiinaDir> --patched
python tools/openshiina/export-catalog.py --source <OpenShiinaDir> --check
```

**APK 构建**，同时执行 `aapt2`、`apksigner` 和资源检查：

```bash
python tools/openshiina/build-apk.py --dev --source <OpenShiinaDir> --build-root <OutDir>
```

## 5. 上游同步与发布

- 使用 [`sync-upstream.py`](tools/openshiina/sync-upstream.py) 同步，不手改游戏目录。仅在[处理补丁冲突](engine/openshiina/patches/README.md#同步上游时的冲突)时按说明修改锁定提交。
- 每次发版都须同步上游。[发布工作流](.github/workflows/openshiina-host-release.yml)会调用 `sync-upstream.py --release-tag <tag>`，刷新 `games.json` 和 `source-lock.json`，通过测试和 APK 校验后回写 `main`。
- 发布会采用上游最新提交。需要固定版本时填写工作流的 `target_commit`。
- 正式版始终使用同一签名密钥。调试签名的 APK 不得作为 Release 发布。
- 未经用户明确指令，不得向远端 `git push`、创建 PR 或发布 Release。

## 6. 文档与交付

- README 面向玩家，保留支持范围、使用方法和对外契约。适配步骤写入[指南](docs/porting-guide.md)，单个游戏的证据写入 `docs/<游戏名>.md`。
- 当前上游版本引用 `source-lock.json`，避免在多处重复填写。历史记录中的版本和提交保持原值。
- 游戏名称使用中文 / 英文 / 日文。没有可靠依据的名称、版本和测试结果须注明“未确认”或“未验证”。
- 区分宿主实测、上游声称和代码推断，不修改历史日志以配合新结论。
- 提交信息使用 `类型(范围): 描述` 格式，类型使用英文小写，如 `feat`、`fix`、`docs`、`chore`。
- 交付时说明改动、依据、已运行的检查及结果、未验证项目和遗留风险。
