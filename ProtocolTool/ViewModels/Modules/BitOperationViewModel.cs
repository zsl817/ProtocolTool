using System.Windows;
using System.Windows.Input;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Modules;

/// <summary>
/// 位运算与反转 ViewModel：按位取反、位序反转、字节序反转、0/1 位图。
/// </summary>
public class BitOperationViewModel : ObservableObject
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

    public ICommand InvertCommand { get; }
    public ICommand BitReverseCommand { get; }
    public ICommand ByteReverseCommand { get; }
    public ICommand BitmapCommand { get; }
    public ICommand CopyCommand { get; }

    public BitOperationViewModel()
    {
        InvertCommand = new RelayCommand(OnInvert);
        BitReverseCommand = new RelayCommand(OnBitReverse);
        ByteReverseCommand = new RelayCommand(OnByteReverse);
        BitmapCommand = new RelayCommand(OnBitmap);
        CopyCommand = new RelayCommand(OnCopy);
    }

    private byte[] ReadInput() => HexUtils.ParseHexBytes(Input);

    private void OnInvert()
    {
        try
        {
            var bytes = ReadInput();
            Result = HexUtils.ToHexString(bytes.Select(b => (byte)(b ^ 0xFF)).ToArray());
        }
        catch (Exception ex) { Result = $"解析失败：{ex.Message}"; }
    }

    private void OnBitReverse()
    {
        try
        {
            var bytes = ReadInput();
            Result = HexUtils.ToHexString(bytes.Select(ReverseBits).ToArray());
        }
        catch (Exception ex) { Result = $"解析失败：{ex.Message}"; }
    }

    private void OnByteReverse()
    {
        try
        {
            var bytes = ReadInput();
            Array.Reverse(bytes);
            Result = HexUtils.ToHexString(bytes);
        }
        catch (Exception ex) { Result = $"解析失败：{ex.Message}"; }
    }

    private void OnBitmap()
    {
        try
        {
            var bytes = ReadInput();
            var lines = new List<string>();
            foreach (var b in bytes)
            {
                var bin = Convert.ToString(b, 2).PadLeft(8, '0');
                var bits = string.Join(" ", bin.Select(c => c.ToString()));
                lines.Add($"0x{b:X2} = {bin}   [{bits}]");
            }
            Result = string.Join("\n", lines);
        }
        catch (Exception ex) { Result = $"解析失败：{ex.Message}"; }
    }

    private static byte ReverseBits(byte b)
    {
        byte result = 0;
        for (int i = 0; i < 8; i++)
            result = (byte)((result << 1) | ((b >> i) & 1));
        return result;
    }

    private void OnCopy()
    {
        if (!string.IsNullOrEmpty(Result))
            Clipboard.SetText(Result);
    }
}
