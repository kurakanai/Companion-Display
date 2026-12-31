using CompanionDisplayWinUI.ClassImplementations;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.Threading;

namespace CompanionDisplayWinUI.Pages.Widgets.OBS.SharedAssets;

public sealed partial class OBSUnavailableOverlay : UserControl
{
    public OBSUnavailableOverlay()
    {
        InitializeComponent();
    }
    private void Button_Tapped(object sender, TappedRoutedEventArgs _1)
    {
        Thread thread = new(Globals.obsControls.ManualConnectReq);
        thread.Start();
        System.Timers.Timer timer = new(3000) { Enabled = true };
        (sender as Button).IsEnabled = false;
        timer.Elapsed += (sender, args) =>
        {
            if (!Globals.obsControls.connectionSuccessful)
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    ReconnectBtn.IsEnabled = true;
                    ReconnectBtn.Content = AppStrings.obsConnectionFailed;
                    timer.Dispose();
                });
            }
        };
    }

}
