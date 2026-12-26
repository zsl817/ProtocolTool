using System.Windows.Controls;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.Modules;

namespace ProtocolTool.Views.Modules;

/// <summary>
/// 模块 4：线圈状态展开图 + 反向打包
/// </summary>
[ToolModule("协议调试", 2)]
public class CoilModule : IToolModule
{
    public string Title => "线圈状态展开 / 打包";
    public string Icon => "🎛️";
    public string Description => "Modbus 线圈状态展开成 0/1 网格与字节明细，以及 0/1 序列反向打包成十六进制。";
    public ObservableObject ViewModel => _vm ??= new CoilViewModel();
    private CoilViewModel? _vm;
    public UserControl CreateView() => new CoilView();
}

/// <summary>线圈状态展开 / 打包 View（纯界面）</summary>
public partial class CoilView : UserControl
{
    public CoilView()
    {
        InitializeComponent();
    }
}
