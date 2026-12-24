using System;
using System.Windows.Forms;
namespace ISITnetTool.Modern
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainFormModern());
        }
    }
}
