using CompanionDisplayWinUI.API;
using CompanionDisplayWinUI.ClassImplementations;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using System.IO;
using System.Threading;

namespace CompanionDisplayWinUI
{
    public partial class App : Application
    {
        public App()
        {
            this.UnhandledException += LogCrash;
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            WindowsStuff.SetAdmin();
            ConfigAPI.LoadGeneralConfigs();
            this.InitializeComponent();
            Thread thread = new(InitializeOBS);
            thread.Start();
            Thread thread1 = new(InitMedia);
            thread1.Start();
            Thread thread2 = new(ConfigAPI.LoadMusicConfig);
            thread2.Start();
            ConfigAPI.LoadSecConfig(DispatcherQueue.GetForCurrentThread());

        }

        private void LogCrash(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            try{
                File.WriteAllText(Globals.BlackBoxFile, e.Message + "\n" + e.Exception.StackTrace);
            } catch { }
        }

        private void InitializeOBS()
        {
            ConfigAPI.LoadOBSConfig();
            Globals.obsControls.Connect();
        }
        private void InitMedia()
        {
            Globals.StartedPlayer = true;
        }
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            StartApp();
        }
        public static void StartApp(){
            if (File.Exists(Globals.BlackBoxFile))
            {
                BlackBoxRecover safeWindow = new();
                safeWindow.Activate();
            }
            else
            {
                CommonlyAccessedInstances.m_window = new MainWindow();
                CommonlyAccessedInstances.m_window.Activate();
                try
                {
                    switch (Globals.ColorSchemeSelect)
                    {
                        case (0):
                            break;
                        case (1):
                            ThemingAPI.SetAppTheme(ElementTheme.Dark);
                            break;
                        case (2):
                            ThemingAPI.SetAppTheme(ElementTheme.Light);
                            break;
                    }
                    ThemingAPI.OverrideAccent();
                    if (Globals.FontFamily != "")
                    {
                        ThemingAPI.SetFont(new Microsoft.UI.Xaml.Media.FontFamily(Globals.FontFamily));
                    }
                }
                catch
                {
                }
            }
        }
    }
}
