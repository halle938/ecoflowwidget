using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EcoFlowWidget {
    static class Theme {
        public static readonly Color Window=Color.FromArgb(23,25,31), Surface=Color.FromArgb(31,35,44),
            Field=Color.FromArgb(26,29,37), Border=Color.FromArgb(57,64,78), Text=Color.FromArgb(237,241,248),
            Muted=Color.FromArgb(161,173,192), Accent=Color.FromArgb(105,145,255), Hover=Color.FromArgb(43,49,62);
        [DllImport("user32.dll")] static extern uint GetDpiForSystem();
        public static float Scale {
            get { try { uint dpi=GetDpiForSystem(); return dpi > 0 ? dpi/96f : 1; } catch (EntryPointNotFoundException) { return 1; } }
        }
        public static int S(int n) { return (int)Math.Round(n*Scale); }
        public static Font Font(float size, FontStyle style) {
            try { using (var f=new FontFamily("Segoe UI Variable Text")) return new Font(f,size,style,GraphicsUnit.Point); }
            catch (ArgumentException) { return new Font(SystemFonts.MessageBoxFont.FontFamily,size,style,GraphicsUnit.Point); }
        }
        public static GraphicsPath Round(Rectangle r, int radius) {
            var p=new GraphicsPath(); int d=Math.Min(radius*2,Math.Min(r.Width,r.Height));
            if (d < 2) { p.AddRectangle(r); return p; }
            p.AddArc(r.Left,r.Top,d,d,180,90); p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            p.CloseFigure(); return p;
        }
        public static Bitmap MenuIcon(string name, bool active) {
            int size=S(20); var b=new Bitmap(size,size);
            using (var g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias; g.ScaleTransform(size/20f,size/20f);
                using (var p=new Pen(active ? Accent : Muted,1.65f)) {
                    p.StartCap=LineCap.Round; p.EndCap=LineCap.Round; p.LineJoin=LineJoin.Round;
                    if (name == "show") {
                        g.DrawRectangle(p,2,4,16,12); g.DrawLine(p,2,7,18,7);
                        if (active) g.DrawLine(p,6,12,9,14); if (active) g.DrawLine(p,9,14,14,9);
                    } else if (name == "refresh") {
                        g.DrawArc(p,3,3,14,14,35,270); g.DrawLines(p,new Point[] { new Point(13,2),new Point(17,4),new Point(16,8) });
                    } else if (name == "settings") {
                        g.DrawEllipse(p,6,6,8,8); g.DrawEllipse(p,3,3,14,14);
                        for (int i=0; i<8; i++) {
                            double a=i*Math.PI/4; g.DrawLine(p,10+7*(float)Math.Cos(a),10+7*(float)Math.Sin(a),10+9*(float)Math.Cos(a),10+9*(float)Math.Sin(a));
                        }
                    } else {
                        g.DrawArc(p,3,3,14,14,305,290); g.DrawLine(p,10,2,10,10);
                    }
                }
            }
            return b;
        }
    }
    class DarkRenderer : ToolStripRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) {
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using (var b=new SolidBrush(Theme.Surface))
            using (var p=Theme.Round(new Rectangle(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1),Theme.S(10))) e.Graphics.FillPath(b,p);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
            using (var p=Theme.Round(new Rectangle(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1),Theme.S(10)))
            using (var pen=new Pen(Theme.Border)) e.Graphics.DrawPath(pen,p);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
            if (!e.Item.Selected && !e.Item.Pressed) return;
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            var r=new Rectangle(Theme.S(3),Theme.S(1),e.Item.Width-Theme.S(6),e.Item.Height-Theme.S(2));
            using (var p=Theme.Round(r,Theme.S(6))) using (var b=new SolidBrush(Theme.Hover)) e.Graphics.FillPath(b,p);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor=Theme.Text; base.OnRenderItemText(e); }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) {
            using (var p=new Pen(Theme.Border)) e.Graphics.DrawLine(p,Theme.S(12),e.Item.Height/2,e.Item.Width-Theme.S(12),e.Item.Height/2);
        }
    }
    class DarkMenu : ContextMenuStrip {
        [StructLayout(LayoutKind.Sequential)] struct MouseData { public Point Point; public uint MouseDataValue, Flags, Time; public IntPtr Extra; }
        delegate IntPtr MouseHook(int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id,MouseHook callback,IntPtr module,uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        MouseHook callback;
        IntPtr hook;
        System.Windows.Forms.Timer distanceTimer=new System.Windows.Forms.Timer();
        int farTicks;
        public DarkMenu() {
            Renderer=new DarkRenderer(); BackColor=Theme.Surface; ForeColor=Theme.Text;
            Font=Theme.Font(10,FontStyle.Regular); Padding=new Padding(Theme.S(5));
            ImageScalingSize=new Size(Theme.S(18),Theme.S(18)); ShowCheckMargin=false; ShowImageMargin=true;
            AutoClose=true; distanceTimer.Interval=100;
            distanceTimer.Tick += delegate {
                Point p=Cursor.Position; Rectangle r=RectangleToScreen(ClientRectangle);
                int dx=Math.Max(0,Math.Max(r.Left-p.X,p.X-r.Right));
                int dy=Math.Max(0,Math.Max(r.Top-p.Y,p.Y-r.Bottom));
                if (dx*dx+dy*dy > Theme.S(80)*Theme.S(80)) { if (++farTicks >= 4) Close(ToolStripDropDownCloseReason.AppClicked); }
                else farTicks=0;
            };
            Opened += delegate {
                farTicks=0; callback=OnMouseHook;
                hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
                distanceTimer.Start();
            };
            Closed += delegate { StopWatching(); };
            SizeChanged += delegate {
                if (Width < 2 || Height < 2) return;
                using (var p=Theme.Round(new Rectangle(0,0,Width,Height),Theme.S(10))) {
                    var old=Region; Region=new Region(p); if (old != null) old.Dispose();
                }
            };
        }
        IntPtr OnMouseHook(int code, IntPtr message, IntPtr data) {
            if (code >= 0 && Visible) {
                int m=message.ToInt32();
                if (m == 0x201 || m == 0x204 || m == 0x207 || m == 0x20B || m == 0x20A) {
                    var point=(MouseData)Marshal.PtrToStructure(data,typeof(MouseData));
                    if (!RectangleToScreen(ClientRectangle).Contains(point.Point) && IsHandleCreated) {
                        BeginInvoke((Action)delegate { if (Visible) Close(ToolStripDropDownCloseReason.AppClicked); });
                    }
                }
            }
            return CallNextHookEx(hook,code,message,data);
        }
        void StopWatching() {
            distanceTimer.Stop();
            if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook=IntPtr.Zero; }
            callback=null;
        }
        protected override void Dispose(bool disposing) {
            if (disposing) { StopWatching(); distanceTimer.Dispose(); }
            base.Dispose(disposing);
        }
        public ToolStripMenuItem AddAction(string key) {
            var item=new ToolStripMenuItem(L.T(key),Theme.MenuIcon(key,true));
            item.Name=key; item.Padding=new Padding(Theme.S(5),Theme.S(5),Theme.S(14),Theme.S(5));
            Items.Add(item); return item;
        }
    }
    class RoundButton : Button {
        public bool Primary, SelectedState;
        bool hover;
        public RoundButton(string text, bool primary) {
            Text=text; Primary=primary; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
            ForeColor=Theme.Text; Cursor=Cursors.Hand; Height=Theme.S(36);
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += delegate { hover=true; Invalidate(); }; MouseLeave += delegate { hover=false; Invalidate(); };
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
            Color fill=Primary ? (hover ? Color.FromArgb(83,126,250) : Color.FromArgb(66,108,231)) :
                (SelectedState ? Theme.Hover : (hover ? Theme.Hover : Theme.Surface));
            using (var p=Theme.Round(new Rectangle(0,0,Width-1,Height-1),Theme.S(7)))
            using (var b=new SolidBrush(fill)) using (var pen=new Pen(SelectedState || Focused ? Theme.Accent : Theme.Border)) {
                g.FillPath(b,p); g.DrawPath(pen,p);
            }
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,Theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        }
    }
    class DarkField : Panel {
        public TextBox Input;
        public DarkField(string value, bool password) {
            BackColor=Theme.Field; Height=Theme.S(54); Dock=DockStyle.Fill; Cursor=Cursors.IBeam; TabStop=false;
            Input=new TextBox { Text=value ?? "", BorderStyle=BorderStyle.None, BackColor=Theme.Field,
                ForeColor=Theme.Text, UseSystemPasswordChar=password, Font=Theme.Font(11,FontStyle.Regular) };
            Controls.Add(Input);
            Input.GotFocus += delegate { Invalidate(); }; Input.LostFocus += delegate { Invalidate(); };
            MouseDown += delegate(object sender, MouseEventArgs e) {
                if (e.Button != MouseButtons.Left) return;
                Input.Focus();
                int index=Input.GetCharIndexFromPosition(new Point(Math.Max(0,e.X-Input.Left),Input.Height/2));
                Input.Select(index,0);
            };
        }
        protected override void OnLayout(LayoutEventArgs e) {
            base.OnLayout(e);
            if (Input != null) Input.SetBounds(Theme.S(11),(Height-Input.PreferredHeight)/2,Math.Max(1,Width-Theme.S(22)),Input.PreferredHeight);
        }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using (var p=Theme.Round(new Rectangle(0,0,Width-1,Height-1),Theme.S(7)))
            using (var pen=new Pen(Input.Focused ? Theme.Accent : Theme.Border,Input.Focused ? 2 : 1)) e.Graphics.DrawPath(pen,p);
        }
    }
    class DemoSwitch : CheckBox {
        public DemoSwitch(bool value) {
            Text=L.T("demo"); Checked=value; Height=Theme.S(34); Dock=DockStyle.Fill;
            ForeColor=Theme.Text; BackColor=Theme.Window; Cursor=Cursors.Hand;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
            int y=(Height-Theme.S(20))/2;
            using (var p=Theme.Round(new Rectangle(0,y,Theme.S(36),Theme.S(20)),Theme.S(10)))
            using (var b=new SolidBrush(Checked ? Color.FromArgb(66,108,231) : Theme.Border)) g.FillPath(b,p);
            using (var b=new SolidBrush(Theme.Text)) g.FillEllipse(b,Checked ? Theme.S(19) : Theme.S(3),y+Theme.S(3),Theme.S(14),Theme.S(14));
            var r=new Rectangle(Theme.S(46),0,Width-Theme.S(46),Height);
            TextRenderer.DrawText(g,Text,Font,r,Theme.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        }
    }
    class RefreshSlider : Control {
        const int Minimum=500, Maximum=60000;
        int value;
        public event EventHandler ValueChanged;
        public int Value {
            get { return value; }
            set {
                int next=Math.Max(Minimum,Math.Min(Maximum,value));
                if (this.value == next) return;
                this.value=next; Invalidate();
                if (ValueChanged != null) ValueChanged(this,EventArgs.Empty);
            }
        }
        public RefreshSlider(int initialValue) {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);
            BackColor=Theme.Window; Cursor=Cursors.Hand; TabStop=true; AccessibleRole=AccessibleRole.Slider;
            AccessibleName=L.T("interval"); Height=Theme.S(30); Value=initialValue;
        }
        float ThumbX() {
            float radius=Theme.S(8), left=radius+Theme.S(2), right=Math.Max(left+1,Width-radius-Theme.S(2));
            double t=Math.Log((double)value/Minimum)/Math.Log((double)Maximum/Minimum);
            return left+(right-left)*(float)Math.Max(0,Math.Min(1,t));
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(BackColor); }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
            int radius=Theme.S(8), left=radius+Theme.S(2), right=Math.Max(left+1,Width-radius-Theme.S(2));
            int cy=Height/2, track=Theme.S(4); float thumb=ThumbX();
            var baseRect=Rectangle.FromLTRB(left,cy-track/2,right,cy+(track+1)/2);
            using (var path=Theme.Round(baseRect,track/2)) using (var b=new SolidBrush(Theme.Border)) g.FillPath(b,path);
            var filled=Rectangle.FromLTRB(left,cy-track/2,Math.Max(left+1,(int)thumb),cy+(track+1)/2);
            using (var path=Theme.Round(filled,track/2)) using (var b=new SolidBrush(Theme.Accent)) g.FillPath(b,path);
            using (var b=new SolidBrush(Theme.Text)) using (var pen=new Pen(Theme.Accent,Theme.S(2))) {
                g.FillEllipse(b,thumb-radius,cy-radius,radius*2,radius*2);
                g.DrawEllipse(pen,thumb-radius,cy-radius,radius*2,radius*2);
            }
            if (Focused) using (var pen=new Pen(Color.FromArgb(110,Theme.Accent),Theme.S(1)))
                g.DrawEllipse(pen,thumb-radius-Theme.S(3),cy-radius-Theme.S(3),radius*2+Theme.S(6),radius*2+Theme.S(6));
        }
        void SetFromX(int x) {
            float radius=Theme.S(8), left=radius+Theme.S(2), right=Math.Max(left+1,Width-radius-Theme.S(2));
            double t=Math.Max(0,Math.Min(1,(x-left)/(double)(right-left)));
            double raw=Minimum*Math.Pow((double)Maximum/Minimum,t);
            int step=raw < 5000 ? 100 : raw < 20000 ? 500 : 1000;
            Value=(int)(Math.Round(raw/step)*step);
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { Focus(); Capture=true; SetFromX(e.X); }
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if (Capture && (e.Button & MouseButtons.Left) != 0) SetFromX(e.X);
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) Capture=false;
        }
        protected override bool IsInputKey(Keys keyData) {
            Keys key=keyData & Keys.KeyCode;
            return key == Keys.Left || key == Keys.Right || key == Keys.Home || key == Keys.End || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            int step=value < 5000 ? 100 : value < 20000 ? 500 : 1000;
            if (e.KeyCode == Keys.Left) { Value=value-step; e.Handled=true; }
            else if (e.KeyCode == Keys.Right) { Value=value+step; e.Handled=true; }
            else if (e.KeyCode == Keys.Home) { Value=Minimum; e.Handled=true; }
            else if (e.KeyCode == Keys.End) { Value=Maximum; e.Handled=true; }
            base.OnKeyDown(e);
        }
    }
}
