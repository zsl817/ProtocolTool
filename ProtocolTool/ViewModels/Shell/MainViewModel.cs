using System.Windows.Controls;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Shell;

/// <summary>
/// 主窗口 ViewModel：组合左侧菜单、顶部区域和内容区三大组件，
/// 负责处理模块切换，协调各子 ViewModel 的联动。
/// </summary>
public class MainViewModel : ObservableObject
{
    /// <summary>左侧菜单 ViewModel</summary>
    public SidebarViewModel Sidebar { get; }

    /// <summary>顶部公共区域 ViewModel</summary>
    public HeaderViewModel Header { get; } = new();

    private UserControl? _currentView;
    /// <summary>当前模块视图（内容区显示）</summary>
    public UserControl? CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    public MainViewModel()
    {
        Sidebar = new SidebarViewModel();
        // 订阅菜单切换事件
        Sidebar.ModuleSelected += OnModuleSelected;
    }

    /// <summary>处理模块切换：更新顶部标题、描述，并切换内容视图</summary>
    private void OnModuleSelected(ModuleDescriptor desc)
    {
        Header.Title = desc.Title;
        Header.Description = desc.Description;

        // 创建视图并绑定 ViewModel
        var view = desc.Module.CreateView();
        view.DataContext = desc.Module.ViewModel;
        CurrentView = view;
    }

    /// <summary>默认选中第一个模块（程序启动时调用）</summary>
    public void SelectDefaultModule()
    {
        var first = ModuleRegistry.Modules.FirstOrDefault();
        if (first != null)
        {
            // 通过 Sidebar 的选中逻辑触发完整切换流程
            foreach (var group in Sidebar.Groups)
            {
                var item = group.Items.FirstOrDefault(i => i.Descriptor == first);
                if (item != null)
                {
                    Sidebar.OnItemClicked(item);
                    return;
                }
            }
        }
    }
}
