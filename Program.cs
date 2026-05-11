using System;
using System.Windows.Forms;
using GestaoOrdensServico.Infra;
using GestaoOrdensServico.UI;

namespace GestaoOrdensServico
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            SerilogBootstrap.Configure();

            try
            {
                Application.Run(new MainForm());
            }
            finally
            {
                SerilogBootstrap.Close();
            }
        }
    }
}
