using System.Windows.Controls;
using ProtocolTool.Mvvm;

namespace ProtocolTool.Framework;

/// <summary>
/// 工具模块接口。所有功能模块都实现此接口，由框架自动发现并加载到左侧菜单。
/// 每个模块采用 MVVM：提供 ViewModel（业务逻辑）和对应 View（UserControl）。
/// </summary>
public interface IToolModule
{
    /// <summary>模块显示名称（出现在左侧菜单）</summary>
    string Title { get; }

    /// <summary>模块图标（可选，用简单符号/emoji 或留空）</summary>
    string Icon { get; }

    /// <summary>模块描述（显示在顶部公共区域）</summary>
    string Description { get; }

    /// <summary>模块的 ViewModel 实例（承载业务逻辑与状态）</summary>
    ObservableObject ViewModel { get; }

    /// <summary>创建模块的视图（UserControl），其 DataContext 由框架自动绑定为 <see cref="ViewModel"/>。</summary>
    UserControl CreateView();
}
