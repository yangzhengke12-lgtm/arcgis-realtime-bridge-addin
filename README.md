# ArcGIS Realtime Bridge Add-in

ArcGIS Realtime Bridge 是一个轻量级 ArcGIS Pro Add-in，用于把当前打开的
ArcGIS Pro 工程状态实时导出为 JSON。它适合本地 AI/GIS 工作流：例如让外部
脚本、MCP 服务或智能体了解 ArcGIS Pro 中正在打开什么地图、图层和选区。

ArcGIS Realtime Bridge is a lightweight ArcGIS Pro Add-in that exports the
currently opened project state to JSON. It is intended for local AI/GIS
workflows where another process needs to understand what is open in ArcGIS Pro.

导出的状态包括：

- 当前工程名称、路径、home folder 和默认 geodatabase
- 当前活动地图视图和相机信息
- maps 与 scenes
- 图层名称、图层类型、可见性、数据源和选中要素数量
- 独立表及其选中记录数量

The exported state includes:

- current project name, path, home folder, and default geodatabase
- active map view and camera
- maps and scenes
- layer names, layer types, visibility, data sources, and selection counts
- standalone tables and selection counts

Add-in 在 ArcGIS Pro 运行且插件加载后，大约每两秒刷新一次 JSON。它也会在
**Add-In** 选项卡中添加一个名为 **Codex Bridge** 的分组，并提供
**Export State** 按钮用于手动刷新。

The Add-in refreshes the JSON roughly every two seconds while ArcGIS Pro is
running. It also adds an **Add-In** tab group named **Codex Bridge** with an
**Export State** button for manual refresh.

## Output / 输出

默认情况下，状态文件写入：

By default the state file is written to:

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\arcgis_current_state.json
```

可以通过环境变量覆盖输出目录：

You can override the output folder with the environment variable:

```powershell
$env:ARCGIS_REALTIME_BRIDGE_STATE_DIR = "D:\gis-bridge-state"
```

同一个环境变量也会被可选的 MCP workflow 使用。

The same environment variable is used by the optional MCP workflow.

## Requirements / 环境要求

- Windows
- ArcGIS Pro 3.6 或兼容版本
- ArcGIS Pro SDK for .NET
- Visual Studio 2022
- .NET 8 SDK

## Build / 构建

如果 ArcGIS Pro 安装在默认路径，可以直接通过 Visual Studio 或 MSBuild 构建。

If ArcGIS Pro is installed in the default location, build normally from Visual
Studio or MSBuild.

如果 ArcGIS Pro 安装在其他位置，可以传入安装目录：

If ArcGIS Pro is installed elsewhere, pass the install directory:

```powershell
msbuild .\ArcGISRealtimeBridge\ArcGISRealtimeBridge.csproj `
  /p:Configuration=Debug `
  /p:Platform="Any CPU" `
  /p:ArcGISProInstallDir="D:\ArcGIS\Pro"
```

构建产物是项目 `bin` 目录下的 `.esriAddinX` 插件包。

The build output is an `.esriAddinX` package under the project `bin` folder.

## Optional MCP Workflow / 可选 MCP 工作流

可选 workflow 位于：

The optional workflow is:

```text
mcp_workflows\inspect_current_state.py
```

它会读取 `arcgis_current_state.json`，自动选择目标 feature layers，并通过
ArcPy 检查对应数据源。它设计为通过支持 ArcPy 的 MCP server 执行，例如
ArcGIS Pro Bridge MCP Server。

It reads `arcgis_current_state.json`, chooses feature layers automatically, and
uses ArcPy to inspect their data sources. It is designed to be executed through
an ArcPy-capable MCP server, such as ArcGIS Pro Bridge MCP Server.

目标选择规则：

Target selection rule:

1. 优先检查 `selection_count > 0` 的 feature layers
2. 如果没有选中图层，则检查可见的 feature layers
3. 如果没有可见图层，则检查所有带数据源的 feature layers

1. inspect feature layers with `selection_count > 0`
2. if nothing is selected, inspect visible feature layers
3. if nothing is visible, inspect all feature layers with a data source

结果会写入：

The result is written to:

```text
mcp_linked_result.json
```

## Related Project / 相关项目

可选 MCP 集成可以配合以下项目使用：

Optional MCP integration can be done with:

https://github.com/Sangwxx/ArcGIS-Pro-Bridge-MCP-Server

本仓库不包含、也不重新分发该项目的源代码。

This repository does not include or redistribute that project's source code.

## License / 许可证

MIT. See [LICENSE](LICENSE).

MIT 许可证。详见 [LICENSE](LICENSE)。
