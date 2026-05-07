using AiApiApp.Services;

namespace AiApiApp
{
    public partial class App : Application
    {
        public App(IDatabaseService db)
        {
            InitializeComponent();

            // Initialise SQLite tables before any page loads
            db.InitialiseAsync().GetAwaiter().GetResult();

            MainPage = new AppShell();
        }
    }
}

