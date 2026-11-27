using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Management.Automation;
using System.Management.Automation.Runspaces;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        try
        {
            using (var script = new StreamReader(typeof(Program).Assembly.GetManifestResourceStream("game.ps1")))
            using (var session = RunspaceFactory.CreateRunspace())
            {
                session.ApartmentState = ApartmentState.STA;
                session.ThreadOptions = PSThreadOptions.UseCurrentThread;
                session.Open();
                using (var engine = PowerShell.Create())
                {
                    engine.Runspace = session;
                    engine.AddScript(script.ReadToEnd()).Invoke();
                    if (engine.HadErrors)
                        throw new InvalidOperationException(engine.Streams.Error[0].ToString());
                }
            }
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "Ошибка запуска игры", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
