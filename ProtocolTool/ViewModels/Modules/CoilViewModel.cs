using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Input;
using ProtocolTool.Framework;
using ProtocolTool.Models;
using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Modules;

/// <summary>
/// 线圈状态展开 / 打包 ViewModel：展开成 0/1 网格与字节明细，以及 0/1 序列反向打包。
/// </summary>
public class CoilViewModel : ObservableObject
{
    private string _coilInput = "05 CD 6B";
    public string CoilInput
    {
        get => _coilInput;
        set => SetProperty(ref _coilInput, value);
    }

    private string _startAddr = "0";
    public string StartAddr
    {
        get => _startAddr;
        set => SetProperty(ref _startAddr, value);
    }

    private string _coilCount = "";
    public string CoilCount
    {
        get => _coilCount;
        set => SetProperty(ref _coilCount, value);
    }

    private string _expandSummary = "";
    public string ExpandSummary
    {
        get => _expandSummary;
        set => SetProperty(ref _expandSummary, value);
    }

    private string _expandTextResult = "";
    public string ExpandTextResult
    {
        get => _expandTextResult;
        set => SetProperty(ref _expandTextResult, value);
    }

    private string _packInput = "";
    public string PackInput
    {
        get => _packInput;
        set => SetProperty(ref _packInput, value);
    }

    private string _packResult = "";
    public string PackResult
    {
        get => _packResult;
        set => SetProperty(ref _packResult, value);
    }

    // 显示方式
    public enum DisplayMode { GridDetail, GridOnly, DetailOnly }
    private DisplayMode _mode = DisplayMode.GridDetail;
    public bool IsGridDetail { get => _mode == DisplayMode.GridDetail; set { if (value) SetMode(DisplayMode.GridDetail); } }
    public bool IsGridOnly { get => _mode == DisplayMode.GridOnly; set { if (value) SetMode(DisplayMode.GridOnly); } }
    public bool IsDetailOnly { get => _mode == DisplayMode.DetailOnly; set { if (value) SetMode(DisplayMode.DetailOnly); } }

    private void SetMode(DisplayMode m)
    {
        if (_mode == m) return;
        _mode = m;
        OnPropertyChanged(nameof(IsGridDetail));
        OnPropertyChanged(nameof(IsGridOnly));
        OnPropertyChanged(nameof(IsDetailOnly));
    }

    private ObservableCollection<CoilByteRow> _coilRows = new();
    public ObservableCollection<CoilByteRow> CoilRows
    {
        get => _coilRows;
        set => SetProperty(ref _coilRows, value);
    }

    public ICommand ExpandCommand { get; }
    public ICommand CopyExpandCommand { get; }
    public ICommand ExampleCommand { get; }
    public ICommand PackCommand { get; }
    public ICommand CopyPackCommand { get; }

    public CoilViewModel()
    {
        ExpandCommand = new RelayCommand(OnExpand);
        CopyExpandCommand = new RelayCommand(OnCopyExpand);
        ExampleCommand = new RelayCommand(OnExample);
        PackCommand = new RelayCommand(OnPack);
        CopyPackCommand = new RelayCommand(OnCopyPack);
    }

    private void OnExample()
    {
        CoilInput = "FF 00 0F";
        StartAddr = "0";
        CoilCount = "";
        OnExpand();
    }

    private void OnExpand()
    {
        try
        {
            var bytes = HexUtils.ParseHexBytes(CoilInput);
            int startAddr = string.IsNullOrWhiteSpace(StartAddr) ? 0 : int.Parse(StartAddr.Trim());
            int totalBits = bytes.Length * 8;
            int validCount = string.IsNullOrWhiteSpace(CoilCount)
                ? totalBits
                : Math.Min(int.Parse(CoilCount.Trim()), totalBits);

            BuildResult(bytes, startAddr, validCount);
        }
        catch (Exception ex)
        {
            ExpandSummary = $"解析失败：{ex.Message}";
        }
    }

    private void BuildResult(byte[] bytes, int startAddr, int validCount)
    {
        if (bytes.Length == 0)
        {
            ExpandSummary = "请输入数据字节";
            CoilRows = new ObservableCollection<CoilByteRow>();
            ExpandTextResult = "";
            return;
        }

        int totalBits = bytes.Length * 8;
        ExpandSummary = $"字节数：{bytes.Length} ｜ 可表示线圈：{totalBits} ｜ 有效线圈：{validCount}";

        var rows = new ObservableCollection<CoilByteRow>();
        var sb = new StringBuilder();
        sb.AppendLine("字节\t十六进制\t二进制\tD7…D0\t线圈地址\t为 ON 的地址");

        for (int byteIdx = 0; byteIdx < bytes.Length; byteIdx++)
        {
            byte b = bytes[byteIdx];
            var bits = new List<CoilBit>();
            var onInByte = new List<int>();

            for (int bitIdx = 0; bitIdx < 8; bitIdx++)
            {
                int addr = startAddr + byteIdx * 8 + bitIdx;
                bool valid = addr < startAddr + validCount;
                bool on = (b & (1 << bitIdx)) != 0;

                bits.Add(new CoilBit
                {
                    BitIndex = bitIdx,
                    Address = addr,
                    IsOn = on,
                    IsValid = valid,
                });

                if (valid && on)
                    onInByte.Add(addr);
            }

            string bin = Convert.ToString(b, 2).PadLeft(8, '0');
            string addrRange = $"{startAddr + byteIdx * 8} ～ {startAddr + byteIdx * 8 + 7}";
            string onList = onInByte.Count > 0 ? string.Join(", ", onInByte) : "";
            sb.AppendLine($"{byteIdx}\t0x{b:X2}\t{bin}\t{addrRange}\t{onList}");

            rows.Add(new CoilByteRow
            {
                Header = $"字节 {byteIdx}  0x{b:X2}",
                AddressRange = $"地址 {addrRange}",
                Bits = bits,
            });
        }

        CoilRows = rows;
        ExpandTextResult = sb.ToString();
    }

    private void OnCopyExpand()
    {
        if (!string.IsNullOrEmpty(ExpandTextResult))
            Clipboard.SetText(ExpandTextResult);
    }

    private void OnPack()
    {
        try
        {
            var input = PackInput.Replace(",", " ").Replace("，", " ").Replace(" ", "");

            if (string.IsNullOrEmpty(input))
            {
                PackResult = "请输入 0/1 序列";
                return;
            }

            var bytes = new List<byte>();
            for (int i = 0; i < input.Length; i += 8)
            {
                int remaining = Math.Min(8, input.Length - i);
                byte b = 0;
                for (int j = 0; j < remaining; j++)
                {
                    char c = input[i + j];
                    if (c != '0' && c != '1')
                        throw new FormatException($"非法字符 '{c}'，只允许 0 或 1");
                    if (c == '1')
                        b |= (byte)(1 << j);
                }
                bytes.Add(b);
            }

            PackResult = HexUtils.ToHexString(bytes.ToArray());
        }
        catch (Exception ex)
        {
            PackResult = $"打包失败：{ex.Message}";
        }
    }

    private void OnCopyPack()
    {
        if (!string.IsNullOrEmpty(PackResult))
            Clipboard.SetText(PackResult);
    }
}
