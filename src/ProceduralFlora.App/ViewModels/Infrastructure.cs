using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ProceduralFlora.App.ViewModels;

/// <summary>Base class for dispatcher-owned observable desktop view models.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    /// <summary>Raised after an observable view-model property changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Notifies bindings that a property value has changed.</summary>
    /// <param name="name">Property name, inferred from the caller when omitted.</param>
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>Updates the backing field and raises a notification only when its value changes.</summary>
    /// <typeparam name="T">Property value type.</typeparam>
    /// <param name="field">Backing field modified in place.</param>
    /// <param name="value">Requested value.</param>
    /// <param name="name">Binding property name inferred from the caller when omitted.</param>
    /// <returns>True when the field changed.</returns>
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}

/// <summary>Adapts parameterless desktop actions and optional availability predicates to ICommand.</summary>
/// <param name="execute">Action invoked by the command.</param>
/// <param name="canExecute">Optional availability predicate; null means always enabled.</param>
public sealed class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    /// <summary>Signals that a binding should reevaluate command availability.</summary>
    public event EventHandler? CanExecuteChanged;
    /// <summary>Evaluates the optional availability predicate.</summary>
    /// <param name="parameter">Unused ICommand argument; the predicate is parameterless.</param>
    /// <returns>True when no predicate exists or the predicate returns true.</returns>
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
    /// <summary>Invokes the configured action without reevaluating availability.</summary>
    /// <param name="parameter">Unused ICommand argument.</param>
    public void Execute(object? parameter) => execute();
    /// <summary>Notifies command consumers that availability may have changed.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
