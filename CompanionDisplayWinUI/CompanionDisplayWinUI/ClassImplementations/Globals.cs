using CompanionDisplayWinUI.API;
using LibreHardwareMonitor.Hardware;
using Microsoft.Web.WebView2.Core;
using System;

namespace CompanionDisplayWinUI.ClassImplementations
{
    static class Globals
    {
        // Base variables
        public readonly static string Version = "27.1";
        public readonly static string UpdateZip = "https://github.com/kurakanai/Companion-Display/releases/latest/download/release.zip";
        public readonly static string UpdateZipSig = "https://github.com/kurakanai/Companion-Display/releases/latest/download/release.zip.sig";
        public readonly static string UpdateString = "https://github.com/kurakanai/Companion-Display/releases/latest/download/release.txt";
        public readonly static string UpdateZipBeta = "https://github.com/kurakanai/Companion-Display/releases/download/prerelease_latest/release.zip";
        public readonly static string UpdateZipSigBeta = "https://github.com/kurakanai/Companion-Display/releases/download/prerelease_latest/release.zip.sig";
        public readonly static string UpdateStringBeta = "https://github.com/kurakanai/Companion-Display/releases/download/prerelease_latest/release.txt";
        public readonly static string PublicKeyPem = """
        -----BEGIN PUBLIC KEY-----
        MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEVsK3QUj2Dpn6mS9YINAZ5O7S5PH4
        Fpz0T6leOyqjxhIXWZ5SpoP7UfTti7qJLOBx5x/2Hfa0EVRP75fQ6akr3Q==
        -----END PUBLIC KEY-----
        """;
        public readonly static string DiscordID = "1155340829485961277";
        // Runtime variables
        public static bool IsAdmin = false;
        public static ObsControls obsControls = new();
        public static SleepTimer sleepTimer = new();
        public static ServerComponent serverComponent = new();
        public static CoreWebView2 CoreWebView2 = null;
        public static string obsIP = "ws://127.0.0.1:4455", obsPass = "";
        public static bool ClearTab = false, StartedPlayer = false, IsAllApps = false, InjectedCustomAccent = false, ImageFailed = false,
        injectedSizeChangeEvent = false;
        public static IHardware CurrentHW;
        public static TimeAPI publicTimeViewModel = new();
        public static int PiPAmount = 0;
        // App config files
        public readonly static string MediaConfigFile = "Config/MediaConfig.crlh", TimeConfigFile = "Config/TimeConfig.crlh",
        TimeConfigFileQS = "Config/TimeConfigQS.crlh", PhotoConfigFile = "Config/PhotoConfig.crlh",
        OBSConfigFile = "Config/OBSSettings.crlh", MusicSettingsFile = "Config/PlayerSettings.crlh",
        WidgetOrderFile = "Config/WidgetOrder.crlh", BlackBoxFile = "Config/BlackBox.crlh";

        // Loaded Configs
        public static int ColorSchemeSelect = 0, ColorSchemeSelectAccentR = 0, ColorSchemeSelectAccentG = 0, ColorSchemeSelectAccentB = 0,
        BackgroundColorR = 0, BackgroundColorG = 0, BackgroundColorB = 0,
        InjectCustomAccent = 0, Backdrop = 0;
        public static string BackgroundLink = "", Wallpaper = "",
        FontFamily = "";
        public static bool Blur = true, StealFocus = false, IgnoreUpdates = false, IsUpdateAvailable = false, SmartFlipToggle = false,
        IsBetaProgram = false, HideAddButton = false, LaunchOnStartup = false, LockLayout = false, OverrideColor = false,
        enableUISounds = false;
        public static double sleepModeOpacity = 10;
        public static int SleepColorR = 0, SleepColorG = 0, SleepColorB = 0, NewTabBehavior = 0;
        public static Uri SearchEngine = new("https://www.google.com"), MusicProvider = new("https://open.spotify.com");
        public static bool triggerSetup = true, useLessDemandingEffects = false, use12HourClock = false, 
        showPromo = true, disableDiscord = false;
        public static float scale = 1.0f;
    }
}
