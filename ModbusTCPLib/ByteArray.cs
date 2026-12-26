using System;
using System.Collections.Generic;
using System.Linq;

namespace ModbusRTULib.Model
{
    /// <summary>
    /// 专为 ModbusTCP 报文拼装/解析设计的字节缓冲类
    /// </summary>
    public class ByteArray
    {
        private readonly List<byte> list = new List<byte>();

        public ByteArray() { }

        public ByteArray(byte[] bytes)
        {
            if (bytes != null)
                list.AddRange(bytes);
        }

        public ByteArray(IEnumerable<byte> bytes)
        {
            if (bytes != null)
                list.AddRange(bytes);
        }

        #region 属性

        public List<byte> List => list;

        public byte[] Array => list.ToArray();

        public int Length => list.Count;

        public bool IsEmpty => list.Count == 0;

        public byte this[int index]
        {
            get => list[index];
            set => list[index] = value;
        }

        #endregion

        #region 追加（Modbus 大端为主）

        /// <summary>追加 1 字节</summary>
        public ByteArray AddByte(byte value)
        {
            list.Add(value);
            return this;
        }
        /// <summary>追加多个字节</summary>
        public ByteArray AddByte(params byte[] values)
        {
            if (values == null || values.Length == 0)
                return this;

            list.AddRange(values);
            return this;
        }

        public ByteArray AddByte(ushort value)
        {
            list.Add((byte)(value >> 8));       // 高字节
            list.Add((byte)(value & 0xFF));     // 低字节
            return this;
        }

        /// <summary>追加 2 个指定字节</summary>
        public ByteArray AddByte(byte b1, byte b2)
        {
            list.Add(b1);
            list.Add(b2);
            return this;
        }

        /// <summary>追加 4 个指定字节</summary>
        public ByteArray AddByte(byte b1, byte b2, byte b3, byte b4)
        {
            list.Add(b1);
            list.Add(b2);
            list.Add(b3);
            list.Add(b4);
            return this;
        }

        /// <summary>追加 2 字节（默认大端，高字节在前；Modbus 常用）</summary>
        public ByteArray AddBytes2(ushort value, bool bigEndian = true)
        {
            if (bigEndian)
            {
                list.Add((byte)(value >> 8));
                list.Add((byte)(value & 0xFF));
            }
            else
            {
                list.Add((byte)(value & 0xFF));
                list.Add((byte)(value >> 8));
            }
            return this;
        }

        /// <summary>追加 2 字节（有符号 short，默认大端）</summary>
        public ByteArray AddBytes2(short value, bool bigEndian = true)
            => AddBytes2(unchecked((ushort)value), bigEndian);

        /// <summary>追加 4 字节（默认大端）</summary>
        public ByteArray AddBytes4(uint value, bool bigEndian = true)
        {
            if (bigEndian)
            {
                list.Add((byte)(value >> 24));
                list.Add((byte)(value >> 16));
                list.Add((byte)(value >> 8));
                list.Add((byte)(value & 0xFF));
            }
            else
            {
                list.Add((byte)(value & 0xFF));
                list.Add((byte)(value >> 8));
                list.Add((byte)(value >> 16));
                list.Add((byte)(value >> 24));
            }
            return this;
        }

        /// <summary>追加 4 字节（有符号 int，默认大端）</summary>
        public ByteArray AddBytes4(int value, bool bigEndian = true)
            => AddBytes4(unchecked((uint)value), bigEndian);

        /// <summary>追加 2 字节，Modbus 默认大端：高字节在前</summary>
        public ByteArray AddUInt16(ushort value, bool bigEndian = true)
            => AddBytes2(value, bigEndian);

        /// <summary>追加 2 字节有符号（温度等）</summary>
        public ByteArray AddInt16(short value, bool bigEndian = true)
            => AddBytes2(value, bigEndian);

        /// <summary>追加原始字节数组</summary>
        public ByteArray AddBytes(byte[] values)
        {
            if (values != null)
                list.AddRange(values);
            return this;
        }

        /// <summary>追加另一个 ByteArray</summary>
        public ByteArray AddBytes(ByteArray other)
        {
            if (other != null)
                list.AddRange(other.list);
            return this;
        }

        #endregion

        #region 获取 / 解析（Modbus 帧直接按索引取）

        /// <summary>取单字节</summary>
        public byte GetByte(int index) => list[index];

        /// <summary>取 2 字节，大端</summary>
        public ushort GetUInt16(int index, bool bigEndian = true)
        {
            CheckRange(index, 2);
            if (bigEndian)
                return (ushort)((list[index] << 8) | list[index + 1]);
            return (ushort)((list[index + 1] << 8) | list[index]);
        }

        /// <summary>取 2 字节有符号</summary>
        public short GetInt16(int index, bool bigEndian = true)
            => unchecked((short)GetUInt16(index, bigEndian));

        /// <summary>取 4 字节，大端</summary>
        public uint GetUInt32(int index, bool bigEndian = true)
        {
            CheckRange(index, 4);
            if (bigEndian)
            {
                return ((uint)list[index] << 24)
                     | ((uint)list[index + 1] << 16)
                     | ((uint)list[index + 2] << 8)
                     | list[index + 3];
            }
            return ((uint)list[index + 3] << 24)
                 | ((uint)list[index + 2] << 16)
                 | ((uint)list[index + 1] << 8)
                 | list[index];
        }

        /// <summary>取 4 字节有符号</summary>
        public int GetInt32(int index, bool bigEndian = true)
            => unchecked((int)GetUInt32(index, bigEndian));

        /// <summary>按索引取子数组</summary>
        public byte[] GetBytes(int index, int count)
        {
            CheckRange(index, count);
            return list.GetRange(index, count).ToArray();
        }

        #endregion

        #region 清理 / 截取

        public void Clear() => list.Clear();

        /// <summary>移除前 count 个字节（粘包处理常用）</summary>
        public void RemoveFirst(int count)
        {
            if (count <= 0) return;
            if (count >= list.Count)
            {
                list.Clear();
                return;
            }
            list.RemoveRange(0, count);
        }

        #endregion

        #region Modbus 专用便捷方法

        /// <summary>
        /// 追加 MBAP 头（事务号、协议0、长度、单元号）
        /// </summary>
        public ByteArray AddMbap(ushort transactionId, ushort length, byte unitId)
        {
            AddUInt16(transactionId);   // 事务标识
            AddUInt16(0x0000);          // 协议标识
            AddUInt16(length);          // 后续长度（UnitId + PDU）
            AddByte(unitId);            // 单元标识
            return this;
        }

        /// <summary>
        /// 从完整响应帧解析 MBAP 各字段
        /// </summary>
        public (ushort TransactionId, ushort ProtocolId, ushort Length, byte UnitId, byte FunctionCode) ParseMbap()
        {
            if (list.Count < 8)
                throw new ArgumentException("ModbusTCP 响应帧长度不足，至少需要 8 字节");

            ushort txId = GetUInt16(0);
            ushort protocolId = GetUInt16(2);
            ushort length = GetUInt16(4);
            byte unitId = list[6];
            byte func = list[7];

            return (txId, protocolId, length, unitId, func);
        }

        /// <summary>
        /// 判断是否为 Modbus 异常响应（功能码最高位为 1）
        /// </summary>
        public bool IsExceptionResponse()
            => list.Count > 7 && (list[7] & 0x80) != 0;

        /// <summary>
        /// 获取 Modbus 异常码（异常响应时调用）
        /// </summary>
        public byte GetExceptionCode()
            => list.Count > 8 ? list[8] : (byte)0;

        #endregion

        #region 十六进制调试

        public string ToHexString(string separator = " ")
            => string.Join(separator, list.Select(b => b.ToString("X2")));

        public override string ToString() => ToHexString();

        #endregion

        #region 私有

        private void CheckRange(int index, int count)
        {
            if (index < 0 || count < 0 || index + count > list.Count)
                throw new ArgumentOutOfRangeException($"索引越界：index={index}, count={count}, length={list.Count}");
        }

        #endregion
    }
}