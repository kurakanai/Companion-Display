using CompanionDisplayWinUI.API;
using LibreHardwareMonitor.Hardware;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CompanionDisplayWinUI.Pages.Widgets.Sensors.SharedAssets;

public sealed partial class SharedSensorLayout : UserControl
{
    public SharedSensorLayout(ISensor sensor)
    {
        InitializeComponent();
        this.sensor = sensor;
        switch (sensor.SensorType)
        {
            case SensorType.Load:
                sensorSuffix = "%";
                break;
            case SensorType.Clock:
                sensorSuffix = "MHz";
                break;
            case SensorType.Power:
                sensorSuffix = "W";
                break;
            case SensorType.SmallData:
                sensorSuffix = "MB";
                break;
            case SensorType.Factor:
                sensorSuffix = "x";
                break;
            case SensorType.Fan:
                sensorSuffix = "RPM";
                break;
            case SensorType.Temperature:
                sensorSuffix = "ªC";
                break;
            case SensorType.Voltage:
                sensorSuffix = "V";
                break;
        }
        if (sensor.Name.Length > 10){
            SensorNameTextBox.Text = sensor.Name[..10] + "...";
        }
        else{
            SensorNameTextBox.Text = sensor.Name;
        }
        needsExtraPrecision = sensorSuffix == "V";
    }
    private string sensorSuffix;
    ISensor sensor;
    public bool needsExtraPrecision;
    public double lastValue;
    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        HardwareMonitorAPI.UpdateSensorValueEvent += UpdateUI;
    }
    public void Page_Unloaded(object _1, RoutedEventArgs _2)
    {
        HardwareMonitorAPI.UpdateSensorValueEvent -= UpdateUI;
    }
    private void UpdateUI()
    {
        HardwareMonitorAPI.UpdateSensorValue(sensor, lastValue, Load, Termin, TempProgress, sensorSuffix, DispatcherQueue, needsExtraPrecision);
    }

}
