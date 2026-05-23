using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Messenger
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

                Form1 mainForm = new Form1();

                if (args.Length > 0 && File.Exists(args[0]))
                {
                    mainForm.FileToAutoPlay = args[0];
                }
                Application.Run(mainForm);
          
        }
    }
}
