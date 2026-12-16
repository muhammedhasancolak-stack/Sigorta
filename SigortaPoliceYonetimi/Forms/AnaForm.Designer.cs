namespace SigortaPoliceYonetimi.Forms
{
    partial class AnaForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.lblDurum = new System.Windows.Forms.ToolStripStatusLabel();
            this.pnlMenu = new System.Windows.Forms.Panel();
            this.pnlIcerik = new System.Windows.Forms.Panel();
            this.pnlSayfa = new System.Windows.Forms.Panel();
            this.lblSayfaBaslik = new System.Windows.Forms.Label();
            this.statusStrip1.SuspendLayout();
            this.pnlIcerik.SuspendLayout();
            this.SuspendLayout();
            //
            // statusStrip1
            //
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblDurum});
            this.statusStrip1.Location = new System.Drawing.Point(0, 739);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(1384, 22);
            this.statusStrip1.TabIndex = 2;
            //
            // lblDurum
            //
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new System.Drawing.Size(39, 17);
            this.lblDurum.Text = "Hazır";
            //
            // pnlMenu  (sol menü; öğeleri AnaForm.cs'te rol bazlı oluşturulur)
            //
            this.pnlMenu.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlMenu.Location = new System.Drawing.Point(0, 0);
            this.pnlMenu.Name = "pnlMenu";
            this.pnlMenu.Size = new System.Drawing.Size(200, 739);
            this.pnlMenu.TabIndex = 0;
            this.pnlMenu.Tag = "TemaDisi";
            //
            // pnlIcerik  (sağ taraf: sayfa başlığı + açılan ekran)
            //
            this.pnlIcerik.Controls.Add(this.pnlSayfa);
            this.pnlIcerik.Controls.Add(this.lblSayfaBaslik);
            this.pnlIcerik.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlIcerik.Location = new System.Drawing.Point(200, 0);
            this.pnlIcerik.Name = "pnlIcerik";
            this.pnlIcerik.Size = new System.Drawing.Size(1184, 739);
            this.pnlIcerik.TabIndex = 1;
            this.pnlIcerik.Tag = "TemaDisi";
            //
            // pnlSayfa
            //
            this.pnlSayfa.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlSayfa.Location = new System.Drawing.Point(0, 56);
            this.pnlSayfa.Name = "pnlSayfa";
            this.pnlSayfa.Size = new System.Drawing.Size(1152, 683);
            this.pnlSayfa.TabIndex = 1;
            //
            // lblSayfaBaslik
            //
            this.lblSayfaBaslik.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSayfaBaslik.Font = new System.Drawing.Font("Segoe UI Semibold", 15F);
            this.lblSayfaBaslik.Location = new System.Drawing.Point(0, 0);
            this.lblSayfaBaslik.Name = "lblSayfaBaslik";
            this.lblSayfaBaslik.Padding = new System.Windows.Forms.Padding(26, 0, 0, 0);
            this.lblSayfaBaslik.Size = new System.Drawing.Size(1152, 56);
            this.lblSayfaBaslik.TabIndex = 0;
            this.lblSayfaBaslik.Text = "Özet";
            this.lblSayfaBaslik.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // AnaForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1384, 761);
            this.Controls.Add(this.pnlIcerik);
            this.Controls.Add(this.pnlMenu);
            this.Controls.Add(this.statusStrip1);
            this.MinimumSize = new System.Drawing.Size(1100, 640);
            this.Name = "AnaForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Sigorta360 – Poliçe Yönetimi";
            this.Load += new System.EventHandler(this.AnaForm_Load);
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.pnlIcerik.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel lblDurum;
        private System.Windows.Forms.Panel pnlMenu;
        private System.Windows.Forms.Panel pnlIcerik;
        private System.Windows.Forms.Panel pnlSayfa;
        private System.Windows.Forms.Label lblSayfaBaslik;
    }
}
