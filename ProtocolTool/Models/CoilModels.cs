using System.Windows.Media;

namespace ProtocolTool.Models;

/// <summary>网格中的单个线圈位（数据模型）</summary>
public class CoilBit
{
    public int BitIndex { get; set; }
    public int Address { get; set; }
    public bool IsOn { get; set; }
    public bool IsValid { get; set; }

    /// <summary>位序号标签（D0～D7）</summary>
    public string BitLabel => $"D{BitIndex}";

    /// <summary>状态标签</summary>
    public string StateLabel => !IsValid ? "—" : (IsOn ? "ON" : "OFF");

    /// <summary>格子背景色</summary>
    public Brush CellBg
    {
        get
        {
            if (!IsValid)
                return new SolidColorBrush(Color.FromRgb(0xF2, 0xF3, 0xF7));
            return IsOn
                ? new SolidColorBrush(Color.FromRgb(0xE6, 0xF7, 0xEE))
                : new SolidColorBrush(Color.FromRgb(0xFB, 0xEF, 0xEF));
        }
    }

    /// <summary>状态文字颜色</summary>
    public Brush StateFg
    {
        get
        {
            if (!IsValid)
                return new SolidColorBrush(Color.FromRgb(0xAA, 0xAF, 0xBB));
            return IsOn
                ? new SolidColorBrush(Color.FromRgb(0x18, 0xA0, 0x5A))
                : new SolidColorBrush(Color.FromRgb(0xD0, 0x3A, 0x32));
        }
    }
}

/// <summary>网格中的一行（一个字节）</summary>
public class CoilByteRow
{
    public string Header { get; set; } = "";
    public string AddressRange { get; set; } = "";
    public List<CoilBit> Bits { get; set; } = new();
}
