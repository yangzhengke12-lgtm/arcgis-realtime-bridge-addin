using ArcGIS.Desktop.Framework.Contracts;

namespace ArcGISRealtimeBridge
{
    internal class ExportNowButton : Button
    {
        protected override async void OnClick()
        {
            await Module1.Current.ExportStateAsync("button");
        }
    }
}
