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

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                using var client = new System.Net.Http.HttpClient { Timeout = System.TimeSpan.FromSeconds(1) };
                client.PostAsync("http://127.0.0.1:5000/shutdown", new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json")).Wait(1000);
            }
            catch { }

            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-Command \"Stop-Process -Name python -Force -ErrorAction SilentlyContinue\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using (var proc = System.Diagnostics.Process.Start(psi))
                {
                    proc?.WaitForExit(1000);
                }
            }
            catch { }

            base.OnExit(e);
        }
    }
}