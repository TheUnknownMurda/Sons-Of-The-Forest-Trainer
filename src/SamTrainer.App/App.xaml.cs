using System.Windows;

namespace SamTrainer.App;

public partial class App : Application
{
    private static Mutex _single;
    private static EventWaitHandle _show;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, "SamTrainer.SingleInstance", out var first);
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, "SamTrainer.Show");
        if (!first)
        {
            // Déjà lancé : on ramène la fenêtre existante au premier plan.
            _show.Set();
            Shutdown();
            return;
        }
        DispatcherUnhandledException += (_, ex) =>
        {
            Files.Log("Erreur : " + ex.Exception);
            ex.Handled = true;
        };
        var w = new MainWindow();
        MainWindow = w;
        w.Show();
        new Thread(() =>
        {
            while (_show.WaitOne()) Dispatcher.BeginInvoke(w.BringUp);
        }) { IsBackground = true }.Start();
    }
}
