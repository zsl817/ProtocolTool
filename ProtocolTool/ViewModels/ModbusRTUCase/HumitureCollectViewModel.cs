using ModbusRTULib;
using ProtocolTool.Models;
using ProtocolTool.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ProtocolTool.ViewModels.ModbusRTUCase
{
    public class HumitureCollectViewModel : ObservableObject
    {
        /// <summary>
        /// ModbusRTU通信对象
        /// </summary>
        private ModbusRTU modbus = new ModbusRTU();

        /// <summary>
        /// 当前连接状态
        /// </summary>
        private bool isConnected { get; set; } = false;

        private CancellationTokenSource cts;
        public ObservableCollection<string> PortNames { get; } = new();
        public ObservableCollection<int> BaudRates { get; } = new() { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
        // 日志集合
        public ObservableCollection<LogItem> Logs { get; } = new();

        // 四个温湿度模块展示项
        public ObservableCollection<HumitureDisplayItem> HumitureItems { get; } = new();

        #region 默认值绑定
        private string _selectedPort;
        public string SelectedPort
        {
            get => _selectedPort;
            set => SetProperty(ref _selectedPort, value);
        }

        private int _selectedBaud;
        public int SelectedBaud
        {
            get => _selectedBaud;
            set => SetProperty(ref _selectedBaud, value);
        }
        #endregion

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }

        public HumitureCollectViewModel()
        {
            ConnectCommand = new RelayCommand(OnConnection);
            DisconnectCommand = new RelayCommand(OnDisconnect);
            LoadPorts();

            SelectedBaud = 9600;

            HumitureItems.Add(new HumitureDisplayItem { Title = "温湿度模块1", Temperature = "0", Humidity = "0" });
            HumitureItems.Add(new HumitureDisplayItem { Title = "温湿度模块2", Temperature = "0", Humidity = "0" });
            HumitureItems.Add(new HumitureDisplayItem { Title = "温湿度模块3", Temperature = "0", Humidity = "0" });
            HumitureItems.Add(new HumitureDisplayItem { Title = "温湿度模块4", Temperature = "0", Humidity = "0" });
        }

        public void LoadPorts()
        {
            PortNames.Clear();
            foreach (var p in SerialPort.GetPortNames())
                PortNames.Add(p);
            SelectedPort = PortNames.FirstOrDefault() ?? string.Empty;
        }

        /// <summary>
        /// 建立连接
        /// </summary>
        private void OnConnection()
        {
            try
            {
                if (isConnected)
                {
                    AppendLog("温湿度模块已经连接!", "Warn");
                    return;
                }

                isConnected = modbus.Connect(SelectedPort, SelectedBaud, Parity.None, 8, StopBits.One);
                if (isConnected)
                {
                    AppendLog("温湿度模块连接成功", "Success");

                    cts?.Cancel();
                    cts?.Dispose();
                    cts = new CancellationTokenSource();
                    var token = cts.Token;
                    Task.Run(() => Communication(token), token);
                }
                else
                {
                    AppendLog("温湿度模块连接失败", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("温湿度模块连接错误:" + ex.Message, "Error");
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        private void OnDisconnect()
        {
            try
            {
                if (!isConnected)
                {
                    AppendLog("温湿度模块已经断开连接!", "Warn");
                    return;
                }

                cts?.Cancel();
                modbus.DisConnect();
                isConnected = false;

                cts?.Dispose();
                cts = null;

                AppendLog("温湿度模块断开连接成功", "Success");
            }
            catch (Exception ex)
            {
                AppendLog("温湿度模块断开连接错误:" + ex.Message, "Error");
            }
        }

        private async Task Communication(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (ReadStation(1, 0, token, out var hum1, out var temp1))
                        UpdateStationUi(1, hum1, temp1);

                    if (ReadStation(2, 0, token, out var hum2, out var temp2))
                        UpdateStationUi(2, hum2, temp2);

                    if (ReadStation(3, 0, token, out var hum3, out var temp3))
                        UpdateStationUi(3, hum3, temp3);

                    if (ReadStation(4, 0, token, out var hum4, out var temp4))
                        UpdateStationUi(4, hum4, temp4);

                    await Task.Delay(200, token);
                }
            }
            catch (OperationCanceledException)
            {
                // 正常取消
            }
            catch (Exception ex)
            {
                AppendLog("轮询通信异常:" + ex.Message, "Error");
            }
        }

        /// <summary>
        /// 读取指定站点并解析温湿度
        /// </summary>
        private bool ReadStation(int slaveId, int startAddress, CancellationToken token, out double humidity, out double temperature)
        {
            humidity = 0;
            temperature = 0;

            if (token.IsCancellationRequested) return false;

            try
            {
                byte[] data = modbus.ReadOutputRegisters((byte)slaveId, (ushort)startAddress, 2);
                if (data == null || data.Length != 4)
                {
                    AppendLog($"{slaveId}号站读取失败：返回数据为空或长度不正确", "Warn");
                    return false;
                }

                ushort rawHumidity = (ushort)((data[0] << 8) | data[1]);
                short rawTemperature = (short)((data[2] << 8) | data[3]);

                humidity = rawHumidity * 0.1;
                temperature = rawTemperature * 0.1;
                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                AppendLog($"{slaveId}号站读取异常:" + ex.Message, "Error");
                return false;
            }
        }

        /// <summary>
        /// 按站点号更新对应展示项
        /// </summary>
        private void UpdateStationUi(int slaveId, double humidity, double temperature)
        {
            string humStr = humidity.ToString("F1");
            string tempStr = temperature.ToString("F1");

            Application.Current.Dispatcher.Invoke(() =>
            {
                if (slaveId >= 1 && slaveId <= HumitureItems.Count)
                {
                    HumitureItems[slaveId - 1].Humidity = humStr;
                    HumitureItems[slaveId - 1].Temperature = tempStr;
                }
            });
        }

        /// <summary>
        /// 追加日志
        /// </summary>
        public void AppendLog(string message, string category = null)
        {
            var line = $"[{category}] [{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";

            Brush color = category switch
            {
                "Error" => Brushes.Red,
                "Warn" => Brushes.Orange,
                "Success" => Brushes.DarkBlue,
                _ => Brushes.Black
            };

            var item = new LogItem { Text = line, Color = color };

            if (Application.Current.Dispatcher.CheckAccess())
                Logs.Add(item);
            else
                Application.Current.Dispatcher.Invoke(() => Logs.Add(item));
        }
    }

    /// <summary>
    /// 温湿度展示项
    /// </summary>
    public class HumitureDisplayItem : ObservableObject
    {
        public string Title { get; set; }

        private string _temperature = "0";
        public string Temperature
        {
            get => _temperature;
            set
            {
                if (_temperature != value)
                {
                    _temperature = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _humidity = "0";
        public string Humidity
        {
            get => _humidity;
            set
            {
                if (_humidity != value)
                {
                    _humidity = value;
                    OnPropertyChanged();
                }
            }
        }
    }
}