using Jarvis.Data;
using Microsoft.Extensions.Configuration;
using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;

namespace Jarvis
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : System.Windows.Application
    {
        public static IConfiguration Configuration { get; private set; }
        public static DatabaseService Database { get; private set; } = null!;
        public static CommandRepository Commands { get; private set; } = null!;
        public static SettingsRepository Settings { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            // 1. Загрузка конфигурации
            Configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            // 2. Инициализация БД (создаст таблицы, если их нет)
            Database = new DatabaseService(Configuration);
            Database.Initialize();

            // 3. Репозитории
            Commands = new CommandRepository(Database);
            Settings = new SettingsRepository(Database);

            base.OnStartup(e);
        }
    }

}
