using CompanionDisplayWinUI.API;
using CompanionDisplayWinUI.ClassImplementations;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace CompanionDisplayWinUI
{
    public sealed partial class SpotifyPlayer : Page
    {
        public SpotifyPlayer()
        {
            this.InitializeComponent();
            PageCacheHandler.mediaPlayer = this;
            this.NavigationCacheMode = NavigationCacheMode.Required;
        }
        private bool FTU = true;
        private async void SpotifyBuiltin_Loaded(object sender, RoutedEventArgs e)
        {
            if (FTU)
            {
                await BrowserAPI.CreateWebviewProperly(SpotifyBuiltin, Globals.MusicProvider, true);
                FTU = !FTU;
            }
        }
        public void KillThis()
        {
            this.NavigationCacheMode = NavigationCacheMode.Disabled;
            PageCacheHandler.mediaPlayer = null;
        }
    }
}
