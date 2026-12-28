using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Obstruo.Service;
using Obstruo.Shared.Enums;
using Obstruo.Shared.Messages;

namespace Obstruo.Tests;

/// <summary>
/// What the dashboard is told about protection. The database is deliberately never
/// initialized: startup reports Error in exactly that situation, so it must not throw.
/// </summary>
public class ProtectionStateTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IpcServer _ipc;

    public ProtectionStateTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddObstruoServices();
        _provider = services.BuildServiceProvider();
        _ipc = _provider.GetRequiredService<IpcServer>();
    }

    public void Dispose() => _provider.Dispose();

    private FieldInfo Field(string name) =>
        typeof(IpcServer).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!;

    private void PauseUntil(DateTime utc) => Field("_pausedUntil").SetValue(_ipc, utc);
    private ProtectionState State => (ProtectionState)Field("_protectionState").GetValue(_ipc)!;

    [Fact]
    public void TamperAllClear_DuringPause_StaysPaused()
    {
        PauseUntil(DateTime.UtcNow.AddMinutes(5));
        _ipc.SetProtectionState(ProtectionState.Active);
        Assert.Equal(ProtectionState.DisabledTemporary, State);

        PauseUntil(DateTime.MinValue);
        _ipc.SetProtectionState(ProtectionState.Active);
        Assert.Equal(ProtectionState.Active, State);
    }

    [Fact]
    public void ErrorReason_IsKeptForLaterClients_UntilRecovered()
    {
        var alert = new AlertMessage
        {
            Timestamp = "2026-01-01T00:00:00Z", AlertType = AlertType.Port53Conflict,
            Severity = Severity.Critical, Message = "port 53",
        };

        _ipc.BroadcastAlert(alert);
        Assert.Null(Field("_errorAlert").GetValue(_ipc));

        _ipc.SetProtectionState(ProtectionState.Error);
        _ipc.BroadcastAlert(alert);
        Assert.Same(alert, Field("_errorAlert").GetValue(_ipc));

        _ipc.SetProtectionState(ProtectionState.Active);
        Assert.Null(Field("_errorAlert").GetValue(_ipc));
    }
}
