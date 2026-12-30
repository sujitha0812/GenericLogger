using CoreLogger.Manager;
using System.Windows;

namespace CoreLogger.UI.TestApp
{
    public partial class CoreLoggerTestWindow : Window
    {
        public CoreLoggerTestWindow()
        {
            InitializeComponent();
            LogManager.Initialize("PerformanceLogSettings.xml", "Performance Logger");
            DataContext = new PerformanceTestViewModel();
        }

        /// <summary>Lets a host application supply its own write target/runner
        /// (e.g. wired to a specific LogManager instance) instead of the
        /// default LogManagerWriteTarget adapter.</summary>
        public CoreLoggerTestWindow(PerfTestRunner runner)
        {
            InitializeComponent();
            LogManager.Initialize("PerformanceLogSettings.xml", "Performance Logger");
            DataContext = new PerformanceTestViewModel(runner);
        }
    }
}
