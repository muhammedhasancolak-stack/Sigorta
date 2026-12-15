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

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.lblBaslik = new System.Windows.Forms.Label();
            this.lblAciklama = new System.Windows.Forms.Label();
            this.picQr = new System.Windows.Forms.PictureBox();
            this.txtAdres = new System.Windows.Forms.TextBox();
            this.lblDurum = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.zamanlayici = new System.Windows.Forms.Timer(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.picQr)).BeginInit();
            this.SuspendLayout();
            //
            // lblBaslik
            //
            this.lblBaslik.Font = new System.Drawing.Font("Segoe UI Semibold", 13F);
            this.lblBaslik.Location = new System.Drawing.Point(20, 16);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Size = new System.Drawing.Size(380, 28);
            this.lblBaslik.TabIndex = 0;
            this.lblBaslik.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblAciklama
            //
            this.lblAciklama.Location = new System.Drawing.Point(20, 48);
            this.lblAciklama.Name = "lblAciklama";
            this.lblAciklama.Size = new System.Drawing.Size(380, 40);
            this.lblAciklama.TabIndex = 1;
            this.lblAciklama.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            //
            // picQr
            //
            this.picQr.BackColor = System.Drawing.Color.White;
            this.picQr.Location = new System.Drawing.Point(60, 94);
            this.picQr.Name = "picQr";
            this.picQr.Size = new System.Drawing.Size(300, 300);
            this.picQr.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picQr.TabIndex = 2;
            this.picQr.TabStop = false;
            //
            // txtAdres
            //
            this.txtAdres.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtAdres.Location = new System.Drawing.Point(20, 404);
            this.txtAdres.Name = "txtAdres";
            this.txtAdres.ReadOnly = true;
            this.txtAdres.Size = new System.Drawing.Size(380, 13);
            this.txtAdres.TabIndex = 3;
            this.txtAdres.TabStop = false;
            this.txtAdres.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            //
            // lblDurum
            //
            this.lblDurum.Location = new System.Drawing.Point(20, 426);
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new System.Drawing.Size(380, 22);
            this.lblDurum.TabIndex = 4;
            this.lblDurum.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // btnKapat
            //
            this.btnKapat.Location = new System.Drawing.Point(150, 458);
            this.btnKapat.Name = "btnKapat";
            this.btnKapat.Size = new System.Drawing.Size(120, 32);
            this.btnKapat.TabIndex = 5;
            this.btnKapat.Text = "Kapat";
            this.btnKapat.UseVisualStyleBackColor = true;
            this.btnKapat.Click += new System.EventHandler(this.btnKapat_Click);
            //
            // zamanlayici
            //
            this.zamanlayici.Interval = 2000;
            this.zamanlayici.Tick += new System.EventHandler(this.zamanlayici_Tick);
            //
            // QrForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnKapat;
            this.ClientSize = new System.Drawing.Size(420, 506);
            this.Controls.Add(this.lblBaslik);
            this.Controls.Add(this.lblAciklama);
            this.Controls.Add(this.picQr);
            this.Controls.Add(this.txtAdres);
            this.Controls.Add(this.lblDurum);
            this.Controls.Add(this.btnKapat);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "QrForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "QR";
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.QrForm_FormClosed);
            this.Load += new System.EventHandler(this.QrForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.picQr)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblBaslik;
        private System.Windows.Forms.Label lblAciklama;
        private System.Windows.Forms.PictureBox picQr;
        private System.Windows.Forms.TextBox txtAdres;
        private System.Windows.Forms.Label lblDurum;
        private System.Windows.Forms.Button btnKapat;
        private System.Windows.Forms.Timer zamanlayici;
    }
}
