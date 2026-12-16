namespace SigortaPoliceYonetimi.Forms
{
    partial class GirisForm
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
            this.pnlBaslik = new System.Windows.Forms.Panel();
            this.lblLogo = new System.Windows.Forms.Label();
            this.lblSlogan = new System.Windows.Forms.Label();
            this.lblKullanici = new System.Windows.Forms.Label();
            this.txtKullanici = new System.Windows.Forms.TextBox();
            this.lblSifre = new System.Windows.Forms.Label();
            this.txtSifre = new System.Windows.Forms.TextBox();
            this.lblHata = new System.Windows.Forms.Label();
            this.btnGiris = new System.Windows.Forms.Button();
            this.btnVazgec = new System.Windows.Forms.Button();
            this.btnGoogle = new System.Windows.Forms.Button();
            this.btnQr = new System.Windows.Forms.Button();
            this.lblIpucu = new System.Windows.Forms.Label();
            this.picLogo = new System.Windows.Forms.PictureBox();
            this.lblGirisBaslik = new System.Windows.Forms.Label();
            this.lblVeya = new System.Windows.Forms.Label();
            this.pnlBaslik.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlBaslik
            //
            this.pnlBaslik.Controls.Add(this.picLogo);
            this.pnlBaslik.Controls.Add(this.lblLogo);
            this.pnlBaslik.Controls.Add(this.lblSlogan);
            this.pnlBaslik.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlBaslik.Location = new System.Drawing.Point(0, 0);
            this.pnlBaslik.Name = "pnlBaslik";
            this.pnlBaslik.Size = new System.Drawing.Size(300, 450);
            this.pnlBaslik.TabIndex = 0;
            //
            // lblLogo
            //
            this.lblLogo.Font = new System.Drawing.Font("Segoe UI Semibold", 22F);
            this.lblLogo.Location = new System.Drawing.Point(0, 200);
            this.lblLogo.Name = "lblLogo";
            this.lblLogo.Size = new System.Drawing.Size(300, 44);
            this.lblLogo.TabIndex = 0;
            this.lblLogo.Text = "Sigorta360";
            this.lblLogo.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblSlogan
            //
            this.lblSlogan.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.lblSlogan.Location = new System.Drawing.Point(0, 246);
            this.lblSlogan.Name = "lblSlogan";
            this.lblSlogan.Size = new System.Drawing.Size(300, 22);
            this.lblSlogan.TabIndex = 1;
            this.lblSlogan.Text = "Poliçe, müşteri ve hasar yönetimi";
            this.lblSlogan.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblKullanici
            //
            this.lblKullanici.AutoSize = true;
            this.lblKullanici.Location = new System.Drawing.Point(340, 92);
            this.lblKullanici.Name = "lblKullanici";
            this.lblKullanici.Size = new System.Drawing.Size(67, 13);
            this.lblKullanici.TabIndex = 1;
            this.lblKullanici.Text = "Kullanıcı adı";
            //
            // txtKullanici
            //
            this.txtKullanici.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.txtKullanici.Location = new System.Drawing.Point(340, 110);
            this.txtKullanici.MaxLength = 30;
            this.txtKullanici.Name = "txtKullanici";
            this.txtKullanici.Size = new System.Drawing.Size(380, 27);
            this.txtKullanici.TabIndex = 2;
            //
            // lblSifre
            //
            this.lblSifre.AutoSize = true;
            this.lblSifre.Location = new System.Drawing.Point(340, 150);
            this.lblSifre.Name = "lblSifre";
            this.lblSifre.Size = new System.Drawing.Size(28, 13);
            this.lblSifre.TabIndex = 3;
            this.lblSifre.Text = "Şifre";
            //
            // txtSifre
            //
            this.txtSifre.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.txtSifre.Location = new System.Drawing.Point(340, 168);
            this.txtSifre.MaxLength = 50;
            this.txtSifre.Name = "txtSifre";
            this.txtSifre.Size = new System.Drawing.Size(380, 27);
            this.txtSifre.TabIndex = 4;
            this.txtSifre.UseSystemPasswordChar = true;
            //
            // lblHata
            //
            this.lblHata.Location = new System.Drawing.Point(340, 202);
            this.lblHata.Name = "lblHata";
            this.lblHata.Size = new System.Drawing.Size(380, 20);
            this.lblHata.TabIndex = 5;
            //
            // btnGiris
            //
            this.btnGiris.Location = new System.Drawing.Point(340, 226);
            this.btnGiris.Name = "btnGiris";
            this.btnGiris.Size = new System.Drawing.Size(270, 38);
            this.btnGiris.TabIndex = 6;
            this.btnGiris.Text = "Giriş Yap";
            this.btnGiris.UseVisualStyleBackColor = true;
            this.btnGiris.Click += new System.EventHandler(this.btnGiris_Click);
            //
            // btnVazgec
            //
            this.btnVazgec.Location = new System.Drawing.Point(620, 226);
            this.btnVazgec.Name = "btnVazgec";
            this.btnVazgec.Size = new System.Drawing.Size(100, 38);
            this.btnVazgec.TabIndex = 7;
            this.btnVazgec.Text = "Vazgeç";
            this.btnVazgec.UseVisualStyleBackColor = true;
            this.btnVazgec.Click += new System.EventHandler(this.btnVazgec_Click);
            //
            // btnGoogle
            //
            this.btnGoogle.Location = new System.Drawing.Point(340, 306);
            this.btnGoogle.Name = "btnGoogle";
            this.btnGoogle.Size = new System.Drawing.Size(380, 38);
            this.btnGoogle.TabIndex = 8;
            this.btnGoogle.Text = "Google ile giriş yap";
            this.btnGoogle.UseVisualStyleBackColor = true;
            this.btnGoogle.Click += new System.EventHandler(this.btnGoogle_Click);
            //
            // btnQr
            //
            this.btnQr.Location = new System.Drawing.Point(340, 352);
            this.btnQr.Name = "btnQr";
            this.btnQr.Size = new System.Drawing.Size(380, 38);
            this.btnQr.TabIndex = 9;
            this.btnQr.Text = "Telefonla QR ile giriş";
            this.btnQr.UseVisualStyleBackColor = true;
            this.btnQr.Click += new System.EventHandler(this.btnQr_Click);
            //
            // lblIpucu
            //
            this.lblIpucu.Location = new System.Drawing.Point(340, 400);
            this.lblIpucu.Name = "lblIpucu";
            this.lblIpucu.Size = new System.Drawing.Size(380, 32);
            this.lblIpucu.TabIndex = 10;
            this.lblIpucu.Text = "Demo kullanıcıları: acente · uzman · yonetici   (şifre: 1234)";
            this.lblIpucu.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // picLogo
            //
            this.picLogo.Location = new System.Drawing.Point(102, 96);
            this.picLogo.Name = "picLogo";
            this.picLogo.Size = new System.Drawing.Size(96, 96);
            this.picLogo.TabStop = false;
            //
            // lblGirisBaslik
            //
            this.lblGirisBaslik.AutoSize = true;
            this.lblGirisBaslik.Font = new System.Drawing.Font("Segoe UI Semibold", 16F);
            this.lblGirisBaslik.Location = new System.Drawing.Point(336, 36);
            this.lblGirisBaslik.Name = "lblGirisBaslik";
            this.lblGirisBaslik.Text = "Giriş yap";
            //
            // lblVeya
            //
            this.lblVeya.Location = new System.Drawing.Point(340, 274);
            this.lblVeya.Name = "lblVeya";
            this.lblVeya.Size = new System.Drawing.Size(380, 22);
            this.lblVeya.Text = "veya";
            this.lblVeya.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // GirisForm
            //
            this.AcceptButton = this.btnGiris;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnVazgec;
            this.ClientSize = new System.Drawing.Size(760, 450);
            this.Controls.Add(this.pnlBaslik);
            this.Controls.Add(this.lblKullanici);
            this.Controls.Add(this.txtKullanici);
            this.Controls.Add(this.lblSifre);
            this.Controls.Add(this.txtSifre);
            this.Controls.Add(this.lblHata);
            this.Controls.Add(this.btnGiris);
            this.Controls.Add(this.btnVazgec);
            this.Controls.Add(this.btnGoogle);
            this.Controls.Add(this.btnQr);
            this.Controls.Add(this.lblIpucu);
            this.Controls.Add(this.lblGirisBaslik);
            this.Controls.Add(this.lblVeya);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "GirisForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Sigorta360 – Giriş";
            this.pnlBaslik.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel pnlBaslik;
        private System.Windows.Forms.Label lblLogo;
        private System.Windows.Forms.Label lblSlogan;
        private System.Windows.Forms.Label lblKullanici;
        private System.Windows.Forms.TextBox txtKullanici;
        private System.Windows.Forms.Label lblSifre;
        private System.Windows.Forms.TextBox txtSifre;
        private System.Windows.Forms.Label lblHata;
        private System.Windows.Forms.Button btnGiris;
        private System.Windows.Forms.Button btnVazgec;
        private System.Windows.Forms.Button btnGoogle;
        private System.Windows.Forms.Button btnQr;
        private System.Windows.Forms.Label lblIpucu;
        private System.Windows.Forms.PictureBox picLogo;
        private System.Windows.Forms.Label lblGirisBaslik;
        private System.Windows.Forms.Label lblVeya;
    }
}
