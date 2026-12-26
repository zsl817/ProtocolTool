using System.IO.Ports;
using System.Text;

namespace ModbusRTULib
{
    public class ModbusRTU
    {
        #region 构造方法
        /// <summary>
        /// 构造函数
        /// </summary>
        public ModbusRTU()
        {
            serialPort = new SerialPort();
        }
        #endregion

        #region 字段或者属性
        /// <summary>
        /// 串口通信对象
        /// </summary>
        private SerialPort serialPort;

        /// <summary>读取超时时间</summary>
        public int ReadTimeOut { get; set; } = 2000;

        /// <summary>写入超时时间</summary>
        public int WriteTimeOut { get; set; } = 2000;

        /// <summary>未收到数据时的轮询休眠时间(ms)</summary>
        public int SleepTime { get; set; } = 2;

        /// <summary>等待从站首字节响应的超时时间(ms)</summary>
        public int ReceiveTimeOut { get; set; } = 500;

        /// <summary>收到数据后帧内静默窗口(ms)，超过此时间无新数据则认为帧结束</summary>
        public int FrameEndSilence { get; set; } = 50;

        /// <summary>发送前帧间延时(ms)，部分设备要求帧间隔≥3.5字符时间</summary>
        public int PreSendDelay { get; set; } = 0;

        /// <summary>接收帧长度上限（Modbus RTU 单帧最大 256 字节）</summary>
        public int MaxFrameLength { get; set; } = 256;
        /// <summary>
        /// Dtr使能标志(一般情况使用不上有些厂商配置正确连接不上可以设置为true尝试一下)
        /// </summary>
        private bool dtrEnable = false;
        public bool DtrEnable
        {
            get { return dtrEnable; }
            set
            {
                dtrEnable = value;
                this.serialPort.DtrEnable = dtrEnable;
            }
        }

        /// <summary>
        /// Rts使能标志(一般情况使用不上有些厂商配置正确连接不上可以设置为true尝试一下)
        /// </summary>
        private bool rtsEnable = false;
        public bool RrtsEnable
        {
            get { return rtsEnable; }
            set
            {
                rtsEnable = value;
                this.serialPort.RtsEnable = dtrEnable;
            }
        }

        /// <summary>串口事务锁，保证"发一帧+收一帧"不被其他线程插队</summary>
        private readonly object _ioLock = new object();
        #endregion

        #region 建立连接断开连接
        /// <summary>
        /// 建立连接
        /// </summary>
        /// <param name="protName">串口号</param>
        /// <param name="baudRate">波特率</param>
        /// <param name="parity">校验位</param>
        /// <param name="dataBit">数据位</param>
        /// <param name="stopBits">停止</param>
        /// <returns>返回bool，是否成功</returns>
        public bool Connect(string protName, int baudRate = 9600,
            Parity parity = Parity.None, int dataBit = 8, StopBits stopBits = StopBits.One)
        {
            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.Close();
            }
            serialPort = new SerialPort
            {
                PortName = protName,
                BaudRate = baudRate,
                Parity = parity,
                DataBits = dataBit,
                StopBits = stopBits,
                WriteTimeout = WriteTimeOut,
                ReadTimeout = ReadTimeOut
            };
            try
            {
                serialPort.Open();
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void DisConnect()
        {
            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.Close();
            }
        }

        #endregion

        #region 01H读取输出线圈 
        /// <summary>
        /// 读取输出线圈
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始线圈地址</param>
        /// <param name="length">长度</param>
        /// <returns>返回数据</returns>
        public byte[] ReadOutputCoils(byte slaveId, ushort start, ushort length)
        {
            //编写通信方法按照五步法来定义规范
            //第一步:拼接报文 第二步:发送报文 第三步:接收报文 第四步:验证报文 第五步:解析报文
            //从站地址+功能码+开始线圈地址+线圈数量+CRC

            // 第一步：拼接报文（0x01 读线圈）
            byte[] frame = ModbusCrc16.AppendCrc(new List<byte>
            {
                slaveId,                  // 站地址
                0x01,                     // 功能码：读线圈
                (byte)(start >> 8),       // 起始线圈地址高字节
                (byte)(start & 0xFF),     // 起始线圈地址低字节
                (byte)(length >> 8),      // 线圈数量高字节
                (byte)(length & 0xFF)     // 线圈数量低字节
            });

            // 第二步+第三步：计算期望长度并收发
            // 0x01 按位返回，每8个线圈占1字节
            int byteCount = (length + 7) / 8;
            int expectedLength = 5 + byteCount; // 站号1+功能码1+字节数1+数据N+CRC2
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return null;

            // 第四步：严格校验（合并一行）
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x01 ||
                receive[2] != byteCount ||
                !ModbusCrc16.CheckCRC(receive))
                return null;

            // 第五步：提取数据区
            byte[] data = new byte[byteCount];
            Array.Copy(receive, 3, data, 0, byteCount);
            return data;

        }
        #endregion

        #region 02H读取输入线圈 
        /// <summary>
        /// 读取输入线圈
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始线圈地址</param>
        /// <param name="length">长度</param>
        /// <returns>返回数据</returns>
        public byte[] ReadInputCoils(byte slaveId, ushort start, ushort length)
        {
            //编写通信方法按照五步法来定义规范
            //第一步:拼接报文 第二步:发送报文 第三步:接收报文 第四步:验证报文 第五步:解析报文
            //从站地址+功能码+开始线圈地址+线圈数量+CRC
            // 第一步：拼接报文（0x02 读离散输入）
            byte[] frame = ModbusCrc16.AppendCrc(new List<byte>
            {
                slaveId,                  // 站地址
                0x02,                     // 功能码
                (byte)(start >> 8),       // 起始地址高字节
                (byte)(start & 0xFF),     // 起始地址低字节
                (byte)(length >> 8),      // 数量高字节
                (byte)(length & 0xFF)     // 数量低字节
            });

            // 第二步+第三步：计算期望长度并收发
            // 0x02 按位返回，每8个点占1字节
            int byteCount = (length + 7) / 8;
            int expectedLength = 5 + byteCount; // 地址1+功能码1+字节数1+数据N+CRC2
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return null;

            // 第四步：严格校验（合并一行）
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x02 ||
                receive[2] != byteCount ||
                !ModbusCrc16.CheckCRC(receive))
                return null;

            // 第五步：提取数据区
            byte[] data = new byte[byteCount];
            Array.Copy(receive, 3, data, 0, byteCount);
            return data;
        }
        #endregion

        #region 03H读取输出寄存器
        /// <summary>
        /// 读取输出寄存器
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">开始寄存器地址</param>
        /// <param name="length">长度</param>
        /// <returns>返回数据</returns>
        public byte[] ReadOutputRegisters(byte slaveId, ushort start, ushort length)
        {
            // 1. 组装请求报文（0x03 读保持寄存器）
            byte[] frame = ModbusCrc16.AppendCrc(new List<byte>
            {
                slaveId,                  // 站地址
                0x03,                     // 功能码：读保持寄存器
                (byte)(start >> 8),       // 起始地址高字节
                (byte)(start & 0xFF),     // 起始地址低字节
                (byte)(length >> 8),      // 寄存器数量高字节
                (byte)(length & 0xFF)     // 寄存器数量低字节
            });

            // 2. 计算期望返回长度（0x03：每个寄存器2字节）
            int byteCount = length * 2;
            int expectedLength = 5 + byteCount; // 地址1 + 功能码1 + 字节数1 + 数据 + CRC2

            // 3. 收发并一次性校验
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return null;

            // 4. 合并校验：长度 + 地址 + 功能码 + 字节数 + CRC
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x03 ||
                receive[2] != byteCount ||
                !ModbusCrc16.CheckCRC(receive))
                return null;

            // 5. 直接提取数据区（去掉 3字节头 + 2字节CRC）
            byte[] result = new byte[byteCount];
            Array.Copy(receive, 3, result, 0, byteCount);
            return result;
        }
        #endregion

        #region 04H读取输入寄存器
        /// <summary>
        /// 读取输入寄存器
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="length">长度</param>
        /// <returns>返回数据</returns>
        public byte[] ReadInputRegisters(byte slaveId, ushort start, ushort length)
        {
            // 第一步：拼接报文（0x04 读输入寄存器）
            byte[] frame = ModbusCrc16.AppendCrc(new List<byte>
            {
                slaveId,                  // 站地址
                0x04,                     // 功能码：读输入寄存器
                (byte)(start >> 8),       // 起始地址高字节
                (byte)(start & 0xFF),     // 起始地址低字节
                (byte)(length >> 8),      // 寄存器数量高字节
                (byte)(length & 0xFF)     // 寄存器数量低字节
            });

            // 第二步+第三步：计算期望长度并收发
            // 0x04：每个寄存器2字节
            int byteCount = length * 2;
            int expectedLength = 5 + byteCount; // 地址1+功能码1+字节数1+数据N+CRC2
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return null;
            // 第四步：严格校验（合并一行）
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x04 ||
                receive[2] != byteCount ||
                !ModbusCrc16.CheckCRC(receive))
                return null;

            // 第五步：提取数据区
            byte[] data = new byte[byteCount];
            Array.Copy(receive, 3, data, 0, byteCount);
            return data;
        }
        #endregion

        #region 05H预置单线圈
        /// <summary>
        /// 预置单线圈
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="address">线圈地址</param>
        /// <param name="value">线圈值（true=ON，false=OFF）</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleCoil(byte slaveId, ushort address, bool value)
        {
            // 第一步：拼接报文（0x05 写单线圈）
            // 线圈值：0xFF00 表示 ON，0x0000 表示 OFF
            byte[] frame = ModbusCrc16.AppendCrc(new List<byte>
            {
                slaveId,                  // 站地址
                0x05,                     // 功能码：写单线圈
                (byte)(address >> 8),     // 线圈地址高字节
                (byte)(address & 0xFF),   // 线圈地址低字节
                (byte)(value ? 0xFF : 0x00), // 值高字节
                (byte)(value ? 0x00 : 0x00)  // 值低字节
            });

            // 第二步+第三步：发送并接收响应
            // 0x05 正常响应：站号1 + 功能码1 + 地址2 + 值2 + CRC2 = 8字节
            int expectedLength = 8;
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return false;

            // 第四步：严格校验
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x05 ||
                receive[2] != (byte)(address >> 8) ||
                receive[3] != (byte)(address & 0xFF) ||
                receive[4] != (byte)(value ? 0xFF : 0x00) ||
                receive[5] != 0x00 ||
                !ModbusCrc16.CheckCRC(receive))
                return false;

            // 第五步：0x05 响应与请求一致，校验通过即成功
            return true;
        }
        #endregion

        #region 06H预置单寄存器
        /// <summary>
        /// 预置单寄存器（无符号 16 位主方法）
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">寄存器值</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleRegister(byte slaveId, ushort address, ushort value)
        {
            // 第一步：拼接报文（0x06 写单寄存器）
            byte[] frame = ModbusCrc16.AppendCrc(new List<byte>
            {
                slaveId,                  // 站地址
                0x06,                     // 功能码：写单寄存器
                (byte)(address >> 8),     // 寄存器地址高字节
                (byte)(address & 0xFF),   // 寄存器地址低字节
                (byte)(value >> 8),       // 值高字节
                (byte)(value & 0xFF)      // 值低字节
            });

            // 第二步+第三步：发送并接收响应
            // 0x06 正常响应：站号1 + 功能码1 + 地址2 + 值2 + CRC2 = 8字节
            int expectedLength = 8;
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return false;

            // 第四步：严格校验
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x06 ||
                receive[2] != (byte)(address >> 8) ||
                receive[3] != (byte)(address & 0xFF) ||
                receive[4] != (byte)(value >> 8) ||
                receive[5] != (byte)(value & 0xFF) ||
                !ModbusCrc16.CheckCRC(receive))
                return false;

            // 第五步：响应与请求一致即成功
            return true;
        }

        /// <summary>
        /// 预置单寄存器（有符号 16 位重载）
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">寄存器值（负数按补码发送）</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleRegister(byte slaveId, ushort address, short value)
        {
            return WriteSingleRegister(slaveId, address, unchecked((ushort)value));
        }

        /// <summary>
        /// 预置单寄存器（字节数组重载，长度必须为 2：高字节在前、低字节在后）
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">2 字节寄存器值</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleRegister(byte slaveId, ushort address, byte[] value)
        {
            if (value == null || value.Length != 2)
                return false;

            ushort val = (ushort)((value[0] << 8) | value[1]);
            return WriteSingleRegister(slaveId, address, val);
        }
        #endregion

        #region 0FH（15H）预置多线圈
        /// <summary>
        /// 预置多线圈（0x0F，主方法：bool 数组）
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始线圈地址</param>
        /// <param name="values">线圈值数组（按位打包）</param>
        /// <returns>是否成功</returns>
        public bool WriteMultipleCoils(byte slaveId, ushort start, bool[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            int length = values.Length;
            int byteCount = (length + 7) / 8;

            // 将 bool 数组按位打包为字节数组（低位在前）
            byte[] coilData = new byte[byteCount];
            for (int i = 0; i < length; i++)
            {
                if (values[i])
                    coilData[i / 8] |= (byte)(1 << (i % 8));
            }

            return WriteMultipleCoilsRaw(slaveId, start, (ushort)length, coilData);
        }

        /// <summary>
        /// 预置多线圈（0x0F，List&lt;bool&gt; 重载）
        /// </summary>
        public bool WriteMultipleCoils(byte slaveId, ushort start, List<bool> values)
        {
            if (values == null || values.Count == 0)
                return false;
            return WriteMultipleCoils(slaveId, start, values.ToArray());
        }

        /// <summary>
        /// 预置多线圈（0x0F，ushort 数组重载：0=OFF，非0=ON）
        /// </summary>
        public bool WriteMultipleCoils(byte slaveId, ushort start, ushort[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            bool[] bools = new bool[values.Length];
            for (int i = 0; i < values.Length; i++)
                bools[i] = values[i] != 0;

            return WriteMultipleCoils(slaveId, start, bools);
        }

        /// <summary>
        /// 预置多线圈（0x0F，short 数组重载：0=OFF，非0=ON）
        /// </summary>
        public bool WriteMultipleCoils(byte slaveId, ushort start, short[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            bool[] bools = new bool[values.Length];
            for (int i = 0; i < values.Length; i++)
                bools[i] = values[i] != 0;

            return WriteMultipleCoils(slaveId, start, bools);
        }

        /// <summary>
        /// 预置多线圈（0x0F，已按位打包的原始字节重载）
        /// 注意：coilCount 是线圈数量，不是字节数；packedData 长度必须 = (coilCount + 7) / 8
        /// </summary>
        public bool WriteMultipleCoils(byte slaveId, ushort start, ushort coilCount, byte[] packedData)
        {
            if (coilCount == 0 || packedData == null)
                return false;

            int expectedBytes = (coilCount + 7) / 8;
            if (packedData.Length != expectedBytes)
                return false;

            return WriteMultipleCoilsRaw(slaveId, start, coilCount, packedData);
        }

        /// <summary>
        /// 内部：发送 0x0F 写多线圈报文
        /// </summary>
        private bool WriteMultipleCoilsRaw(byte slaveId, ushort start, ushort length, byte[] coilData)
        {
            if (coilData == null || coilData.Length == 0)
                return false;

            int byteCount = coilData.Length;

            // 第一步：拼接报文（0x0F 写多线圈）
            var frameList = new List<byte>
            {
                slaveId,                  // 站地址
                0x0F,                     // 功能码：写多线圈
                (byte)(start >> 8),       // 起始地址高字节
                (byte)(start & 0xFF),     // 起始地址低字节
                (byte)(length >> 8),      // 线圈数量高字节
                (byte)(length & 0xFF),    // 线圈数量低字节
                (byte)byteCount           // 字节数
            };
            frameList.AddRange(coilData);
            byte[] frame = ModbusCrc16.AppendCrc(frameList);

            // 第二步+第三步：发送并接收响应
            // 0x0F 正常响应：站号1 + 功能码1 + 起始地址2 + 数量2 + CRC2 = 8字节
            int expectedLength = 8;
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return false;

            // 第四步：严格校验
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x0F ||
                receive[2] != (byte)(start >> 8) ||
                receive[3] != (byte)(start & 0xFF) ||
                receive[4] != (byte)(length >> 8) ||
                receive[5] != (byte)(length & 0xFF) ||
                !ModbusCrc16.CheckCRC(receive))
                return false;

            // 第五步：响应校验通过即成功
            return true;
        }
        #endregion

        #region 10H（16H）预置多寄存器
        /// <summary>
        /// 预置多寄存器（0x10，主方法：ushort 数组）
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="values">寄存器值数组</param>
        /// <returns>是否成功</returns>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, ushort[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            int length = values.Length;
            int byteCount = length * 2;

            // 将 ushort 数组按大端序打包为字节数组
            byte[] regData = new byte[byteCount];
            for (int i = 0; i < length; i++)
            {
                regData[i * 2] = (byte)(values[i] >> 8);
                regData[i * 2 + 1] = (byte)(values[i] & 0xFF);
            }

            return WriteMultipleRegistersRaw(slaveId, start, (ushort)length, regData);
        }

        /// <summary>
        /// 预置多寄存器（0x10，List&lt;ushort&gt; 重载）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, List<ushort> values)
        {
            if (values == null || values.Count == 0)
                return false;
            return WriteMultipleRegisters(slaveId, start, values.ToArray());
        }

        /// <summary>
        /// 预置多寄存器（0x10，short 数组重载，按补码发送）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, short[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            ushort[] us = new ushort[values.Length];
            for (int i = 0; i < values.Length; i++)
                us[i] = unchecked((ushort)values[i]);

            return WriteMultipleRegisters(slaveId, start, us);
        }

        /// <summary>
        /// 预置多寄存器（0x10，int 数组重载，仅支持 0~65535）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, int[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            ushort[] us = new ushort[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] < 0 || values[i] > ushort.MaxValue)
                    return false;
                us[i] = (ushort)values[i];
            }

            return WriteMultipleRegisters(slaveId, start, us);
        }

        /// <summary>
        /// 预置多寄存器（0x10，ulong 数组重载，每个 ulong 拆分为 4 个寄存器，大端序）
        /// 注意：Modbus 协议 byteCount 最大为 255，因此单次最多写 31 个 ulong（124 个寄存器）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, ulong[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            // 每个 ulong 占 4 个寄存器（8 字节）
            int regCount = values.Length * 4;

            // 校验寄存器总数与 byteCount 上限（byteCount <= 255）
            if (regCount > ushort.MaxValue || regCount * 2 > byte.MaxValue)
                return false;

            byte[] regData = new byte[regCount * 2];

            for (int i = 0; i < values.Length; i++)
            {
                ulong v = values[i];
                int offset = i * 8;

                // 大端序：高字节在前
                regData[offset + 0] = (byte)(v >> 56);
                regData[offset + 1] = (byte)(v >> 48);
                regData[offset + 2] = (byte)(v >> 40);
                regData[offset + 3] = (byte)(v >> 32);
                regData[offset + 4] = (byte)(v >> 24);
                regData[offset + 5] = (byte)(v >> 16);
                regData[offset + 6] = (byte)(v >> 8);
                regData[offset + 7] = (byte)(v & 0xFF);
            }

            return WriteMultipleRegistersRaw(slaveId, start, (ushort)regCount, regData);
        }

        /// <summary>
        /// 预置多寄存器（0x10，long 数组重载，按补码拆分为 4 个寄存器，大端序）
        /// 注意：Modbus 协议 byteCount 最大为 255，因此单次最多写 31 个 long（124 个寄存器）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, long[] values)
        {
            if (values == null || values.Length == 0)
                return false;

            // 每个 long 占 4 个寄存器（8 字节）
            int regCount = values.Length * 4;

            // 校验寄存器总数与 byteCount 上限（byteCount <= 255）
            if (regCount > ushort.MaxValue || regCount * 2 > byte.MaxValue)
                return false;

            byte[] regData = new byte[regCount * 2];

            for (int i = 0; i < values.Length; i++)
            {
                // 使用补码语义转换为无符号 ulong 后按字节拆分
                ulong v = unchecked((ulong)values[i]);
                int offset = i * 8;

                // 大端序：高字节在前
                regData[offset + 0] = (byte)(v >> 56);
                regData[offset + 1] = (byte)(v >> 48);
                regData[offset + 2] = (byte)(v >> 40);
                regData[offset + 3] = (byte)(v >> 32);
                regData[offset + 4] = (byte)(v >> 24);
                regData[offset + 5] = (byte)(v >> 16);
                regData[offset + 6] = (byte)(v >> 8);
                regData[offset + 7] = (byte)(v & 0xFF);
            }

            return WriteMultipleRegistersRaw(slaveId, start, (ushort)regCount, regData);
        }

        /// <summary>
        /// 预置多寄存器（0x10，List&lt;ulong&gt; 重载）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, List<ulong> values)
        {
            if (values == null || values.Count == 0)
                return false;
            return WriteMultipleRegisters(slaveId, start, values.ToArray());
        }

        /// <summary>
        /// 预置多寄存器（0x10，List&lt;long&gt; 重载）
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, List<long> values)
        {
            if (values == null || values.Count == 0)
                return false;
            return WriteMultipleRegisters(slaveId, start, values.ToArray());
        }

        /// <summary>
        /// 预置多寄存器（0x10，string 重载）
        /// 将字符串按指定编码转为字节，自动补齐偶数长度，每个寄存器 2 字节（大端）
        /// </summary>
        /// <param name="slaveId">站地址</param>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="text">要写入的字符串</param>
        /// <param name="encoding">编码方式，默认 ASCII</param>
        /// <param name="swapBytesInRegister">是否交换每个寄存器内的两个字节（应对字内小端设备）</param>
        /// <returns>是否成功</returns>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, string text, Encoding encoding = null, bool swapBytesInRegister = false)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            encoding ??= Encoding.ASCII;
            byte[] raw = encoding.GetBytes(text);

            // 补齐偶数长度（寄存器为 2 字节）
            int paddedLen = (raw.Length + 1) / 2 * 2;
            byte[] data = new byte[paddedLen];
            Array.Copy(raw, data, raw.Length);
            // 奇数时默认尾部补 0x00；如需补空格可改为 ' '

            if (swapBytesInRegister)
            {
                for (int i = 0; i < data.Length; i += 2)
                {
                    (data[i], data[i + 1]) = (data[i + 1], data[i]);
                }
            }

            int registerCount = data.Length / 2;
            if (registerCount == 0 || registerCount * 2 > byte.MaxValue)
                return false;

            // 调用你已有的四参原始字节重载
            return WriteMultipleRegisters(slaveId, start, (ushort)registerCount, data);
        }

        /// <summary>
        /// 预置多寄存器（0x10，原始字节数组重载）
        /// 注意：registerCount 是寄存器数量，data 长度必须 = registerCount * 2
        /// </summary>
        public bool WriteMultipleRegisters(byte slaveId, ushort start, ushort registerCount, byte[] data)
        {
            if (registerCount == 0 || data == null || data.Length != registerCount * 2)
                return false;

            return WriteMultipleRegistersRaw(slaveId, start, registerCount, data);
        }

        /// <summary>
        /// 内部：发送 0x10 写多寄存器报文
        /// </summary>
        private bool WriteMultipleRegistersRaw(byte slaveId, ushort start, ushort length, byte[] regData)
        {
            if (regData == null || regData.Length == 0)
                return false;

            int byteCount = regData.Length;
            if (byteCount > byte.MaxValue)
                return false;

            // 第一步：拼接报文（0x10 写多寄存器）
            var frameList = new List<byte>
            {
                slaveId,                  // 站地址
                0x10,                     // 功能码：写多寄存器
                (byte)(start >> 8),       // 起始地址高字节
                (byte)(start & 0xFF),     // 起始地址低字节
                (byte)(length >> 8),      // 寄存器数量高字节
                (byte)(length & 0xFF),    // 寄存器数量低字节
                (byte)byteCount           // 字节数
            };
            frameList.AddRange(regData);
            byte[] frame = ModbusCrc16.AppendCrc(frameList);

            // 第二步+第三步：发送并接收响应
            // 0x10 正常响应：站号1 + 功能码1 + 起始地址2 + 数量2 + CRC2 = 8字节
            int expectedLength = 8;
            if (!SendAndReceive(frame, expectedLength, out byte[] receive) || receive == null)
                return false;

            // 第四步：严格校验
            if (receive.Length != expectedLength ||
                receive[0] != slaveId ||
                receive[1] != 0x10 ||
                receive[2] != (byte)(start >> 8) ||
                receive[3] != (byte)(start & 0xFF) ||
                receive[4] != (byte)(length >> 8) ||
                receive[5] != (byte)(length & 0xFF) ||
                !ModbusCrc16.CheckCRC(receive))
                return false;

            // 第五步：响应校验通过即成功
            return true;
        }
        #endregion

        #region 发送报文接收报文
        /// <summary>
        /// 发送一帧并接收一帧响应
        /// </summary>
        /// <param name="send">完整发送帧（含 CRC）</param>
        /// <param name="expectedLength">预期响应帧长度；传 0 表示未知，仅靠静默窗口判断帧结束</param>
        /// <param name="receive">接收到的完整帧</param>
        /// <returns>是否成功收到数据</returns>
        private bool SendAndReceive(byte[] send, int expectedLength, out byte[] receive)
        {
            receive = null;

            if (send == null || send.Length == 0)
                return false;
            if (serialPort == null || !serialPort.IsOpen)
                return false;

            lock (_ioLock)
            {
                try
                {
                    // 发送前帧间延时（可选）
                    if (PreSendDelay > 0)
                        Thread.Sleep(PreSendDelay);

                    // 清空接收缓冲区，避免上次残留干扰
                    serialPort.DiscardInBuffer();

                    // 发送
                    serialPort.Write(send, 0, send.Length);

                    var buffer = new List<byte>(expectedLength > 0 ? expectedLength : 64);

                    DateTime firstByteDeadline = DateTime.Now.AddMilliseconds(ReceiveTimeOut);
                    DateTime silenceDeadline = DateTime.MaxValue;

                    while (true)
                    {
                        // 1. 收到数据：读取并推进静默窗口
                        if (serialPort.BytesToRead > 0)
                        {
                            int toRead = serialPort.BytesToRead;
                            if (buffer.Count + toRead > MaxFrameLength)
                                toRead = MaxFrameLength - buffer.Count;

                            if (toRead > 0)
                            {
                                byte[] temp = new byte[toRead];
                                int n = serialPort.Read(temp, 0, toRead);
                                for (int i = 0; i < n; i++)
                                    buffer.Add(temp[i]);
                            }

                            // 重置静默窗口
                            silenceDeadline = DateTime.Now.AddMilliseconds(FrameEndSilence);

                            // 按预期长度立即截断
                            if (expectedLength > 0 && buffer.Count >= expectedLength)
                                break;

                            // 达到上限
                            if (buffer.Count >= MaxFrameLength)
                                break;

                            continue;
                        }

                        // 2. 没有数据：判断是否退出
                        if (buffer.Count == 0)
                        {
                            if (DateTime.Now >= firstByteDeadline)
                                return false;   // 首字节超时
                        }
                        else
                        {
                            if (DateTime.Now >= silenceDeadline)
                                break;          // 帧结束
                        }

                        // 3. 休眠等待下次轮询
                        Thread.Sleep(SleepTime);
                    }

                    if (buffer.Count == 0)
                        return false;

                    receive = buffer.ToArray();
                    return true;
                }
                catch (TimeoutException)
                {
                    return false;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }
        #endregion
    }

    #region CRC校验
    public static class ModbusCrc16
    {
        // 预计算 CRC-16 查找表（256 项）
        private static readonly ushort[] CrcTable = InitCrcTable();

        private static ushort[] InitCrcTable()
        {
            var table = new ushort[256];
            for (int i = 0; i < 256; i++)
            {
                ushort crc = (ushort)i;
                for (int j = 0; j < 8; j++)
                {
                    if ((crc & 0x0001) != 0)
                        crc = (ushort)((crc >> 1) ^ 0xA001);
                    else
                        crc >>= 1;
                }
                table[i] = crc;
            }
            return table;
        }

        /// <summary>
        /// 计算 Modbus CRC16（查表法）
        /// 支持 byte[] 或 List<byte>，返回 2 字节 CRC 数组（低字节在前）
        /// </summary>
        public static byte[] GetCrcBytes(IEnumerable<byte> data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            ushort crc = 0xFFFF;
            foreach (byte b in data)
            {
                byte index = (byte)(crc ^ b);
                crc = (ushort)((crc >> 8) ^ CrcTable[index]);
            }

            return new byte[] { (byte)(crc & 0xFF), (byte)(crc >> 8) };
        }

        /// <summary>
        /// 计算 CRC 并返回拼接好 CRC 的完整 byte[]
        /// 支持传入 byte[] 或 List<byte>（任何 IEnumerable<byte>）
        /// </summary>
        public static byte[] AppendCrc(IEnumerable<byte> data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            var list = new List<byte>(data);
            byte[] crc = GetCrcBytes(list);
            list.Add(crc[0]);
            list.Add(crc[1]);
            return list.ToArray();
        }

        /// <summary>
        /// 校验报文 CRC（最后两字节为 CRC，低字节在前）
        /// </summary>
        /// <param name="value">完整报文（数据 + CRC）</param>
        /// <returns>CRC 是否正确</returns>
        public static bool CheckCRC(byte[] value)
        {
            if (value == null) return false;
            if (value.Length <= 2) return false;

            int length = value.Length;
            byte[] buf = new byte[length - 2];
            Array.Copy(value, 0, buf, 0, buf.Length);

            byte[] CRCbuf = GetCrcBytes(buf);
            if (CRCbuf[0] == value[length - 2] && CRCbuf[1] == value[length - 1])
            {
                return true;
            }
            return false;
        }
    }
    #endregion
}
