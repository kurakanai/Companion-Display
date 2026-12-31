using CompanionDisplayWinUI.API;
using CompanionDisplayWinUI.AppDesign.ArduinoElements;
using Microsoft.UI.Xaml.Controls;

namespace CompanionDisplayWinUI
{
    public sealed partial class MusixmatchIntegrationProto : Page
    {
        public MusixmatchIntegrationProto()
        {
            this.InitializeComponent();
        }

        private ArduinoAPI arduinoFunctionality;

        private void Button_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            arduinoFunctionality.ConnectAndStream();
        }

        private void Content_Loaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            ContentAR.Navigate(typeof(ArduinoInterfaceHomePage));
            arduinoFunctionality = new ArduinoAPI(ContentAR, "COM9");
        }

        private void Button_Click_1(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            throw new System.Exception();
        }
    }
}
