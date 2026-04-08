using QuestPDF.Infrastructure;
using System.Windows;

namespace login
{
    public partial class App : Application
    {

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // ✅ Licencia para desarrollo (gratis)
            QuestPDF.Settings.License = LicenseType.Community;

            DatabaseConnection.InitializeDatabase();
        }
    }
}