using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProtocolTool.Models.ModbusTCPCase
{
    /// <summary>
    /// Modbus 写入数据模型
    /// 集中管理写入输入框的默认值
    /// </summary>
    public class ModbusWriteDataModel
    {
        // 整型写入默认值
        public string WriteInt0 { get; set; } = "1";
        public string WriteInt1 { get; set; } = "2";
        public string WriteInt2 { get; set; } = "3";
        public string WriteInt3 { get; set; } = "4";
        public string WriteInt4 { get; set; } = "5";

        // 浮点写入默认值
        public string WriteFloat0 { get; set; } = "1.1";
        public string WriteFloat1 { get; set; } = "2.2";
        public string WriteFloat2 { get; set; } = "3.3";
        public string WriteFloat3 { get; set; } = "4.4";
        public string WriteFloat4 { get; set; } = "5.5";

        // 字符串写入默认值
        public string WriteString0 { get; set; } = "Hello";
        public string WriteString1 { get; set; } = "World";
    }
}
