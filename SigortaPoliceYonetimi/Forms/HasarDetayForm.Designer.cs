namespace SigortaPoliceYonetimi.Forms
{
    partial class HasarDetayForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            if (disposing && picOnizleme.Image != null)
            {
                picOnizleme.Image.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.grpBildirim = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.lblPolice = new System.Windows.Forms.Label();
            this.cmbPolice = new System.Windows.Forms.ComboBox();
            this.lblPoliceBilgi = new System.Windows.Forms.Label();
            this.lblTarih = new System.Windows.Forms.Label();
            this.dtpTarih = new System.Windows.Forms.DateTimePicker();
            this.lblTalep = new System.Windows.Forms.Label();
            this.nudTalep = new System.Windows.Forms.NumericUpDown();
            this.lblAciklama = new System.Windows.Forms.Label();
            this.txtAciklama = new System.Windows.Forms.TextBox();
            this.lblKapsam = new System.Windows.Forms.Label();
            this.btnBildir = new System.Windows.Forms.Button();
            this.grpFotograf = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.lstFotograflar = new System.Windows.Forms.ListBox();
            this.picOnizleme = new System.Windows.Forms.PictureBox();
            this.btnFotoEkle = new System.Windows.Forms.Button();
            this.lblFotoBilgi = new System.Windows.Forms.Label();
            this.btnTelefonFoto = new System.Windows.Forms.Button();
            this.grpKarar = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.lblYz = new System.Windows.Forms.Label();
            this.lblOnaylanan = new System.Windows.Forms.Label();
            this.nudOnaylanan = new System.Windows.Forms.NumericUpDown();
            this.lblNot = new System.Windows.Forms.Label();
            this.txtNot = new System.Windows.Forms.TextBox();
            this.btnOnayla = new System.Windows.Forms.Button();
            this.btnReddet = new System.Windows.Forms.Button();
            this.lblDurumBilgi = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.grpBildirim.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudTalep)).BeginInit();
            this.grpFotograf.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picOnizleme)).BeginInit();
            this.grpKarar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudOnaylanan)).BeginInit();
            this.SuspendLayout();
            //
            // grpBildirim
            //
            this.grpBildirim.Controls.Add(this.lblPolice);
            this.grpBildirim.Controls.Add(this.cmbPolice);
            this.grpBildirim.Controls.Add(this.lblPoliceBilgi);
            this.grpBildirim.Controls.Add(this.lblTarih);
            this.grpBildirim.Controls.Add(this.dtpTarih);
            this.grpBildirim.Controls.Add(this.lblTalep);
            this.grpBildirim.Controls.Add(this.nudTalep);
            this.grpBildirim.Controls.Add(this.lblAciklama);
            this.grpBildirim.Controls.Add(this.txtAciklama);
            this.grpBildirim.Controls.Add(this.lblKapsam);
            this.grpBildirim.Controls.Add(this.btnBildir);
            this.grpBildirim.Location = new System.Drawing.Point(12, 12);
            this.grpBildirim.Name = "grpBildirim";
            this.grpBildirim.Size = new System.Drawing.Size(636, 228);
            this.grpBildirim.TabIndex = 0;
            this.grpBildirim.TabStop = false;
            this.grpBildirim.Text = "Hasar bildirimi";
            //
            // lblPolice
            //
            this.lblPolice.AutoSize = true;
            this.lblPolice.Location = new System.Drawing.Point(14, 27);
            this.lblPolice.Name = "lblPolice";
            this.lblPolice.Size = new System.Drawing.Size(40, 13);
            this.lblPolice.TabIndex = 0;
            this.lblPolice.Text = "Poliçe";
            //
            // cmbPolice
            //
            this.cmbPolice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbPolice.FormattingEnabled = true;
            this.cmbPolice.Location = new System.Drawing.Point(120, 23);
            this.cmbPolice.Name = "cmbPolice";
            this.cmbPolice.Size = new System.Drawing.Size(500, 21);
            this.cmbPolice.TabIndex = 1;
            this.cmbPolice.SelectedIndexChanged += new System.EventHandler(this.PoliceSecildi);
            //
            // lblPoliceBilgi
            //
            this.lblPoliceBilgi.Location = new System.Drawing.Point(120, 50);
            this.lblPoliceBilgi.Name = "lblPoliceBilgi";
            this.lblPoliceBilgi.Size = new System.Drawing.Size(500, 18);
            this.lblPoliceBilgi.TabIndex = 2;
            //
            // lblTarih
            //
            this.lblTarih.AutoSize = true;
            this.lblTarih.Location = new System.Drawing.Point(14, 80);
            this.lblTarih.Name = "lblTarih";
            this.lblTarih.Size = new System.Drawing.Size(67, 13);
            this.lblTarih.TabIndex = 3;
            this.lblTarih.Text = "Hasar tarihi";
            //
            // dtpTarih
            //
            this.dtpTarih.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpTarih.Location = new System.Drawing.Point(120, 76);
            this.dtpTarih.Name = "dtpTarih";
            this.dtpTarih.Size = new System.Drawing.Size(130, 20);
            this.dtpTarih.TabIndex = 4;
            //
            // lblTalep
            //
            this.lblTalep.AutoSize = true;
            this.lblTalep.Location = new System.Drawing.Point(280, 80);
            this.lblTalep.Name = "lblTalep";
            this.lblTalep.Size = new System.Drawing.Size(95, 13);
            this.lblTalep.TabIndex = 5;
            this.lblTalep.Text = "Talep tutarı (TL)";
            //
            // nudTalep
            //
            this.nudTalep.DecimalPlaces = 2;
            this.nudTalep.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
            this.nudTalep.Location = new System.Drawing.Point(390, 76);
            this.nudTalep.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            this.nudTalep.Name = "nudTalep";
            this.nudTalep.Size = new System.Drawing.Size(150, 20);
            this.nudTalep.TabIndex = 6;
            this.nudTalep.ThousandsSeparator = true;
            this.nudTalep.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.nudTalep.ValueChanged += new System.EventHandler(this.KapsamGoster);
            //
            // lblAciklama
            //
            this.lblAciklama.AutoSize = true;
            this.lblAciklama.Location = new System.Drawing.Point(14, 110);
            this.lblAciklama.Name = "lblAciklama";
            this.lblAciklama.Size = new System.Drawing.Size(53, 13);
            this.lblAciklama.TabIndex = 7;
            this.lblAciklama.Text = "Açıklama";
            //
            // txtAciklama
            //
            this.txtAciklama.Location = new System.Drawing.Point(120, 107);
            this.txtAciklama.MaxLength = 500;
            this.txtAciklama.Multiline = true;
            this.txtAciklama.Name = "txtAciklama";
            this.txtAciklama.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtAciklama.Size = new System.Drawing.Size(500, 66);
            this.txtAciklama.TabIndex = 8;
            //
            // lblKapsam
            //
            this.lblKapsam.Location = new System.Drawing.Point(120, 184);
            this.lblKapsam.Name = "lblKapsam";
            this.lblKapsam.Size = new System.Drawing.Size(384, 32);
            this.lblKapsam.TabIndex = 9;
            //
            // btnBildir
            //
            this.btnBildir.Location = new System.Drawing.Point(510, 182);
            this.btnBildir.Name = "btnBildir";
            this.btnBildir.Size = new System.Drawing.Size(110, 32);
            this.btnBildir.TabIndex = 10;
            this.btnBildir.Text = "Hasarı Bildir";
            this.btnBildir.UseVisualStyleBackColor = true;
            this.btnBildir.Click += new System.EventHandler(this.btnBildir_Click);
            //
            // grpFotograf
            //
            this.grpFotograf.Controls.Add(this.lstFotograflar);
            this.grpFotograf.Controls.Add(this.picOnizleme);
            this.grpFotograf.Controls.Add(this.btnFotoEkle);
            this.grpFotograf.Controls.Add(this.btnTelefonFoto);
            this.grpFotograf.Controls.Add(this.lblFotoBilgi);
            this.grpFotograf.Location = new System.Drawing.Point(12, 248);
            this.grpFotograf.Name = "grpFotograf";
            this.grpFotograf.Size = new System.Drawing.Size(636, 150);
            this.grpFotograf.TabIndex = 1;
            this.grpFotograf.TabStop = false;
            this.grpFotograf.Text = "Fotoğraflar";
            //
            // lstFotograflar
            //
            this.lstFotograflar.FormattingEnabled = true;
            this.lstFotograflar.Location = new System.Drawing.Point(14, 24);
            this.lstFotograflar.Name = "lstFotograflar";
            this.lstFotograflar.Size = new System.Drawing.Size(300, 108);
            this.lstFotograflar.TabIndex = 0;
            this.lstFotograflar.SelectedIndexChanged += new System.EventHandler(this.lstFotograflar_SelectedIndexChanged);
            //
            // picOnizleme
            //
            this.picOnizleme.BackColor = System.Drawing.Color.White;
            this.picOnizleme.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.picOnizleme.Location = new System.Drawing.Point(324, 24);
            this.picOnizleme.Name = "picOnizleme";
            this.picOnizleme.Size = new System.Drawing.Size(176, 108);
            this.picOnizleme.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picOnizleme.TabIndex = 1;
            this.picOnizleme.TabStop = false;
            //
            // btnFotoEkle
            //
            this.btnFotoEkle.Location = new System.Drawing.Point(510, 24);
            this.btnFotoEkle.Name = "btnFotoEkle";
            this.btnFotoEkle.Size = new System.Drawing.Size(110, 30);
            this.btnFotoEkle.TabIndex = 2;
            this.btnFotoEkle.Text = "Fotoğraf Ekle";
            this.btnFotoEkle.UseVisualStyleBackColor = true;
            this.btnFotoEkle.Click += new System.EventHandler(this.btnFotoEkle_Click);
            //
            // lblFotoBilgi
            //
            this.lblFotoBilgi.Location = new System.Drawing.Point(510, 98);
            this.lblFotoBilgi.Name = "lblFotoBilgi";
            this.lblFotoBilgi.Size = new System.Drawing.Size(116, 40);
            this.lblFotoBilgi.TabIndex = 3;
            this.lblFotoBilgi.Text = "Telefonla QR okutup fotoğraf çekin.";
            //
            // btnTelefonFoto
            //
            this.btnTelefonFoto.Location = new System.Drawing.Point(510, 60);
            this.btnTelefonFoto.Name = "btnTelefonFoto";
            this.btnTelefonFoto.Size = new System.Drawing.Size(110, 30);
            this.btnTelefonFoto.TabIndex = 4;
            this.btnTelefonFoto.Text = "Telefondan (QR)";
            this.btnTelefonFoto.UseVisualStyleBackColor = true;
            this.btnTelefonFoto.Click += new System.EventHandler(this.btnTelefonFoto_Click);
            //
            // grpKarar
            //
            this.grpKarar.Controls.Add(this.lblYz);
            this.grpKarar.Controls.Add(this.lblOnaylanan);
            this.grpKarar.Controls.Add(this.nudOnaylanan);
            this.grpKarar.Controls.Add(this.lblNot);
            this.grpKarar.Controls.Add(this.txtNot);
            this.grpKarar.Controls.Add(this.btnOnayla);
            this.grpKarar.Controls.Add(this.btnReddet);
            this.grpKarar.Location = new System.Drawing.Point(12, 406);
            this.grpKarar.Name = "grpKarar";
            this.grpKarar.Size = new System.Drawing.Size(636, 176);
            this.grpKarar.TabIndex = 2;
            this.grpKarar.TabStop = false;
            this.grpKarar.Text = "Hasar uzmanı kararı";
            //
            // lblYz
            //
            this.lblYz.Location = new System.Drawing.Point(14, 22);
            this.lblYz.Name = "lblYz";
            this.lblYz.Size = new System.Drawing.Size(606, 32);
            this.lblYz.TabIndex = 0;
            //
            // lblOnaylanan
            //
            this.lblOnaylanan.AutoSize = true;
            this.lblOnaylanan.Location = new System.Drawing.Point(14, 64);
            this.lblOnaylanan.Name = "lblOnaylanan";
            this.lblOnaylanan.Size = new System.Drawing.Size(118, 13);
            this.lblOnaylanan.TabIndex = 1;
            this.lblOnaylanan.Text = "Onaylanan tutar (TL)";
            //
            // nudOnaylanan
            //
            this.nudOnaylanan.DecimalPlaces = 2;
            this.nudOnaylanan.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
            this.nudOnaylanan.Location = new System.Drawing.Point(160, 60);
            this.nudOnaylanan.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            this.nudOnaylanan.Name = "nudOnaylanan";
            this.nudOnaylanan.Size = new System.Drawing.Size(150, 20);
            this.nudOnaylanan.TabIndex = 2;
            this.nudOnaylanan.ThousandsSeparator = true;
            this.nudOnaylanan.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            //
            // lblNot
            //
            this.lblNot.AutoSize = true;
            this.lblNot.Location = new System.Drawing.Point(14, 94);
            this.lblNot.Name = "lblNot";
            this.lblNot.Size = new System.Drawing.Size(133, 13);
            this.lblNot.TabIndex = 3;
            this.lblNot.Text = "Karar notu / red nedeni";
            //
            // txtNot
            //
            this.txtNot.Location = new System.Drawing.Point(160, 90);
            this.txtNot.MaxLength = 500;
            this.txtNot.Multiline = true;
            this.txtNot.Name = "txtNot";
            this.txtNot.Size = new System.Drawing.Size(460, 40);
            this.txtNot.TabIndex = 4;
            //
            // btnOnayla
            //
            this.btnOnayla.Location = new System.Drawing.Point(394, 136);
            this.btnOnayla.Name = "btnOnayla";
            this.btnOnayla.Size = new System.Drawing.Size(110, 32);
            this.btnOnayla.TabIndex = 5;
            this.btnOnayla.Text = "Onayla";
            this.btnOnayla.UseVisualStyleBackColor = true;
            this.btnOnayla.Click += new System.EventHandler(this.btnOnayla_Click);
            //
            // btnReddet
            //
            this.btnReddet.Location = new System.Drawing.Point(510, 136);
            this.btnReddet.Name = "btnReddet";
            this.btnReddet.Size = new System.Drawing.Size(110, 32);
            this.btnReddet.TabIndex = 6;
            this.btnReddet.Text = "Reddet";
            this.btnReddet.UseVisualStyleBackColor = true;
            this.btnReddet.Click += new System.EventHandler(this.btnReddet_Click);
            //
            // lblDurumBilgi
            //
            this.lblDurumBilgi.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblDurumBilgi.Location = new System.Drawing.Point(12, 598);
            this.lblDurumBilgi.Name = "lblDurumBilgi";
            this.lblDurumBilgi.Size = new System.Drawing.Size(500, 20);
            this.lblDurumBilgi.TabIndex = 3;
            //
            // btnKapat
            //
            this.btnKapat.Location = new System.Drawing.Point(548, 592);
            this.btnKapat.Name = "btnKapat";
            this.btnKapat.Size = new System.Drawing.Size(100, 30);
            this.btnKapat.TabIndex = 4;
            this.btnKapat.Text = "Kapat";
            this.btnKapat.UseVisualStyleBackColor = true;
            this.btnKapat.Click += new System.EventHandler(this.btnKapat_Click);
            //
            // HasarDetayForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(660, 634);
            this.Controls.Add(this.grpBildirim);
            this.Controls.Add(this.grpFotograf);
            this.Controls.Add(this.grpKarar);
            this.Controls.Add(this.lblDurumBilgi);
            this.Controls.Add(this.btnKapat);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "HasarDetayForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Hasar";
            this.Load += new System.EventHandler(this.HasarDetayForm_Load);
            this.grpBildirim.ResumeLayout(false);
            this.grpBildirim.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudTalep)).EndInit();
            this.grpFotograf.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.picOnizleme)).EndInit();
            this.grpKarar.ResumeLayout(false);
            this.grpKarar.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudOnaylanan)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private SigortaPoliceYonetimi.Forms.KartPanel grpBildirim;
        private System.Windows.Forms.Label lblPolice;
        private System.Windows.Forms.ComboBox cmbPolice;
        private System.Windows.Forms.Label lblPoliceBilgi;
        private System.Windows.Forms.Label lblTarih;
        private System.Windows.Forms.DateTimePicker dtpTarih;
        private System.Windows.Forms.Label lblTalep;
        private System.Windows.Forms.NumericUpDown nudTalep;
        private System.Windows.Forms.Label lblAciklama;
        private System.Windows.Forms.TextBox txtAciklama;
        private System.Windows.Forms.Label lblKapsam;
        private System.Windows.Forms.Button btnBildir;
        private SigortaPoliceYonetimi.Forms.KartPanel grpFotograf;
        private System.Windows.Forms.ListBox lstFotograflar;
        private System.Windows.Forms.PictureBox picOnizleme;
        private System.Windows.Forms.Button btnFotoEkle;
        private System.Windows.Forms.Label lblFotoBilgi;
        private System.Windows.Forms.Button btnTelefonFoto;
        private SigortaPoliceYonetimi.Forms.KartPanel grpKarar;
        private System.Windows.Forms.Label lblYz;
        private System.Windows.Forms.Label lblOnaylanan;
        private System.Windows.Forms.NumericUpDown nudOnaylanan;
        private System.Windows.Forms.Label lblNot;
        private System.Windows.Forms.TextBox txtNot;
        private System.Windows.Forms.Button btnOnayla;
        private System.Windows.Forms.Button btnReddet;
        private System.Windows.Forms.Label lblDurumBilgi;
        private System.Windows.Forms.Button btnKapat;
    }
}
