using System;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using NavigationSimulatorUI.Helpers;
using NavigationSimulatorUI.Models;

namespace NavigationSimulatorUI.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public FlightModel Flight { get; } = new FlightModel();
        private UdpCommunicator _udp;
        private Timer _networkTimer;
        private int _gpsSubSampler = 0;

        private bool _isSimulationRunning = false;
        public bool IsSimulationRunning
        {
            get => _isSimulationRunning;
            set
            {
                _isSimulationRunning = value;
                Notify(nameof(IsSimulationRunning));
                Notify(nameof(StartButtonVisibility));
                Notify(nameof(StopButtonVisibility));
            }
        }

        public Visibility StartButtonVisibility => IsSimulationRunning ? Visibility.Collapsed : Visibility.Visible;
        public Visibility StopButtonVisibility => IsSimulationRunning ? Visibility.Visible : Visibility.Collapsed;

        public event Action<double, double> OnGpsPointCreated;
        public event Action<double, double> OnInsPointCreated;
        public event Action<double, double> OnEstimatedPointCreated;

        public string TrueData => $"Lat: {Flight.CurrentLat:F6} | Lon: {Flight.CurrentLon:F6}\nAlt (Z): {Flight.Z:F2} m\nSpd: {Flight.Speed:F1} m/s | Head: {Flight.Heading * 180 / Math.PI:F1}°";

        private string _sensorData = "Simulation Paused";
        public string SensorData { get => _sensorData; set { _sensorData = value; Notify(nameof(SensorData)); } }

        private string _estimatedData = "Waiting for System...";
        public string EstimatedData { get => _estimatedData; set { _estimatedData = value; Notify(nameof(EstimatedData)); } }

        private string _errorData = "0.00 m";
        public string ErrorData { get => _errorData; set { _errorData = value; Notify(nameof(ErrorData)); } }

        public ICommand StartCommand { get; }
        public ICommand StopCommand { get; }

        public MainViewModel()
        {
            _udp = new UdpCommunicator(12000);
            _udp.OnMessageReceived += HandleIncomingLocation;

            StartCommand = new RelayCommand(ExecuteStart);
            StopCommand = new RelayCommand(ExecuteStop);

            _networkTimer = new Timer(NetworkSendingLoop, null, Timeout.Infinite, Timeout.Infinite);
        }

        private void ExecuteStart()
        {
            if (IsSimulationRunning) return;
            IsSimulationRunning = true;

            Flight.ResetInsTo(Flight.X, Flight.Y);
            _udp.StartListening();

            _networkTimer.Change(0, SimConstants.IMU_SEND_INTERVAL_MS);
        }

        private void ExecuteStop()
        {
            if (!IsSimulationRunning) return;
            IsSimulationRunning = false;
            _networkTimer.Change(Timeout.Infinite, Timeout.Infinite);
            _udp.StopListening();
            SensorData = "Simulation Paused";
        }

        private void NetworkSendingLoop(object state)
        {
            if (!IsSimulationRunning) return;

            // 1. שליחת חבילת IMU/INS (CSV) לפורט 11001
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // קריאה ישירה לפונקציה המובנית החדשה בתוך מודל הטיסה
            double ax = Flight.ValueNoise(Flight.AccelX, 0.05);
            double ay = Flight.ValueNoise(Flight.AccelY, 0.05);
            double az = Flight.ValueNoise(9.81, 0.1);
            double gz = Flight.ValueNoise(Flight.GyroZ, 0.01);

            string imuCsv = $"{timestamp},{ax:F4},{ay:F4},{az:F4},0.0,0.0,{gz:F4}";
            _udp.Send(imuCsv, 11001);

            // 2. תת-דגימה לשידור GPS
            _gpsSubSampler++;
            if (_gpsSubSampler >= SimConstants.GPS_SUB_SAMPLE_COUNT)
            {
                _gpsSubSampler = 0;

                var gpsLL = Flight.GetGpsLatLon();
                string gga = NmeaHelpers.CreateGga(DateTime.UtcNow, gpsLL.lat, gpsLL.lon, Flight.Z);
                string vtg = NmeaHelpers.CreateVtg(Flight.Heading, Flight.Speed);

                _udp.Send(gga, 11000);
                _udp.Send(vtg, 11000);

                var gpsXY = Flight.GetXYFromLatLon(gpsLL.lat, gpsLL.lon);

                Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    OnGpsPointCreated?.Invoke(gpsXY.x, gpsXY.y);
                    OnInsPointCreated?.Invoke(Flight.InsX, Flight.InsY);

                    Notify(nameof(TrueData));

                    double currentHz = 1000.0 / SimConstants.IMU_SEND_INTERVAL_MS;
                    double gpsSec = (SimConstants.IMU_SEND_INTERVAL_MS * SimConstants.GPS_SUB_SAMPLE_COUNT) / 1000.0;
                    SensorData = $"IMU Rate: {currentHz:F1}Hz | GPS Rate: פעם ב-{gpsSec:F1} שניות\nQueue Status: Optimal Flow";
                });
            }
        }

        private void HandleIncomingLocation(string message)
        {
            if (!IsSimulationRunning || string.IsNullOrWhiteSpace(message)) return;

            var parts = message.Trim().Split(',');
            double extractedLat = 0, extractedLon = 0;
            bool foundLat = false, foundLon = false;

            foreach (var part in parts)
            {
                if (double.TryParse(part.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
                {
                    if (!foundLat && val > 40.0 && val < 50.0) { extractedLat = val; foundLat = true; continue; }
                    if (!foundLon && val > 5.0 && val < 15.0) { extractedLon = val; foundLon = true; }
                }
            }

            if (foundLat && foundLon)
            {
                var estXY = Flight.GetXYFromLatLon(extractedLat, extractedLon);

                Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    Flight.ResetInsTo(estXY.x, estXY.y);
                    OnEstimatedPointCreated?.Invoke(estXY.x, estXY.y);

                    EstimatedData = $"Kalman Lat: {extractedLat:F6}\nKalman Lon: {extractedLon:F6}\nReal-Time Sync: Active";

                    double dx = estXY.x - Flight.X;
                    double dy = estXY.y - Flight.Y;
                    double errorMeters = Math.Sqrt(dx * dx + dy * dy);
                    ErrorData = $"{errorMeters:F2} m";
                });
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}