using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ProtocolTool.Mvvm;

/// <summary>
/// 实现了 INotifyPropertyChanged 的 ViewModel 基类。
/// 所有 ViewModel 继承此类即可获得属性变更通知能力。
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>触发属性变更通知</summary>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>设置字段值，值变化时触发通知。返回是否发生变化。</summary>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
