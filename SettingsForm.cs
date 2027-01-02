using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EcoFlowWidget {
    class BrandMark : Control {
        public BrandMark() { Size=new Size(Theme.S(44),Theme.S(44)); }
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(Width/44f,Height/44f);
            using (var p=Theme.Round(new Rectangle(0,0,43,43),12))
            using (var b=new SolidBrush(Color.FromArgb(44,61,106))) g.FillPath(b,p);
            using (var pen=new Pen(Theme.Accent,2.2f)) {
                pen.StartCap=LineCap.Round; pen.EndCap=LineCap.Round;
                using (var p=Theme.Round(new Rectangle(8,14,25,16),4)) g.DrawPath(pen,p);
                g.DrawLine(pen,36,19,36,25); g.DrawLine(pen,13,22,25,22);
            }
        }
    }
    public class SettingsForm : Form {
        DarkField access, secret, serial, capacity;
        DemoSwitch demo, startup, showInput, allTaskbars;
        RefreshSlider refreshInterval;
        Label intervalValue;
        RoundButton eu, us;
        Label message;
        string region;
        public Settings Result;
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
        protected override CreateParams CreateParams {
            get { var p=base.CreateParams; p.ClassStyle |= 0x00020000; return p; }
        }
        public SettingsForm(Settings s) {
            AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.CenterScreen; ShowInTaskbar=false;
            Text="EcoFlow — " + L.T("settings"); BackColor=Theme.Window; ForeColor=Theme.Text;
            Font=Theme.Font(10,FontStyle.Regular); KeyPreview=true;
            region=s.Region == "US" ? "US" : "EU";
            int width=Theme.S(600), pad=Theme.S(22), content=width-2*pad;
            var noteSize=TextRenderer.MeasureText(L.T("note"),Font,new Size(content,1000),
                TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
            int noteHeight=Math.Max(Theme.S(36),noteSize.Height+Theme.S(8));
            int[] heights={66,36,88,88,88,42,42,42,60,0,48};
            int height=pad*2+noteHeight;
            foreach (int h in heights) height+=Theme.S(h);
            ClientSize=new Size(width,height);
            var grid=new TableLayoutPanel { Dock=DockStyle.Fill, BackColor=Theme.Window, ColumnCount=2, RowCount=11,
                Padding=new Padding(pad), Margin=Padding.Empty };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            for (int i=0; i<heights.Length; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute,i == 9 ? noteHeight : Theme.S(heights[i])));
            Controls.Add(grid);
            var header=new Panel { Dock=DockStyle.Fill, Margin=Padding.Empty, BackColor=Theme.Window };
            var mark=new BrandMark { Location=new Point(0,Theme.S(4)) }; header.Controls.Add(mark);
            var title=new Label { Text="EcoFlow · " + L.T("settings"), Font=Theme.Font(15,FontStyle.Bold), ForeColor=Theme.Text,
                AutoEllipsis=true, Size=new Size(content-Theme.S(100),Theme.S(30)), Location=new Point(Theme.S(56),0) };
            var sub=new Label { Text=L.T("subtitle"), Font=Theme.Font(9,FontStyle.Regular), ForeColor=Theme.Muted,
                AutoEllipsis=true, Size=new Size(content-Theme.S(100),Theme.S(23)), Location=new Point(Theme.S(57),Theme.S(32)) };
            header.Controls.Add(title); header.Controls.Add(sub);
            var close=new RoundButton("×",false) { Size=new Size(Theme.S(32),Theme.S(32)),
                Location=new Point(content-Theme.S(32),0), AccessibleName=L.T("cancel") };
            close.Click += delegate { Close(); }; header.Controls.Add(close);
            header.SizeChanged += delegate {
                close.Left=header.ClientSize.Width-close.Width;
                title.Width=Math.Max(1,close.Left-title.Left-Theme.S(8));
                sub.Width=Math.Max(1,close.Left-sub.Left-Theme.S(8));
            };
            MouseEventHandler drag=delegate(object sender,MouseEventArgs e) {
                if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero); }
            };
            header.MouseDown+=drag; mark.MouseDown+=drag; title.MouseDown+=drag; sub.MouseDown+=drag;
            grid.Controls.Add(header,0,0); grid.SetColumnSpan(header,2);
            var link=new LinkLabel { Text=L.T("keys"), AutoSize=true, BackColor=Theme.Window, ForeColor=Theme.Accent, LinkColor=Theme.Accent,
                ActiveLinkColor=Theme.Text, VisitedLinkColor=Theme.Accent, Anchor=AnchorStyles.Left, Margin=Padding.Empty };
            link.LinkClicked += delegate {
                try { System.Diagnostics.Process.Start("https://developer-eu.ecoflow.com/"); }
                catch { ShowMessage(L.T("urlerr")); }
            };
            grid.Controls.Add(link,0,1); grid.SetColumnSpan(link,2);
            access=new DarkField(s.AccessKey,true); secret=new DarkField(s.SecretKey,true);
            serial=new DarkField(s.Serial,false); capacity=new DarkField(s.Capacity.ToString(CultureInfo.InvariantCulture),false);
            grid.Controls.Add(Group(L.T("access"),access,true),0,2); grid.Controls.Add(Group(L.T("secret"),secret,true),1,2);
            var serialGroup=Group(L.T("serial"),serial,false); serialGroup.Margin=Padding.Empty;
            grid.Controls.Add(serialGroup,0,3); grid.SetColumnSpan(serialGroup,2);
            var segment=new FlowLayoutPanel { Dock=DockStyle.Fill, WrapContents=false, Margin=Padding.Empty, BackColor=Theme.Window };
            eu=new RoundButton("EU",false) { Width=Theme.S(76), Height=Theme.S(50) };
            us=new RoundButton("US",false) { Width=Theme.S(76), Height=Theme.S(50) };
            segment.Padding=new Padding(0,Theme.S(4),0,0);
            eu.Click += delegate { region="EU"; UpdateRegion(); }; us.Click += delegate { region="US"; UpdateRegion(); };
            segment.Controls.Add(eu); segment.Controls.Add(us); UpdateRegion();
            grid.Controls.Add(Group(L.T("region"),segment,true),0,4); grid.Controls.Add(Group(L.T("capacity"),capacity,true),1,4);
            demo=new DemoSwitch(s.Demo) { Margin=Padding.Empty };
            startup=new DemoSwitch(s.AutoStart) { Text=L.T("startup"), Margin=Padding.Empty };
            grid.Controls.Add(demo,0,5); grid.Controls.Add(startup,1,5);
            showInput=new DemoSwitch(s.ShowInputWhenCharging) { Text=L.T("showinput"), Margin=Padding.Empty };
            grid.Controls.Add(showInput,0,6); grid.SetColumnSpan(showInput,2);
            allTaskbars=new DemoSwitch(s.ShowOnAllTaskbars) { Text=L.T("alltaskbars"), Margin=Padding.Empty };
            grid.Controls.Add(allTaskbars,0,7); grid.SetColumnSpan(allTaskbars,2);
            var intervalRow=new Panel { Dock=DockStyle.Fill, Margin=Padding.Empty, BackColor=Theme.Window };
            var intervalLabel=new Label { Text=L.T("interval"), Location=new Point(0,0), Size=new Size(Theme.S(140),Theme.S(30)),
                ForeColor=Theme.Muted, Font=Theme.Font(9,FontStyle.Regular), TextAlign=ContentAlignment.MiddleLeft, Margin=Padding.Empty };
            int sliderLeft=Theme.S(150), sliderWidth=Math.Max(Theme.S(80),content-Theme.S(245));
            refreshInterval=new RefreshSlider(s.RefreshInterval) { Location=new Point(sliderLeft,Theme.S(1)), Size=new Size(sliderWidth,Theme.S(30)),
                AccessibleName=L.T("interval"), AccessibleDescription=L.T("interval") };
            intervalValue=new Label { Location=new Point(content-Theme.S(80),0), Size=new Size(Theme.S(80),Theme.S(30)),
                ForeColor=Theme.Accent, Font=Theme.Font(10,FontStyle.Bold), TextAlign=ContentAlignment.MiddleRight, Margin=Padding.Empty };
            var minValue=new Label { Text=IntervalText(500), Location=new Point(sliderLeft,Theme.S(32)), Size=new Size(Theme.S(48),Theme.S(18)),
                ForeColor=Theme.Muted, Font=Theme.Font(8,FontStyle.Regular), TextAlign=ContentAlignment.MiddleLeft, Margin=Padding.Empty };
            var maxValue=new Label { Text=IntervalText(60000), Location=new Point(sliderLeft+sliderWidth-Theme.S(48),Theme.S(32)), Size=new Size(Theme.S(48),Theme.S(18)),
                ForeColor=Theme.Muted, Font=Theme.Font(8,FontStyle.Regular), TextAlign=ContentAlignment.MiddleRight, Margin=Padding.Empty };
            intervalValue.Text=IntervalText(refreshInterval.Value);
            refreshInterval.ValueChanged += delegate { intervalValue.Text=IntervalText(refreshInterval.Value); };
            intervalRow.Controls.Add(intervalLabel); intervalRow.Controls.Add(refreshInterval);
            intervalRow.Controls.Add(intervalValue); intervalRow.Controls.Add(minValue); intervalRow.Controls.Add(maxValue);
            grid.Controls.Add(intervalRow,0,8); grid.SetColumnSpan(intervalRow,2);
            message=new Label { Text=L.T("note"), BackColor=Theme.Window, ForeColor=Theme.Muted, Font=Theme.Font(9,FontStyle.Regular),
                Dock=DockStyle.Fill, Margin=Padding.Empty, TextAlign=ContentAlignment.MiddleLeft };
            grid.Controls.Add(message,0,9); grid.SetColumnSpan(message,2);
            var footer=new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.RightToLeft, WrapContents=false, Margin=Padding.Empty, BackColor=Theme.Window };
            var save=new RoundButton(L.T("save"),true) { Width=Math.Max(Theme.S(100),TextRenderer.MeasureText(L.T("save"),Font).Width+Theme.S(28)) };
            var cancel=new RoundButton(L.T("cancel"),false) { Width=Math.Max(Theme.S(90),TextRenderer.MeasureText(L.T("cancel"),Font).Width+Theme.S(28)), DialogResult=DialogResult.Cancel };
            save.Click += delegate {
                double cap;
                if (!Double.TryParse(capacity.Input.Text.Replace(',', '.'),NumberStyles.Float,CultureInfo.InvariantCulture,out cap) ||
                    Double.IsNaN(cap) || Double.IsInfinity(cap) || cap < 0 || cap > 1000000) { ShowMessage(L.T("caperr")); capacity.Input.Focus(); return; }
                if (!demo.Checked && (String.IsNullOrWhiteSpace(access.Input.Text) || String.IsNullOrWhiteSpace(secret.Input.Text))) { ShowMessage(L.T("keyerr")); access.Input.Focus(); return; }
                Result=new Settings { AccessKey=access.Input.Text.Trim(), SecretKey=secret.Input.Text.Trim(), Serial=serial.Input.Text.Trim(),
                    Region=region, Capacity=cap, Demo=demo.Checked, AutoStart=startup.Checked,
                    ShowInputWhenCharging=showInput.Checked, ShowOnAllTaskbars=allTaskbars.Checked, RefreshInterval=refreshInterval.Value };
                DialogResult=DialogResult.OK; Close();
            };
            footer.Controls.Add(save); footer.Controls.Add(cancel);
            grid.Controls.Add(footer,0,10); grid.SetColumnSpan(footer,2);
            AcceptButton=save; CancelButton=cancel;
            Resize += delegate { UpdateRegionShape(); }; UpdateRegionShape();
        }
        void UpdateRegion() {
            eu.SelectedState=region == "EU"; us.SelectedState=region == "US"; eu.Invalidate(); us.Invalidate();
        }
        void ShowMessage(string text) { message.Text=text; message.ForeColor=Color.FromArgb(255,165,130); }
        static string IntervalText(int milliseconds) {
            string seconds=milliseconds%1000 == 0 ? (milliseconds/1000).ToString(CultureInfo.CurrentCulture) : (milliseconds/1000.0).ToString("0.0",CultureInfo.CurrentCulture);
            return seconds+" s";
        }
        void UpdateRegionShape() {
            if (Width < 2 || Height < 2) return;
            using (var p=Theme.Round(new Rectangle(0,0,Width,Height),Theme.S(14))) {
                var old=Region; Region=new Region(p); if (old != null) old.Dispose();
            }
        }
        static Control Group(string text,Control input,bool gap) {
            var group=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=2, Margin=new Padding(0,0,gap ? Theme.S(10) : 0,Theme.S(4)), BackColor=Theme.Window };
            group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            group.RowStyles.Add(new RowStyle(SizeType.Absolute,Theme.S(24))); group.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var label=new Label { Text=text, Dock=DockStyle.Fill, BackColor=Theme.Window, ForeColor=Theme.Muted, Font=Theme.Font(9,FontStyle.Regular), TextAlign=ContentAlignment.MiddleLeft, Margin=Padding.Empty };
            var field=input as DarkField;
            if (field != null) {
                label.Cursor=Cursors.IBeam;
                label.Click += delegate { field.Input.Focus(); };
            }
            input.Dock=DockStyle.Fill; input.Margin=Padding.Empty;
            group.Controls.Add(label,0,0); group.Controls.Add(input,0,1); return group;
        }
    }
}
