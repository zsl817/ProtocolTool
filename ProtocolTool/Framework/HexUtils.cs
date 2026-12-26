using System.Globalization;
using System.Text;

namespace ProtocolTool.Framework;

/// <summary>
/// 通用转换/格式化工具，供各功能模块复用。
/// </summary>
public static class HexUtils
{
    /// <summary>
    /// 解析十六进制字节字符串（支持空格、逗号、0x 前缀分隔）。
    /// 如 "05 CD 6B"、"0x05,0xCD"、"05CD"。
    /// </summary>
    public static byte[] ParseHexBytes(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Array.Empty<byte>();

        // 去掉 "0x"/"0X" 前缀，统一用空格分隔
        var cleaned = input
            .Replace("0x", " ", StringComparison.OrdinalIgnoreCase)
            .Replace("0X", " ")
            .Replace(",", " ")
            .Replace(";", " ")
            .Replace("\t", " ")
            .Replace("\r", " ")
            .Replace("\n", " ");

        var tokens = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = new List<byte>();

        foreach (var token in tokens)
        {
            // 若 token 是偶数长度，逐字节拆分；否则作为整体但要求是合法十六进制
            var hex = token.Trim();
            if (hex.Length % 2 == 0 && hex.Length > 2)
            {
                for (int i = 0; i < hex.Length; i += 2)
                {
                    if (byte.TryParse(hex.Substring(i, 2), NumberStyles.HexNumber, null, out var b))
                        result.Add(b);
                    else
                        throw new FormatException($"无法解析十六进制: \"{hex.Substring(i, 2)}\"");
                }
            }
            else
            {
                if (byte.TryParse(hex, NumberStyles.HexNumber, null, out var b))
                    result.Add(b);
                else
                    throw new FormatException($"无法解析十六进制: \"{hex}\"");
            }
        }

        return result.ToArray();
    }

    /// <summary>字节数组 → 空格分隔的十六进制字符串（大写）</summary>
    public static string ToHexString(byte[] data, bool upper = true, string separator = " ")
    {
        var sb = new StringBuilder();
        for (int i = 0; i < data.Length; i++)
        {
            if (i > 0) sb.Append(separator);
            sb.Append(data[i].ToString(upper ? "X2" : "x2"));
        }
        return sb.ToString();
    }

    /// <summary>字节数组 → 二进制字符串（每个字节 8 位，高位在前，空格分隔）</summary>
    public static string ToBinaryString(byte[] data, string separator = " ")
    {
        var sb = new StringBuilder();
        for (int i = 0; i < data.Length; i++)
        {
            if (i > 0) sb.Append(separator);
            sb.Append(Convert.ToString(data[i], 2).PadLeft(8, '0'));
        }
        return sb.ToString();
    }

    /// <summary>二进制字符串（空格分隔的 8 位组）→ 字节数组</summary>
    public static byte[] ParseBinaryString(string input)
    {
        var tokens = input.Replace(",", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var result = new List<byte>();
        foreach (var token in tokens)
        {
            var bin = token.Trim();
            if (bin.Length > 8)
            {
                for (int i = 0; i < bin.Length; i += 8)
                    result.Add(Convert.ToByte(bin.Substring(i, Math.Min(8, bin.Length - i)).PadRight(8, '0'), 2));
            }
            else
            {
                result.Add(Convert.ToByte(bin.PadLeft(8, '0'), 2));
            }
        }
        return result.ToArray();
    }

    /// <summary>计算 Modbus CRC16（多项式 0xA001，初值 0xFFFF，低字节在前）</summary>
    public static ushort ModbusCrc16(byte[] data, int offset, int length)
    {
        ushort crc = 0xFFFF;
        for (int i = offset; i < offset + length; i++)
        {
            crc ^= data[i];
            for (int j = 0; j < 8; j++)
            {
                if ((crc & 0x0001) != 0)
                    crc = (ushort)((crc >> 1) ^ 0xA001);
                else
                    crc >>= 1;
            }
        }
        return crc;
    }

    /// <summary>求和校验（Sum）：所有字节相加，取低 8 位</summary>
    public static byte ChecksumSum8(byte[] data)
    {
        uint sum = 0;
        foreach (var b in data) sum += b;
        return (byte)(sum & 0xFF);
    }

    /// <summary>求和校验（Sum16）：所有字节相加，取低 16 位</summary>
    public static ushort ChecksumSum16(byte[] data)
    {
        uint sum = 0;
        foreach (var b in data) sum += b;
        return (ushort)(sum & 0xFFFF);
    }

    /// <summary>异或校验（XOR）：所有字节异或</summary>
    public static byte ChecksumXor(byte[] data)
    {
        byte xor = 0;
        foreach (var b in data) xor ^= b;
        return xor;
    }

    /// <summary>CRC8（多项式 0x07，初值 0x00）</summary>
    public static byte Crc8(byte[] data)
    {
        byte crc = 0x00;
        foreach (var b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc & 0x80) != 0 ? (byte)((crc << 1) ^ 0x07) : (byte)(crc << 1);
        }
        return crc;
    }

    /// <summary>CRC16-CCITT（多项式 0x1021，初值 0x0000，高字节在前）</summary>
    public static ushort Crc16Ccitt(byte[] data)
    {
        ushort crc = 0x0000;
        foreach (var b in data)
        {
            crc ^= (ushort)(b << 8);
            for (int i = 0; i < 8; i++)
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
        }
        return crc;
    }

    /// <summary>CRC32（标准 IEEE 802.3，初值 0xFFFFFFFF，结果取反）</summary>
    public static uint Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (var b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        }
        return crc ^ 0xFFFFFFFF;
    }
}
