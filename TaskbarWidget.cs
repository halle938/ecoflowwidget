using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Automation;

namespace EcoFlowWidget {
    sealed class TaskbarPlacement {
        public IntPtr Taskbar;
        public Rectangle Bounds;
        public float Scale;
    }
    static class TaskbarLayout {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr state);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder text, int capacity);
        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr state);
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        public static void EnableDpi() {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch (EntryPointNotFoundException) { }
            try { SetProcessDPIAware(); } catch (EntryPointNotFoundException) { }
        }
        public static void KeepAboveTaskbar(IntPtr hwnd) {
            IntPtr bar=FindWindow("Shell_TrayWnd",null);
            if (bar == IntPtr.Zero || hwnd == IntPtr.Zero) return;
            // If Explorer has raised the taskbar, restore the widget without activating it.
            IntPtr current=GetWindow(bar,3); // GW_HWNDPREV
            for (int i=0; current != IntPtr.Zero && i<256; i++) {
                if (current == hwnd) return;
                current=GetWindow(current,3);
            }
            SetWindowPos(hwnd,new IntPtr(-1),0,0,0,0,0x0001 | 0x0002 | 0x0010 | 0x0200);
        }
        static string WindowClass(IntPtr hwnd) {
            var name=new System.Text.StringBuilder(128);
            GetClassName(hwnd,name,name.Capacity); return name.ToString();
        }
        public static IntPtr PrimaryHandle { get { return FindWindow("Shell_TrayWnd",null); } }
        public static List<TaskbarPlacement> LocateAll(int logicalWidth,bool allTaskbars) {
            var bars=new List<IntPtr>();
            IntPtr primary=PrimaryHandle;
            if (primary != IntPtr.Zero) bars.Add(primary);
            if (allTaskbars) EnumWindows(delegate(IntPtr hwnd,IntPtr state) {
                    string cls=WindowClass(hwnd);
                    if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") {
                        bool found=false; foreach (IntPtr item in bars) if (item == hwnd) { found=true; break; }
                        if (!found) bars.Add(hwnd);
                    }
                    return true;
                },IntPtr.Zero);
            var placements=new List<TaskbarPlacement>();
            foreach (IntPtr bar in bars) {
                var placement=LocateOne(bar,logicalWidth);
                if (placement != null) placements.Add(placement);
            }
            return placements;
        }
        static TaskbarPlacement LocateOne(IntPtr bar,int logicalWidth) {
            RECT b;
            if (bar == IntPtr.Zero || !GetWindowRect(bar,out b) || b.Right-b.Left < b.Bottom-b.Top) return null;
            Rectangle screen=Screen.FromHandle(bar).Bounds;
            var barRect=Rectangle.FromLTRB(b.Left,b.Top,b.Right,b.Bottom);
            var visible=Rectangle.Intersect(screen,barRect);
            if (visible.Height < 24) return null;
            float scale=Math.Max(1f,Math.Min(4f,barRect.Height/48f));
            int width=(int)Math.Round(logicalWidth*scale), height=(int)Math.Round(32*scale), gap=(int)Math.Round(6*scale);
            if (height > visible.Height || width+gap*2 > visible.Width) return null;
            IntPtr foreground=GetForegroundWindow(); RECT f;
            uint shellPid=0, foregroundPid=0;
            GetWindowThreadProcessId(bar,out shellPid);
            if (foreground != IntPtr.Zero) GetWindowThreadProcessId(foreground,out foregroundPid);
            if (foreground != IntPtr.Zero && foregroundPid != shellPid &&
                foregroundPid != (uint)System.Diagnostics.Process.GetCurrentProcess().Id &&
                !IsZoomed(foreground) && GetWindowRect(foreground,out f) &&
                f.Left <= screen.Left && f.Top <= screen.Top && f.Right >= screen.Right && f.Bottom >= screen.Bottom) return null;
            var occupied=new List<Rectangle>();
            try {
                var root=AutomationElement.FromHandle(bar);
                var cond=new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
                    new PropertyCondition(AutomationElement.ClassNameProperty,"TrayNotifyWnd"));
                var cache=new CacheRequest(); cache.Add(AutomationElement.BoundingRectangleProperty);
                using (cache.Activate()) {
                    var items=root.FindAll(TreeScope.Descendants,cond);
                    foreach (AutomationElement item in items) {
                        var r=item.Cached.BoundingRectangle;
                        if (r.IsEmpty || r.Width <= 0 || r.Height <= 0) continue;
                        var rect=Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),(int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom));
                        if (rect.IntersectsWith(barRect)) occupied.Add(rect);
                    }
                }
            } catch { occupied.Clear(); }
            int top=barRect.Top+(barRect.Height-height)/2;
            for (int x=visible.Right-width-gap;x>=visible.Left+gap;x-=Math.Max(1,(int)(4*scale))) {
                var candidate=new Rectangle(x,top,width,height);
                var padded=Rectangle.Inflate(candidate,gap/2,0);
                bool free=true;
                foreach (var r in occupied) if (padded.IntersectsWith(r)) { free=false; break; }
                if (free) return new TaskbarPlacement { Taskbar=bar,Bounds=candidate,Scale=scale };
            }
            if (occupied.Count == 0)
                return new TaskbarPlacement { Taskbar=bar,Bounds=new Rectangle(visible.Right-width-gap,top,width,height),Scale=scale };
            return null;
        }
    }
    public class TaskbarWidget : Form {
        sealed class MirrorSurface : Form {
            public float ScaleFactor;
            public IntPtr Taskbar;
            public MirrorSurface(ContextMenuStrip menu) {
                Text="EcoFlow Widget"; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
                StartPosition=FormStartPosition.Manual; BackColor=Color.FromArgb(32,32,32); ContextMenuStrip=menu;
            }
            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams {
                get { var cp=base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x00080000; return cp; }
            }
            public void Apply(TaskbarPlacement placement) {
                Taskbar=placement.Taskbar; ScaleFactor=placement.Scale;
                if (Bounds != placement.Bounds) Bounds=placement.Bounds;
                if (!Visible) Show();
            }
        }
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        const int ManualRefreshThreshold=5000;
        Settings settings=Settings.Load();
        Reading reading=new Reading();
        NotifyIcon tray=new NotifyIcon();
        DarkMenu menu=new DarkMenu();
        System.Windows.Forms.Timer dataTimer=new System.Windows.Forms.Timer(), layoutTimer=new System.Windows.Forms.Timer(), zTimer=new System.Windows.Forms.Timer();
        bool busy, locating, exiting, enabled=true;
        int missedLayouts;
        int logicalWidth=230;
        float scale=1;
        Icon currentIcon;
        ToolTip tooltip=new ToolTip();
        ToolStripMenuItem showItem, refreshItem;
        readonly Dictionary<IntPtr,MirrorSurface> mirrors=new Dictionary<IntPtr,MirrorSurface>();
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams {
            get { var cp=base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x00080000; return cp; }
        }
        public TaskbarWidget(bool openSettings) {
            Text="EcoFlow Widget"; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
            StartPosition=FormStartPosition.Manual; Size=new Size(230,32); Location=new Point(-2000,-2000);
            BackColor=Color.FromArgb(32,32,32);
            showItem=menu.AddAction("show"); showItem.Checked=true; showItem.CheckOnClick=true;
            showItem.CheckedChanged += delegate {
                enabled=showItem.Checked;
                var old=showItem.Image; showItem.Image=Theme.MenuIcon("show",enabled); if (old != null) old.Dispose();
                if (!enabled) { Hide(); HideMirrors(); } else Locate();
            };
            refreshItem=menu.AddAction("refresh"); refreshItem.Click += delegate { RefreshData(); };
            ApplyRefreshInterval();
            var config=menu.AddAction("settings"); config.Click += delegate { OpenSettings(); };
            menu.Items.Add(new ToolStripSeparator());
            var exit=menu.AddAction("exit"); exit.Click += delegate { exiting=true; Close(); };
            menu.Opening += delegate {
                string prior=L.Language; L.Reload();
                foreach (ToolStripItem item in menu.Items) if (item is ToolStripMenuItem) item.Text=L.T(item.Name);
                if (prior != L.Language) UpdateDisplay();
            };
            ContextMenuStrip=menu; tray.ContextMenuStrip=menu; tray.Text="EcoFlow Widget";
            tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenSettings(); };
            UpdateDisplay(); tray.Visible=true;
            Shown += delegate { Locate(); RefreshData(); if (openSettings) BeginInvoke((Action)delegate { OpenSettings(); }); };
            dataTimer.Tick += delegate { RefreshData(); }; dataTimer.Start();
            layoutTimer.Interval=2500; layoutTimer.Tick += delegate { Locate(); RenderSurface(); }; layoutTimer.Start();
            zTimer.Interval=350; zTimer.Tick += delegate {
                if (enabled && !exiting) {
                    if (Visible && IsHandleCreated) TaskbarLayout.KeepAboveTaskbar(Handle);
                    foreach (var mirror in mirrors.Values)
                        if (mirror.Visible && mirror.IsHandleCreated) TaskbarLayout.KeepAboveTaskbar(mirror.Handle);
                }
            }; zTimer.Start();
            FormClosing += delegate(object sender, FormClosingEventArgs e) { if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel=true; enabled=false; showItem.Checked=false; Hide(); HideMirrors(); } };
            FormClosed += delegate {
                CloseMirrors();
                dataTimer.Dispose(); layoutTimer.Dispose(); zTimer.Dispose(); tooltip.Dispose(); tray.Visible=false; tray.Dispose();
                if (currentIcon != null) currentIcon.Dispose(); menu.Dispose();
            };
        }
        async void Locate() {
            if (locating || !enabled || exiting) return;
            locating=true;
            int width=logicalWidth;
            bool allTaskbars=settings.ShowOnAllTaskbars;
            List<TaskbarPlacement> placements=await Task.Run(delegate { return TaskbarLayout.LocateAll(width,allTaskbars); });
            locating=false;
            if (IsDisposed || exiting || !enabled) return;
            if (placements.Count == 0) {
                // UI Automation can briefly lose the taskbar tree while Explorer handles a click.
                // Keep the last position through short interruptions.
                missedLayouts++;
                if (missedLayouts >= 6) { if (Visible) Hide(); HideMirrors(); }
                return;
            }
            IntPtr primary=TaskbarLayout.PrimaryHandle;
            TaskbarPlacement main=null;
            foreach (TaskbarPlacement p in placements) if (p.Taskbar == primary) { main=p; break; }
            if (main != null) {
                missedLayouts=0; scale=main.Scale;
                if (Bounds != main.Bounds) Bounds=main.Bounds;
                if (!Visible) Show();
            } else {
                missedLayouts++;
                if (missedLayouts >= 6 && Visible) Hide();
            }
            UpdateMirrors(placements,primary);
            RenderSurface();
            if (Visible) TaskbarLayout.KeepAboveTaskbar(Handle);
        }
        void HideMirrors() {
            foreach (MirrorSurface mirror in mirrors.Values) if (!mirror.IsDisposed) mirror.Hide();
        }
        void CloseMirrors() {
            foreach (MirrorSurface mirror in mirrors.Values) if (!mirror.IsDisposed) { mirror.Close(); mirror.Dispose(); }
            mirrors.Clear();
        }
        void UpdateMirrors(List<TaskbarPlacement> placements,IntPtr primary) {
            var active=new HashSet<IntPtr>();
            foreach (TaskbarPlacement p in placements) {
                if (p.Taskbar == primary) continue;
                active.Add(p.Taskbar);
                MirrorSurface mirror;
                if (!mirrors.TryGetValue(p.Taskbar,out mirror) || mirror.IsDisposed) {
                    mirror=new MirrorSurface(menu); mirrors[p.Taskbar]=mirror;
                }
                mirror.Apply(p);
            }
            var stale=new List<IntPtr>();
            foreach (var pair in mirrors) if (!active.Contains(pair.Key)) stale.Add(pair.Key);
            foreach (IntPtr key in stale) {
                MirrorSurface mirror=mirrors[key]; mirrors.Remove(key);
                if (!mirror.IsDisposed) { mirror.Close(); mirror.Dispose(); }
            }
        }
        static GraphicsPath RoundRect(Rectangle r, int radius) {
            var p=new GraphicsPath(); int d=radius*2;
            p.AddArc(r.Left,r.Top,d,d,180,90); p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.Left,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p;
        }
        void OpenSettings() {
            using (var f=new SettingsForm(settings)) {
                if (f.ShowDialog() == DialogResult.OK && f.Result != null) {
                    try {
                        f.Result.Save(); settings=f.Result; ApplyRefreshInterval();
                        Locate(); reading=new Reading(); RefreshData();
                    }
                    catch { MessageBox.Show(L.T("saveerr"),"EcoFlow"); }
                }
            }
        }
        void ApplyRefreshInterval() {
            settings.RefreshInterval=Settings.SafeRefreshInterval(settings.RefreshInterval);
            dataTimer.Interval=settings.RefreshInterval;
            if (refreshItem != null) refreshItem.Visible=settings.RefreshInterval >= ManualRefreshThreshold;
        }
        async void RefreshData() {
            if (busy) return;
            if (settings.Demo) { reading=new Reading { Soc=78, Out=124, In=0, Minutes=214, Charging=false, Name=L.T("demotag") }; UpdateDisplay(); return; }
            busy=true; Settings snapshot=settings.Copy();
            Reading next=await Task.Run(delegate { return Api.Read(snapshot); });
            busy=false; if (IsDisposed || exiting) return;
            if (snapshot.AccessKey != settings.AccessKey || snapshot.SecretKey != settings.SecretKey || snapshot.Serial != settings.Serial || snapshot.Region != settings.Region || snapshot.Demo != settings.Demo) { RefreshData(); return; }
            reading=next; UpdateDisplay();
        }
        string TimeText() {
            if (!reading.Minutes.HasValue || reading.Minutes <= 0) return "—";
            int m=(int)Math.Ceiling(reading.Minutes.Value);
            return m >= 60 ? String.Format("{0} {1} {2:00} {3}",m/60,L.T("hour"),m%60,L.T("minute")) : m + " " + L.T("minute");
        }
        string SocText() { return reading.Soc.HasValue ? Math.Round(reading.Soc.Value).ToString("0") + "%" : "—"; }
        string PowerText(double? value) {
            if (!value.HasValue) return "—";
            if (value.Value >= 1000)
                return (value.Value/1000.0).ToString("0.00",CultureInfo.InvariantCulture) + " " + L.T("kilowatts");
            return Math.Round(value.Value).ToString("0",CultureInfo.InvariantCulture) + " " + L.T("watts");
        }
        string OutText() { return PowerText(reading.Out); }
        string InText() { return PowerText(reading.In); }
        bool ShowInputValue() { return settings.ShowInputWhenCharging && reading.In.HasValue && reading.In.GetValueOrDefault() > reading.Out.GetValueOrDefault(); }
        void UpdateDisplay() {
            string tip=String.IsNullOrEmpty(reading.Error) ? "EcoFlow " + SocText() + " | " + OutText() + " | " + TimeText() + (settings.Demo ? " · " + L.T("demotag") : "") : "EcoFlow: " + reading.Error;
            tray.Text=tip.Length > 63 ? tip.Substring(0,63) : tip;
            using (var b=new Bitmap(32,32)) using (var g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
                using (var p=new Pen(Color.FromArgb(56,190,144),3)) g.DrawRectangle(p,3,8,23,16);
                using (var br=new SolidBrush(Color.FromArgb(56,190,144))) g.FillRectangle(br,28,12,3,8);
                using (var br=new SolidBrush(Color.White)) { if (reading.Soc.HasValue) g.FillRectangle(br,7,12,(int)(15*reading.Soc.Value/100),8); }
                IntPtr h=b.GetHicon(); try { var next=(Icon)Icon.FromHandle(h).Clone(); tray.Icon=next; if (currentIcon != null) currentIcon.Dispose(); currentIcon=next; } finally { DestroyIcon(h); }
            }
            MeasureLayout();
            tooltip.SetToolTip(this, tip + (settings.Demo ? "" : ("\n" + L.T(reading.Charging ? "tocharge" : "toempty"))));
            RenderSurface();
            if (enabled) Locate();
        }
        string[] Values() {
            var values=new List<string>();
            values.Add(SocText()); values.Add(OutText());
            if (ShowInputValue()) values.Add(InText());
            if (reading.Minutes.HasValue && reading.Minutes.Value > 0) values.Add(TimeText());
            return values.ToArray();
        }
        int GlyphKind(int index) {
            if (index == 0) return 0;
            if (index == 1) return 1;
            if (ShowInputValue() && index == 2) return 2;
            return 3;
        }
        static readonly string taskbarFont = FindTaskbarFont();
        static string FindTaskbarFont() {
            try { using (var family=new FontFamily("Segoe UI Variable Text")) return family.Name; }
            catch (ArgumentException) { return SystemFonts.MessageBoxFont.FontFamily.Name; }
        }
        static Font CreateTaskbarFont() {
            return new Font(taskbarFont,14,FontStyle.Regular,GraphicsUnit.Pixel);
        }
        static void DrawCenteredText(Graphics g, string value, Font font, Brush brush, float x) {
            using (var path=new GraphicsPath())
            using (var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()) {
                fmt.FormatFlags |= StringFormatFlags.NoWrap;
                path.AddString(value,font.FontFamily,(int)font.Style,font.Size,PointF.Empty,fmt);
                RectangleF ink=path.GetBounds();
                if (ink.IsEmpty) return;
                using (var move=new Matrix()) {
                    move.Translate(x-ink.Left,16-(ink.Top+ink.Bottom)/2);
                    path.Transform(move);
                }
                g.FillPath(brush,path);
            }
        }
        int[] MeasureValues(Graphics g, Font font) {
            var values=Values(); var widths=new int[values.Length];
            using (var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()) {
                for (int i=0; i<values.Length; i++) widths[i]=(int)Math.Ceiling(g.MeasureString(values[i],font,1000,fmt).Width);
            }
            return widths;
        }
        void MeasureLayout() {
            using (var b=new Bitmap(1,1)) using (var g=Graphics.FromImage(b))
            using (var f=CreateTaskbarFont()) {
                var values=Values(); var widths=MeasureValues(g,f);
                logicalWidth=16 + values.Length*19 + Math.Max(0,values.Length-1)*12;
                foreach (int width in widths) logicalWidth+=width;
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }
        void RenderSurface() {
            if (IsHandleCreated && Visible) RenderSurface(Handle,Bounds,scale);
            foreach (MirrorSurface mirror in mirrors.Values)
                if (!mirror.IsDisposed && mirror.IsHandleCreated && mirror.Visible) RenderSurface(mirror.Handle,mirror.Bounds,mirror.ScaleFactor);
        }
        void RenderSurface(IntPtr handle,Rectangle bounds,float targetScale) {
            if (handle == IntPtr.Zero || bounds.Width <= 0 || bounds.Height <= 0) return;
            bool light=false;
            try { using (var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) { light=key != null && Convert.ToInt32(key.GetValue("SystemUsesLightTheme",0)) != 0; } } catch { }
            Color fg=light ? Color.FromArgb(35,35,35) : Color.FromArgb(245,245,245);
            Color bg=light ? Color.FromArgb(45,255,255,255) : Color.FromArgb(55,35,35,35);
            int width=Math.Max(1,(int)Math.Round(logicalWidth*targetScale));
            int height=Math.Max(1,(int)Math.Round(32*targetScale));
            using (var bitmap=new Bitmap(width,height,PixelFormat.Format32bppPArgb)) {
                using (var g=Graphics.FromImage(bitmap)) {
                    g.Clear(Color.Transparent); g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit; g.ScaleTransform(targetScale,targetScale);
                    using (var path=RoundRect(new Rectangle(0,0,logicalWidth-1,31),8))
                    using (var brush=new SolidBrush(bg))
                    using (var outline=new Pen(light ? Color.FromArgb(90,40,40,40) : Color.FromArgb(85,255,255,255),1)) {
                        g.FillPath(brush,path); g.DrawPath(outline,path);
                    }
                    using (var f=CreateTaskbarFont())
                    using (var brush=new SolidBrush(fg))
                    using (var pen=new Pen(fg,1.55f)) {
                        pen.StartCap=LineCap.Round; pen.EndCap=LineCap.Round; pen.LineJoin=LineJoin.Round;
                        var values=Values(); var widths=MeasureValues(g,f); int x=8;
                        for (int i=0; i<values.Length; i++) {
                            DrawGlyph(g,pen,x,GlyphKind(i));
                            DrawCenteredText(g,values[i],f,brush,x+19);
                            x += 19+widths[i]+12;
                        }
                    }
                }
                LayeredSurface.Show(handle,bounds.Location,bitmap);
            }
        }
        static void DrawGlyph(Graphics g, Pen p, int x, int kind) {
            var state=g.Save(); g.TranslateTransform(x+1,9); g.ScaleTransform(0.78f,0.78f);
            if (kind == 0) {
                using (var path=RoundRect(new Rectangle(0,3,15,12),2)) g.DrawPath(p,path);
                g.DrawLine(p,17,7,17,11);
                g.DrawLine(p,3,9,10,9);
            } else if (kind == 1) {
                g.DrawLines(p,new Point[] { new Point(10,0),new Point(3,10),new Point(8,10),new Point(6,18),new Point(15,7),new Point(10,7),new Point(10,0) });
            } else if (kind == 2) {
                g.DrawLine(p,5,1,5,7); g.DrawLine(p,12,1,12,7); g.DrawLine(p,3,7,14,7);
                g.DrawLine(p,4,7,4,10); g.DrawLine(p,13,7,13,10); g.DrawLine(p,8.5f,10,8.5f,16);
                g.DrawLine(p,6,16,11,16);
            } else {
                g.DrawEllipse(p,1,1,16,16); g.DrawLines(p,new Point[] { new Point(9,4),new Point(9,9),new Point(12,11) });
            }
            g.Restore(state);
        }
    }
}
