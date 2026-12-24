# ShiinaRio 宿主工程

[仓库 README](../../../README.md) · [仓库规范](../../../AGENTS.md) · [适配指南](../../../docs/porting-guide.md)

本目录是基于 .NET 10 for Android 和 Avalonia 的宿主工程。它接收 TYN 的启动请求，准备设置、存档和汉化资源，再通过上游 OpenShiina 运行游戏。

## 目录

| 路径 | 内容 |
| --- | --- |
| `Tyranor.OpenShiina.Host/Shared/` | 不依赖 Android 的契约、请求校验、目录解析、设置、EVB 解包和存档迁移代码，由测试工程直接引用 |
| `Tyranor.OpenShiina.Host/ShiinaRioLaunchActivity.cs` | 对外入口，校验请求、检查权限并准备数据 |
| `Tyranor.OpenShiina.Host/TyranorShiinaRioActivity.cs` | 在 `:game` 进程中运行游戏 |
| `Tyranor.OpenShiina.Host/Properties/AndroidManifest.xml` | Android 清单 |
| `Tyranor.OpenShiina.Host.Tests/` | xUnit 测试，不需要上游源码或游戏文件 |

项目文件中的版本号仅用于占位。`build-apk.py` 从 [`source-lock.json`](../source-lock.json) 读取并写入实际的 `versionCode` 和 `versionName`。

## 启动流程

1. `ShiinaRioLaunchActivity` 从 APK 读取 `tyn/games.json`，校验 Intent，并将 `LAUNCH_TARGET` 解析为游戏方案。
2. 检查「所有文件访问权限」。授权后继续当前请求。
3. 准备 `<游戏目录>/savedata/ShiinaRio/`，按需迁移旧存档，再原子写入 `settings.json`。失败时显示错误并停止启动。
4. `TyranorShiinaRioActivity` 设置 `OPENSHIINA_DATA` 和 `OPENSHIINA_GPU`，加载上游的 `Formats.Json`。
5. 同步 EVB 汉化资源。失败时记录日志并按原版继续。
6. 使用已解析的方案打开游戏。没有方案时由 `SchemeDetector` 检查目录。仍无法确定时由上游处理，失败则显示错误。

目标名依次按方案名、忽略大小写的方案名、入口文件名、补全 `.exe` 后的文件名匹配。通用兜底方案不作为匹配结果。

### 数据位置

| 路径 | 内容 |
| --- | --- |
| `savedata/ShiinaRio/settings.json` | 本次启动的设置 |
| `savedata/ShiinaRio/startup.log` | 播放器启动日志 |
| `savedata/ShiinaRio/scn/<方案目录名>/` | 存档、`engine.log` 和 `crash.log` |
| `translation/` | 汉化覆盖文件 |
| `translation/.tyranor-evb-overlay.json` | 宿主解包的源文件信息和文件清单 |

宿主日志使用 logcat 标签 `TyranorShiinaRio`。

## EVB 汉化

[`ShiinaRioEvbTranslationSync`](Tyranor.OpenShiina.Host/Shared/ShiinaRioEvbTranslationSync.cs) 选择汉化 EXE 并维护缓存，[`EvbVirtualFileExtractor`](Tyranor.OpenShiina.Host/Shared/EvbVirtualFileExtractor.cs) 解析文件。

- 仅检查游戏根目录，按 PE 文件中的 `.enigma1` 节识别。
- `LAUNCH_TARGET` 指向 EVB 文件时优先使用。其余候选排除安装、卸载、设置和更新程序，再按中文标记、修改时间和文件名排序。
- 仅提取 `%DEFAULT FOLDER%` 中的文件，不写出 `.dll`、`.exe`、`.sys`、`.bat` 等可执行或系统文件。
- 单个文件最大 64 MiB，总计最大 256 MiB，最多 4096 个文件。路径穿越条目会被忽略。
- 源 EXE 的名称、大小和修改时间均未变化，且托管文件完整时复用缓存。
- `translation/` 非空且没有标记文件时，视为用户翻译并保持不变。

状态说明和排查方法见[适配指南](../../../docs/porting-guide.md#示例拔作岛单文件汉化)。

## 存档迁移

首次启动时，存档按以下顺序复制到 `<游戏目录>/savedata/ShiinaRio/scn/`，先复制的优先：

1. `<游戏目录>/.tyranor/openshiina/scn/`（v0.1.3、v0.1.4）
2. `<ExternalFilesDir>/games/<gameKey>/openshiina-data/scn/`（v0.1.2 及更早）

- 仅复制目标中缺失的文件，保留旧存档和目标已有文件。`savedata/` 中 `ShiinaRio/` 以外的内容不读写，已有目录的大小写不同时沿用。
- 每个 `gameKey` 从外部目录成功导入后写入 `.migrated-scn-v1-<gameKey>`，防止恢复用户已删除的存档。旧数据根中的同名标记会一并带到新目录。外部目录没有旧存档时不写此标记。
- 全部成功后写入 `.migrated-savedata-v1`，没有旧存档时也写。TYN 据此判断新目录是否生效，存在后不再读取 `.tyranor`。
- 迁移在启动 `:game` 之前完成，并由 `MigrationLock` 串行执行。`TyranorShiinaRioActivity` 拒绝没有完成标记的数据根，避免宿主升级后从最近任务恢复时继续写入旧目录。
- 中断后可重试。临时文件不会作为存档使用。
- 拒绝符号链接以及源目录与目标目录重叠的情况。
- `gameKey` 包含游戏路径，从 v0.1.2 及更早版本升级前移动过的游戏须先移回原路径。

## 已知限制

- `Formats.Json` 解包到应用目录后，仅按文件长度判断是否更新。两个版本长度相同但内容不同时，可能继续使用旧文件。升级后若方案异常，应先检查此项。
- `renderer` 为 `Gpu` 时仅表示请求 GPU。实际渲染方式以 `engine.log` 为准。
- 宿主未声明 `INTERNET` 权限，上游的共享翻译下载不可用。仅使用游戏目录中的 `translation/`。
- 播放器的 `language` 支持中文值，但上游未提供全部语言的界面文本。

## 运行宿主测试

在仓库根目录运行，需要 .NET 10 SDK，无需 Android 工作负载：

```bash
dotnet test engine/openshiina/host-apk/Tyranor.OpenShiina.Host.Tests/Tyranor.OpenShiina.Host.Tests.csproj -c Release
```

测试覆盖目录解析、`gameKey` 固定向量、请求校验、设置、EVB 解包与缓存，以及存档迁移。

## 构建调试 APK

前置条件：

- .NET 10 SDK 和 `android` 工作负载
- JDK 17
- Android SDK API 36、build-tools 和 NDK
- CMake 3.20+、Ninja、Python 3.10+

脚本从 `JAVA_HOME`、`ANDROID_HOME` 等环境变量查找工具，也可使用 `--java-home`、`--android-sdk` 和 `--dotnet` 指定。

在仓库根目录使用 Bash 运行：

```bash
REV=$(python -c "import json; print(json.load(open('engine/openshiina/source-lock.json', encoding='utf-8'))['upstream']['commit'])")
git -c core.autocrlf=false clone https://github.com/kagaminehaku/OpenShiina.git ../openshiina-src
git -C ../openshiina-src checkout --detach "$REV"
python tools/openshiina/build-apk.py --dev --source ../openshiina-src --build-root ../openshiina-build
```

`--build-root` 必须位于本仓库和上游工作区之外。脚本默认会**重置上游工作区**，请勿传入含未提交改动的目录。输出为 `../openshiina-build/publish/*-Signed.apk`，默认包含 arm64-v8a 和 x86_64。

脚本会检查清单、签名、`games.json`、`Formats.Json` 和两种 ABI 的原生库。任何一项失败都会终止构建。

### 签名

`--dev` 在构建目录生成调试密钥。该签名不能覆盖安装正式 Release。

正式构建去掉 `--dev`，并通过以下环境变量提供签名信息。也可使用 `--keystore`、`--store-pass`、`--key-alias` 和 `--key-pass`，但命令行可能被系统或终端记录。

- `ANDROID_KEYSTORE_PATH`
- `ANDROID_KEYSTORE_PASSWORD`
- `ANDROID_KEY_ALIAS`
- `ANDROID_KEY_PASSWORD`
