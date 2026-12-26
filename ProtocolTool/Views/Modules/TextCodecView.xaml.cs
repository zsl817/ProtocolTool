using System.Windows.Controls;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;
using ProtocolTool.ViewModels.Modules;

namespace ProtocolTool.Views.Modules;

/// <summary>
/// 模块 2：文本与编码互转（UTF-8）
/// </summary>
[ToolModule("编码与转换", 2)]
public class TextCodecModule : IToolModule
{
    public string Title => "文本 ↔ 编码";
    public string Icon => "🔤";
    public string Description => "UTF-8 文本与十六进制/二进制互转，支持分隔符与大小写设置。";
    public ObservableObject ViewModel => _vm ??= new TextCodecViewModel();
    private TextCodecViewModel? _vm;
    public UserControl CreateView() => new TextCodecView();
}

/// <summary>文本 ↔ 编码 View（纯界面）</summary>
public partial class TextCodecView : UserControl
{
    public TextCodecView()
    {
        InitializeComponent();
    }
}
