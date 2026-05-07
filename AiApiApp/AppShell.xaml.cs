using AiApiApp.Views;

namespace AiApiApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Register secondary (detail) pages so they can be navigated to with ///route
            Routing.RegisterRoute(nameof(AddSourcePage), typeof(AddSourcePage));
            Routing.RegisterRoute(nameof(RequestDetailsPage), typeof(RequestDetailsPage));
            Routing.RegisterRoute(nameof(ResultDetailsPage), typeof(ResultDetailsPage));
        }
    }
}
