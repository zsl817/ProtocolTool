using ProtocolTool.Mvvm;

namespace ProtocolTool.ViewModels.Shell;

/// <summary>
/// 顶部公共区域 ViewModel：显示当前模块的标题与描述。
/// </summary>
public class HeaderViewModel : ObservableObject
{
    private string _title = "";
    /// <summary>当前模块标题</summary>
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    private string _description = "";
    /// <summary>当前模块描述</summary>
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }
}
