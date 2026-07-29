[![OpenUPM](https://img.shields.io/npm/v/com.txcombo.unity-git-worktree-label?label=openupm&registry_uri=https://package.openupm.com)](https://openupm.com/packages/com.txcombo.unity-git-worktree-label/)

# Unity Git Worktree Label

主工具栏上的彩色身份按钮，用于在并行开多个 git worktree（各自一个 Unity Editor 实例）时，一眼分辨当前是哪个 worktree / branch。

Editor-only，零运行时影响；不修改游戏 `.env`；默认不修改 Editor 主窗口标题。

## 功能

- 主工具栏（默认右侧）显示按钮，文案默认为 `{gitRootFolderName} ({branch})`
- 按钮颜色默认由 `gitRootPath + branch` 做 hash 得到的可读色，不同 worktree/branch 颜色不同
- Tooltip 显示完整 git 根路径与完整 branch 名
- **左键**：在系统文件管理器中打开 git 根目录（不是 Unity `Project/` 目录）
- **右键**菜单：
  - Copy path — 复制 git 根绝对路径到剪贴板
  - Open in terminal — 优先 Windows Terminal（`wt.exe -d <gitRoot>`），不可用时回退 `cmd.exe /K cd /d <gitRoot>`
  - Refresh — 重新解析 git 信息并刷新文案/颜色（例如 `git checkout` 切分支后手动刷新，不自动轮询）

## 安装

通过 **OpenUPM**（https://package.openupm.com）安装，包名 `com.txcombo.unity-git-worktree-label`。

```
openupm add com.txcombo.unity-git-worktree-label
```

或在 Unity Package Manager 里添加 scoped registry：

- Name: `package.openupm.com`
- URL: `https://package.openupm.com`
- Scope(s): `com.txcombo.unity-git-worktree-label`

然后在 Package Manager 的 `My Registries` 中安装 `Unity Git Worktree Label`。

不要直接把本仓库 clone 进项目——本仓库是开发源码，OpenUPM 包才是构建、带版本号的分发产物。

## 配置

配置优先级（高 → 低）：

1. 环境变量
   - `UNITY_GIT_WORKTREE_LABEL_COLOR`：如 `#FF6600` 或 `FF6600`
   - `UNITY_GIT_WORKTREE_LABEL_TEXT`：强制覆盖按钮文案
2. `Project/UserSettings/GitWorktreeLabel.json`（本机专属，不进 git）
3. `Project/GitWorktreeLabel.json`（Unity 工程根，可提交到 git 做团队默认值）
4. 默认：文案 `{folder} ({branch})`；颜色由 `hash(gitRootPath + branch)` 生成

配置放在 **Unity 工程根**（`Project/`），不是 git 根，因为一个 git 仓库可能包含多个 Unity 工程。

### JSON 示例

`Project/GitWorktreeLabel.json` 或 `Project/UserSettings/GitWorktreeLabel.json`：

```json
{
  "color": "#3A7BD5",
  "text": "my-custom-label"
}
```

两个字段都可省略；省略的字段按上述优先级继续向下查找。

不建议在 committed 配置里固定团队统一颜色（会让不同 worktree 颜色一致，失去区分度），除非确实需要。

## 实现说明

- 工具栏接入基于 vendor 的最小 [unity-toolbar-extender](https://github.com/marijnz/unity-toolbar-extender)（MIT）风格 reflection 方案，位于 `Editor/ToolbarExtender/`
- git 信息解析优先调用 `git` CLI（`rev-parse --show-toplevel` + 分支查询）；CLI 不可用时回退到手动解析 `.git`（worktree 场景下 `.git` 是文件而非目录）
- 仅在 Editor 加载时解析一次并缓存，不做文件监听或定时轮询

## 发布

维护者发布流程：更新 `packages/com.txcombo.unity-git-worktree-label/package.json` 中的 `version`，提交，打 tag `vX.Y.Z` 并推送。GitHub Actions（`.github/workflows/release.yml`）会校验 tag 与 package.json 版本一致，组装 UPM 包并强制推送到 `upm` 分支与 `upm/vX.Y.Z` tag，供 OpenUPM 抓取。

## License

MIT
