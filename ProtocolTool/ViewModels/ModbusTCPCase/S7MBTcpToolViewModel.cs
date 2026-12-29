using ModbusTCPLib;
using ProtocolTool.Models.ModbusTCPCase;
using ProtocolTool.Mvvm;
using System;
using System.Buffers.Binary;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ProtocolTool.ViewModels.ModbusTCPCase
{
    public class S7MBTcpToolViewModel : ObservableObject
    {
        private readonly ModbusTCP modbus = new ModbusTCP();
        private readonly object modbusLock = new object();

        private bool isConnected;
        private CancellationTokenSource cts;

        /// <summary>
        /// 写入数据模型，集中管理写入默认值
        /// </summary>
        private readonly ModbusWriteDataModel writeData = new ModbusWriteDataModel();

        #region 读取数据显示

        public ObservableCollection<Brush> BoolBrushes { get; } =
            new ObservableCollection<Brush>
            {
                Brushes.Red, Brushes.Red, Brushes.Red,
                Brushes.Red, Brushes.Red
            };

        public ObservableCollection<int> IntValues { get; } =
            new ObservableCollection<int> { 0, 0, 0, 0, 0 };

        public ObservableCollection<string> FloatValues { get; } =
            new ObservableCollection<string>
            {
                "0.0", "0.0", "0.0", "0.0", "0.0"
            };

        public ObservableCollection<string> StringValues { get; } =
            new ObservableCollection<string>
            {
                "我是字符串", "我是字符串"
            };

        #endregion

        #region 写入输入数据

        // 整型输入：DBW2、DBW4、DBW6、DBW8、DBW10

        public string WriteInt0
        {
            get => writeData.WriteInt0;
            set
            {
                if (writeData.WriteInt0 == value) return;
                writeData.WriteInt0 = value;
                OnPropertyChanged();
            }
        }

        public string WriteInt1
        {
            get => writeData.WriteInt1;
            set
            {
                if (writeData.WriteInt1 == value) return;
                writeData.WriteInt1 = value;
                OnPropertyChanged();
            }
        }

        public string WriteInt2
        {
            get => writeData.WriteInt2;
            set
            {
                if (writeData.WriteInt2 == value) return;
                writeData.WriteInt2 = value;
                OnPropertyChanged();
            }
        }

        public string WriteInt3
        {
            get => writeData.WriteInt3;
            set
            {
                if (writeData.WriteInt3 == value) return;
                writeData.WriteInt3 = value;
                OnPropertyChanged();
            }
        }

        public string WriteInt4
        {
            get => writeData.WriteInt4;
            set
            {
                if (writeData.WriteInt4 == value) return;
                writeData.WriteInt4 = value;
                OnPropertyChanged();
            }
        }


        // 浮点输入：DBD12、DBD16、DBD20、DBD24、DBD28

        public string WriteFloat0
        {
            get => writeData.WriteFloat0;
            set
            {
                if (writeData.WriteFloat0 == value) return;
                writeData.WriteFloat0 = value;
                OnPropertyChanged();
            }
        }

        public string WriteFloat1
        {
            get => writeData.WriteFloat1;
            set
            {
                if (writeData.WriteFloat1 == value) return;
                writeData.WriteFloat1 = value;
                OnPropertyChanged();
            }
        }

        public string WriteFloat2
        {
            get => writeData.WriteFloat2;
            set
            {
                if (writeData.WriteFloat2 == value) return;
                writeData.WriteFloat2 = value;
                OnPropertyChanged();
            }
        }

        public string WriteFloat3
        {
            get => writeData.WriteFloat3;
            set
            {
                if (writeData.WriteFloat3 == value) return;
                writeData.WriteFloat3 = value;
                OnPropertyChanged();
            }
        }

        public string WriteFloat4
        {
            get => writeData.WriteFloat4;
            set
            {
                if (writeData.WriteFloat4 == value) return;
                writeData.WriteFloat4 = value;
                OnPropertyChanged();
            }
        }


        // 字符串输入：DBB32、DBB84

        public string WriteString0
        {
            get => writeData.WriteString0;
            set
            {
                if (writeData.WriteString0 == value) return;
                writeData.WriteString0 = value;
                OnPropertyChanged();
            }
        }

        public string WriteString1
        {
            get => writeData.WriteString1;
            set
            {
                if (writeData.WriteString1 == value) return;
                writeData.WriteString1 = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region 通信参数

        private string _ipAddress = "192.168.10.200";

        public string IPAddress
        {
            get => _ipAddress;
            set => SetProperty(ref _ipAddress, value);
        }

        private int _port = 502;

        public int Port
        {
            get => _port;
            set => SetProperty(ref _port, value);
        }

        #endregion

        #region 命令

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }

        public ICommand WriteIntCommand { get; }
        public ICommand WriteFloatCommand { get; }
        public ICommand WriteStringCommand { get; }

        public S7MBTcpToolViewModel()
        {
            ConnectCommand = new RelayCommand(OnConnection);
            DisconnectCommand = new RelayCommand(OnDisconnect);
            WriteIntCommand = new RelayCommand(() => OnWriteData(SiemensDataType.Int));
            WriteFloatCommand = new RelayCommand(() => OnWriteData(SiemensDataType.Float));
            WriteStringCommand = new RelayCommand(() => OnWriteData(SiemensDataType.String));
        }

        #endregion

        #region 连接与断开

        /// <summary>
        /// 建立连接
        /// </summary>
        private void OnConnection()
        {
            try
            {
                if (isConnected)
                {
                    ShowMessage("Modbus 已经连接！", "警告",
                        MessageBoxImage.Warning);
                    return;
                }

                lock (modbusLock)
                {
                    isConnected = modbus.Connect(IPAddress, Port);
                }

                if (!isConnected)
                {
                    ShowMessage("Modbus 连接失败", "错误",
                        MessageBoxImage.Error);
                    return;
                }

                cts?.Cancel();
                cts?.Dispose();

                cts = new CancellationTokenSource();
                CancellationToken token = cts.Token;

                Task.Run(() => PLCCommunication(token), token);

                ShowMessage("Modbus 连接成功", "成功",
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                isConnected = false;

                ShowMessage("Modbus 连接错误：\n" + ex.Message,
                    "错误", MessageBoxImage.Error);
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
                    ShowMessage("Modbus 已经断开连接！", "警告",
                        MessageBoxImage.Warning);
                    return;
                }

                cts?.Cancel();

                lock (modbusLock)
                {
                    modbus.DisConnect();
                    isConnected = false;
                }

                cts?.Dispose();
                cts = null;

                ShowMessage("Modbus 断开连接成功", "成功",
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowMessage("Modbus 断开连接错误：\n" + ex.Message,
                    "错误", MessageBoxImage.Error);
            }
        }

        #endregion

        #region PLC轮询读取

        private async Task PLCCommunication(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    byte[] data;

                    // 读取和写入共用同一把锁，避免同时操作Modbus对象
                    lock (modbusLock)
                    {
                        if (!isConnected)
                            break;

                        data = modbus.ReadOutputRegisters(0, 68);
                    }

                    if (data != null && data.Length >= 136)
                    {
                        bool[] bools = new bool[5];

                        for (int i = 0; i < 5; i++)
                        {
                            bools[i] = (bool)ParseSiemensData(
                                data, 0, SiemensDataType.Bool, i);
                        }

                        int[] ints = new int[5];

                        for (int i = 0; i < 5; i++)
                        {
                            ints[i] = (short)ParseSiemensData(
                                data, 2 + i * 2, SiemensDataType.Short);
                        }

                        float[] floats = new float[5];

                        for (int i = 0; i < 5; i++)
                        {
                            floats[i] = (float)ParseSiemensData(
                                data, 12 + i * 4, SiemensDataType.Float);
                        }

                        string[] strs = new string[2];

                        strs[0] = (string)ParseSiemensData(
                            data, 32, SiemensDataType.String, 50);

                        strs[1] = (string)ParseSiemensData(
                            data, 84, SiemensDataType.String, 50);

                        SetBoolValues(bools);
                        SetIntValues(ints);
                        SetFloatValues(floats);
                        SetStringValues(strs);
                    }

                    await Task.Delay(200, token);
                }
            }
            catch (OperationCanceledException)
            {
                // 正常取消轮询
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    ShowMessage("轮询通信异常：\n" + ex.Message,
                        "错误", MessageBoxImage.Error);
                }
            }
        }

        #endregion

        #region Siemens数据解析

        public object ParseSiemensData(
            byte[] data,
            int start,
            SiemensDataType type,
            int param = 0)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (start < 0 || start >= data.Length)
                throw new ArgumentOutOfRangeException(nameof(start));

            switch (type)
            {
                case SiemensDataType.Bool:

                    if (param < 0 || param > 7)
                        throw new ArgumentOutOfRangeException(nameof(param));

                    return ((data[start] >> param) & 1) == 1;

                case SiemensDataType.Byte:
                    return data[start];

                case SiemensDataType.Short:
                    return BinaryPrimitives.ReadInt16BigEndian(
                        data.AsSpan(start, 2));

                case SiemensDataType.UShort:
                    return BinaryPrimitives.ReadUInt16BigEndian(
                        data.AsSpan(start, 2));

                case SiemensDataType.Int:
                    return BinaryPrimitives.ReadInt32BigEndian(
                        data.AsSpan(start, 4));

                case SiemensDataType.UInt:
                    return BinaryPrimitives.ReadUInt32BigEndian(
                        data.AsSpan(start, 4));

                case SiemensDataType.Float:
                    return BitConverter.Int32BitsToSingle(
                        BinaryPrimitives.ReadInt32BigEndian(
                            data.AsSpan(start, 4)));

                case SiemensDataType.Double:
                    return BitConverter.Int64BitsToDouble(
                        BinaryPrimitives.ReadInt64BigEndian(
                            data.AsSpan(start, 8)));

                case SiemensDataType.Long:
                    return BinaryPrimitives.ReadInt64BigEndian(
                        data.AsSpan(start, 8));

                case SiemensDataType.ULong:
                    return BinaryPrimitives.ReadUInt64BigEndian(
                        data.AsSpan(start, 8));

                case SiemensDataType.String:
                    {
                        if (start + 2 > data.Length)
                            return string.Empty;

                        int maxLen = data[start];
                        int curLen = data[start + 1];

                        if (curLen > maxLen)
                            curLen = maxLen;

                        if (param > 0 && curLen > param)
                            curLen = param;

                        int available = data.Length - start - 2;

                        if (curLen > available)
                            curLen = available;

                        return curLen > 0
                            ? Encoding.ASCII.GetString(
                                data, start + 2, curLen)
                            : string.Empty;
                    }

                default:
                    throw new NotSupportedException(
                        $"不支持类型：{type}");
            }
        }

        #endregion


        #region 批量写入数据
        private void OnWriteData(SiemensDataType type)
        {
            if (!isConnected)
            {
                ShowMessage("请先连接PLC！", "提示", MessageBoxImage.Warning);
                return;
            }

            // 每个 case 只准备写入项：(地址, 数据)，统一在 switch 后一次 lock 写入
            var writeItems = new List<(ushort Address, object Data)>();
            string successMsg = null;
            string failMsg = null;
            string errorPrefix = null;

            switch (type)
            {
                case SiemensDataType.Byte:
                case SiemensDataType.Short:
                case SiemensDataType.UShort:
                case SiemensDataType.UInt:
                case SiemensDataType.Double:
                case SiemensDataType.Long:
                case SiemensDataType.ULong:
                case SiemensDataType.Bool:
                    return;
                case SiemensDataType.Int:
                    {
                        string[] inputValues ={WriteInt0, WriteInt1, WriteInt2, WriteInt3, WriteInt4};

                        short[] values = new short[inputValues.Length];

                        for (int i = 0; i < inputValues.Length; i++)
                        {
                            if (!short.TryParse(
                                inputValues[i],
                                NumberStyles.Integer,
                                CultureInfo.InvariantCulture,
                                out values[i]))
                            {
                                ShowMessage(
                                    $"第{i + 1}个整型数据格式错误！请输入-32768到32767之间的整数。",
                                    "输入错误",
                                    MessageBoxImage.Warning);
                                return;
                            }
                        }

                        writeItems.Add((1, values));
                        successMsg = "全部5个整型数据写入成功！";
                        failMsg = "整型数据写入失败！";
                        errorPrefix = "整型数据写入异常：\n";
                    }
                    break;

                case SiemensDataType.Float:
                    {
                        string[] inputValues ={WriteFloat0, WriteFloat1, WriteFloat2, WriteFloat3, WriteFloat4};

                        float[] values = new float[inputValues.Length];

                        for (int i = 0; i < inputValues.Length; i++)
                        {
                            if (!float.TryParse(
                                inputValues[i],
                                NumberStyles.Float,
                                CultureInfo.InvariantCulture,
                                out values[i]))
                            {
                                ShowMessage(
                                    $"第{i + 1}个浮点数据格式错误！",
                                    "输入错误",
                                    MessageBoxImage.Warning);
                                return;
                            }
                        }

                        // 5个Float，每个4字节，总共20字节
                        byte[] bytes = new byte[values.Length * 4];

                        for (int i = 0; i < values.Length; i++)
                        {
                            int bitValue = BitConverter.SingleToInt32Bits(values[i]);
                            BinaryPrimitives.WriteInt32BigEndian(
                                bytes.AsSpan(i * 4, 4), bitValue);
                        }

                        writeItems.Add((6, bytes));
                        successMsg = "全部5个浮点数据写入成功！";
                        failMsg = "浮点数据写入失败！";
                        errorPrefix = "浮点数据写入异常：\n";
                    }
                    break;

                case SiemensDataType.String:
                    {
                        string[] inputValues ={WriteString0 ?? string.Empty,WriteString1 ?? string.Empty};

                        ushort[] addresses = { 16, 42 };

                        for (int i = 0; i < inputValues.Length; i++)
                        {
                            string value = inputValues[i];

                            foreach (char c in value)
                            {
                                if (c > 127)
                                {
                                    ShowMessage(
                                        $"第{i + 1}个字符串包含非ASCII字符，请使用英文或ASCII字符！",
                                        "输入错误",
                                        MessageBoxImage.Warning);
                                    return;
                                }
                            }

                            byte[] textBytes = Encoding.ASCII.GetBytes(value);

                            if (textBytes.Length > 50)
                            {
                                ShowMessage($"第{i + 1}个字符串长度不能超过50个字节！","输入错误",MessageBoxImage.Warning);
                                return;
                            }

                            // Siemens STRING[50]格式：最大长度、当前长度、内容
                            byte[] data = new byte[52];
                            data[0] = 50;
                            data[1] = (byte)textBytes.Length;
                            Array.Copy(textBytes, 0, data, 2, textBytes.Length);

                            writeItems.Add((addresses[i], data));
                        }

                        successMsg = "全部2个字符串写入成功！";
                        failMsg = "字符串写入失败！";
                        errorPrefix = "字符串数据写入异常：\n";
                    }
                    break;

                default:
                    return;
            }

            // 统一写入点：只此一处 lock + 连接检查 + WriteMultipleRegisters
            try
            {
                bool result = true;

                lock (modbusLock)
                {
                    if (!isConnected)
                        throw new Exception("PLC连接已经断开");

                    foreach (var item in writeItems)
                    {
                        result = item.Data is short[] shorts
                            ? modbus.WriteMultipleRegisters(item.Address, shorts)
                            : modbus.WriteMultipleRegisters(item.Address, (byte[])item.Data);

                        if (!result)
                            break;
                    }
                }

                ShowMessage(
                    result ? successMsg : failMsg,
                    result ? "写入成功" : "写入失败",
                    result ? MessageBoxImage.Information : MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                ShowMessage(errorPrefix + ex.Message, "错误", MessageBoxImage.Error);
            }
        }
        #endregion


        #region 更新界面数据

        public void SetBoolValues(bool[] values)
        {
            if (values == null)
                return;

            Application.Current.Dispatcher.Invoke(() =>
            {
                for (int i = 0;
                     i < BoolBrushes.Count && i < values.Length;
                     i++)
                {
                    BoolBrushes[i] =
                        values[i] ? Brushes.Green : Brushes.Red;
                }
            });
        }

        public void SetIntValues(int[] values)
        {
            if (values == null)
                return;

            Application.Current.Dispatcher.Invoke(() =>
            {
                for (int i = 0;
                     i < IntValues.Count && i < values.Length;
                     i++)
                {
                    IntValues[i] = values[i];
                }
            });
        }

        public void SetFloatValues(float[] values)
        {
            if (values == null)
                return;

            Application.Current.Dispatcher.Invoke(() =>
            {
                for (int i = 0;
                     i < FloatValues.Count && i < values.Length;
                     i++)
                {
                    FloatValues[i] = values[i].ToString(
                        "0.###",
                        CultureInfo.InvariantCulture);
                }
            });
        }

        public void SetStringValues(string[] values)
        {
            if (values == null)
                return;

            Application.Current.Dispatcher.Invoke(() =>
            {
                for (int i = 0;
                     i < StringValues.Count && i < values.Length;
                     i++)
                {
                    StringValues[i] = values[i] ?? string.Empty;
                }
            });
        }

        #endregion

        #region 消息提示

        private void ShowMessage(
            string message,
            string title,
            MessageBoxImage icon)
        {
            if (Application.Current?.Dispatcher == null)
            {
                MessageBox.Show(
                    message,
                    title,
                    MessageBoxButton.OK,
                    icon);
                return;
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(
                    message,
                    title,
                    MessageBoxButton.OK,
                    icon);
            });
        }

        #endregion
    }
}