# ArcGIS Realtime Bridge Add-in

## 中文说明

ArcGIS Realtime Bridge Add-in 是一个给 ArcGIS Pro 使用的本地状态桥接插件。

它的作用可以直接理解成：

- 把当前 ArcGIS Pro 工程状态实时导出成 JSON
- 让 AI 客户端、MCP Server 或外部脚本知道 ArcGIS Pro 里当前打开了什么
- 让外部工作流可以读取工程、地图、图层、数据源、选区和相机视角等上下文
- 降低 AI/GIS 自动化时反复手动描述图层和工程状态的成本

这个项目不是 ArcGIS Pro 的替代品，也不是完整的 MCP Server。它是一个 ArcGIS Pro
Add-in，负责把 ArcGIS Pro 当前状态写到本机 JSON 文件。真正的 MCP 调用、ArcPy
执行和 AI 客户端接入，可以配合其他 MCP Server 完成。

## 它能做什么

当前版本适合这些场景：

- 实时导出当前 ArcGIS Pro 工程名称、路径、home folder 和默认 geodatabase
- 导出活动地图视图、视图类型和 camera 信息
- 导出工程中的 maps 与 scenes
- 导出图层名称、图层类型、可见性、数据源、断链状态和选中要素数量
- 导出 standalone tables 及其数据源和选中记录数量
- 在 ArcGIS Pro 的 **Add-In** 选项卡里提供 **Export State** 按钮手动刷新
- 给 MCP/ArcPy workflow 提供稳定的输入状态文件
- 帮助 AI 判断当前应该优先检查选中图层、可见图层还是全部要素图层

## 它不适合做什么

当前版本不适合直接用于这些场景：

- 替代 ArcGIS Pro 图形界面
- 直接对公网开放
- 无人值守地修改生产数据
- 作为通用文件管理器浏览本机任意目录
- 独立完成 Buffer、Clip、Merge 等地理处理
- 单独作为 MCP Server 运行

它的定位是“ArcGIS Pro 当前状态导出器”，不是完整的桌面助手或远程 GIS 服务。

## 工作方式

插件加载后会自动创建状态目录，并大约每两秒导出一次状态：

```text
ArcGIS Pro
  -> ArcGIS Realtime Bridge Add-in
  -> arcgis_current_state.json
  -> MCP workflow / Python script / AI client
```

也可以点击 ArcGIS Pro 中的 **Add-In > Codex Bridge > Export State** 立即手动导出。

默认状态文件位置：

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\arcgis_current_state.json
```

可以通过环境变量覆盖输出目录：

```powershell
$env:ARCGIS_REALTIME_BRIDGE_STATE_DIR = "D:\gis-bridge-state"
```

可选 MCP workflow 会读取同一个目录。

## 使用前需要准备什么

请先确认：

- 你使用的是 Windows
- 你的电脑已经安装 ArcGIS Pro 3.6 或兼容版本
- ArcGIS Pro 可以正常启动
- 已安装 ArcGIS Pro SDK for .NET
- 已安装 Visual Studio 2022
- 已安装 .NET 8 SDK

如果只想查看源码，不需要安装 ArcGIS Pro SDK。如果要构建 `.esriAddinX` 插件包，则必须有 ArcGIS Pro SDK 和 ArcGIS Pro 相关 DLL。

## 快速开始

### 第一步：获取项目

克隆或下载本项目后，进入项目目录：

```powershell
cd arcgis-realtime-bridge-addin
```

### 第二步：构建 Add-in

如果 ArcGIS Pro 安装在默认路径，可以直接用 Visual Studio 或 MSBuild 构建：

```powershell
msbuild .\ArcGISRealtimeBridge\ArcGISRealtimeBridge.csproj `
  /p:Configuration=Debug `
  /p:Platform="Any CPU"
```

如果 ArcGIS Pro 安装在其他位置，手动传入安装目录：

```powershell
msbuild .\ArcGISRealtimeBridge\ArcGISRealtimeBridge.csproj `
  /p:Configuration=Debug `
  /p:Platform="Any CPU" `
  /p:ArcGISProInstallDir="D:\ArcGIS\Pro"
```

构建成功后，插件包通常位于：

```text
ArcGISRealtimeBridge\bin\Any CPU\Debug\net8.0-windows\ArcGISRealtimeBridge.esriAddinX
```

### 第三步：安装 Add-in

双击生成的 `.esriAddinX` 文件，按 ArcGIS Pro Add-In 安装提示完成安装。

然后启动或重启 ArcGIS Pro。

### 第四步：打开一个 ArcGIS Pro 工程

打开任意 `.aprx` 工程。插件加载后会自动开始导出状态。

你也可以点击：

```text
Add-In -> Codex Bridge -> Export State
```

手动触发一次导出。

### 第五步：检查状态文件

默认情况下，检查这个文件是否存在：

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\arcgis_current_state.json
```

如果你设置了 `ARCGIS_REALTIME_BRIDGE_STATE_DIR`，则到对应目录检查。

## JSON 里有什么

`arcgis_current_state.json` 主要包含：

- `schema_version`：状态结构版本
- `generated_at`：生成时间
- `trigger`：触发来源，例如 `startup`、`timer` 或 `button`
- `status`：导出状态，通常为 `ok`
- `project`：当前工程信息
- `active_view`：当前活动视图和 camera
- `maps`：工程中的地图、场景、图层和表

图层信息包含：

- 图层名称
- 图层 URI
- 图层类型
- 是否可见
- 数据源路径
- 是否疑似断链
- 选中要素数量

这些信息可以帮助 AI 或外部脚本理解 ArcGIS Pro 当前上下文。

## 可选 MCP 工作流

本仓库包含一个可选 workflow：

```text
mcp_workflows\inspect_current_state.py
```

它的作用是：

1. 读取 `arcgis_current_state.json`
2. 找出 feature layers
3. 自动选择要检查的目标图层
4. 使用 ArcPy `Describe`、`GetCount` 和 `ListFields` 检查数据源
5. 写出 `mcp_linked_result.json`

目标选择规则：

1. 优先检查有选中要素的 feature layers
2. 如果没有选中图层，则检查当前可见的 feature layers
3. 如果没有可见图层，则检查所有带数据源的 feature layers

输出结果位置：

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\mcp_linked_result.json
```

这个 workflow 设计为通过支持 ArcPy 的 MCP Server 执行，例如：

https://github.com/Sangwxx/ArcGIS-Pro-Bridge-MCP-Server

本仓库不包含、也不重新分发该项目源码。

## 和 MCP Server 的关系

最容易混淆的是：这个项目不是 MCP Server。

推荐组合方式是：

```text
ArcGIS Realtime Bridge Add-in
  负责：在 ArcGIS Pro 内部实时导出当前状态

ArcGIS Pro Bridge MCP Server
  负责：让 AI 客户端调用 MCP tools，并在 ArcPy 环境里执行代码

AI 客户端
  负责：读取工具结果、生成分析步骤、组织 ArcPy 工作流
```

如果你只安装 MCP Server，AI 不一定知道 ArcGIS Pro 当前界面里选中了什么图层。

如果你只安装这个 Add-in，它只会导出 JSON，不会自己提供 MCP tools。

两个项目配合时，AI 可以先读取实时状态，再决定下一步检查或处理哪些数据。

## 最容易误解的地方

### 1. 这个 Add-in 不是双击打开的桌面软件

它需要安装到 ArcGIS Pro，随 ArcGIS Pro 加载运行。

### 2. JSON 文件不是命令行命令

`arcgis_current_state.json` 是给脚本、MCP workflow 或 AI 客户端读取的结构化状态，不是复制到 PowerShell 里运行的命令。

### 3. 状态文件可能包含本机路径

导出的 JSON 会包含工程路径、图层数据源路径和 geodatabase 路径。公开分享日志或状态文件前，请先确认里面没有敏感路径或业务数据。

### 4. 没有 ArcGIS Pro SDK 时不能直接构建

源码可以阅读，但构建 Add-in 需要本机存在 ArcGIS Pro SDK 和 ArcGIS Pro 相关程序集。

## 常见问题

### 找不到状态 JSON

请检查：

- ArcGIS Pro 是否已经重启
- Add-in 是否已经安装并启用
- 是否打开了一个 ArcGIS Pro 工程
- 是否点击过 **Export State**
- 是否设置了 `ARCGIS_REALTIME_BRIDGE_STATE_DIR`

### 状态一直不更新

请尝试：

- 重启 ArcGIS Pro
- 手动点击 **Export State**
- 检查 Add-in 是否被 ArcGIS Pro 禁用
- 检查目标输出目录是否有写入权限

### 构建失败，提示找不到 ArcGIS 命名空间

通常是没有找到 ArcGIS Pro SDK 或 ArcGIS Pro DLL。

可以尝试：

- 确认 ArcGIS Pro 已安装
- 确认 ArcGIS Pro SDK for .NET 已安装
- 使用 `/p:ArcGISProInstallDir="你的ArcGIS Pro安装目录"` 指定路径
- 使用 Visual Studio 2022 打开项目构建

### MCP workflow 运行失败，提示找不到 arcpy

`mcp_workflows\inspect_current_state.py` 需要在 ArcPy 可用的 Python 环境中运行。

建议通过 ArcGIS Pro Bridge MCP Server 或 ArcGIS Pro 自带 Python 环境执行。

### 图层显示为断链

如果图层没有数据源且不是 group layer，状态里会把它标记为疑似断链。常见原因包括：

- 数据文件被移动
- geodatabase 路径改变
- 网络盘未挂载
- SDE 连接不可用

## 本地校验

仓库提供了一个简单检查脚本：

```powershell
.\check_repo.ps1
```

它会检查常见本机路径是否误入仓库，并编译检查可选 MCP workflow。

注意：这个检查不等于完整构建。完整构建仍然需要 ArcGIS Pro SDK。

## 安全提醒

这个项目只在本机导出 ArcGIS Pro 状态。请注意：

- 不要把状态目录直接暴露到公网
- 不要公开分享包含敏感数据源路径的 JSON
- 不要让 AI 未经确认直接修改生产数据
- 对重要数据先备份，再执行写操作
- MCP/ArcPy 执行能力应只开放给可信客户端

## 开源信息

- License: [MIT](LICENSE)
- Notice: [NOTICE](NOTICE)

ArcGIS Pro 和 ArcPy 是 Esri 的产品。本项目不是 Esri 官方项目，也不代表 Esri。

---

## English

ArcGIS Realtime Bridge Add-in is a local state bridge for ArcGIS Pro.

In practical terms, it:

- exports the current ArcGIS Pro project state to JSON
- lets AI clients, MCP servers, or external scripts understand what is open in ArcGIS Pro
- exposes project, map, layer, data source, selection, table, and camera context
- reduces the amount of manual GIS context you need to describe during AI/GIS automation

This project is not a replacement for ArcGIS Pro and is not a full MCP server. It is an ArcGIS Pro
Add-in that writes the current ArcGIS Pro state to a local JSON file. MCP tool calls, ArcPy execution,
and AI client integration can be handled by a separate MCP server.

## What It Can Do

The current version is useful for:

- exporting the current ArcGIS Pro project name, path, home folder, and default geodatabase
- exporting the active map view, view type, and camera information
- exporting maps and scenes in the project
- exporting layer names, layer types, visibility, data sources, broken-source hints, and selection counts
- exporting standalone tables, their data sources, and selection counts
- adding an **Export State** button under **Add-In > Codex Bridge** in ArcGIS Pro
- providing a stable input state file for MCP/ArcPy workflows
- helping AI decide whether to inspect selected, visible, or all feature layers first

## What It Is Not For

The current version is not intended to:

- replace the ArcGIS Pro graphical interface
- be exposed directly to the public internet
- modify production data without supervision
- work as a general-purpose local file manager
- run geoprocessing tools such as Buffer, Clip, or Merge by itself
- run as a standalone MCP server

Its role is to export the current ArcGIS Pro state, not to act as a complete desktop assistant or remote GIS service.

## How It Works

After the Add-in is loaded, it creates the state directory and exports state roughly every two seconds:

```text
ArcGIS Pro
  -> ArcGIS Realtime Bridge Add-in
  -> arcgis_current_state.json
  -> MCP workflow / Python script / AI client
```

You can also click **Add-In > Codex Bridge > Export State** in ArcGIS Pro to export immediately.

Default state file:

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\arcgis_current_state.json
```

You can override the output directory with:

```powershell
$env:ARCGIS_REALTIME_BRIDGE_STATE_DIR = "D:\gis-bridge-state"
```

The optional MCP workflow reads the same directory.

## Requirements

Please make sure you have:

- Windows
- ArcGIS Pro 3.6 or a compatible version
- ArcGIS Pro SDK for .NET
- Visual Studio 2022
- .NET 8 SDK

You can read the source without the ArcGIS Pro SDK. Building the `.esriAddinX` package requires the SDK and ArcGIS Pro assemblies.

## Quick Start

### Step 1: Get the project

Clone or download this project, then enter the project directory:

```powershell
cd arcgis-realtime-bridge-addin
```

### Step 2: Build the Add-in

If ArcGIS Pro is installed in the default location, build with Visual Studio or MSBuild:

```powershell
msbuild .\ArcGISRealtimeBridge\ArcGISRealtimeBridge.csproj `
  /p:Configuration=Debug `
  /p:Platform="Any CPU"
```

If ArcGIS Pro is installed elsewhere, pass the install directory:

```powershell
msbuild .\ArcGISRealtimeBridge\ArcGISRealtimeBridge.csproj `
  /p:Configuration=Debug `
  /p:Platform="Any CPU" `
  /p:ArcGISProInstallDir="D:\ArcGIS\Pro"
```

The generated Add-in package is usually:

```text
ArcGISRealtimeBridge\bin\Any CPU\Debug\net8.0-windows\ArcGISRealtimeBridge.esriAddinX
```

### Step 3: Install the Add-in

Double-click the generated `.esriAddinX` file and follow the ArcGIS Pro Add-In installation prompt.

Then start or restart ArcGIS Pro.

### Step 4: Open an ArcGIS Pro project

Open any `.aprx` project. The Add-in starts exporting state automatically after it loads.

You can also trigger an export manually:

```text
Add-In -> Codex Bridge -> Export State
```

### Step 5: Check the state file

By default, check:

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\arcgis_current_state.json
```

If you set `ARCGIS_REALTIME_BRIDGE_STATE_DIR`, check that directory instead.

## What Is in the JSON

`arcgis_current_state.json` mainly contains:

- `schema_version`: state schema version
- `generated_at`: generation time
- `trigger`: export trigger, such as `startup`, `timer`, or `button`
- `status`: export status, usually `ok`
- `project`: current project information
- `active_view`: current active view and camera
- `maps`: maps, scenes, layers, and tables in the project

Layer information includes:

- layer name
- layer URI
- layer type
- visibility
- data source path
- broken-source hint
- selection count

This helps AI clients or external scripts understand the current ArcGIS Pro context.

## Optional MCP Workflow

This repository includes an optional workflow:

```text
mcp_workflows\inspect_current_state.py
```

It:

1. reads `arcgis_current_state.json`
2. finds feature layers
3. chooses target layers automatically
4. uses ArcPy `Describe`, `GetCount`, and `ListFields` to inspect data sources
5. writes `mcp_linked_result.json`

Target selection rule:

1. inspect feature layers with selected features first
2. if nothing is selected, inspect visible feature layers
3. if nothing is visible, inspect all feature layers with data sources

Result file:

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\mcp_linked_result.json
```

The workflow is designed to be executed through an ArcPy-capable MCP server, such as:

https://github.com/Sangwxx/ArcGIS-Pro-Bridge-MCP-Server

This repository does not include or redistribute that project's source code.

## Relationship to MCP Servers

The most common confusion is that this project is not an MCP server.

Recommended combination:

```text
ArcGIS Realtime Bridge Add-in
  Responsibility: export live ArcGIS Pro state from inside ArcGIS Pro

ArcGIS Pro Bridge MCP Server
  Responsibility: expose MCP tools to AI clients and run code in an ArcPy environment

AI client
  Responsibility: read tool results, generate analysis steps, and coordinate ArcPy workflows
```

If you only install an MCP server, the AI may not know which layers are selected in the live ArcGIS Pro UI.

If you only install this Add-in, it exports JSON but does not expose MCP tools by itself.

Used together, the AI can read live state first, then decide which data to inspect or process next.

## Common Misunderstandings

### 1. This Add-in is not a standalone desktop app

It must be installed into ArcGIS Pro and runs with ArcGIS Pro.

### 2. The JSON file is not a command-line command

`arcgis_current_state.json` is structured state for scripts, MCP workflows, or AI clients. It is not something to paste into PowerShell.

### 3. The state file may contain local paths

The exported JSON can contain project paths, layer data source paths, and geodatabase paths. Review it before sharing logs or state files publicly.

### 4. You cannot build it without the ArcGIS Pro SDK

The source can be read anywhere, but building the Add-in requires ArcGIS Pro SDK and ArcGIS Pro assemblies.

## FAQ

### I cannot find the state JSON

Check whether:

- ArcGIS Pro has been restarted
- the Add-in is installed and enabled
- an ArcGIS Pro project is open
- **Export State** has been clicked at least once
- `ARCGIS_REALTIME_BRIDGE_STATE_DIR` points to a custom directory

### The state file is not updating

Try:

- restarting ArcGIS Pro
- clicking **Export State** manually
- checking whether ArcGIS Pro disabled the Add-in
- checking write permissions for the output directory

### Build fails with missing ArcGIS namespaces

This usually means the ArcGIS Pro SDK or ArcGIS Pro DLLs were not found.

Try:

- confirming ArcGIS Pro is installed
- confirming ArcGIS Pro SDK for .NET is installed
- passing `/p:ArcGISProInstallDir="your ArcGIS Pro install directory"`
- building from Visual Studio 2022

### The MCP workflow cannot find arcpy

`mcp_workflows\inspect_current_state.py` must run in a Python environment where ArcPy is available.

Use ArcGIS Pro Bridge MCP Server or the Python environment bundled with ArcGIS Pro.

### A layer is marked as broken

If a layer has no data source and is not a group layer, the state marks it as likely broken. Common causes include:

- moved data files
- changed geodatabase paths
- disconnected network drives
- unavailable SDE connections

## Local Check

This repository provides a small check script:

```powershell
.\check_repo.ps1
```

It checks for common local paths accidentally committed to the repository and compiles the optional MCP workflow.

This is not a full build. A full build still requires the ArcGIS Pro SDK.

## Security Notes

This project exports local ArcGIS Pro state. Please:

- do not expose the state directory directly to the public internet
- do not publicly share JSON files containing sensitive data source paths
- do not let AI modify production data without confirmation
- back up important data before running write operations
- expose MCP/ArcPy execution only to trusted clients

## Open Source

- License: [MIT](LICENSE)
- Notice: [NOTICE](NOTICE)

ArcGIS Pro and ArcPy are Esri products. This project is not affiliated with or endorsed by Esri.
