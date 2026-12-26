using System.Windows.Controls;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.Modules;

namespace ProtocolTool.Views.Modules;

/// <summary>
/// 模块 1：数值进制转换（十进制/十六进制/二进制/八进制互转 + 大端字节切分）
/// </summary>
[ToolModule("编码与转换", 1)]
public class NumberConverterModule : IToolModule
{
    public string Title => "数值进制转换";
    public string Icon => "🔢";
    public string Description => "数字本身的进制互转：十进制、十六进制、二进制、八进制，以及大端字节切分。";
    public ObservableObject ViewModel => _vm ??= new NumberConverterViewModel();
    private NumberConverterViewModel? _vm;
    public UserControl CreateView() => new NumberConverterView();
}

/// <summary>数值进制转换 View（纯界面，DataContext 由框架绑定）</summary>
public partial class NumberConverterView : UserControl
{
    public NumberConverterView()
    {
        InitializeComponent();
    }
}
