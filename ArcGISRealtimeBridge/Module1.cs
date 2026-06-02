using System;
using System.IO;
using System.Threading;
using ArcGIS.Desktop.Framework;
using ArcGIS.Desktop.Framework.Contracts;

namespace ArcGISRealtimeBridge
{
    internal class Module1 : Module
    {
        private const int ExportIntervalMs = 2000;
        private Timer _timer;
        private int _isExporting;

        private static Module1 _this;

        public static Module1 Current => _this ??= (Module1)FrameworkApplication.FindModule("ArcGISRealtimeBridge_Module");

        internal static string BridgeRoot
        {
            get
            {
                var configuredRoot = Environment.GetEnvironmentVariable("ARCGIS_REALTIME_BRIDGE_STATE_DIR");
                if (!string.IsNullOrWhiteSpace(configuredRoot))
                    return configuredRoot;

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "ArcGISRealtimeBridge",
                    "state");
            }
        }

        internal static string StatePath => Path.Combine(BridgeRoot, "arcgis_current_state.json");

        protected override bool Initialize()
        {
            Directory.CreateDirectory(BridgeRoot);
            _timer = new Timer(_ => _ = ExportStateAsync("timer"), null, 1000, ExportIntervalMs);
            _ = ExportStateAsync("startup");
            return true;
        }

        internal async System.Threading.Tasks.Task ExportStateAsync(string trigger)
        {
            if (Interlocked.Exchange(ref _isExporting, 1) == 1)
                return;

            try
            {
                await StateExporter.ExportAsync(StatePath, trigger);
            }
            catch (Exception ex)
            {
                StateExporter.WriteError(StatePath, trigger, ex);
            }
            finally
            {
                Interlocked.Exchange(ref _isExporting, 0);
            }
        }

        protected override bool CanUnload()
        {
            _timer?.Dispose();
            _timer = null;
            return true;
        }
    }
}
