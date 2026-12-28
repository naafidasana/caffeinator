using System.Runtime.InteropServices;

namespace Caffeinator;

[Flags]
internal enum ExecutionState : uint
{
    SystemRequired = 0x00000001,
    DisplayRequired = 0x00000002,
    Continuous = 0x80000000,
}

internal sealed class AwakeService(
    Func<ExecutionState, bool> setState, TimeProvider clock, TimeSpan? duration = null, bool keepDisplayOn = true)
{
    private DateTimeOffset? _deadline;

    public AwakeService(TimeSpan? duration, bool keepDisplayOn)
        : this(SetWindowsState, TimeProvider.System, duration, keepDisplayOn) { }

    public event Action? Changed;

    public bool IsAwake { get; private set; }

    public bool KeepDisplayOn { get; private set; } = keepDisplayOn;

    public TimeSpan? Duration { get; private set; } = duration;

    public TimeSpan? Remaining => _deadline - clock.GetUtcNow();

    public bool Start(TimeSpan? duration)
    {
        if (!setState(AwakeFlags(KeepDisplayOn)))
        {
            return false;
        }

        IsAwake = true;
        Duration = duration;
        _deadline = clock.GetUtcNow() + duration;
        Changed?.Invoke();
        return true;
    }

    public bool Stop()
    {
        if (!setState(ExecutionState.Continuous))
        {
            return false;
        }

        IsAwake = false;
        _deadline = null;
        Changed?.Invoke();
        return true;
    }

    public bool Toggle() => IsAwake ? Stop() : Start(Duration);

    public bool SetKeepDisplayOn(bool keepDisplayOn)
    {
        if (IsAwake && !setState(AwakeFlags(keepDisplayOn)))
        {
            return false;
        }

        KeepDisplayOn = keepDisplayOn;
        Changed?.Invoke();
        return true;
    }

    public void Tick()
    {
        if (Remaining <= TimeSpan.Zero)
        {
            Stop();
        }
    }

    private static ExecutionState AwakeFlags(bool keepDisplayOn) =>
        ExecutionState.Continuous
        | ExecutionState.SystemRequired
        | (keepDisplayOn ? ExecutionState.DisplayRequired : 0);

    private static bool SetWindowsState(ExecutionState state) => SetThreadExecutionState(state) != 0;

    [DllImport("kernel32.dll")]
    private static extern ExecutionState SetThreadExecutionState(ExecutionState esFlags);
}
