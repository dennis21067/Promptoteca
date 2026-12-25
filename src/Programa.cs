using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("Promptoteca")]
[assembly: AssemblyProduct("Promptoteca")]
[assembly: AssemblyCompany("Instituto Cubano de Biodiversidad")]
[assembly: AssemblyCopyright("Dennis Denis Ávila")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: ComVisible(false)]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Promptoteca
{
    static class Programa
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--selftest") return Store.AutoPrueba();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (Portada p = new Portada()) p.ShowDialog();
            Application.Run(new Principal());
            return 0;
        }
    }
}
