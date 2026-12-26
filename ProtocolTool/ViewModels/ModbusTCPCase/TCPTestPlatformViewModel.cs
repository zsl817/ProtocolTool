using ModbusTCPLib;
using ProtocolTool.Models;
using ProtocolTool.Mvvm;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using thinger.DataConvertLib;
using DataFormat = thinger.DataConvertLib.DataFormat;

namespace ProtocolTool.ViewModels.ModbusTCPCase
{
    public class TCPTestPlatformViewModel : ObservableObject
    {
        /// <summary>
        /// ModbusRTU通信对象
        /// </summary>
        private ModbusTCP modbus = new ModbusTCP();

        /// <summary>
        /// 当前连接状态
        /// </summary>
        private bool isConnected { get; set; } = false;
        private DataFormat dataFormat = DataFormat.ABCD;

        #region 默认值绑定
        //大小端
        public ObservableCollection<string> Endians { get; } = new(Enum.GetNames(typeof(DataFormat)));
        //存储区
        public ObservableCollection<string> StorageArea { get; } = new(Enum.GetNames(typeof(StoreArea)));
        //数据类型
        public ObservableCollection<string> DataTypes { get; } = new(Enum.GetNames(typeof(DataType)));
        // 日志集合
        public ObservableCollection<LogItem> Logs { get; } = new();
        private string _selectedEndian;
        public string SelectedEndian
        {
            get => _selectedEndian;
            set => SetProperty(ref _selectedEndian, value);
        }

        private string _selectedStorageArea;
        public string SelectedStorageArea
        {
            get => _selectedStorageArea;
            set => SetProperty(ref _selectedStorageArea, value);
        }

        private string _selectedDataType;
        public string SelectedDataType
        {
            get => _selectedDataType;
            set => SetProperty(ref _selectedDataType, value);
        }

        private string _iPAddress; // 默认值
        public string IPAddress
        {
            get => _iPAddress;
            set
            {
                if (_iPAddress != value)
                {
                    _iPAddress = value;
                    OnPropertyChanged();
                }
            }
        }

        private int _port; // 默认值
        public int Port
        {
            get => _port;
            set
            {
                if (_port != value)
                {
                    _port = value;
                    OnPropertyChanged();
                }
            }
        }

        private int _slaveAddress; // 默认值
        public int SlaveAddress
        {
            get => _slaveAddress;
            set
            {
                if (_slaveAddress != value)
                {
                    _slaveAddress = value; 
                    modbus.SlaveId = (byte)value;//给ModbusTCP设置站地址
                    OnPropertyChanged();
                }
            }
        }

        private int _startAddress; // 默认值
        public int StartAddress
        {
            get => _startAddress;
            set
            {
                if (_startAddress != value)
                {
                    _startAddress = value;
                    OnPropertyChanged();
                }
            }
        }

        private int _readLength; // 默认值
        public int ReadLength
        {
            get => _readLength;
            set
            {
                if (_readLength != value)
                {
                    _readLength = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand ReadCommand { get; }
        public ICommand WriteCommand { get; }
        public ICommand ClearLogsCommand { get; }
        public TCPTestPlatformViewModel()
        {
            ConnectCommand = new RelayCommand(OnConnection);
            DisconnectCommand = new RelayCommand(OnDisconnect);
            ReadCommand = new RelayCommand(OnReadData);
            ClearLogsCommand = new RelayCommand(() => Logs.Clear());
            IPAddress = "127.0.0.1";
            Port = 502;
            SlaveAddress = 1;
            StartAddress = 0;
            ReadLength = 10;
            SelectedStorageArea = StorageArea.FirstOrDefault() ?? string.Empty;
            SelectedEndian = Endians.FirstOrDefault() ?? string.Empty;
            SelectedDataType = DataTypes.FirstOrDefault() ?? string.Empty;
        }
        #region 读取按钮相关功能代码

        /// <summary>
        /// 读取数据
        /// </summary>
        private void OnReadData()
        {
            ushort start = (ushort)StartAddress;
            ushort length = (ushort)ReadLength;
            DataType dataType = (DataType)Enum.Parse(typeof(DataType), SelectedDataType, true);
            StoreArea storeArea = (StoreArea)Enum.Parse(typeof(StoreArea), SelectedStorageArea, true);
            dataFormat = (DataFormat)Enum.Parse(typeof(DataFormat), SelectedEndian, true);

            switch (dataType)
            {
                case DataType.Bool: ReadBool(storeArea, start, length); break;
                case DataType.Byte: ReadByte(storeArea, start, length); break;
                case DataType.Short: ReadShort(storeArea, start, length); break;
                case DataType.UShort: ReadUShort(storeArea, start, length); break;
                case DataType.Int: ReadInt(storeArea, start, length); break;
                case DataType.UInt: ReadUInt(storeArea, start, length); break;
                case DataType.Float: ReadFloat(storeArea, start, length); break;
                case DataType.Double: ReadDouble(storeArea, start, length); break;
                case DataType.Long: ReadLong(storeArea, start, length); break;
                case DataType.ULong: ReadULong(storeArea, start, length); break;
                case DataType.String: ReadString(storeArea, start, length); break;
                case DataType.ByteArray: ReadByteArray(storeArea, start, length); break;
                case DataType.HexString: ReadHexString(storeArea, start, length); break;
            }


        }

        private void ReadBool(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                        result = modbus.ReadOutputCoils(start, length);
                        break;
                    case StoreArea.输入线圈1x:
                        result = modbus.ReadInputCoils(start, length);
                        break;
                    case StoreArea.输出寄存器4x:
                    case StoreArea.输入寄存器3x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(BitLib.GetBitArrayFromByteArray(result, 0, length)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadByte(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                        result = modbus.ReadOutputCoils(start, length);
                        break;
                    case StoreArea.输入线圈1x:
                        result = modbus.ReadInputCoils(start, length);
                        break;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, length);
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(result), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadShort(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, length);
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(ShortLib.GetShortArrayFromByteArray(result)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadUShort(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, length);
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(UShortLib.GetUShortArrayFromByteArray(result)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadInt(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, (ushort)(length * 2));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, (ushort)(length * 2));
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(IntLib.GetIntArrayFromByteArray(result, dataFormat)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadUInt(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, (ushort)(length * 2));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, (ushort)(length * 2));
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(UIntLib.GetUIntArrayFromByteArray(result, dataFormat)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadFloat(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, (ushort)(length * 2));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, (ushort)(length * 2));
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(FloatLib.GetFloatArrayFromByteArray(result, dataFormat)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadDouble(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, (ushort)(length * 4));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, (ushort)(length * 4));
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(DoubleLib.GetDoubleArrayFromByteArray(result, dataFormat)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadLong(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, (ushort)(length * 4));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, (ushort)(length * 4));
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(LongLib.GetLongArrayFromByteArray(result, dataFormat)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadULong(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, (ushort)(length * 4));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, (ushort)(length * 4));
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(ULongLib.GetULongArrayFromByteArray(result, dataFormat)), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadString(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, length);
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(result), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadByteArray(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, length);
                        break;
                }
                if (result != null)
                {
                    AppendLog("读取成功:" + StringLib.GetStringFromValueArray(result), "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        private void ReadHexString(StoreArea storeArea, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                        AppendLog("读取失败，不支持该存储区", "Error");
                        return;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(start, length);
                        break;
                }
                if (result != null)
                {
                    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                    string hex = BitConverter.ToString(result).Replace("-", " ");
                    string textGbk = Encoding.GetEncoding(936).GetString(result).TrimEnd('\0');

                    AppendLog($"读取成功 | Hex: {hex} | GBK: {textGbk}", "Success");
                }
                else
                {
                    AppendLog("读取失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("读取失败:" + ex.Message, "Error");
            }
        }

        #endregion

        #region 写入按钮相关代码

        #endregion

        #region 连接断开按钮绑定方法
        /// <summary>
        /// 建立连接
        /// </summary>
        private void OnConnection()
        {
            try
            {
                if (isConnected)
                {
                    AppendLog("Modbus已经连接!", "Warn");
                    return;
                }
                isConnected = modbus.Connect(IPAddress, Port);
                if (isConnected)
                {
                    AppendLog("Modbus连接成功", "Success");
                }
                else
                {
                    AppendLog("Modbus连接失败", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("Modbus连接错误:" + ex.Message, "Error");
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
                    AppendLog("Modbus已经断开连接!", "Warn");
                    return;
                }
                modbus.DisConnect();
                isConnected = false;
                AppendLog("Modbus断开连接成功", "Success");

            }
            catch (Exception ex)
            {
                AppendLog("Modbus断开连接错误:" + ex.Message, "Error");
            }
        }
        #endregion

        #region 写日志方法
        /// <summary>
        /// 追加一条日志到 Result（连接日志/通信日志通用）。
        /// </summary>
        /// <param name="message"></param>
        /// <param name="category"></param>
        public void AppendLog(string message, string category = null)
        {
            var line = $"[{category}] [{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";

            // 按状态给颜色
            Brush color = category switch
            {
                "Error" => Brushes.Red,
                "Warn" => Brushes.Orange,
                "Success" => Brushes.DarkBlue
            };

            var item = new LogItem { Text = line, Color = color };

            if (Application.Current.Dispatcher.CheckAccess())
                Logs.Add(item);
            else
                Application.Current.Dispatcher.Invoke(() => Logs.Add(item));
        }
        #endregion
    }
}
