namespace ProtocolTool.Framework;

/// <summary>
/// 标记一个类为工具模块。框架启动时通过反射扫描程序集，
/// 所有带此特性的 <see cref="IToolModule"/> 实现都会被自动注册。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class ToolModuleAttribute : Attribute
{
    /// <summary>模块分组（用于菜单分组，如 "协议调试"、"编码转换"）</summary>
    public string Category { get; set; } = "通用";

    /// <summary>菜单排序值，越小越靠前</summary>
    public int Order { get; set; } = 0;

    public ToolModuleAttribute() { }

    public ToolModuleAttribute(string category, int order = 0)
    {
        Category = category;
        Order = order;
    }
}
