using Microsoft.VisualBasic;
using ModbusRTULib;
using ProtocolTool.Framework;
using ProtocolTool.Models;
using ProtocolTool.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using thinger.DataConvertLib;
using DataFormat = thinger.DataConvertLib.DataFormat;

namespace ProtocolTool.ViewModels.ModbusRTUCase
{
    /// <summary>
    /// Modbus RTU 协议测试平台。
    /// 用途：对 RTU 帧（如 01 03 00 00 00 0A C5 CD）做解析 / 校验 / 构造。
    /// 后续新功能：复制本类，改 DoConvert 与相关属性即可。
    /// </summary>
    public class RTUTestPlatformViewModel : ObservableObject
    {
        /// <summary>
        /// ModbusRTU通信对象
        /// </summary>
        private ModbusRTU modbus = new ModbusRTU();

        /// <summary>
        /// 当前连接状态
        /// </summary>
        private bool isConnected { get; set; } = false;
        private DataFormat dataFormat = DataFormat.ABCD;

        #region 默认数据绑定
        //端口
        public ObservableCollection<string> PortNames { get; } = new();
        //波特率
        public ObservableCollection<int> BaudRates { get; } = new() { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
        //校验位
        public ObservableCollection<string> Parities { get; } = new(Enum.GetNames(typeof(Parity)));
        //停止位
        public ObservableCollection<string> StopBits { get; } = new(Enum.GetNames(typeof(StopBits)));
        //数据位
        public ObservableCollection<int> DataBits { get; } = new() { 5, 6, 7, 8 };
        //大小端
        public ObservableCollection<string> Endians { get; } = new(Enum.GetNames(typeof(DataFormat)));
        //存储区
        public ObservableCollection<string> StorageArea { get; } = new(Enum.GetNames(typeof(StoreArea)));
        //数据类型
        public ObservableCollection<string> DataTypes { get; } = new(Enum.GetNames(typeof(DataType)));
        // 日志集合
        public ObservableCollection<LogItem> Logs { get; } = new();
        #endregion

        #region 控件默认值绑定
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

        private string _selectedParity;
        public string SelectedParity
        {
            get => _selectedParity;
            set => SetProperty(ref _selectedParity, value);
        }

        private int _selectedDataBit;
        public int SelectedDataBit
        {
            get => _selectedDataBit;
            set => SetProperty(ref _selectedDataBit, value);
        }

        private string _selectedStopBit;
        public string SelectedStopBit
        {
            get => _selectedStopBit;
            set => SetProperty(ref _selectedStopBit, value);
        }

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

        private string _slaveAddress; // 默认值
        public string SlaveAddress
        {
            get => _slaveAddress;
            set
            {
                if (_slaveAddress != value)
                {
                    _slaveAddress = value;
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

        private string _writeData; // 默认值
        public string WriteData
        {
            get => _writeData;
            set
            {
                if (_writeData != value)
                {
                    _writeData = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        // ===== 2. 通用命令 =====
        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand ReadCommand { get; }
        public ICommand WriteCommand { get; }
        public ICommand ClearLogsCommand { get; }


        public RTUTestPlatformViewModel()
        {
            LoadPorts();
            ConnectCommand = new RelayCommand(OnConnection);
            DisconnectCommand = new RelayCommand(OnDisconnect);
            ReadCommand = new RelayCommand(OnReadData);
            WriteCommand = new RelayCommand(OnWriteData);
            ClearLogsCommand = new RelayCommand(() => Logs.Clear());
            SelectedBaud = 9600;
            SelectedParity = "None";
            SelectedDataBit = 8;
            SelectedStopBit = "One";
            SelectedEndian = "ABCD";
            SlaveAddress = "1";
            StartAddress = 0;
            ReadLength = 10;
            SelectedStorageArea = StorageArea.FirstOrDefault() ?? string.Empty;
            SelectedDataType = DataTypes.FirstOrDefault() ?? string.Empty;
        }
        #region 写入数据操作按钮绑定相关功能方法
        /// <summary>
        /// 写入数据
        /// </summary>
        private void OnWriteData()
        {
            byte slaveId = byte.Parse(SlaveAddress);
            ushort start = (ushort)StartAddress;
            ushort length = (ushort)ReadLength;
            DataType dataType = (DataType)Enum.Parse(typeof(DataType), SelectedDataType, true);
            StoreArea storeArea = (StoreArea)Enum.Parse(typeof(StoreArea), SelectedStorageArea, true);
            dataFormat = (DataFormat)Enum.Parse(typeof(DataFormat), SelectedEndian, true);

            switch (dataType)
            {
                case DataType.Bool:WriteBool(storeArea, slaveId, start, WriteData);break;
                case DataType.Byte:WriteByte(storeArea, slaveId, start, WriteData);break;
                case DataType.Short:WriteShort(storeArea, slaveId, start, WriteData);break;
                case DataType.UShort: WriteUShort(storeArea, slaveId, start, WriteData);break;
                case DataType.Int: WriteInt(storeArea, slaveId, start, WriteData); break;
                case DataType.UInt: WriteUInt(storeArea, slaveId, start, WriteData); break;
                case DataType.Float: WriteFloat(storeArea, slaveId, start, WriteData); break;
                case DataType.Double: WriteDouble(storeArea, slaveId, start, WriteData); break;
                case DataType.Long: WriteLong(storeArea, slaveId, start, WriteData); break;
                case DataType.ULong: WriteULong(storeArea, slaveId, start, WriteData); break;
                case DataType.String: WriteString(storeArea, slaveId, start, WriteData); break;
                case DataType.ByteArray: WriteByteArray(storeArea, slaveId, start, WriteData); break;
                case DataType.HexString: WriteHexString(storeArea, slaveId, start, WriteData); break;
            }

        }
        private void WriteBool(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                bool result = false;
                bool[] values = BitLib.GetBitArrayFromBitArrayString(setValue);
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:

                        if (values.Length == 1)
                        {
                            result = modbus.WriteSingleCoil(slaveId, start, values.FirstOrDefault());
                        }
                        else
                        {
                            result = modbus.WriteMultipleCoils(slaveId, start, values);
                        }
                        break;
                    case StoreArea.输入线圈1x:
                    case StoreArea.输出寄存器4x:
                    case StoreArea.输入寄存器3x:
                        AppendLog("写入失败，不支持该存储区", "Error");
                        return;
                }
                if (result)
                {
                    string valuesStr = string.Join(" ", values.Select(v => v ? "1" : "0"));
                    string mode = values.Length == 1 ? "单线圈" : "多线圈";
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={valuesStr}", "Success");
                }
                else
                {
                    AppendLog("写入失败，请检查参数是否正确", "Error");
                }

            }
            catch (Exception ex)
            {
                AppendLog("写入失败:" + ex.Message, "Error");
            }
        }
        private void WriteByte(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                bool result = false;
                string mode = string.Empty;

                // 按空格分割，按 byte 解析（限制 0~255）
                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                byte[] values = parts.Select(p => byte.Parse(p)).ToArray();

                switch (storeArea)
                {
                    case StoreArea.输出寄存器4x:
                        if (values.Length == 1)
                        {
                            // 单寄存器：byte 提升为 ushort 写入（值是 0~255）
                            result = modbus.WriteSingleRegister(slaveId, start, values[0]);
                            mode = "单寄存器";
                        }
                        else
                        {
                            // 多寄存器：每个 byte 单独作为一个寄存器值（0~255），转成 ushort[]
                            ushort[] regs = values.Select(v => (ushort)v).ToArray();
                            result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                            mode = $"多寄存器({regs.Length}个)";
                        }
                        break;

                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                    case StoreArea.输入寄存器3x:
                        AppendLog("写入失败，不支持该存储区", "Error");
                        return;
                }

                if (result)
                {
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                }
                else
                {
                    AppendLog("写入失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("写入失败:" + ex.Message, "Error");
            }
        }
        private void WriteShort(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                short[] values = ShortLib.GetShortArrayFromString(setValue);
                bool result = false;
                string mode = string.Empty;

                switch (storeArea)
                {
                    case StoreArea.输出寄存器4x:
                        if (values.Length == 1)
                        {
                            result = modbus.WriteSingleRegister(slaveId, start, values[0]);
                            mode = "单寄存器";
                        }
                        else
                        {
                            result = modbus.WriteMultipleRegisters(slaveId, start, values);
                            mode = $"多寄存器({values.Length}个)";
                        }
                        break;

                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                    case StoreArea.输入寄存器3x:
                        AppendLog("写入失败，不支持该存储区", "Error");
                        return;
                }

                if (result)
                {
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                }
                else
                {
                    AppendLog("写入失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("写入失败:" + ex.Message, "Error");
            }
        }
        private void WriteUShort(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                ushort[] values = UShortLib.GetUShortArrayFromString(setValue);
                bool result = false;
                string mode = string.Empty;

                switch (storeArea)
                {
                    case StoreArea.输出寄存器4x:
                        if (values.Length == 1)
                        {
                            result = modbus.WriteSingleRegister(slaveId, start, values[0]);
                            mode = "单寄存器";
                        }
                        else
                        {
                            result = modbus.WriteMultipleRegisters(slaveId, start, values);
                            mode = $"多寄存器({values.Length}个)";
                        }
                        break;

                    case StoreArea.输出线圈0x:
                    case StoreArea.输入线圈1x:
                    case StoreArea.输入寄存器3x:
                        AppendLog("写入失败，不支持该存储区", "Error");
                        return;
                }

                if (result)
                {
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                }
                else
                {
                    AppendLog("写入失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("写入失败:" + ex.Message, "Error");
            }
        }
        private void WriteInt(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int[] values = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!int.TryParse(parts[i], out values[i]))
                    { AppendLog($"写入失败：第 {i + 1} 个值不是有效 Int：{parts[i]}", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x){ AppendLog("写入失败，不支持该存储区", "Error"); return; }

                byte[] bytes = ByteArrayLib.GetByteArrayFromIntArray(values, dataFormat);
                ushort[] regs = UShortLib.GetUShortArrayFromByteArray(bytes);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                string mode = $"多寄存器({regs.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteUInt(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                uint[] values = new uint[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!uint.TryParse(parts[i], out values[i]))
                    { AppendLog($"写入失败：第 {i + 1} 个值不是有效 UInt：{parts[i]}", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x)
                { AppendLog("写入失败，不支持该存储区", "Error"); return; }

                byte[] bytes = ByteArrayLib.GetByteArrayFromUIntArray(values, dataFormat);
                ushort[] regs = UShortLib.GetUShortArrayFromByteArray(bytes);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                string mode = $"多寄存器({regs.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteFloat(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                float[] values = new float[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!float.TryParse(parts[i], out values[i]))
                    { AppendLog($"写入失败：第 {i + 1} 个值不是有效 Float：{parts[i]}", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x)
                { AppendLog("写入失败，不支持该存储区", "Error"); return; }

                byte[] bytes = ByteArrayLib.GetByteArrayFromFloatArray(values, dataFormat);
                ushort[] regs = UShortLib.GetUShortArrayFromByteArray(bytes);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                string mode = $"多寄存器({regs.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteDouble(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                double[] values = new double[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!double.TryParse(parts[i], out values[i]))
                    { AppendLog($"写入失败：第 {i + 1} 个值不是有效 Double：{parts[i]}", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x)
                { AppendLog("写入失败，不支持该存储区", "Error"); return; }

                byte[] bytes = ByteArrayLib.GetByteArrayFromDoubleArray(values, dataFormat);
                ushort[] regs = UShortLib.GetUShortArrayFromByteArray(bytes);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                string mode = $"多寄存器({regs.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteLong(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                long[] values = new long[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!long.TryParse(parts[i], out values[i]))
                    { AppendLog($"写入失败：第 {i + 1} 个值不是有效 Long：{parts[i]}", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x)
                { AppendLog("写入失败，不支持该存储区", "Error"); return; }

                long[] regs = LongLib.GetLongArrayFromString(setValue);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                string mode = $"多寄存器({regs.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteULong(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                string[] parts = setValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                ulong[] values = new ulong[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!ulong.TryParse(parts[i], out values[i]))
                    { AppendLog($"写入失败：第 {i + 1} 个值不是有效 ULong：{parts[i]}", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x)
                { AppendLog("写入失败，不支持该存储区", "Error"); return; }

                ulong[] regs = ULongLib.GetULongArrayFromString(setValue);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, regs);
                string mode = $"多寄存器({regs.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={string.Join(" ", values)}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteString(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrEmpty(setValue)) { AppendLog("写入失败：写入数据不能为空", "Error"); return; }

                if (storeArea != StoreArea.输出寄存器4x)
                { AppendLog("写入失败，不支持该存储区", "Error"); return; }

                // DataConvertLib：字符串 -> 字节数组
                byte[] bytes = ByteArrayLib.GetByteArrayFromString(setValue, Encoding.UTF8);
                if (bytes == null || bytes.Length == 0)
                { AppendLog("写入失败：字符串转换结果为空", "Error"); return; }

                if (bytes.Length % 2 != 0) Array.Resize(ref bytes, bytes.Length + 1);

                bool result = modbus.WriteMultipleRegisters(slaveId, start, setValue);
                string mode = $"多寄存器({setValue.Length}个)";

                if (result)
                    AppendLog($"写入成功({mode}): 起始地址={start}, 写入值={setValue}", "Success");
                else
                    AppendLog("写入失败，请检查参数是否正确", "Error");
            }
            catch (Exception ex) { AppendLog("写入失败:" + ex.Message, "Error"); }
        }
        private void WriteByteArray(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue))
                {
                    AppendLog("写入失败：写入数据不能为空", "Error");
                    return;
                }

                if (storeArea != StoreArea.输出寄存器4x)
                {
                    AppendLog("写入失败，不支持该存储区", "Error");
                    return;
                }

                // 输入按空格、逗号分隔；默认按十六进制字节解析，如 "41 42" -> 0x41, 0x42
                string[] parts = setValue.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                byte[] bytes = new byte[parts.Length];

                for (int i = 0; i < parts.Length; i++)
                {
                    string p = parts[i].Trim();
                    bool ok;

                    if (p.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    {
                        ok = byte.TryParse(
                            p.Substring(2),
                            System.Globalization.NumberStyles.HexNumber,
                            null,
                            out bytes[i]);
                    }
                    else
                    {
                        // 默认把输入当十六进制（如 41 表示 0x41）
                        ok = byte.TryParse(
                            p,
                            System.Globalization.NumberStyles.HexNumber,
                            null,
                            out bytes[i]);
                    }

                    if (!ok)
                    {
                        AppendLog($"写入失败：第 {i + 1} 个字节格式不正确：{p}", "Error");
                        return;
                    }
                }

                // 寄存器是 2 字节，奇数长度补 0x00
                if (bytes.Length % 2 != 0)
                    Array.Resize(ref bytes, bytes.Length + 1);

                ushort registerCount = (ushort)(bytes.Length / 2);
                if (registerCount == 0)
                {
                    AppendLog("写入失败：字节数不能为0", "Error");
                    return;
                }

                // 直接调用你贴出的原始字节数组重载
                bool result = modbus.WriteMultipleRegisters(slaveId, start, registerCount, bytes);
                string mode = $"多寄存器({registerCount}个)";

                if (result)
                {
                    AppendLog(
                        $"写入成功({mode}): 起始地址={start}, 写入值={BitConverter.ToString(bytes).Replace("-", " ")}",
                        "Success");
                }
                else
                {
                    AppendLog("写入失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("写入失败:" + ex.Message, "Error");
            }
        }
        private void WriteHexString(StoreArea storeArea, byte slaveId, ushort start, string setValue)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(setValue))
                {
                    AppendLog("写入失败：写入数据不能为空", "Error");
                    return;
                }

                if (storeArea != StoreArea.输出寄存器4x)
                {
                    AppendLog("写入失败，不支持该存储区", "Error");
                    return;
                }

                // 去掉空格、短横线、0x前缀
                string hex = setValue
                    .Replace(" ", "")
                    .Replace("-", "")
                    .Trim();

                if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    hex = hex.Substring(2);

                if (hex.Length == 0 || hex.Length % 2 != 0)
                {
                    AppendLog("写入失败：十六进制字符串长度必须为偶数", "Error");
                    return;
                }

                // 手动解析十六进制字符串 -> byte[]
                byte[] bytes = new byte[hex.Length / 2];
                for (int i = 0; i < bytes.Length; i++)
                {
                    string byteStr = hex.Substring(i * 2, 2);
                    if (!byte.TryParse(
                            byteStr,
                            System.Globalization.NumberStyles.HexNumber,
                            null,
                            out bytes[i]))
                    {
                        AppendLog($"写入失败：第 {i + 1} 个字节格式不正确：{byteStr}", "Error");
                        return;
                    }
                }

                ushort registerCount = (ushort)(bytes.Length / 2);
                if (registerCount == 0)
                {
                    AppendLog("写入失败：至少需要 2 个十六进制字符（1个寄存器）", "Error");
                    return;
                }

                // 直接调用原始字节重载，不再用 UShortLib
                bool result = modbus.WriteMultipleRegisters(slaveId, start, registerCount, bytes);
                string mode = $"多寄存器({registerCount}个)";

                if (result)
                {
                    AppendLog(
                        $"写入成功({mode}): 起始地址={start}, 写入值={hex}",
                        "Success");
                }
                else
                {
                    AppendLog("写入失败，请检查参数是否正确", "Error");
                }
            }
            catch (Exception ex)
            {
                AppendLog("写入失败:" + ex.Message, "Error");
            }
        }
        #endregion

        #region 读取数据操作按钮绑定相关功能方法

        /// <summary>
        /// 读取数据
        /// </summary>
        private void OnReadData()
        {
            byte slaveId = byte.Parse(SlaveAddress);
            ushort start = (ushort)StartAddress;
            ushort length = (ushort)ReadLength;
            DataType dataType = (DataType)Enum.Parse(typeof(DataType), SelectedDataType, true);
            StoreArea storeArea = (StoreArea)Enum.Parse(typeof(StoreArea), SelectedStorageArea, true);
            dataFormat = (DataFormat)Enum.Parse(typeof(DataFormat), SelectedEndian, true);

            switch (dataType)
            {
                case DataType.Bool:
                    ReadBool(storeArea, slaveId, start, length);
                    break;
                case DataType.Byte:
                    ReadByte(storeArea, slaveId, start, length);
                    break;
                case DataType.Short:
                    ReadShort(storeArea, slaveId, start, length);
                    break;
                case DataType.UShort:
                    ReadUShort(storeArea, slaveId, start, length);
                    break;
                case DataType.Int:
                    ReadInt(storeArea, slaveId, start, length);
                    break;
                case DataType.UInt:
                    ReadUInt(storeArea, slaveId, start, length);
                    break;
                case DataType.Float:
                    ReadFloat(storeArea, slaveId, start, length);
                    break;
                case DataType.Double:
                    ReadDouble(storeArea, slaveId, start, length);
                    break;
                case DataType.Long:
                    ReadLong(storeArea, slaveId, start, length);
                    break;
                case DataType.ULong:
                    ReadULong(storeArea, slaveId, start, length);
                    break;
                case DataType.String:
                    ReadString(storeArea, slaveId, start, length);
                    break;
                case DataType.ByteArray:
                    ReadByteArray(storeArea, slaveId, start, length);
                    break;
                case DataType.HexString:
                    ReadHexString(storeArea, slaveId, start, length);
                    break;
            }

        }

        #region 读取bool
        private void ReadBool(StoreArea storeArea, byte slaveId, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                        result = modbus.ReadOutputCoils(slaveId, start, length);
                        break;
                    case StoreArea.输入线圈1x:
                        result = modbus.ReadInputCoils(slaveId, start, length);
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
        #endregion

        #region 读取字节
        private void ReadByte(StoreArea storeArea, byte slaveId, ushort start, ushort length)
        {
            try
            {
                byte[] result = null;
                switch (storeArea)
                {
                    case StoreArea.输出线圈0x:
                        result = modbus.ReadOutputCoils(slaveId, start, length);
                        break;
                    case StoreArea.输入线圈1x:
                        result = modbus.ReadInputCoils(slaveId, start, length);
                        break;
                    case StoreArea.输出寄存器4x:
                        result = modbus.ReadOutputRegisters(slaveId, start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, length);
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
        #endregion

        #region 读取Short
        private void ReadShort(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, length);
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
        #endregion

        #region 读取UShort
        private void ReadUShort(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, length);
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
        #endregion

        #region 读取Int
        private void ReadInt(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, (ushort)(length * 2));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, (ushort)(length * 2));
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
        #endregion

        #region 读取UInt
        private void ReadUInt(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, (ushort)(length * 2));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, (ushort)(length * 2));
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
        #endregion

        #region 读取Float
        private void ReadFloat(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, (ushort)(length * 2));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, (ushort)(length * 2));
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
        #endregion

        #region 读取Double
        private void ReadDouble(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, (ushort)(length * 4));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, (ushort)(length * 4));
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
        #endregion

        #region 读取Long
        private void ReadLong(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, (ushort)(length * 4));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, (ushort)(length * 4));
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
        #endregion

        #region 读取ULong
        private void ReadULong(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, (ushort)(length * 4));
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, (ushort)(length * 4));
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
        #endregion

        #region 读取String
        private void ReadString(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, length);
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
        #endregion

        #region 读取ByteArray
        private void ReadByteArray(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, length);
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
        #endregion

        #region 读取HexString
        private void ReadHexString(StoreArea storeArea, byte slaveId, ushort start, ushort length)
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
                        result = modbus.ReadOutputRegisters(slaveId, start, length);
                        break;
                    case StoreArea.输入寄存器3x:
                        result = modbus.ReadInputRegisters(slaveId, start, length);
                        break;
                }
                if (result != null)
                {
                    string hex = BitConverter.ToString(result).Replace("-", " ");
                    // 如果不需要空格，用 Replace("-", "")
                    AppendLog("读取成功:" + hex, "Success");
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

        #endregion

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
                Parity parity = (Parity)Enum.Parse(typeof(Parity), SelectedParity, true);
                StopBits stopBits = (StopBits)Enum.Parse(typeof(StopBits), SelectedStopBit, true);
                if (stopBits == System.IO.Ports.StopBits.None)
                    stopBits = System.IO.Ports.StopBits.One;
                isConnected = modbus.Connect(SelectedPort, SelectedBaud, parity, SelectedDataBit, stopBits);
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

        public void LoadPorts()
        {
            PortNames.Clear();
            foreach (var p in SerialPort.GetPortNames())
                PortNames.Add(p);
            SelectedPort = PortNames.FirstOrDefault() ?? string.Empty;
        }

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
    }
}