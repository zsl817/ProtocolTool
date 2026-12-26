using System.Text;
using System.Windows;
using System.Windows.Input;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Modules;

/// <summary>
/// 数值进制转换 ViewModel：十进制/十六进制/二进制/八进制互转 + 大端字节切分。
/// </summary>
public class NumberConverterViewModel : ObservableObject
{
    private string _input = "";
    public string Input
    {
        get => _input;
        set => SetProperty(ref _input, value);
    }

    private string _result = "";
    public string Result
    {
        get => _result;
        set => SetProperty(ref _result, value);
    }

    // 进制选择：用一个枚举管理，RadioButton 通过 IsChecked 绑定到计算属性
    public enum BaseKind { Decimal, Hex, Binary, Octal }

    private BaseKind _base = BaseKind.Decimal;

    public bool IsDecimal
    {
        get => _base == BaseKind.Decimal;
        set { if (value) SetBase(BaseKind.Decimal); }
    }
    public bool IsHex
    {
        get => _base == BaseKind.Hex;
        set { if (value) SetBase(BaseKind.Hex); }
    }
    public bool IsBinary
    {
        get => _base == BaseKind.Binary;
        set { if (value) SetBase(BaseKind.Binary); }
    }
    public bool IsOctal
    {
        get => _base == BaseKind.Octal;
        set { if (value) SetBase(BaseKind.Octal); }
    }

    private void SetBase(BaseKind kind)
    {
        if (_base == kind) return;
        _base = kind;
        OnPropertyChanged(nameof(IsDecimal));
        OnPropertyChanged(nameof(IsHex));
        OnPropertyChanged(nameof(IsBinary));
        OnPropertyChanged(nameof(IsOctal));
    }

    public ICommand ConvertCommand { get; }
    public ICommand CopyCommand { get; }

    public NumberConverterViewModel()
    {
        ConvertCommand = new RelayCommand(OnConvert);
        CopyCommand = new RelayCommand(OnCopy);
    }

    private void OnConvert()
    {
        var input = Input.Trim();
        if (string.IsNullOrEmpty(input))
        {
            Result = "请输入数值";
            return;
        }

        try
        {
            long value = ParseValue(input);
            Result = BuildResult(value);
        }
        catch (Exception ex)
        {
            Result = $"解析失败：{ex.Message}";
        }
    }

    private long ParseValue(string input)
    {
        if (_base == BaseKind.Hex) return Convert.ToInt64(input.Replace("0x", "").Replace("0X", "").Trim(), 16);
        if (_base == BaseKind.Binary) return Convert.ToInt64(input.Replace(" ", ""), 2);
        if (_base == BaseKind.Octal) return Convert.ToInt64(input.TrimStart('0', 'o', 'O'), 8);
        return long.Parse(input);
    }

    private static string BuildResult(long value)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"十进制：{value}");
        sb.AppendLine($"十六进制：0x{value:X}（{value:X}）");
        sb.AppendLine($"二进制：{Convert.ToString(value, 2)}");
        sb.AppendLine($"八进制：0o{Convert.ToString(value, 8)}");

        var bytes = BigEndianBytes(value);
        sb.Append("按 8 位字节切分（大端）：");
        sb.Append(bytes.Length == 0 ? "（无）" : HexUtils.ToHexString(bytes));
        sb.AppendLine();
        sb.AppendLine($"字节数：{bytes.Length}");
        return sb.ToString();
    }

    private static byte[] BigEndianBytes(long value)
    {
        if (value < 0) return Array.Empty<byte>();
        if (value == 0) return new byte[] { 0x00 };

        var list = new List<byte>();
        while (value > 0)
        {
            list.Insert(0, (byte)(value & 0xFF));
            value >>= 8;
        }
        return list.ToArray();
    }

    private void OnCopy()
    {
        if (!string.IsNullOrEmpty(Result) && Result != "请输入数值")
            Clipboard.SetText(Result);
    }
}
