using System.Collections.ObjectModel;
using System.Windows.Input;
using ProtocolTool.Framework;
using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Shell;

/// <summary>菜单分组视图模型（一组分类 + 分类下的模块项）</summary>
public class MenuGroupViewModel : ObservableObject
{
    public string Category { get; init; } = "";
    public ObservableCollection<MenuItemViewModel> Items { get; } = new();
}

/// <summary>菜单项视图模型（对应一个工具模块）</summary>
public class MenuItemViewModel : ObservableObject
{
    public required ModuleDescriptor Descriptor { get; init; }

    public string Title => Descriptor.Title;
    public string Icon => Descriptor.Icon;
    public string DisplayText => string.IsNullOrEmpty(Icon) ? Title : $"{Icon}  {Title}";

    private bool _isSelected;
    /// <summary>是否选中（控制菜单高亮）</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

/// <summary>
/// 左侧菜单 ViewModel：负责将注册的模块组织成分组列表，
/// 并维护当前选中项。是独立的可复用组件。
/// </summary>
public class SidebarViewModel : ObservableObject
{
    /// <summary>品牌主标题</summary>
    public string BrandTitle { get; set; } = "上位机测试工具";

    /// <summary>品牌副标题</summary>
    public string BrandSubtitle { get; set; } = "Protocol Tool";

    private ObservableCollection<MenuGroupViewModel> _groups = new();
    public ObservableCollection<MenuGroupViewModel> Groups
    {
        get => _groups;
        private set => SetProperty(ref _groups, value);
    }

    private MenuItemViewModel? _selectedItem;
    public MenuItemViewModel? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (_selectedItem == value)
                return;

            // 取消旧选中
            if (_selectedItem != null)
                _selectedItem.IsSelected = false;

            _selectedItem = value;

            // 高亮新选中
            if (_selectedItem != null)
                _selectedItem.IsSelected = true;

            OnPropertyChanged();
            OnPropertyChanged(nameof(IsAnySelected));
        }
    }

    public bool IsAnySelected => SelectedItem != null;

    /// <summary>模块切换请求事件（由 MainViewModel 订阅）</summary>
    public event Action<ModuleDescriptor>? ModuleSelected;

    /// <summary>菜单项点击命令（供 View 绑定）</summary>
    public ICommand SelectItemCommand { get; }

    /// <summary>构造并载入模块分组</summary>
    public SidebarViewModel()
    {
        SelectItemCommand = new RelayCommand<MenuItemViewModel>(item =>
        {
            if (item != null)
                OnItemClicked(item);
        });
        LoadModules();
    }

    /// <summary>根据模块注册中心构建分组菜单</summary>
    public void LoadModules()
    {
        var groups = new ObservableCollection<MenuGroupViewModel>();
        MenuGroupViewModel? current = null;

        foreach (var desc in ModuleRegistry.Modules)
        {
            if (current == null || current.Category != desc.Category)
            {
                current = new MenuGroupViewModel { Category = desc.Category };
                groups.Add(current);
            }

            current.Items.Add(new MenuItemViewModel { Descriptor = desc });
        }

        Groups = groups;
    }

    /// <summary>由 View 调用：用户点击了某个菜单项</summary>
    public void OnItemClicked(MenuItemViewModel item)
    {
        SelectedItem = item;
        ModuleSelected?.Invoke(item.Descriptor);
    }
}
