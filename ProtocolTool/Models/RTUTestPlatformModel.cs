using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace ProtocolTool.Models
{
    /// <summary>串口通信参数</summary>
    public class RTUTestPlatformModel
    {
      
    }

    public enum StoreArea
    {
        输出线圈0x,
        输入线圈1x,
        输出寄存器4x,
        输入寄存器3x
    }
    public class SerialConfig
    {
        public string PortName { get; set; } = "";
        public int BaudRate { get; set; } = 9600;
        public string Parity { get; set; } = "None";
        public int DataBits { get; set; } = 8;
        public string StopBits { get; set; } = "1";
        public string Endian { get; set; } = "Big-Endian";
    }
    public class LogItem
    {
        public string Text { get; set; } = "";
        public Brush Color { get; set; } = Brushes.Black;
    }
}
