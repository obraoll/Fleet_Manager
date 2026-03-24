using FleetManager.Services;

namespace FleetManager.Tests;

public class ApplicationNavigationServiceTests
{
    [Fact]
    public void NavigateToVehicleByRegistration_Trims_And_Calls_Handler()
    {
        var nav = new ApplicationNavigationService();
        string? got = null;
        nav.RegisterHandler(r => got = r);
        nav.NavigateToVehicleByRegistration(" AB-999-ZZ ");
        Assert.Equal("AB-999-ZZ", got);
    }

    [Fact]
    public void NavigateToVehicleByRegistration_Ignores_Null_Or_Empty()
    {
        var nav = new ApplicationNavigationService();
        var called = false;
        nav.RegisterHandler(_ => called = true);
        nav.NavigateToVehicleByRegistration(null);
        nav.NavigateToVehicleByRegistration("   ");
        Assert.False(called);
    }

    [Fact]
    public void NavigateToView_Trims_And_Calls_View_Handler()
    {
        var nav = new ApplicationNavigationService();
        string? got = null;
        nav.RegisterViewNavigation(v => got = v);
        nav.NavigateToView(" StatisticsView ");
        Assert.Equal("StatisticsView", got);
    }
}
