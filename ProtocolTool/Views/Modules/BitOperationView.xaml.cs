using System.Windows.Controls;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.Modules;

namespace ProtocolTool.Views.Modules;

/// <summary>
/// 模块 3：位运算与反转（按位取反、位序反转、字节序反转、0/1 位图）
/// </summary>
[ToolModule("协议调试", 1)]
public class BitOperationModule : IToolModule
{
    public string Title => "位运算与反转";
    public string Icon => "🧮";
    public string Description => "字节级位处理：按位取反、位序反转（LSB↔MSB）、字节顺序反转、0/1 位图。";
    public ObservableObject ViewModel => _vm ??= new BitOperationViewModel();
    private BitOperationViewModel? _vm;
    public UserControl CreateView() => new BitOperationView();
}

/// <summary>位运算与反转 View（纯界面）</summary>
public partial class BitOperationView : UserControl
{
    public BitOperationView()
    {
        InitializeComponent();
    }
}
