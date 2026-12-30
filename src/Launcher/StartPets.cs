using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("小蝶和汐桃 · 一起启动")]
[assembly: AssemblyDescription("Launch the two desktop companions from the extracted folder")]
[assembly: AssemblyVersion("1.6.1.0")]
[assembly: AssemblyFileVersion("1.6.1.0")]

internal static class StartPets
{
    [STAThread]
    private static int Main()
    {
        string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pets");
        string[] programs = { "Xiaodie.exe", "Xitao.exe" };
        try
        {
            foreach (string program in programs)
            {
                if (!File.Exists(Path.Combine(directory, program)))
                    throw new FileNotFoundException("缺少 pets\\" + program +
                        "。请先把下载的 ZIP 完整解压到一个文件夹，再启动。");
            }
            foreach (string program in programs)
            {
                var start = new ProcessStartInfo(Path.Combine(directory, program))
                {
                    WorkingDirectory = directory,
                    UseShellExecute = false
                };
                using (Process child = Process.Start(start)) { }
            }
            return 0;
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "小蝶和汐桃 · 启动失败",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
