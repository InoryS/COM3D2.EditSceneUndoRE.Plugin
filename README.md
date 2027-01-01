[English](#english) | [简体中文](#简体中文)

# English

## COM3D2.EditSceneUndoRE.Plugin

Undo, redo and four temporary save slots for the in-game character editor in COM3D2 and COM3D2.5. Requires BepInEx 5.

### Features

- `Ctrl+Z` to undo and `Ctrl+Y` to redo.
- Toggle the in-game window (Chinese UI) with the gear menu button or `Left Ctrl+F8`.
- Keeps up to 100 history entries, four quick slots and a reset-to-initial-state button.
- Supports temporary costumes, body sub-slots, all 13 colors, and switching between the new and old bodies in COM3D2.5.
- Fixes the history branch problem when you keep editing after an undo.

### Performance

| Item | Original | RE |
| --- | --- | --- |
| Locating the editor | `GameObject.Find` every frame | Harmony binds when the editor finishes initializing |
| Outside the editor scene | `Update` runs every frame | No per-frame plugin callbacks |
| Property detection | Walks every MPN every frame | Checked after a property change |
| Color reads | Binary serialization every frame | Calls the game API directly |
| Snapshot saving | Repeated serialization and deep copies | Saved only after a change is confirmed |
| Slider dragging | A temporary snapshot every frame | Recorded once when the mouse is released |

Isolated tests were run on both Unity runtimes on the local machine; idle check results with the window hidden are as follows.

| Game version | 100,000 consecutive calls | Average per call | GC count |
| --- | ---: | ---: | ---: |
| COM3D2 2.49.6 | 2.01 ms | 0.000020 ms | 0 |
| COM3D2.5 3.49.6 | 3.39 ms | 0.000034 ms | 0 |

These are micro-benchmarks of the idle callback. The real-world improvement over the 0.6 ms previously measured in the full plugin environment still needs to be re-measured with Tracy.

### Installation

Quit the game and move the old EditSceneUndo DLL out of `Sybaris/UnityInjector/` or `UnityInjector/` so the two plugins do not both react to the same shortcuts. Extract the archive for your game version into the game root directory so the DLL ends up in `BepInEx/plugins/EditSceneUndoRE/`, or copy the DLL there yourself.

| Game | DLL |
| --- | --- |
| COM3D2 2.x | `COM3D2.EditSceneUndoRE.Plugin.dll` |
| COM3D2.5 3.x | `COM3D25.EditSceneUndoRE.Plugin.dll` |

### Usage

- `Ctrl+Z` undoes and `Ctrl+Y` redoes; both left and right Ctrl work.
- Click **Undo** in the gear menu or press `Left Ctrl+F8` to show or hide the window. Drag the title bar to move it and drag the bottom-right corner to resize it.
- Click A–D on the **Store** row to save the current appearance, then click the matching button on the **Load** row to restore it. Quick slots persist across editor sessions and are cleared when the game exits. On COM3D2.5 the new and old bodies can only load slots saved from the same body type.
- The initial state is recorded again whenever you enter the editor, switch character or change body type. History keeps up to 100 entries including the initial state. Loading a quick slot and resetting to the initial state can both be undone.

After the first launch, shortcuts and window settings can be adjusted in `BepInEx/config/Github.InoryS.COM3D2.EditSceneUndoRE.Plugin.cfg`. `Reset`, `QuickStore1`–`QuickStore4` and `QuickLoad1`–`QuickLoad4` are empty by default.

### How It Works

The component is attached to the editor object after `SceneEdit.OnCompleteFadeIn` and is destroyed with it on exit. Property processing and color changes mark the current character as dirty. Once the mouse button is released and outfit processing has finished, the plugin compares the actual properties and colors and saves a snapshot only when something changed. One continuous slider drag produces a single history step. While the window is hidden, its input and drawing components are disabled.

### Build from Source

Run from the repository root with the .NET SDK (10 or newer). The DLLs are written to `bin/Release/COM3D2/net35/` and `bin/Release/COM3D25/net48/` inside the project folder.

```bash
dotnet build COM3D2.EditSceneUndoRE.Plugin.slnx -c COM3D2-Release
dotnet build COM3D2.EditSceneUndoRE.Plugin.slnx -c COM3D25_UNITY_2022-Release
```

---

# 简体中文

## COM3D2.EditSceneUndoRE.Plugin

为 COM3D2 和 COM3D2.5 的游戏内角色编辑器提供撤销、重做和四个临时存档。需要 BepInEx 5。

### 功能

- Ctrl+Z 撤销，Ctrl+Y 重做。
- 齿轮菜单按钮或 左 Ctrl+F8 开关中文操作窗口。
- 保留 100 条历史、四个临时存档和恢复初始状态功能。
- 支持临时服装、子槽位、全部 13 种颜色，以及 COM3D2.5 新旧身体切换。
- 修复撤销后继续编辑时的历史分支问题。

### 性能优化

| 项目 | 原版 | RE 版 |
| --- | --- | --- |
| 查找编辑器 | 每帧 GameObject.Find | Harmony 在编辑器初始化完成时绑定 |
| 非编辑场景 | 每帧执行 Update | 无插件每帧回调 |
| 属性检测 | 每帧遍历全部 MPN | 属性变化后检测 |
| 颜色读取 | 每帧二进制序列化 | 直接调用游戏 API |
| 快照保存 | 重复序列化、深拷贝 | 确认变化后保存 |
| 滑块拖动 | 每帧生成临时快照 | 松手后记录一次 |

在本机两个 Unity 运行时中进行了隔离测试，隐藏窗口时的空闲检测结果如下。

| 游戏版本 | 连续调用 10 万次 | 平均每次 | GC 次数 |
|---|---:|---:|---:|
| COM3D2 2.49.6 | 2.01 ms | 0.000020 ms | 0 |
| COM3D2.5 3.49.6 | 3.39 ms | 0.000034 ms | 0 |

这是空闲回调的微基准测试。你原来测到的 0.6 ms 在完整插件环境中的实际改善幅度，还需用 Tracy 复测。

### 安装

退出游戏，将旧版 EditSceneUndo 的 DLL 移出 `Sybaris/UnityInjector/` 或 `UnityInjector/`，避免两个插件同时响应快捷键。将对应版本的压缩包解压到游戏根目录，DLL 会放到 `BepInEx/plugins/EditSceneUndoRE/`；也可以自己把对应版本的一个 DLL 放进该目录。

| 游戏 | DLL |
| --- | --- |
| COM3D2 2.x | `COM3D2.EditSceneUndoRE.Plugin.dll` |
| COM3D2.5 3.x | `COM3D25.EditSceneUndoRE.Plugin.dll` |

### 使用

- 按 `Ctrl+Z` 撤销，按 `Ctrl+Y` 重做，左右 Ctrl 均可。
- 点击齿轮菜单里的 **Undo** 或按 `左 Ctrl+F8` 显示或隐藏窗口。拖动标题栏移动窗口，拖动右下角调整大小。
- 点击「暂存」行的 A–D 保存当前外观，点击「读取」行的相应按钮恢复。临时存档可跨编辑场景使用，退出游戏后清空。COM3D2.5 新旧身体各自只能读取同类身体的存档。
- 每次进入编辑器、更换角色或切换身体类型时重新记录初始状态。历史最多保留 100 条，包含初始状态。读取临时存档和恢复初始状态都可以撤销。

首次启动后可在 `BepInEx/config/Github.InoryS.COM3D2.EditSceneUndoRE.Plugin.cfg` 调整快捷键和窗口设置。`Reset`、`QuickStore1` 至 `QuickStore4`、`QuickLoad1` 至 `QuickLoad4` 默认留空。

### 工作方式

在 `SceneEdit.OnCompleteFadeIn` 后把组件挂到编辑器对象上，退出时随对象销毁。属性处理和颜色修改会标记当前角色有变化。鼠标松开且换装处理结束后，插件比较实际属性和颜色，发生变化才保存快照。连续拖动一次滑块只产生一步历史。窗口隐藏时，窗口的输入和绘制组件会停用。

### 构建

在仓库根目录使用 .NET SDK（10 或更高版本）运行以下命令。DLL 输出到项目子目录的 `bin/Release/COM3D2/net35/` 和 `bin/Release/COM3D25/net48/`。

```bash
dotnet build COM3D2.EditSceneUndoRE.Plugin.slnx -c COM3D2-Release
dotnet build COM3D2.EditSceneUndoRE.Plugin.slnx -c COM3D25_UNITY_2022-Release
```
