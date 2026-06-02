using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using ArcGIS.Desktop.Core;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;

namespace ArcGISRealtimeBridge
{
    internal static class StateExporter
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        internal static async Task ExportAsync(string outputPath, string trigger)
        {
            var snapshot = await QueuedTask.Run(() => BuildSnapshot(trigger));
            WriteJsonAtomic(outputPath, snapshot);
        }

        internal static void WriteError(string outputPath, string trigger, Exception exception)
        {
            var state = new BridgeState
            {
                SchemaVersion = 1,
                GeneratedAt = DateTimeOffset.Now,
                Trigger = trigger,
                Status = "error",
                Error = exception.ToString()
            };
            WriteJsonAtomic(outputPath, state);
        }

        private static BridgeState BuildSnapshot(string trigger)
        {
            var activeView = MapView.Active;
            var project = Project.Current;
            var state = new BridgeState
            {
                SchemaVersion = 1,
                GeneratedAt = DateTimeOffset.Now,
                Trigger = trigger,
                Status = "ok",
                Project = new ProjectState
                {
                    Name = project?.Name,
                    Path = project?.URI,
                    HomeFolder = project?.HomeFolderPath,
                    DefaultGeodatabase = project?.DefaultGeodatabasePath,
                    IsDirty = project?.HasEdits
                },
                ActiveView = activeView == null ? null : new ActiveViewState
                {
                    Caption = activeView.Map?.Name,
                    MapName = activeView.Map?.Name,
                    MapUri = activeView.Map?.URI,
                    ViewType = activeView.ViewingMode.ToString(),
                    Camera = CameraState.From(activeView.Camera)
                },
                Maps = new List<MapState>()
            };

            var maps = project?.GetItems<MapProjectItem>()
                .Select(item => item.GetMap())
                .Where(map => map != null)
                .ToList() ?? new List<Map>();

            foreach (var map in maps)
            {
                var mapState = new MapState
                {
                    Name = map.Name,
                    Uri = map.URI,
                    MapType = map.MapType.ToString(),
                    SpatialReference = map.SpatialReference?.Name,
                    SelectionCount = Safe(() => map.SelectionCount),
                    Layers = new List<LayerState>(),
                    Tables = new List<TableState>()
                };

                foreach (var layer in map.GetLayersAsFlattenedList())
                    mapState.Layers.Add(BuildLayerState(layer));

                foreach (var table in map.GetStandaloneTablesAsFlattenedList())
                    mapState.Tables.Add(BuildTableState(table));

                state.Maps.Add(mapState);
            }

            return state;
        }

        private static LayerState BuildLayerState(Layer layer)
        {
            var state = new LayerState
            {
                Name = layer.Name,
                Uri = layer.URI,
                Type = layer.GetType().Name,
                IsVisible = Safe(() => layer.IsVisible),
                DataSource = Safe(() => layer.GetPath()?.LocalPath)
            };

            state.IsBroken = string.IsNullOrWhiteSpace(state.DataSource) && layer is not GroupLayer;

            if (layer is BasicFeatureLayer featureLayer)
                state.SelectionCount = Safe(() => featureLayer.SelectionCount);

            return state;
        }

        private static TableState BuildTableState(StandaloneTable table)
        {
            return new TableState
            {
                Name = table.Name,
                Uri = table.URI,
                Type = table.GetType().Name,
                DataSource = Safe(() => table.GetPath()?.LocalPath),
                SelectionCount = Safe(() => table.SelectionCount)
            };
        }

        private static T Safe<T>(Func<T> getter)
        {
            try
            {
                return getter();
            }
            catch
            {
                return default;
            }
        }

        private static void WriteJsonAtomic(string outputPath, BridgeState state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var tempPath = outputPath + ".tmp";
            var json = JsonSerializer.Serialize(state, JsonOptions);
            File.WriteAllText(tempPath, json);

            if (File.Exists(outputPath))
                File.Replace(tempPath, outputPath, null);
            else
                File.Move(tempPath, outputPath);
        }
    }

    internal sealed class BridgeState
    {
        [JsonPropertyName("schema_version")]
        public int SchemaVersion { get; set; }

        [JsonPropertyName("generated_at")]
        public DateTimeOffset GeneratedAt { get; set; }

        [JsonPropertyName("trigger")]
        public string Trigger { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; }

        [JsonPropertyName("project")]
        public ProjectState Project { get; set; }

        [JsonPropertyName("active_view")]
        public ActiveViewState ActiveView { get; set; }

        [JsonPropertyName("maps")]
        public List<MapState> Maps { get; set; }
    }

    internal sealed class ProjectState
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("path")]
        public string Path { get; set; }

        [JsonPropertyName("home_folder")]
        public string HomeFolder { get; set; }

        [JsonPropertyName("default_geodatabase")]
        public string DefaultGeodatabase { get; set; }

        [JsonPropertyName("is_dirty")]
        public bool? IsDirty { get; set; }
    }

    internal sealed class ActiveViewState
    {
        [JsonPropertyName("caption")]
        public string Caption { get; set; }

        [JsonPropertyName("map_name")]
        public string MapName { get; set; }

        [JsonPropertyName("map_uri")]
        public string MapUri { get; set; }

        [JsonPropertyName("view_type")]
        public string ViewType { get; set; }

        [JsonPropertyName("camera")]
        public CameraState Camera { get; set; }
    }

    internal sealed class CameraState
    {
        [JsonPropertyName("x")]
        public double? X { get; set; }

        [JsonPropertyName("y")]
        public double? Y { get; set; }

        [JsonPropertyName("z")]
        public double? Z { get; set; }

        [JsonPropertyName("scale")]
        public double? Scale { get; set; }

        [JsonPropertyName("heading")]
        public double? Heading { get; set; }

        [JsonPropertyName("pitch")]
        public double? Pitch { get; set; }

        [JsonPropertyName("roll")]
        public double? Roll { get; set; }

        [JsonPropertyName("spatial_reference")]
        public string SpatialReference { get; set; }

        public static CameraState From(Camera camera)
        {
            if (camera == null)
                return null;

            return new CameraState
            {
                X = Finite(camera.X),
                Y = Finite(camera.Y),
                Z = Finite(camera.Z),
                Scale = Finite(camera.Scale),
                Heading = Finite(camera.Heading),
                Pitch = Finite(camera.Pitch),
                Roll = Finite(camera.Roll),
                SpatialReference = camera.SpatialReference?.Name
            };
        }

        private static double? Finite(double value)
        {
            return double.IsFinite(value) ? value : null;
        }
    }

    internal sealed class MapState
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("uri")]
        public string Uri { get; set; }

        [JsonPropertyName("map_type")]
        public string MapType { get; set; }

        [JsonPropertyName("spatial_reference")]
        public string SpatialReference { get; set; }

        [JsonPropertyName("selection_count")]
        public int SelectionCount { get; set; }

        [JsonPropertyName("layers")]
        public List<LayerState> Layers { get; set; }

        [JsonPropertyName("tables")]
        public List<TableState> Tables { get; set; }
    }

    internal sealed class LayerState
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("uri")]
        public string Uri { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("is_visible")]
        public bool IsVisible { get; set; }

        [JsonPropertyName("is_broken")]
        public bool IsBroken { get; set; }

        [JsonPropertyName("data_source")]
        public string DataSource { get; set; }

        [JsonPropertyName("selection_count")]
        public long? SelectionCount { get; set; }
    }

    internal sealed class TableState
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("uri")]
        public string Uri { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("data_source")]
        public string DataSource { get; set; }

        [JsonPropertyName("selection_count")]
        public long? SelectionCount { get; set; }
    }
}
