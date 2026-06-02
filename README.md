# ArcGIS Realtime Bridge Add-in

ArcGIS Realtime Bridge is a lightweight ArcGIS Pro Add-in that exports the
currently opened project state to JSON. It is intended for local AI/GIS
workflows where another process needs to understand what is open in ArcGIS Pro.

The exported state includes:

- current project name, path, home folder, and default geodatabase
- active map view and camera
- maps and scenes
- layer names, layer types, visibility, data sources, and selection counts
- standalone tables and selection counts

The Add-in refreshes the JSON roughly every two seconds while ArcGIS Pro is
running. It also adds an **Add-In** tab group named **Codex Bridge** with an
**Export State** button for manual refresh.

## Output

By default the state file is written to:

```text
%USERPROFILE%\Documents\ArcGISRealtimeBridge\state\arcgis_current_state.json
```

You can override the output folder with the environment variable:

```powershell
$env:ARCGIS_REALTIME_BRIDGE_STATE_DIR = "D:\gis-bridge-state"
```

The same environment variable is used by the optional MCP workflow.

## Requirements

- Windows
- ArcGIS Pro 3.6 or compatible
- ArcGIS Pro SDK for .NET
- Visual Studio 2022
- .NET 8 SDK

## Build

If ArcGIS Pro is installed in the default location, build normally from Visual
Studio or MSBuild.

If ArcGIS Pro is installed elsewhere, pass the install directory:

```powershell
msbuild .\ArcGISRealtimeBridge\ArcGISRealtimeBridge.csproj `
  /p:Configuration=Debug `
  /p:Platform="Any CPU" `
  /p:ArcGISProInstallDir="D:\ArcGIS\Pro"
```

The build output is an `.esriAddinX` package under the project `bin` folder.

## Optional MCP Workflow

The optional workflow is:

```text
mcp_workflows\inspect_current_state.py
```

It reads `arcgis_current_state.json`, chooses feature layers automatically, and
uses ArcPy to inspect their data sources. It is designed to be executed through
an ArcPy-capable MCP server, such as ArcGIS Pro Bridge MCP Server.

Target selection rule:

1. inspect feature layers with `selection_count > 0`
2. if nothing is selected, inspect visible feature layers
3. if nothing is visible, inspect all feature layers with a data source

The result is written to:

```text
mcp_linked_result.json
```

## Related Project

Optional MCP integration can be done with:

https://github.com/Sangwxx/ArcGIS-Pro-Bridge-MCP-Server

This repository does not include or redistribute that project's source code.

## License

MIT. See [LICENSE](LICENSE).
