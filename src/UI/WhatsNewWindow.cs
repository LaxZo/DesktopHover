using System;
using System.Drawing;
using System.Windows.Forms;

namespace DesktopHover
{
    internal sealed class WhatsNewWindow : Form
    {
        internal WhatsNewWindow(AppSettings preferences, Screen screen)
        {
            bool lv=L10n.Culture(preferences.Language).TwoLetterISOLanguageName=="lv";
            StartPosition=FormStartPosition.Manual; ShowInTaskbar=false; FormBorderStyle=FormBorderStyle.None;
            KeyPreview=true; DoubleBuffered=true; BackColor=Brand.Background; ForeColor=Brand.Text;
            var area=screen.WorkingArea;
            ClientSize=new Size(570,380);
            Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
            using (var outline=Brand.RoundRect(new RectangleF(0,0,Width,Height),16)) Region=new Region(outline);
            Text=(lv ? "Kas jauns" : "What’s new") + "   ·   Desktop Hover " + AppInfo.Version;
            Controls.Add(new Label { Text=Text, Bounds=new Rectangle(28,24,495,38), Font=new Font("Segoe UI",16,FontStyle.Bold) });
            string[] names = lv ? new[] { "Mapju saturs", "Salīdzini attēlus", "Piespraustie logi" }
                : new[] { "Folder previews", "Compare images", "Pinned windows" };
            string[] hints = lv ? new[] { "Uzved peli uz mapes, lai redzētu pirmos attēlus.",
                "Piespraud attēlu un izvēlnē … izvēlies Salīdzināt ar…", "Sistēmas teknē sakārto logus blakus vai režģī." } :
                new[] { "Hover over a folder to see a contact sheet.",
                    "Pin an image and choose Compare with… from the … menu.", "Use the tray menu to tile previews or move them to another display." };
            for (int i=0;i<3;i++)
            {
                int y=76+i*75;
                Controls.Add(new Label { Text=names[i], Bounds=new Rectangle(111,y,430,23), Font=new Font("Segoe UI",11,FontStyle.Bold) });
                Controls.Add(new Label { Text=hints[i], Bounds=new Rectangle(111,y+24,428,42), Font=new Font("Segoe UI",10), ForeColor=Brand.Muted });
            }
            var dismiss = new HoverButton { Compact=true, Selected=true, Text=lv ? "Sapratu" : "Got it", Bounds=new Rectangle(385,319,154,38) };
            dismiss.Click+=delegate { Close(); };
            Controls.Add(dismiss); AcceptButton=dismiss; CancelButton=dismiss;
            var change = new HoverButton { Compact=true, Text=lv ? "Skatīt izmaiņas  ↗" : "View changelog  ↗", Bounds=new Rectangle(28,319,218,38) };
            change.Click+=delegate { SettingsWindow.OpenReleases(preferences.Language); };
            Controls.Add(change);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics; g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for (int i=0;i<3;i++) SettingsWindow.FillRound(g,new Rectangle(28,71+75*i,64,61),12,Brand.Surface);
            SettingsWindow.FillRound(g,new Rectangle(40,85,21,22),4,Brand.Accent);
            SettingsWindow.FillRound(g,new Rectangle(40,91,40,26),4,Brand.AccentFill);
            SettingsWindow.FillRound(g,new Rectangle(40,160,40,33),5,Brand.Muted);
            SettingsWindow.FillRound(g,new Rectangle(40,160,21,33),4,Brand.Accent);
            using (var p=new Pen(Brand.Text,2)) g.DrawLine(p,60,155,60,198);
            for (int i=0;i<4;i++) SettingsWindow.FillRound(g,new Rectangle(40+22*(i%2),235+19*(i/2),18,15),3,i==0?Brand.Accent:Brand.Muted);
        }
    }
}
