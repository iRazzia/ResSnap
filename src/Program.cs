using System;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("ResSnap")]
[assembly: AssemblyDescription("Outil communautaire pour basculer entre deux réglages d'écran")]
[assembly: AssemblyProduct("ResSnap")]
[assembly: AssemblyCompany("Razzia")]
[assembly: AssemblyVersion("1.1.3.0")]
[assembly: AssemblyFileVersion("1.1.3.0")]

namespace ResSnap
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
