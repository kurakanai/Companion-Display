using CompanionDisplayWinUI.API;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;

namespace CompanionDisplayWinUI.Pages.Widgets.Twitch.SharedAssets
{
    public sealed partial class BaseTwitchWrapper : UserControl
    {
        public BaseTwitchWrapper()
        {
            InitializeComponent();
        }
        public static readonly DependencyProperty LinkProperty =
        DependencyProperty.Register(
            nameof(Link),
            typeof(string),
            typeof(BaseTwitchWrapper),
            new PropertyMetadata(""));

        public string Link
        {
            get => (string)GetValue(LinkProperty);
            set {
                SetValue(LinkProperty, value);
                InitWidget(value);
            }
        }
        private async void InitWidget(string link){
            await BrowserAPI.CreateWebviewProperly(Player, new Uri(link), false);
        }
        private void HyperlinkButton_Click(object sender, RoutedEventArgs e)
        {
            if(Player.CoreWebView2 != null){
                Player.CoreWebView2.Reload();
            }
        }

        private void HyperlinkButton_Click_1(object sender, RoutedEventArgs e)
        {
            PopOutPlayer m_window = new(Player.Source);
            m_window.Activate();
        }
    }
}
