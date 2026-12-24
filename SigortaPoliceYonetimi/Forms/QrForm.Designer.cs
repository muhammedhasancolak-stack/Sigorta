namespace SigortaPoliceYonetimi.Forms
{
    partial class QrForm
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

        // Not (1.0): konum ve boyutlar QrForm.KartDuzeni() içinde verilir (kart düzeni).
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.kart = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.lblAciklama = new System.Windows.Forms.Label();
            this.picQr = new System.Windows.Forms.PictureBox();
            this.lblMesaj = new System.Windows.Forms.Label();
            this.lblKod = new System.Windows.Forms.Label();
            this.lblKodAciklama = new System.Windows.Forms.Label();
            this.txtAdres = new System.Windows.Forms.TextBox();
            this.lblDurum = new System.Windows.Forms.Label();
            this.btnYenile = new System.Windows.Forms.Button();
            this.btnKapat = new System.Windows.Forms.Button();
            this.zamanlayici = new System.Windows.Forms.Timer(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.picQr)).BeginInit();
            this.kart.SuspendLayout();
            this.SuspendLayout();
            //
            // kart
            //
            this.kart.Controls.Add(this.lblAciklama);
            this.kart.Controls.Add(this.picQr);
            this.kart.Controls.Add(this.lblMesaj);
            this.kart.Controls.Add(this.lblKod);
            this.kart.Controls.Add(this.lblKodAciklama);
            this.kart.Controls.Add(this.txtAdres);
            this.kart.Controls.Add(this.lblDurum);
            this.kart.Name = "kart";
            this.kart.TabIndex = 0;
            //
            // lblAciklama
            //
            this.lblAciklama.Name = "lblAciklama";
            this.lblAciklama.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            //
            // picQr
            //
            this.picQr.BackColor = System.Drawing.Color.White;
            this.picQr.Name = "picQr";
            this.picQr.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picQr.TabStop = false;
            this.picQr.Visible = false;
            //
            // lblMesaj
            //
            this.lblMesaj.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.lblMesaj.Name = "lblMesaj";
            this.lblMesaj.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblKod
            //
            this.lblKod.Font = new System.Drawing.Font("Segoe UI Semibold", 20F);
            this.lblKod.Name = "lblKod";
            this.lblKod.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblKodAciklama
            //
            this.lblKodAciklama.Name = "lblKodAciklama";
            this.lblKodAciklama.Text = "Eşleşme kodu: telefonda da aynı sayı görünmeli.";
            this.lblKodAciklama.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // txtAdres
            //
            this.txtAdres.Name = "txtAdres";
            this.txtAdres.ReadOnly = true;
            this.txtAdres.TabStop = false;
            this.txtAdres.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            //
            // lblDurum
            //
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // btnYenile
            //
            this.btnYenile.Name = "btnYenile";
            this.btnYenile.Size = new System.Drawing.Size(140, 36);
            this.btnYenile.TabIndex = 1;
            this.btnYenile.Text = "Yeniden dene";
            this.btnYenile.UseVisualStyleBackColor = true;
            this.btnYenile.Click += new System.EventHandler(this.btnYenile_Click);
            //
            // btnKapat
            //
            this.btnKapat.Name = "btnKapat";
            this.btnKapat.Size = new System.Drawing.Size(110, 36);
            this.btnKapat.TabIndex = 0;
            this.btnKapat.Text = "Kapat";
            this.btnKapat.UseVisualStyleBackColor = true;
            this.btnKapat.Click += new System.EventHandler(this.btnKapat_Click);
            //
            // zamanlayici
            //
            this.zamanlayici.Interval = 1000;
            this.zamanlayici.Tick += new System.EventHandler(this.zamanlayici_Tick);
            //
            // QrForm
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.CancelButton = this.btnKapat;
            this.Controls.Add(this.kart);
            this.Controls.Add(this.btnYenile);
            this.Controls.Add(this.btnKapat);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "QrForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "QR";
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.QrForm_FormClosed);
            this.Load += new System.EventHandler(this.QrForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.picQr)).EndInit();
            this.kart.ResumeLayout(false);
            this.kart.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private SigortaPoliceYonetimi.Forms.KartPanel kart;
        private System.Windows.Forms.Label lblAciklama;
        private System.Windows.Forms.PictureBox picQr;
        private System.Windows.Forms.Label lblMesaj;
        private System.Windows.Forms.Label lblKod;
        private System.Windows.Forms.Label lblKodAciklama;
        private System.Windows.Forms.TextBox txtAdres;
        private System.Windows.Forms.Label lblDurum;
        private System.Windows.Forms.Button btnYenile;
        private System.Windows.Forms.Button btnKapat;
        private System.Windows.Forms.Timer zamanlayici;
    }
}
