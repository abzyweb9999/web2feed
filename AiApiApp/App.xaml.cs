using AiApiApp.Services;

namespace AiApiApp
{
    public partial class App : Application
    {
        public App(IDatabaseService db)
        {
InitializeComponent();
    MainPage = new AppShell();

    // Starte die Initialisierung ohne den Main-Thread zu blockieren
    Task.Run(async () => 
    {
        try 
        {
            await db.InitialiseAsync();
        }
        catch (Exception ex)
        {
            // Hier kannst du Fehler loggen
            System.Diagnostics.Debug.WriteLine($"DB-Fehler: {ex.Message}");
        }
    });
        }
    }
}

