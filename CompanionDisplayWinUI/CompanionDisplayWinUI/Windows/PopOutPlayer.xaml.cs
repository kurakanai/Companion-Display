using CompanionDisplayWinUI.API;
using Microsoft.UI.Xaml;
using System;

namespace CompanionDisplayWinUI
{
    public sealed partial class PopOutPlayer : Window
    {
        public PopOutPlayer(Uri popoutLink)
        {
            this.InitializeComponent();
            this.ExtendsContentIntoTitleBar = true;
            link = popoutLink;
        }
        public Uri link;
        private bool FTU = true;
        private async void Player_Loaded(object sender, RoutedEventArgs e)
        {
            if (FTU)
            {
                await BrowserAPI.CreateWebviewProperly(Player, link, true);
                FTU = false;
            }
            Player.Source = link;
        }
    }
}
