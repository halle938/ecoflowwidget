using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace EcoFlowWidget {
    public class Settings {
        public string AccessKey = "", SecretKey = "", Serial = "", Region = "EU";
        public double Capacity = 0;
        public bool Demo = true;
        public bool AutoStart = true;
        public bool ShowInputWhenCharging = false;
        public bool ShowOnAllTaskbars = false;
        public int RefreshInterval = 1000;
        public static readonly int[] RefreshIntervals = { 500, 1000, 2000, 5000, 10000, 30000, 60000 };
        public static int SafeRefreshInterval(int value) { return Math.Max(500,Math.Min(60000,value)); }
        public static string FileName { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EcoFlowWidget", "settings.dat"); } }
        public static Settings Load() {
            try {
                byte[] raw = ProtectedData.Unprotect(File.ReadAllBytes(FileName), null, DataProtectionScope.CurrentUser);
                return new JavaScriptSerializer().Deserialize<Settings>(Encoding.UTF8.GetString(raw)) ?? new Settings();
            } catch { return new Settings(); }
        }
        public void Save() {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            byte[] raw = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this));
            File.WriteAllBytes(FileName, ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser));
            Startup.Apply(AutoStart);
        }
        public Settings Copy() { return (Settings)MemberwiseClone(); }
    }
    static class Startup {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "EcoFlowWidget";
        public static void Apply(bool enabled) {
            using (var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (key == null) throw new IOException("Could not open the Windows startup settings.");
                if (enabled) key.SetValue(ValueName,"\"" + Application.ExecutablePath + "\"",RegistryValueKind.String);
                else key.DeleteValue(ValueName,false);
            }
        }
    }
    public class Reading {
        public double? Soc, Out, In, Minutes;
        public string Name = "", Error = "";
        public bool Charging;
    }
    public static class Api {
        static string cachedAccount="", cachedSerial="", cachedName="";
        static string Host(Settings s) { return s.Region == "US" ? "https://api.ecoflow.com" : "https://api-e.ecoflow.com"; }
        static object Get(Settings s, string path, string sn) {
            string nonce = new Random(Guid.NewGuid().GetHashCode()).Next(100000, 1000000).ToString(CultureInfo.InvariantCulture);
            string stamp = ((long)(DateTime.UtcNow - new DateTime(1970,1,1)).TotalMilliseconds).ToString(CultureInfo.InvariantCulture);
            string query = String.IsNullOrEmpty(sn) ? "" : "sn=" + sn + "&";
            string payload = query + "accessKey=" + s.AccessKey + "&nonce=" + nonce + "&timestamp=" + stamp;
            string sign;
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(s.SecretKey))) {
                sign = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            }
            var req = (HttpWebRequest)WebRequest.Create(Host(s) + path + (String.IsNullOrEmpty(sn) ? "" : "?sn=" + Uri.EscapeDataString(sn)));
            req.Method = "GET"; req.Timeout = 15000; req.ReadWriteTimeout = 15000;
            req.Headers["accessKey"] = s.AccessKey; req.Headers["nonce"] = nonce;
            req.Headers["timestamp"] = stamp; req.Headers["sign"] = sign;
            using (var response = req.GetResponse()) using (var reader = new StreamReader(response.GetResponseStream())) {
                var root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
                if (!root.ContainsKey("code") || Convert.ToString(root["code"]) != "0") {
                    string code = root.ContainsKey("code") ? Convert.ToString(root["code"]) : "?";
                    throw new Exception(L.F("apierr",code));
                }
                return root.ContainsKey("data") ? root["data"] : null;
            }
        }
        static void Flatten(object value, string prefix, Dictionary<string, object> d) {
            var map = value as Dictionary<string, object>;
            if (map == null) return;
            foreach (var pair in map) {
                string key = String.IsNullOrEmpty(prefix) ? pair.Key : prefix + "." + pair.Key;
                d[key.ToLowerInvariant()] = pair.Value;
                if (pair.Value is Dictionary<string, object>) Flatten(pair.Value, key, d);
            }
        }
        static double? Number(Dictionary<string, object> d, params string[] keys) {
            foreach (string k in keys) {
                object v; double n;
                if (d.TryGetValue(k.ToLowerInvariant(), out v) && v != null && Double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !Double.IsNaN(n) && !Double.IsInfinity(n)) return n;
            }
            return null;
        }
        public static Reading Read(Settings s) {
            var r = new Reading();
            try {
                string sn = s.Serial;
                if (String.IsNullOrWhiteSpace(sn)) {
                    string account=s.Region + "|" + s.AccessKey;
                    if (cachedAccount != account) { cachedAccount=account; cachedSerial=""; cachedName=""; }
                    if (!String.IsNullOrEmpty(cachedSerial)) { sn=cachedSerial; r.Name=cachedName; }
                    else {
                    var list = Get(s, "/iot-open/sign/device/list", null) as object[];
                    if (list == null || list.Length == 0) throw new Exception(L.T("nodev"));
                    var devices = new List<Dictionary<string, object>>();
                    foreach (object item in list) { var m = item as Dictionary<string, object>; if (m != null && m.ContainsKey("sn")) devices.Add(m); }
                    if (devices.Count == 0) throw new Exception(L.T("listfail"));
                    var selected = devices.Find(delegate(Dictionary<string, object> m) { return m.ContainsKey("online") && Convert.ToString(m["online"]) == "1"; }) ?? devices[0];
                    sn = Convert.ToString(selected["sn"]);
                    if (selected.ContainsKey("deviceName")) r.Name = Convert.ToString(selected["deviceName"]);
                    cachedSerial=sn; cachedName=r.Name;
                    }
                }
                var d = new Dictionary<string, object>(); Flatten(Get(s, "/iot-open/sign/device/quota/all", sn), "", d);
                r.Soc = Number(d, "showSoc", "cmsBattSoc", "bmsMaster.soc", "soc", "bms_bmsStatus.soc", "pd.soc");
                r.Out = Number(d, "wattsOutSum", "pd.wattsOutSum", "powOutSumW", "outputWatts", "bmsMaster.outputWatts");
                r.In = Number(d, "wattsInSum", "pd.wattsInSum", "powInSumW", "inputWatts", "bmsMaster.inputWatts");
                if (r.Soc.HasValue && (r.Soc < 0 || r.Soc > 100)) r.Soc = null;
                r.Charging = r.In.GetValueOrDefault() > r.Out.GetValueOrDefault();
                r.Minutes = r.Charging ? Number(d, "chgRemainTime", "pd.chgRemainTime", "remainTime", "pd.remainTime") : Number(d, "dsgRemainTime", "pd.dsgRemainTime", "remainTime", "pd.remainTime");
                if (r.Minutes.HasValue) { r.Minutes = Math.Abs(r.Minutes.Value); if (r.Minutes > 10080 || r.Minutes == 0) r.Minutes = null; }
                if (!r.Minutes.HasValue && s.Capacity > 0 && r.Soc.HasValue && r.In.HasValue && r.Out.HasValue) {
                    double net = Math.Abs(r.In.Value - r.Out.Value);
                    if (net > 1) r.Minutes = s.Capacity * (r.Charging ? 100 - r.Soc.Value : r.Soc.Value) / 100 / net * 60;
                }
                if (!r.Soc.HasValue && !r.Out.HasValue) r.Error = L.T("fields");
            } catch (WebException e) {
                var resp = e.Response as HttpWebResponse;
                r.Error = resp == null ? L.T("offline") : L.F("http",(int)resp.StatusCode);
            } catch (Exception e) { cachedSerial=""; r.Error = e.Message; }
            return r;
        }
    }
    static class Program {
        [STAThread] static void Main(string[] args) {
            TaskbarLayout.EnableDpi();
            bool created; using (var mutex=new System.Threading.Mutex(true, "Local\\EcoFlowWidgetDesktop", out created)) {
                if (!created) { MessageBox.Show(L.T("already"),"EcoFlow"); return; }
                try { Startup.Apply(Settings.Load().AutoStart); } catch { }
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TaskbarWidget(Array.IndexOf(args, "--settings") >= 0));
            }
        }
    }
}
