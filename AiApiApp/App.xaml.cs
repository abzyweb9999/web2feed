using AiApiApp.Services;

namespace AiApiApp
{
public partial class App : Application
{
    private readonly ISchedulingService _schedulingService;

    public App(IDatabaseService db, ISchedulingService schedulingService)
    {
        InitializeComponent();
        _schedulingService = schedulingService;

        // Start initialization and scheduling
        Task.Run(async () => 
        {
            try 
            {
                await db.InitialiseAsync();
                _schedulingService.Start();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Startup Error: {ex.Message}");
            }
        });
    }

    protected override void OnSleep()
    {
        base.OnSleep();
        // Optionally stop or adjust scheduling when sleeping
    }

    protected override void OnResume()
    {
        base.OnResume();
        // Resume scheduling if stopped
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
}
