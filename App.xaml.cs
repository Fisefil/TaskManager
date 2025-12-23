using System.Windows;
using TaskManager.tools.DB;

namespace TaskManager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var db = new DataAccess("tasks.db");
            db.InitializeDatabase();

            var window = new MainWindow();
            window.Show();
        }
    }

}
