using System.Windows.Controls;

namespace ProtocolTool.Views.Shell;

/// <summary>
/// 左侧菜单组件（View）。无业务逻辑，仅负责渲染 SidebarViewModel 的数据。
/// </summary>
public partial class SidebarView : UserControl
{
    public SidebarView()
    {
        InitializeComponent();
    }
}
