import json
import math
import os
import sys
from datetime import datetime
from pathlib import Path

import arcpy


DEFAULT_STATE_DIR = Path.home() / "Documents" / "ArcGISRealtimeBridge" / "state"


def resolve_state_dir():
    if len(sys.argv) > 1:
        return Path(sys.argv[1]).expanduser()

    configured = os.environ.get("ARCGIS_REALTIME_BRIDGE_STATE_DIR")
    if configured:
        return Path(configured).expanduser()

    return DEFAULT_STATE_DIR


STATE_DIR = resolve_state_dir()
STATE_PATH = STATE_DIR / "arcgis_current_state.json"
RESULT_PATH = STATE_DIR / "mcp_linked_result.json"


def finite_number(value):
    if isinstance(value, (int, float)) and math.isfinite(value):
        return value
    return None


def layer_key(layer):
    return (layer.get("data_source") or "").lower()


def flatten_feature_layers(state):
    layers = []
    for map_state in state.get("maps", []):
        for layer in map_state.get("layers", []):
            if layer.get("type") != "FeatureLayer":
                continue
            data_source = layer.get("data_source")
            if not data_source:
                continue
            item = dict(layer)
            item["map_name"] = map_state.get("name")
            item["map_type"] = map_state.get("map_type")
            layers.append(item)
    return layers


def choose_targets(feature_layers):
    selected = [layer for layer in feature_layers if (layer.get("selection_count") or 0) > 0]
    if selected:
        return "selected_feature_layers", selected

    visible = [layer for layer in feature_layers if layer.get("is_visible") is True]
    if visible:
        return "visible_feature_layers", visible

    return "all_feature_layers", feature_layers


def describe_dataset(path):
    exists = arcpy.Exists(path)
    info = {
        "path": path,
        "exists": bool(exists),
    }
    if not exists:
        return info

    desc = arcpy.Describe(path)
    info["data_type"] = getattr(desc, "dataType", None)
    info["shape_type"] = getattr(desc, "shapeType", None)
    spatial_ref = getattr(desc, "spatialReference", None)
    info["spatial_reference"] = spatial_ref.name if spatial_ref else None
    extent = getattr(desc, "extent", None)
    if extent:
        info["extent"] = {
            "xmin": finite_number(extent.XMin),
            "ymin": finite_number(extent.YMin),
            "xmax": finite_number(extent.XMax),
            "ymax": finite_number(extent.YMax),
        }

    try:
        info["feature_count"] = int(arcpy.management.GetCount(path)[0])
    except Exception as exc:
        info["feature_count_error"] = str(exc)

    try:
        info["fields"] = [
            {"name": field.name, "type": field.type}
            for field in arcpy.ListFields(path)
        ]
    except Exception as exc:
        info["fields_error"] = str(exc)

    return info


def main():
    with STATE_PATH.open("r", encoding="utf-8-sig") as handle:
        state = json.load(handle)

    feature_layers = flatten_feature_layers(state)
    mode, targets = choose_targets(feature_layers)

    seen = set()
    unique_targets = []
    for target in targets:
        key = layer_key(target)
        if not key or key in seen:
            continue
        seen.add(key)
        unique_targets.append(target)

    inspected = []
    for target in unique_targets:
        data_source = target.get("data_source")
        dataset_info = describe_dataset(data_source)
        inspected.append({
            "map_name": target.get("map_name"),
            "layer_name": target.get("name"),
            "is_visible": target.get("is_visible"),
            "selection_count": target.get("selection_count"),
            "data_source": data_source,
            "dataset": dataset_info,
        })

    result = {
        "workflow": "arcgis_realtime_bridge_to_mcp_arcpy_inspection",
        "status": "ok",
        "generated_at": datetime.now().astimezone().isoformat(),
        "state_file": str(STATE_PATH),
        "input_state": {
            "status": state.get("status"),
            "generated_at": state.get("generated_at"),
            "project_name": (state.get("project") or {}).get("name"),
            "project_path": (state.get("project") or {}).get("path"),
            "map_count": len(state.get("maps", [])),
        },
        "decision": {
            "target_rule": mode,
            "feature_layer_count": len(feature_layers),
            "target_count": len(unique_targets),
            "reason": (
                "优先检查有选择要素的图层；如果没有选择，则检查当前可见的要素图层。"
            ),
        },
        "inspected_layers": inspected,
    }

    RESULT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with RESULT_PATH.open("w", encoding="utf-8") as handle:
        json.dump(result, handle, ensure_ascii=True, indent=2)

    print(json.dumps({
        "status": result["status"],
        "workflow": result["workflow"],
        "project_name": result["input_state"]["project_name"],
        "target_rule": result["decision"]["target_rule"],
        "target_count": result["decision"]["target_count"],
        "result_path": str(RESULT_PATH),
    }, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
