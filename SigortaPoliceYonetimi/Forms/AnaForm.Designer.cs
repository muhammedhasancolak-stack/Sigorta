namespace SigortaPoliceYonetimi.Forms
{
    partial class AnaForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.mnuDosya = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuGoogleBagla = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuOturumKapat = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuCikis = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuMusteriler = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuPoliceler = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuPoliceListesi = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuYeniPolice = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuPrimListesi = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuHasarlar = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuOdemeler = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuRaporlar = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuTarifeler = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuYardim = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuHakkinda = new System.Windows.Forms.ToolStripMenuItem();
            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.lblDurum = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblBaslik = new System.Windows.Forms.Label();
            this.lblAltBaslik = new System.Windows.Forms.Label();
            this.menuStrip1.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            this.SuspendLayout();
            //
            // menuStrip1
            //
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mnuDosya,
            this.mnuMusteriler,
            this.mnuPoliceler,
            this.mnuHasarlar,
            this.mnuOdemeler,
            this.mnuRaporlar,
            this.mnuTarifeler,
            this.mnuYardim});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(884, 24);
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";
            //
            // mnuDosya
            //
            this.mnuDosya.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mnuGoogleBagla,
            this.mnuOturumKapat,
            this.mnuCikis});
            this.mnuDosya.Name = "mnuDosya";
            this.mnuDosya.Size = new System.Drawing.Size(51, 20);
            this.mnuDosya.Text = "&Dosya";
            //
            // mnuGoogleBagla
            //
            this.mnuGoogleBagla.Name = "mnuGoogleBagla";
            this.mnuGoogleBagla.Size = new System.Drawing.Size(200, 22);
            this.mnuGoogleBagla.Text = "Google Hesabımı Bağla";
            this.mnuGoogleBagla.Click += new System.EventHandler(this.mnuGoogleBagla_Click);
            //
            // mnuOturumKapat
            //
            this.mnuOturumKapat.Name = "mnuOturumKapat";
            this.mnuOturumKapat.Size = new System.Drawing.Size(180, 22);
            this.mnuOturumKapat.Text = "Oturumu Kapat";
            this.mnuOturumKapat.Click += new System.EventHandler(this.mnuOturumKapat_Click);
            //
            // mnuCikis
            //
            this.mnuCikis.Name = "mnuCikis";
            this.mnuCikis.Size = new System.Drawing.Size(180, 22);
            this.mnuCikis.Text = "Çıkış";
            this.mnuCikis.Click += new System.EventHandler(this.mnuCikis_Click);
            //
            // mnuMusteriler
            //
            this.mnuMusteriler.Name = "mnuMusteriler";
            this.mnuMusteriler.Size = new System.Drawing.Size(71, 20);
            this.mnuMusteriler.Tag = "2";
            this.mnuMusteriler.Text = "&Müşteriler";
            this.mnuMusteriler.Click += new System.EventHandler(this.mnuMusteriler_Click);
            //
            // mnuPoliceler
            //
            this.mnuPoliceler.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mnuPoliceListesi,
            this.mnuYeniPolice,
            this.mnuPrimListesi});
            this.mnuPoliceler.Name = "mnuPoliceler";
            this.mnuPoliceler.Size = new System.Drawing.Size(64, 20);
            this.mnuPoliceler.Text = "&Poliçeler";
            //
            // mnuPoliceListesi
            //
            this.mnuPoliceListesi.Name = "mnuPoliceListesi";
            this.mnuPoliceListesi.Size = new System.Drawing.Size(180, 22);
            this.mnuPoliceListesi.Tag = "2";
            this.mnuPoliceListesi.Text = "Poliçe Listesi";
            this.mnuPoliceListesi.Click += new System.EventHandler(this.mnuPoliceListesi_Click);
            //
            // mnuYeniPolice
            //
            this.mnuYeniPolice.Name = "mnuYeniPolice";
            this.mnuYeniPolice.Size = new System.Drawing.Size(180, 22);
            this.mnuYeniPolice.Tag = "3";
            this.mnuYeniPolice.Text = "Yeni Poliçe";
            this.mnuYeniPolice.Click += new System.EventHandler(this.mnuYeniPolice_Click);
            //
            // mnuPrimListesi
            //
            this.mnuPrimListesi.Name = "mnuPrimListesi";
            this.mnuPrimListesi.Size = new System.Drawing.Size(240, 22);
            this.mnuPrimListesi.Text = "Prim Listesi (Çok Şekillilik)";
            this.mnuPrimListesi.Click += new System.EventHandler(this.mnuPrimListesi_Click);
            //
            // mnuHasarlar
            //
            this.mnuHasarlar.Name = "mnuHasarlar";
            this.mnuHasarlar.Size = new System.Drawing.Size(62, 20);
            this.mnuHasarlar.Tag = "4";
            this.mnuHasarlar.Text = "&Hasarlar";
            this.mnuHasarlar.Click += new System.EventHandler(this.mnuHasarlar_Click);
            //
            // mnuOdemeler
            //
            this.mnuOdemeler.Name = "mnuOdemeler";
            this.mnuOdemeler.Size = new System.Drawing.Size(71, 20);
            this.mnuOdemeler.Tag = "4";
            this.mnuOdemeler.Text = "Ö&demeler";
            this.mnuOdemeler.Click += new System.EventHandler(this.HenuzHazirDegil_Click);
            //
            // mnuRaporlar
            //
            this.mnuRaporlar.Name = "mnuRaporlar";
            this.mnuRaporlar.Size = new System.Drawing.Size(63, 20);
            this.mnuRaporlar.Tag = "5";
            this.mnuRaporlar.Text = "&Raporlar";
            this.mnuRaporlar.Click += new System.EventHandler(this.mnuRaporlar_Click);
            //
            // mnuTarifeler
            //
            this.mnuTarifeler.Name = "mnuTarifeler";
            this.mnuTarifeler.Size = new System.Drawing.Size(70, 20);
            this.mnuTarifeler.Text = "&Tarifeler";
            this.mnuTarifeler.Click += new System.EventHandler(this.mnuTarifeler_Click);
            //
            // mnuYardim
            //
            this.mnuYardim.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mnuHakkinda});
            this.mnuYardim.Name = "mnuYardim";
            this.mnuYardim.Size = new System.Drawing.Size(56, 20);
            this.mnuYardim.Text = "&Yardım";
            //
            // mnuHakkinda
            //
            this.mnuHakkinda.Name = "mnuHakkinda";
            this.mnuHakkinda.Size = new System.Drawing.Size(180, 22);
            this.mnuHakkinda.Text = "Hakkında";
            this.mnuHakkinda.Click += new System.EventHandler(this.mnuHakkinda_Click);
            //
            // statusStrip1
            //
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblDurum});
            this.statusStrip1.Location = new System.Drawing.Point(0, 539);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.Size = new System.Drawing.Size(884, 22);
            this.statusStrip1.TabIndex = 1;
            this.statusStrip1.Text = "statusStrip1";
            //
            // lblDurum
            //
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new System.Drawing.Size(39, 17);
            this.lblDurum.Text = "Hazır";
            //
            // lblBaslik
            //
            this.lblBaslik.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.lblBaslik.Font = new System.Drawing.Font("Segoe UI", 24F, System.Drawing.FontStyle.Bold);
            this.lblBaslik.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(58)))), ((int)(((byte)(96)))));
            this.lblBaslik.Location = new System.Drawing.Point(142, 210);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Size = new System.Drawing.Size(600, 50);
            this.lblBaslik.TabIndex = 2;
            this.lblBaslik.Text = "Sigorta360";
            this.lblBaslik.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblAltBaslik
            //
            this.lblAltBaslik.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.lblAltBaslik.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.lblAltBaslik.ForeColor = System.Drawing.Color.DimGray;
            this.lblAltBaslik.Location = new System.Drawing.Point(142, 265);
            this.lblAltBaslik.Name = "lblAltBaslik";
            this.lblAltBaslik.Size = new System.Drawing.Size(600, 25);
            this.lblAltBaslik.TabIndex = 3;
            this.lblAltBaslik.Text = "Kasko · Trafik · Konut poliçeleri, müşteri ve hasar yönetimi";
            this.lblAltBaslik.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // AnaForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.WhiteSmoke;
            this.ClientSize = new System.Drawing.Size(884, 561);
            this.Controls.Add(this.lblAltBaslik);
            this.Controls.Add(this.lblBaslik);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "AnaForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Sigorta360 – Poliçe Yönetimi";
            this.Load += new System.EventHandler(this.AnaForm_Load);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem mnuDosya;
        private System.Windows.Forms.ToolStripMenuItem mnuGoogleBagla;
        private System.Windows.Forms.ToolStripMenuItem mnuOturumKapat;
        private System.Windows.Forms.ToolStripMenuItem mnuCikis;
        private System.Windows.Forms.ToolStripMenuItem mnuMusteriler;
        private System.Windows.Forms.ToolStripMenuItem mnuPoliceler;
        private System.Windows.Forms.ToolStripMenuItem mnuPoliceListesi;
        private System.Windows.Forms.ToolStripMenuItem mnuYeniPolice;
        private System.Windows.Forms.ToolStripMenuItem mnuPrimListesi;
        private System.Windows.Forms.ToolStripMenuItem mnuHasarlar;
        private System.Windows.Forms.ToolStripMenuItem mnuOdemeler;
        private System.Windows.Forms.ToolStripMenuItem mnuRaporlar;
        private System.Windows.Forms.ToolStripMenuItem mnuTarifeler;
        private System.Windows.Forms.ToolStripMenuItem mnuYardim;
        private System.Windows.Forms.ToolStripMenuItem mnuHakkinda;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel lblDurum;
        private System.Windows.Forms.Label lblBaslik;
        private System.Windows.Forms.Label lblAltBaslik;
    }
}
