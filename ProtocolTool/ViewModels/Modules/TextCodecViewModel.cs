using System.Text;
using System.Windows;
using System.Windows.Input;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Modules;

/// <summary>
/// 文本 ↔ 编码 ViewModel：UTF-8 文本与十六进制/二进制互转，支持分隔符与大小写。
/// </summary>
public class TextCodecViewModel : ObservableObject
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

    public enum Direction { TextToHex, TextToBin, HexToText, BinToText }
    private Direction _direction = Direction.TextToHex;

    public bool IsTextToHex { get => _direction == Direction.TextToHex; set { if (value) SetDirection(Direction.TextToHex); } }
    public bool IsTextToBin { get => _direction == Direction.TextToBin; set { if (value) SetDirection(Direction.TextToBin); } }
    public bool IsHexToText { get => _direction == Direction.HexToText; set { if (value) SetDirection(Direction.HexToText); } }
    public bool IsBinToText { get => _direction == Direction.BinToText; set { if (value) SetDirection(Direction.BinToText); } }

    private void SetDirection(Direction d)
    {
        if (_direction == d) return;
        _direction = d;
        OnPropertyChanged(nameof(IsTextToHex));
        OnPropertyChanged(nameof(IsTextToBin));
        OnPropertyChanged(nameof(IsHexToText));
        OnPropertyChanged(nameof(IsBinToText));
    }

    private bool _useSpace = true;
    public bool UseSpaceSeparator { get => _useSpace; set { if (value) SetSeparator(true); } }
    public bool NoSeparator { get => !_useSpace; set { if (value) SetSeparator(false); } }
    private void SetSeparator(bool useSpace)
    {
        if (_useSpace == useSpace) return;
        _useSpace = useSpace;
        OnPropertyChanged(nameof(UseSpaceSeparator));
        OnPropertyChanged(nameof(NoSeparator));
    }

    private bool _useUpper = true;
    public bool UseUpper { get => _useUpper; set { if (value) SetCase(true); } }
    public bool UseLower { get => !_useUpper; set { if (value) SetCase(false); } }
    private void SetCase(bool upper)
    {
        if (_useUpper == upper) return;
        _useUpper = upper;
        OnPropertyChanged(nameof(UseUpper));
        OnPropertyChanged(nameof(UseLower));
    }

    public ICommand ConvertCommand { get; }
    public ICommand CopyCommand { get; }

    public TextCodecViewModel()
    {
        ConvertCommand = new RelayCommand(OnConvert);
        CopyCommand = new RelayCommand(OnCopy);
    }

    private void OnConvert()
    {
        try
        {
            Result = DoConvert(Input);
        }
        catch (Exception ex)
        {
            Result = $"转换失败：{ex.Message}";
        }
    }

    private string DoConvert(string input)
    {
        if (_direction == Direction.TextToHex || _direction == Direction.TextToBin)
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            string sep = _useSpace ? " " : "";
            if (_direction == Direction.TextToHex)
            {
                string hex = HexUtils.ToHexString(bytes, _useUpper, sep);
                return string.IsNullOrEmpty(hex) ? "（空输入）" : hex;
            }
            else
            {
                string bin = HexUtils.ToBinaryString(bytes, sep);
                return string.IsNullOrEmpty(bin) ? "（空输入）" : bin;
            }
        }
        else if (_direction == Direction.HexToText)
        {
            var bytes = HexUtils.ParseHexBytes(input);
            return Encoding.UTF8.GetString(bytes);
        }
        else
        {
            var bytes = HexUtils.ParseBinaryString(input);
            return Encoding.UTF8.GetString(bytes);
        }
    }

    private void OnCopy()
    {
        if (!string.IsNullOrEmpty(Result))
            Clipboard.SetText(Result);
    }
}
