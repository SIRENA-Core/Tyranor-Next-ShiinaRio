# OpenShiina 上游补丁

[仓库规范](../../../AGENTS.md) · [适配指南](../../../docs/porting-guide.md) · [宿主工程说明](../host-apk/README.md)

本目录保存应用于锁定上游提交的补丁。锁定版本见 [`source-lock.json`](../source-lock.json)，应用顺序见 [`series`](series)。当前队列为空，构建直接使用锁定的上游源码。

## 何时增加补丁

- Intent、路径校验、设置、进程、EVB 汉化和存档迁移在[宿主工程](../host-apk/README.md)中实现。
- 仅当宿主和上游公开 API 无法满足需求，或上游存在致命缺陷时，才增加补丁。
- 可被上游接受的修复应优先提交上游。合入并同步后，从队列中移除对应补丁。
- 每个补丁只处理一个问题，不将上游源码复制进本仓库。

## 准备两份工作区

以下命令从本仓库根目录运行：

- `<BuildDir>`：用于应用和校验补丁，内容可被重置。
- `<DevDir>`：用于开发补丁，不得传给会重置工作区的脚本。

> `apply-patches.py` 默认检出锁定提交，执行 `reset --hard` 并清理未跟踪文件。`build-apk.py` 和 `sync-upstream.py` 也会重置上游工作区。

## 校验和应用

```bash
python tools/openshiina/verify-upstream.py --source <BuildDir>
python tools/openshiina/apply-patches.py --source <BuildDir>
python tools/openshiina/verify-upstream.py --source <BuildDir> --patched
```

第一条命令要求工作区干净且位于锁定提交。队列为空时，后两条命令仍会确认源码与锁定提交一致。

## 修改和导出

1. 将 `<DevDir>` 检出到锁定提交，创建开发分支，依次应用 `series` 中的现有补丁。当前队列为空，此步无需应用补丁。
2. 修改并测试上游代码，每个问题单独提交。确认 `git -C <DevDir> status --short` 没有输出。
3. 导出补丁，再用 `<BuildDir>` 检查：

```bash
python tools/openshiina/export-patches.py --source <DevDir>
python tools/openshiina/apply-patches.py --source <BuildDir>
python tools/openshiina/verify-upstream.py --source <BuildDir> --patched
python tools/openshiina/test-upstream-integrity.py
```

导出脚本从锁定提交之后的提交生成补丁，并更新 `series` 和 `source-lock.json`。不要手改这些生成结果。

`<DevDir>` 的开发分支须以当前锁定提交为祖先。工作区有未提交改动时先提交或另行保存，再导出。

## 同步上游时的冲突

`sync-upstream.py` 会在新提交上重放补丁。出现冲突时停止同步，不要跳过补丁：

1. 检查上游是否已包含相同修复。已包含时移除该补丁。
2. 仍需保留时，在 `<DevDir>` 将补丁提交变基到目标提交，解决冲突并测试。
3. 将 `source-lock.json` 的 `upstream.commit` 改为目标提交，再运行 `export-patches.py`。顺序不能颠倒，否则新旧上游提交之间的改动也会被导出为补丁。
4. 运行 `sync-upstream.py --source <BuildDir> --target-commit <目标提交>`，更新标签和游戏目录，再执行全部校验。

除上述冲突处理外，不手改 `source-lock.json` 中的锁定提交。

完整的同步和验收步骤见[适配指南](../../../docs/porting-guide.md#同步上游)。
