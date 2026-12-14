# XingyiStarry Minimap

Tactical Annihilation 的独立战斗小地图插件。目标游戏版本为 **1.0.12**，使用 **BepInEx 5**，不依赖 XingyiStarry MP、Rebalance、EarlyPatcher 或其他插件。

## 功能

- 使用原版地图预览的地形配色和六边形几何。
- 以阵营颜色显示普通单位和大型单位圆点，不展示额外单位信息；运输中的乘客不显示。
- 按原版 `DARK / DETECTED / SEEN` 视野状态压暗地形，`DARK` 中的单位不显示。灰度不会压暗阵营圆点。
- 用细线四边形实时标出当前相机在地面上的视野。
- 左键点击地图立即跳转镜头，按住左键拖动可连续导航，保留当前缩放。
- 右上浮动面板，每局默认展开。点击右上角图标折叠/展开，拖动标题栏或该图标移动浮窗。
- 电影、自由摄影和截图模式隐藏小地图。

玩家可见文本跟随游戏内中文/英语语言设置，不含独立语言配置。

## 安装

从 [GitHub Releases](https://github.com/xingyi-starry/annw-minimap/releases/latest) 下载：

- 游戏已有 BepInEx 5：选择 `XingyiStarry-Minimap-<版本>.zip`。
- 首次安装：选择 `XingyiStarry-Minimap-<版本>-with-BepInEx.zip`，包含官方 Windows x64 BepInEx 5.4.23.5。
- ANNW Mod Manager：直接从管理器安装；对应的 `XingyiStarry-Minimap-<版本>-annw.zip` 只包含插件载荷。

退出游戏，将包内内容解压到 `AnnW.exe` 所在目录，重新启动并进入战斗。

从源码构建安装可在仓库目录执行：

```powershell
.\install.ps1 -GameRoot 'D:\path\to\Tactical Annihilation'
```

安装器只写入游戏目录下的 `BepInEx\plugins\XingyiStarry.Minimap\XingyiStarry.Minimap.dll`，不覆盖 BepInEx 核心文件或其他插件。

也可直接将构建产物 `dist\BepInEx\plugins\XingyiStarry.Minimap` 复制到游戏的 `BepInEx\plugins` 下。

## 操作

- **左键点击或拖动地图**：镜头按连续坐标立即跟随指针，不吸附六边格中心；未侦测区域也可用于导航。
- **短按折叠图标**：折叠或展开地图。
- **拖动标题栏或折叠图标**：移动整个浮窗。折叠图标上的小幅移动仍视为点击，超过游戏 UI 的拖动阈值后松开不会触发折叠。
- 浮窗不会拖出屏幕；窗口尺寸变化后会自动回到可见区域。位置和折叠状态仅保留到当前战斗结束。

## 本地构建

需要 .NET SDK 8 和同版本游戏程序集。

```powershell
.\build.ps1 -Configuration Release -GameRoot 'D:\path\to\Tactical Annihilation'
```

构建脚本下载并校验官方 Windows x64 BepInEx 5.4.23.5 引用，只用于编译，不进入插件输出。游戏 DLL 使用私有引用，不复制到 `dist`。

安装或覆盖前退出使用同一游戏目录的 AnnW 进程；如 Mod 同时用于开发测试，其他拥有独立安装目录的游戏实例无需退出。

本地生成发布包：

```powershell
.\package.ps1 -GameRoot 'D:\path\to\Tactical Annihilation'
```

发布包输出到 `releases`。卸载时退出游戏并删除 `BepInEx\plugins\XingyiStarry.Minimap`。

## 维护说明

- 插件只读取本地战局显示 FOW 和相机状态，点击镜头不提交战局操作。
- 存档读取或联机快照恢复会重建战斗场景，面板与纹理随之重建。
- 游戏更新后先核对 `MiniMapGen`、`MiniMapRenderer`、`GetDisplayFOWMap`、`GetWP`、`Camera3D.LookAt`、`CameraInput.UpdateCameraEdgePan` 的签名和视野、输入规则，再运行构建与实际战斗验证。
