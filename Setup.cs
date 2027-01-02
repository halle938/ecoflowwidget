using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace EcoFlowWidgetSetup {
    class InstallSettings {
        public string AccessKey = "", SecretKey = "", Serial = "", Region = "EU";
        public double Capacity = 0;
        public bool Demo = true, AutoStart = true, ShowInputWhenCharging = false, ShowOnAllTaskbars = false;
        public int RefreshInterval = 1000;
        static string SettingsPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EcoFlowWidget","settings.dat"); } }
        public static InstallSettings Load() {
            try {
                byte[] raw=ProtectedData.Unprotect(File.ReadAllBytes(SettingsPath),null,DataProtectionScope.CurrentUser);
                return new JavaScriptSerializer().Deserialize<InstallSettings>(Encoding.UTF8.GetString(raw)) ?? new InstallSettings();
            } catch { return new InstallSettings(); }
        }
        public void Save() {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            byte[] raw=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this));
            File.WriteAllBytes(SettingsPath,ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser));
        }
    }
    static class Startup {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName="EcoFlowWidget";
        public static void Apply(bool enabled,string exe) {
            using (var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (key == null) throw new IOException("Could not open Windows startup settings.");
                if (enabled) key.SetValue(ValueName,"\""+exe+"\"",RegistryValueKind.String);
                else key.DeleteValue(ValueName,false);
            }
        }
    }
    class InstallerForm : Form {
        readonly bool russian=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
        readonly TextBox path;
        readonly CheckBox startup;
        readonly Label status;
        readonly Button install;
        string T(string en,string ru) { return russian ? ru : en; }
        public InstallerForm() {
            Text=T("EcoFlow Widget Setup","Установка EcoFlow Widget");
            StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=true;
            ClientSize=new Size(560,225); Font=new Font("Segoe UI",9f);
            BackColor=Color.FromArgb(30,32,36); ForeColor=Color.White;

            var title=new Label { Text=T("Install EcoFlow Widget","Установка EcoFlow Widget"),Font=new Font("Segoe UI",15f,FontStyle.Bold),
                ForeColor=Color.White,AutoSize=true,Location=new Point(20,18) };
            Controls.Add(title);
            var info=new Label { Text=T("Choose where to install the widget and whether it starts with Windows.","Выберите папку установки и настройте запуск вместе с Windows."),
                ForeColor=Color.FromArgb(190,195,205),AutoSize=true,Location=new Point(22,55) };
            Controls.Add(info);

            path=new TextBox { Location=new Point(22,98),Size=new Size(410,27),Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","EcoFlowWidget") };
            Controls.Add(path);
            var browse=new Button { Text=T("Browse…","Обзор…"),Location=new Point(442,96),Size=new Size(96,30) };
            browse.Click += delegate {
                using (var dialog=new FolderBrowserDialog()) {
                    dialog.Description=T("Select an installation folder","Выберите папку установки");
                    dialog.SelectedPath=Directory.Exists(path.Text) ? path.Text : Path.GetDirectoryName(path.Text);
                    if (dialog.ShowDialog(this) == DialogResult.OK) path.Text=Path.Combine(dialog.SelectedPath,"EcoFlowWidget");
                }
            };
            Controls.Add(browse);

            startup=new CheckBox { Text=T("Start EcoFlow Widget with Windows","Запускать EcoFlow Widget при входе в Windows"),
                AutoSize=true,Location=new Point(22,140),ForeColor=Color.White,Checked=InstallSettings.Load().AutoStart };
            Controls.Add(startup);
            status=new Label { Text="",AutoSize=true,Location=new Point(22,181),ForeColor=Color.FromArgb(255,165,130) };
            Controls.Add(status);
            install=new Button { Text=T("Install","Установить"),Location=new Point(442,174),Size=new Size(96,32),DialogResult=DialogResult.None };
            install.Click += InstallClicked; Controls.Add(install);
            AcceptButton=install;
        }
        void InstallClicked(object sender,EventArgs e) {
            string folder=path.Text.Trim();
            if (String.IsNullOrWhiteSpace(folder)) { status.Text=T("Choose an installation folder.","Выберите папку установки."); return; }
            try {
                string full=Path.GetFullPath(folder);
                Directory.CreateDirectory(full);
                string exe=Path.Combine(full,"EcoFlowWidget.exe");
                using (Stream source=Assembly.GetExecutingAssembly().GetManifestResourceStream("EcoFlowWidget.exe")) {
                    if (source == null) throw new InvalidOperationException("The application file is missing from the installer.");
                    using (var target=File.Create(exe)) source.CopyTo(target);
                }
                InstallSettings settings=InstallSettings.Load(); settings.AutoStart=startup.Checked; settings.Save();
                Startup.Apply(startup.Checked,exe);
                CreateStartMenuShortcut(exe);
                ProcessStart(exe);
                MessageBox.Show(this,T("EcoFlow Widget was installed.","EcoFlow Widget установлен."),Text,MessageBoxButtons.OK,MessageBoxIcon.Information);
                Close();
            } catch (Exception ex) {
                status.Text=T("Installation failed: ","Не удалось установить: ")+ex.Message;
            }
        }
        void CreateStartMenuShortcut(string exe) {
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Microsoft","Windows","Start Menu","Programs");
            Directory.CreateDirectory(folder);
            string shortcutPath=Path.Combine(folder,"EcoFlow Widget.lnk");
            Type shellType=Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell=null, shortcut=null;
            try {
                shell=Activator.CreateInstance(shellType);
                shortcut=shellType.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[] { shortcutPath });
                Type type=shortcut.GetType();
                type.InvokeMember("TargetPath",BindingFlags.SetProperty,null,shortcut,new object[] { exe });
                type.InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,shortcut,new object[] { Path.GetDirectoryName(exe) });
                type.InvokeMember("Description",BindingFlags.SetProperty,null,shortcut,new object[] { "EcoFlow Widget" });
                type.InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,null);
            } finally {
                if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
                if (shell != null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
            }
        }
        static void ProcessStart(string exe) {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { WorkingDirectory=Path.GetDirectoryName(exe) });
        }
    }
    static class Program {
        [STAThread] static void Main() {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm());
        }
    }
}
