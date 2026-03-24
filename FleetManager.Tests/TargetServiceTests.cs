using FleetManager.Services;

namespace FleetManager.Tests;

public class TargetServiceTests
{
    [Fact]
    public async Task ValidateTargetAsync_Rejects_Invalid_Consumption()
    {
        var svc = new TargetService();
        var (ok, msg) = await svc.ValidateTargetAsync(new PerformanceTarget
        {
            VehicleId = 1,
            TargetConsumption = 0,
            MaxMonthlyCost = 100
        });
        Assert.False(ok);
        Assert.Contains("positive", msg, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ValidateTargetAsync_Accepts_Valid_Target()
    {
        var svc = new TargetService();
        var (ok, _) = await svc.ValidateTargetAsync(new PerformanceTarget
        {
            VehicleId = 1,
            TargetConsumption = 7.5m,
            MaxMonthlyCost = 400
        });
        Assert.True(ok);
    }
}
