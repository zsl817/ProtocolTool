using ModbusRTULib.Model;
using System.Net;
using System.Net.Sockets;

namespace ModbusTCPLib
{

    public class ModbusTCP
    {
        /// <summary>
        /// 发送超时时间（毫秒）
        /// </summary>
        public int SendTimeOut { get; set; } = 2000;

        /// <summary>
        /// 接收超时时间（毫秒）
        /// </summary>
        public int ReceiveTimeOut { get; set; } = 200;

        /// <summary>
        /// 单元标识符
        /// </summary>
        public byte SlaveId { get; set; } = 0x01;
        /// <summary>
        /// 每次轮询等待时间（毫秒）
        /// </summary>
        public int SleepTime { get; set; } = 10;

        /// <summary>
        /// 最大等待轮询次数（超时 = SleepTime * MaxWaitTimes）
        /// </summary>
        public int MaxWaitTimes { get; set; } = 50;

        private readonly object _socketLock = new object();
        private Socket socket;
        /// <summary>串口事务锁，保证"发一帧+收一帧"不被其他线程插队</summary>
        private readonly object _ioLock = new object();



        public bool IsConnected
        {
            get
            {
                var s = socket;
                return s != null && s.Connected;
            }
        }

        #region 连接/断开
        public bool Connect(string ip, int port)
        {
            lock (_socketLock)
            {
                // 已连接则不重复建 socket
                if (socket != null && socket.Connected)
                    return true;

                // 清理旧的失败/残留 socket
                CloseSocketInternal();

                Socket newSocket = null;
                try
                {
                    newSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
                    {
                        SendTimeout = SendTimeOut,
                        ReceiveTimeout = ReceiveTimeOut
                    };

                    if (IPAddress.TryParse(ip, out IPAddress ipAddress))
                    {
                        newSocket.Connect(ipAddress, port);
                    }
                    else
                    {
                        newSocket.Connect(ip, port);
                    }

                    socket = newSocket;
                    return true;
                }
                catch
                {
                    try { newSocket?.Close(); } catch { }
                    newSocket?.Dispose();
                    socket = null;
                    return false;
                }
            }
        }

        public void DisConnect()
        {
            lock (_socketLock)
            {
                CloseSocketInternal();
            }
        }

        private void CloseSocketInternal()
        {
            var s = socket;
            socket = null;

            if (s == null) return;

            try
            {
                if (s.Connected)
                {
                    try { s.Shutdown(SocketShutdown.Both); }
                    catch { }
                }
            }
            catch { }

            try { s.Close(); } catch { }

            try { s.Dispose(); } catch { }
        }
        #endregion

        #region 01H读取输出线圈 
        /// <summary>
        /// 读取输出线圈
        /// </summary>
        /// <param name="start">起始线圈地址</param>
        /// <param name="length">长度（线圈数量，1~2000）</param>
        /// <returns>返回线圈数据字节，失败返回 null</returns>
        public byte[] ReadOutputCoils(ushort start, ushort length)
        {
            if (length < 1 || length > 2000)
                throw new ArgumentOutOfRangeException(nameof(length), "线圈数量必须在 1~2000 之间");

            //事务标识符+协议标识符+长度+单元标识+功能码+起始线圈地址+长度
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x06, SlaveId, 0x01)//长度+单元标识+功能码
                .AddByte(start)//起始线圈地址
                .AddByte(length);//长度

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length < 10) return null;                 // 长度不足
                if (receive[0] != 0x00 || receive[1] != 0x00) return null;              // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return null;              // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return null;// MBAP 长度
                if (receive[6] != SlaveId) return null;                                 // 单元标识
                if (receive[7] != 0x01) return null;                                    // 功能码

                int byteLength = (length + 7) / 8;                                      // 期望字节数
                if (receive[8] != byteLength || receive.Length != 9 + byteLength)
                    return null;   // 字节数或总长不符

                byte[] result = new byte[byteLength];
                Array.Copy(receive, 9, result, 0, byteLength);                          // 数据区从索引 9 开始
                return result;
            }

            return null;
        }
        #endregion

        #region 02H读取输入线圈 
        /// <summary>
        /// 读取输入线圈
        /// </summary>
        /// <param name="start">起始线圈地址</param>
        /// <param name="length">长度</param>
        /// <returns>返回数据</returns>
        public byte[] ReadInputCoils(ushort start, ushort length)
        {
            if (length < 1 || length > 2000)
                throw new ArgumentOutOfRangeException(nameof(length), "线圈数量必须在 1~2000 之间");

            //事务标识符+协议标识符+长度+单元标识+功能码+起始线圈地址+长度
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x06, SlaveId, 0x02)//长度+单元标识+功能码
                .AddByte(start)//起始线圈地址
                .AddByte(length);//长度

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length < 10) return null;                 // 长度不足
                if (receive[0] != 0x00 || receive[1] != 0x00) return null;              // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return null;              // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return null;// MBAP 长度
                if (receive[6] != SlaveId) return null;                                 // 单元标识
                if (receive[7] != 0x02) return null;                                    // 功能码

                int byteLength = (length + 7) / 8;                                      // 期望字节数
                if (receive[8] != byteLength || receive.Length != 9 + byteLength)
                    return null;   // 字节数或总长不符

                byte[] result = new byte[byteLength];
                Array.Copy(receive, 9, result, 0, byteLength);                          // 数据区从索引 9 开始
                return result;
            }

            return null;
        }
        #endregion

        #region 03H读取输出寄存器
        /// <summary>
        /// 读取输出寄存器（保持寄存器，功能码 0x03）
        /// </summary>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="length">寄存器数量（1~125）</param>
        /// <returns>返回寄存器原始数据字节，失败返回 null</returns>
        public byte[] ReadOutputRegisters(ushort start, ushort length)
        {
            if (length < 1 || length > 125)
                throw new ArgumentOutOfRangeException(nameof(length), "寄存器数量必须在 1~125 之间");

            //事务标识符+协议标识符+长度+单元标识+功能码+起始寄存器地址+寄存器数量
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x06, SlaveId, 0x03)//长度+单元标识+功能码 0x03
                .AddByte(start)//起始寄存器地址
                .AddByte(length);//寄存器数量

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length < 9) return null;                 // 长度不足(7+1+1)
                if (receive[0] != 0x00 || receive[1] != 0x00) return null;              // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return null;              // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return null;// MBAP 长度
                if (receive[6] != SlaveId) return null;                                 // 单元标识
                if (receive[7] != 0x03) return null;                                    // 功能码

                int byteLength = length * 2;                                            // 每个寄存器 2 字节
                if (receive[8] != byteLength || receive.Length != 9 + byteLength)
                    return null;   // 字节数或总长不符

                byte[] result = new byte[byteLength];
                Array.Copy(receive, 9, result, 0, byteLength);                          // 数据区从索引 9 开始
                return result;
            }

            return null;
        }
        #endregion

        #region 04H读取输入寄存器
        /// <summary>
        /// 读取输入寄存器
        /// </summary>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="length">长度</param>
        /// <returns>返回数据</returns>
        public byte[] ReadInputRegisters(ushort start, ushort length)
        {
            if (length < 1 || length > 125)
                throw new ArgumentOutOfRangeException(nameof(length), "寄存器数量必须在 1~125 之间");

            //事务标识符+协议标识符+长度+单元标识+功能码+起始寄存器地址+寄存器数量
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x06, SlaveId, 0x04)//长度+单元标识+功能码 0x03
                .AddByte(start)//起始寄存器地址
                .AddByte(length);//寄存器数量

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length < 9) return null;                 // 长度不足(7+1+1)
                if (receive[0] != 0x00 || receive[1] != 0x00) return null;              // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return null;              // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return null;// MBAP 长度
                if (receive[6] != SlaveId) return null;                                 // 单元标识
                if (receive[7] != 0x04) return null;                                    // 功能码

                int byteLength = length * 2;                                            // 每个寄存器 2 字节
                if (receive[8] != byteLength || receive.Length != 9 + byteLength)
                    return null;   // 字节数或总长不符

                byte[] result = new byte[byteLength];
                Array.Copy(receive, 9, result, 0, byteLength);                          // 数据区从索引 9 开始
                return result;
            }

            return null;
        }
        #endregion

        #region 05H预置单线圈
        /// <summary>
        /// 预置单线圈
        /// </summary>
        /// <param name="address">线圈地址</param>
        /// <param name="value">线圈值（true=ON，false=OFF）</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleCoil(ushort address, bool value)
        {
            // 功能码 05 规定：ON = 0xFF00，OFF = 0x0000（不能随便传 0x0001）
            ushort coilValue = value ? (ushort)0xFF00 : (ushort)0x0000;

            //事务标识符+协议标识符+长度+单元标识+功能码+线圈地址+写入值
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x06, SlaveId, 0x05)//长度+单元标识+功能码 0x05
                .AddByte(address)//线圈地址
                .AddByte(coilValue);//写入值

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length < 12) return false;               // 正常响应固定 12 字节
                if (receive[0] != 0x00 || receive[1] != 0x00) return false;             // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return false;             // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return false;// MBAP 长度
                if (receive[6] != SlaveId) return false;                                // 单元标识
                if (receive[7] != 0x05) return false;                                   // 功能码（异常为 0x85）

                // 05 的正常响应 = 请求原样回显：地址和写入值必须一致
                ushort respAddr = (ushort)((receive[8] << 8) | receive[9]);
                ushort respValue = (ushort)((receive[10] << 8) | receive[11]);
                if (respAddr != address || respValue != coilValue)
                    return false;

                return true;
            }

            return false;
        }
        #endregion

        #region 06H预置单寄存器
        /// <summary>
        /// 预置单寄存器（无符号 16 位主方法）
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">寄存器值</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleRegister(ushort address, ushort value)
        {
            //事务标识符+协议标识符+长度+单元标识+功能码+寄存器地址+写入值
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x06, SlaveId, 0x06)//长度+单元标识+功能码 0x06
                .AddByte(address)//寄存器地址
                .AddByte(value);//写入值（大端 2 字节）

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length != 12) return false;               // 正常响应固定 12 字节
                if (receive[0] != 0x00 || receive[1] != 0x00) return false;             // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return false;             // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return false;// MBAP 长度
                if (receive[6] != SlaveId) return false;                                // 单元标识
                if (receive[7] != 0x06) return false;                                   // 功能码（异常为 0x86）

                // 06 的正常响应 = 请求原样回显：地址和写入值必须一致
                ushort respAddr = (ushort)((receive[8] << 8) | receive[9]);
                ushort respValue = (ushort)((receive[10] << 8) | receive[11]);
                if (respAddr != address || respValue != value)
                    return false;

                return true;
            }

            return false;
        }

        /// <summary>
        /// 预置单寄存器（有符号 16 位重载）
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">寄存器值（负数按补码发送）</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleRegister(ushort address, short value)
        {
            return WriteSingleRegister(address, unchecked((ushort)value));
        }

        /// <summary>
        /// 预置单寄存器（字节数组重载，长度必须为 2：高字节在前、低字节在后）
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">2 字节寄存器值</param>
        /// <returns>是否成功</returns>
        public bool WriteSingleRegister(ushort address, byte[] value)
        {
            if (value == null || value.Length != 2)
                throw new ArgumentException("寄存器值必须是 2 字节（高字节在前）", nameof(value));

            ushort val = (ushort)((value[0] << 8) | value[1]);
            return WriteSingleRegister(address, val);
        }
        #endregion

        #region 0FH（15H）预置多线圈
        /// <summary>
        /// 预置多线圈（主方法，功能码 0x0F）
        /// </summary>
        /// <param name="start">起始线圈地址</param>
        /// <param name="values">线圈状态（true=ON，false=OFF）</param>
        /// <returns>是否成功</returns>
        public bool WriteMultipleCoils(ushort start, bool[] values)
        {
            if (values == null || values.Length < 1 || values.Length > 1968)
                throw new ArgumentOutOfRangeException(nameof(values), "线圈数量必须在 1~1968 之间");

            int quantity = values.Length;
            int byteLength = (quantity + 7) / 8;

            // 打包：LSB 优先，bit0 对应第一个线圈
            byte[] data = new byte[byteLength];
            for (int i = 0; i < quantity; i++)
            {
                if (values[i])
                    data[i / 8] |= (byte)(1 << (i % 8));
            }

            return WriteMultipleCoilsCore(start, quantity, data);
        }

        /// <summary>
        /// 预置多线圈（字节数组重载，直接按 LSB 优先打包）
        /// </summary>
        /// <param name="start">起始线圈地址</param>
        /// <param name="data">已打包的线圈字节，bit0 对应第一个线圈</param>
        /// <param name="quantity">线圈数量（1~1968）</param>
        /// <returns>是否成功</returns>
        public bool WriteMultipleCoils(ushort start, byte[] data, int quantity)
        {
            if (data == null || quantity < 1 || quantity > 1968)
                throw new ArgumentOutOfRangeException(nameof(quantity), "线圈数量必须在 1~1968 之间");

            int expected = (quantity + 7) / 8;
            if (data.Length != expected)
                throw new ArgumentException($"数据长度应为 {expected} 字节", nameof(data));

            return WriteMultipleCoilsCore(start, (ushort)quantity, data);
        }

        private bool WriteMultipleCoilsCore(ushort start, int quantity, byte[] data)
        {
            //事务标识符+协议标识符+长度+单元标识+功能码+起始地址+数量+字节数+数据
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x00, SlaveId, 0x0F)//长度占位，稍后回填
                .AddByte(start)//起始地址
                .AddByte((ushort)quantity)//线圈数量
                .AddByte((byte)data.Length)//字节数
                .AddByte(data);//数据

            // 回填 MBAP 长度 = 单元标识(1) + PDU(1+2+2+1+data.Length)
            int mbapLength = 6 + data.Length;
            sendCommand.Array[4] = (byte)(mbapLength >> 8);
            sendCommand.Array[5] = (byte)(mbapLength & 0xFF);

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length != 12) return false;              // 正常响应固定 12 字节
                if (receive[0] != 0x00 || receive[1] != 0x00) return false;             // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return false;             // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return false;// MBAP 长度
                if (receive[6] != SlaveId) return false;                                // 单元标识
                if (receive[7] != 0x0F) return false;                                   // 功能码（异常为 0x8F）

                // 响应回显：起始地址 + 数量
                ushort respStart = (ushort)((receive[8] << 8) | receive[9]);
                ushort respQty = (ushort)((receive[10] << 8) | receive[11]);
                return respStart == start && respQty == quantity;
            }

            return false;
        }
        #endregion

        #region 10H（16H）预置多寄存器
        /// <summary>
        /// 预置多寄存器（主方法，功能码 0x10）
        /// </summary>
        /// <param name="start">起始寄存器地址</param>
        /// <param name="values">寄存器值</param>
        /// <returns>是否成功</returns>
        public bool WriteMultipleRegisters(ushort start, ushort[] values)
        {
            if (values == null || values.Length < 1 || values.Length > 123)
                throw new ArgumentOutOfRangeException(nameof(values), "寄存器数量必须在 1~123 之间");

            int quantity = values.Length;
            byte[] data = new byte[quantity * 2];
            for (int i = 0; i < quantity; i++)
            {
                data[i * 2] = (byte)(values[i] >> 8);       // 高字节在前
                data[i * 2 + 1] = (byte)(values[i] & 0xFF); // 低字节在后
            }

            return WriteMultipleRegistersCore(start, quantity, data);
        }

        /// <summary>预置多寄存器（有符号 16 位重载）</summary>
        public bool WriteMultipleRegisters(ushort start, short[] values)
        {
            if (values == null) return false;
            ushort[] u = new ushort[values.Length];
            for (int i = 0; i < values.Length; i++)
                u[i] = unchecked((ushort)values[i]);
            return WriteMultipleRegisters(start, u);
        }

        /// <summary>预置多寄存器（32 位有符号重载，每个 int 占 2 个寄存器，大端）</summary>
        public bool WriteMultipleRegisters(ushort start, int[] values)
        {
            if (values == null) return false;
            ushort[] u = new ushort[values.Length * 2];
            for (int i = 0; i < values.Length; i++)
            {
                uint v = unchecked((uint)values[i]);
                u[i * 2] = (ushort)(v >> 16);
                u[i * 2 + 1] = (ushort)(v & 0xFFFF);
            }
            return WriteMultipleRegisters(start, u);
        }

        /// <summary>预置多寄存器（64 位无符号重载，每个 ulong 占 4 个寄存器，大端）</summary>
        public bool WriteMultipleRegisters(ushort start, ulong[] values)
        {
            if (values == null) return false;
            ushort[] u = new ushort[values.Length * 4];
            for (int i = 0; i < values.Length; i++)
            {
                ulong v = values[i];
                u[i * 4] = (ushort)(v >> 48);
                u[i * 4 + 1] = (ushort)((v >> 32) & 0xFFFF);
                u[i * 4 + 2] = (ushort)((v >> 16) & 0xFFFF);
                u[i * 4 + 3] = (ushort)(v & 0xFFFF);
            }
            return WriteMultipleRegisters(start, u);
        }

        /// <summary>预置多寄存器（64 位有符号重载，每个 long 占 4 个寄存器，大端）</summary>
        public bool WriteMultipleRegisters(ushort start, long[] values)
        {
            if (values == null) return false;
            ulong[] u = new ulong[values.Length];
            for (int i = 0; i < values.Length; i++)
                u[i] = unchecked((ulong)values[i]);
            return WriteMultipleRegisters(start, u);
        }

        /// <summary>
        /// 预置多寄存器（字节数组重载，长度必须为偶数，大端高字节在前）
        /// </summary>
        public bool WriteMultipleRegisters(ushort start, byte[] data)
        {
            if (data == null || data.Length < 2 || data.Length % 2 != 0)
                throw new ArgumentException("字节数组长度必须为偶数且至少 2 字节", nameof(data));

            int quantity = data.Length / 2;
            if (quantity > 123)
                throw new ArgumentOutOfRangeException(nameof(data), "寄存器数量不能超过 123");

            return WriteMultipleRegistersCore(start, quantity, data);
        }

        /// <summary>
        /// 预置多寄存器（字符串重载，ASCII 编码，尾部不足 2 字节补 0）
        /// </summary>
        public bool WriteMultipleRegisters(ushort start, string value)
        {
            if (string.IsNullOrEmpty(value)) return false;

            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(value);
            if (bytes.Length % 2 != 0)
            {
                byte[] padded = new byte[bytes.Length + 1];
                Array.Copy(bytes, padded, bytes.Length);
                bytes = padded;   // 末尾补 0x00 凑整
            }

            return WriteMultipleRegisters(start, bytes);
        }

        /// <summary>
        /// 预置多寄存器（返回寄存器数量，供 bool[] 等特殊场景用）
        /// </summary>
        public bool WriteMultipleRegisters(ushort start, bool[] values)
        {
            if (values == null || values.Length < 1) return false;
            ushort[] u = new ushort[values.Length];
            for (int i = 0; i < values.Length; i++)
                u[i] = values[i] ? (ushort)1 : (ushort)0;
            return WriteMultipleRegisters(start, u);
        }

        private bool WriteMultipleRegistersCore(ushort start, int quantity, byte[] data)
        {
            //事务标识符+协议标识符+长度+单元标识+功能码+起始地址+数量+字节数+数据
            ByteArray sendCommand = new ByteArray()
                .AddByte(0x00, 0x00, 0x00, 0x00)//事务标识符+协议标识符
                .AddByte(0x00, 0x00, SlaveId, 0x10)//长度占位，稍后回填
                .AddByte(start)//起始地址
                .AddByte((ushort)quantity)//寄存器数量
                .AddByte((byte)data.Length)//字节数
                .AddByte(data);//数据

            // 回填 MBAP 长度 = 单元标识(1) + PDU(1+2+2+1+data.Length)
            int mbapLength = 7 + data.Length;
            sendCommand.Array[4] = (byte)(mbapLength >> 8);
            sendCommand.Array[5] = (byte)(mbapLength & 0xFF);

            byte[] receive = null;
            if (SendAndReceive(sendCommand.Array, ref receive))
            {
                if (receive == null || receive.Length != 12) return false;              // 正常响应固定 12 字节
                if (receive[0] != 0x00 || receive[1] != 0x00) return false;             // 事务标识
                if (receive[2] != 0x00 || receive[3] != 0x00) return false;             // 协议标识
                if (receive.Length != 6 + ((receive[4] << 8) | receive[5])) return false;// MBAP 长度
                if (receive[6] != SlaveId) return false;                                // 单元标识
                if (receive[7] != 0x10) return false;                                   // 功能码（异常为 0x90）

                // 响应回显：起始地址 + 数量
                ushort respStart = (ushort)((receive[8] << 8) | receive[9]);
                ushort respQty = (ushort)((receive[10] << 8) | receive[11]);
                return respStart == start && respQty == quantity;
            }

            return false;
        }
        #endregion

        #region 发送并接收方法
        ///// <summary>
        ///// 发送并接收数据（轮询 Available 方式）
        ///// </summary>
        //private bool SendAndReceive(byte[] send, ref byte[] receive)
        //{
        //    receive = null;

        //    if (send == null || send.Length == 0)
        //        return false;

        //    var s = socket;
        //    if (s == null || !s.Connected)
        //        return false;

        //    lock (_ioLock)
        //    {
        //        byte[] buffer = new byte[1024];
        //        using (MemoryStream stream = new MemoryStream())
        //        {
        //            try
        //            {
        //                // 发送报文
        //                s.Send(send, send.Length, SocketFlags.None);

        //                int timer = 0;

        //                while (true)
        //                {
        //                    Thread.Sleep(SleepTime);

        //                    // 判断缓冲区有没有数据
        //                    if (s.Available > 0)
        //                    {
        //                        // 接收数据并放到 Buffer
        //                        int count = s.Receive(buffer, SocketFlags.None);
        //                        if (count <= 0)
        //                            return false;

        //                        // 将读取的数据放到 Stream 中
        //                        stream.Write(buffer, 0, count);
        //                    }
        //                    else
        //                    {
        //                        timer++;

        //                        // 先判断 Stream 有没有数据
        //                        if (stream.Length > 0)
        //                        {
        //                            break;
        //                        }
        //                        // 超时读取
        //                        else if (timer > MaxWaitTimes)
        //                        {
        //                            return false;
        //                        }
        //                        else if (stream.Length > 0)
        //                        {
        //                            break;
        //                        }
        //                    }
        //                }

        //                receive = stream.ToArray();
        //                return true;
        //            }
        //            catch (Exception)
        //            {
        //                return false;
        //            }
        //        }
        //    }
        //}

        private bool SendAndReceive(byte[] send, ref byte[] receive)
        {
            receive = null;
            if (send == null || send.Length == 0)
                return false;
            var s = socket;
            if (s == null || !s.Connected)
                return false;
            lock (_ioLock)
            {
                try
                {
                    // 1. 发送请求帧
                    int sent = 0;
                    while (sent < send.Length)
                    {
                        int n = s.Send(send, sent, send.Length - sent, SocketFlags.None);
                        if (n <= 0)
                            return false;
                        sent += n;
                    }

                    // 2. 先接收 MBAP 前 6 字节（事务2 + 协议2 + 长度2）
                    byte[] head = new byte[6];
                    if (!ReceiveExact(s, head, 6))
                        return false;

                    // 3. 解析后续长度（UnitId 1 + PDU N）
                    int bodyLen = (head[4] << 8) | head[5];
                    if (bodyLen <= 0)
                        return false;

                    // 4. 接收剩余 bodyLen 字节
                    byte[] body = new byte[bodyLen];
                    if (!ReceiveExact(s, body, bodyLen))
                        return false;

                    // 5. 拼成完整响应帧
                    byte[] frame = new byte[6 + bodyLen];
                    Buffer.BlockCopy(head, 0, frame, 0, 6);
                    Buffer.BlockCopy(body, 0, frame, 6, bodyLen);

                    receive = frame;
                    return true;
                }
                catch (SocketException)
                {
                    return false;
                }
                catch (TimeoutException)
                {
                    return false;
                }
                catch (ObjectDisposedException)
                {
                    return false;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }
        /// <summary>
        /// 精确接收指定数量字节（处理 TCP 半包）
        /// </summary>
        private bool ReceiveExact(Socket s, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int n = s.Receive(buffer, offset, count - offset, SocketFlags.None);
                if (n <= 0)
                    return false; // 连接被关闭
                offset += n;
            }
            return true;
        }
        #endregion
    }
}
