using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProtocolTool.Models.ModbusTCPCase
{
    /// <summary>
    /// 西门子 PLC / Modbus 解析支持的数据类型
    /// </summary>
    public enum SiemensDataType
    {
        /// <summary>
        /// 字节类型（8位无符号）
        /// </summary>
        [Description("字节类型")]
        Byte,

        /// <summary>
        /// 有符号16位短整型（西门子 Int）
        /// </summary>
        [Description("有符号16位短整型")]
        Short,

        /// <summary>
        /// 无符号16位短整型（西门子 UInt / Word）
        /// </summary>
        [Description("无符号16位短整型")]
        UShort,

        /// <summary>
        /// 有符号32位整型（西门子 DInt）
        /// </summary>
        [Description("有符号32位短整型")]
        Int,

        /// <summary>
        /// 无符号32位整型（西门子 UDInt / DWord）
        /// </summary>
        [Description("无符号32位短整型")]
        UInt,

        /// <summary>
        /// 32位单精度浮点数（西门子 Real）
        /// </summary>
        [Description("32位单精度浮点数")]
        Float,

        /// <summary>
        /// 64位双精度浮点数（西门子 LReal）
        /// </summary>
        [Description("64位双精度浮点数")]
        Double,

        /// <summary>
        /// 有符号64位长整型（西门子 LInt）
        /// </summary>
        [Description("有符号64位长整型")]
        Long,

        /// <summary>
        /// 无符号64位长整型（西门子 ULInt）
        /// </summary>
        [Description("无符号64位长整型")]
        ULong,

        /// <summary>
        /// 布尔量（西门子 Bool，按位读取）
        /// </summary>
        [Description("布尔类型")]
        Bool,

        /// <summary>
        /// 西门子 String[n]，带 2 字节长度头
        /// </summary>
        [Description("字符串类型")]
        String
    }
}
