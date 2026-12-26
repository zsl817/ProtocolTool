using System.Reflection;

namespace ProtocolTool.Framework;

/// <summary>
/// 模块元数据：注册到菜单时携带的信息。
/// </summary>
public sealed class ModuleDescriptor
{
    public required IToolModule Module { get; init; }
    public required Type ModuleType { get; init; }
    public required string Category { get; init; }
    public required int Order { get; init; }
    public string Title => Module.Title;
    public string Icon => Module.Icon;
    public string Description => Module.Description;
}

/// <summary>
/// 模块注册中心：负责扫描、注册、查询所有工具模块。
/// </summary>
public static class ModuleRegistry
{
    private static readonly List<ModuleDescriptor> _modules = new();
    private static readonly object _lock = new();

    /// <summary>已注册的模块列表（只读快照）</summary>
    public static IReadOnlyList<ModuleDescriptor> Modules
    {
        get
        {
            lock (_lock)
                return _modules.ToArray();
        }
    }

    /// <summary>
    /// 扫描当前程序集中所有带 [ToolModule] 特性且实现 IToolModule 的类，
    /// 自动实例化并注册。这是扩展模块的自动发现入口。
    /// </summary>
    public static void ScanAndRegister()
    {
        var types = Assembly.GetExecutingAssembly().GetTypes();
        foreach (var type in types)
        {
            if (type.IsAbstract || type.IsInterface)
                continue;

            if (!typeof(IToolModule).IsAssignableFrom(type))
                continue;

            var attr = type.GetCustomAttribute<ToolModuleAttribute>();
            if (attr == null)
                continue;

            IToolModule? instance;
            try
            {
                instance = Activator.CreateInstance(type) as IToolModule;
            }
            catch
            {
                instance = null;
            }

            if (instance == null)
                continue;

            var desc = new ModuleDescriptor
            {
                Module = instance,
                ModuleType = type,
                Category = attr.Category,
                Order = attr.Order,
            };

            lock (_lock)
                _modules.Add(desc);
        }

        lock (_lock)
            _modules.Sort((a, b) =>
            {
                int c = string.Compare(a.Category, b.Category, StringComparison.Ordinal);
                if (c != 0) return c;
                return a.Order.CompareTo(b.Order);
            });
    }
}
