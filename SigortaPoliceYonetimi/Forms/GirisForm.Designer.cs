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

        // Not (0.9): konum ve boyutlar burada değil, GirisForm.Yerlestir() içinde piksel olarak verilir.
        // Burada yalnızca kontroller, yazılar, yazı tipleri, sekme sırası ve olaylar tanımlıdır.
        private void InitializeComponent()
        {
            this.pnlBaslik = new System.Windows.Forms.Panel();
            this.picLogo = new System.Windows.Forms.PictureBox();
            this.lblLogo = new System.Windows.Forms.Label();
            this.lblSlogan = new System.Windows.Forms.Label();
            this.pnlForm = new System.Windows.Forms.Panel();
            this.lblGirisBaslik = new System.Windows.Forms.Label();
            this.lblAltBaslik = new System.Windows.Forms.Label();
            this.lblKullanici = new System.Windows.Forms.Label();
            this.txtKullanici = new System.Windows.Forms.TextBox();
            this.lblSifre = new System.Windows.Forms.Label();
            this.txtSifre = new System.Windows.Forms.TextBox();
            this.lblHata = new System.Windows.Forms.Label();
            this.btnGiris = new System.Windows.Forms.Button();
            this.lblVeya = new System.Windows.Forms.Label();
            this.btnGoogle = new System.Windows.Forms.Button();
            this.btnQr = new System.Windows.Forms.Button();
            this.lblIpucu = new System.Windows.Forms.Label();
            this.lnkUnuttum = new SigortaPoliceYonetimi.Forms.BaglantiYazisi("Şifremi unuttum", "Şifremi unuttum");
            this.lnkKayit = new SigortaPoliceYonetimi.Forms.BaglantiYazisi("Hesabınız yok mu? Kayıt olun", "Kayıt olun");
            ((System.ComponentModel.ISupportInitialize)(this.picLogo)).BeginInit();
            this.pnlBaslik.SuspendLayout();
            this.pnlForm.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlBaslik (sol, koyu yeşil marka alanı)
            //
            this.pnlBaslik.Controls.Add(this.picLogo);
            this.pnlBaslik.Controls.Add(this.lblLogo);
            this.pnlBaslik.Controls.Add(this.lblSlogan);
            this.pnlBaslik.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlBaslik.Name = "pnlBaslik";
            this.pnlBaslik.TabIndex = 1;
            //
            // picLogo
            //
            this.picLogo.Name = "picLogo";
            this.picLogo.TabStop = false;
            //
            // lblLogo
            //
            this.lblLogo.AutoSize = true;
            this.lblLogo.Font = new System.Drawing.Font("Segoe UI Semibold", 24F);
            this.lblLogo.Name = "lblLogo";
            this.lblLogo.Text = "Sigorta360";
            //
            // lblSlogan
            //
            this.lblSlogan.AutoSize = true;
            this.lblSlogan.Font = new System.Drawing.Font("Segoe UI", 11.25F);
            this.lblSlogan.Name = "lblSlogan";
            this.lblSlogan.Text = "Kasko, trafik ve konut poliçeleri tek yerde.";
            //
            // pnlForm (sağ, beyaz giriş alanı)
            //
            this.pnlForm.Controls.Add(this.lblGirisBaslik);
            this.pnlForm.Controls.Add(this.lblAltBaslik);
            this.pnlForm.Controls.Add(this.lblKullanici);
            this.pnlForm.Controls.Add(this.lblSifre);
            this.pnlForm.Controls.Add(this.lblHata);
            this.pnlForm.Controls.Add(this.btnGiris);
            this.pnlForm.Controls.Add(this.lblVeya);
            this.pnlForm.Controls.Add(this.btnGoogle);
            this.pnlForm.Controls.Add(this.btnQr);
            this.pnlForm.Controls.Add(this.lblIpucu);
            this.pnlForm.Controls.Add(this.lnkUnuttum);
            this.pnlForm.Controls.Add(this.lnkKayit);
            this.pnlForm.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlForm.Name = "pnlForm";
            this.pnlForm.TabIndex = 0;
            //
            // lblGirisBaslik
            //
            this.lblGirisBaslik.Font = new System.Drawing.Font("Segoe UI Semibold", 19.5F);
            this.lblGirisBaslik.Name = "lblGirisBaslik";
            this.lblGirisBaslik.Text = "Giriş yap";
            //
            // lblAltBaslik
            //
            this.lblAltBaslik.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.lblAltBaslik.Name = "lblAltBaslik";
            this.lblAltBaslik.Text = "Hesabınızla devam edin.";
            //
            // lblKullanici
            //
            this.lblKullanici.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F);
            this.lblKullanici.Name = "lblKullanici";
            this.lblKullanici.Text = "Kullanıcı adı veya e-posta";
            //
            // txtKullanici (kenarlıksız; yuvarlak çerçeveli GirisKutusu içine konur)
            //
            this.txtKullanici.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtKullanici.MaxLength = 100;
            this.txtKullanici.Name = "txtKullanici";
            this.txtKullanici.TabIndex = 0;
            //
            // lblSifre
            //
            this.lblSifre.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F);
            this.lblSifre.Name = "lblSifre";
            this.lblSifre.Text = "Şifre";
            //
            // txtSifre
            //
            this.txtSifre.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtSifre.MaxLength = 50;
            this.txtSifre.Name = "txtSifre";
            this.txtSifre.TabIndex = 0;
            this.txtSifre.UseSystemPasswordChar = true;
            //
            // lblHata
            //
            this.lblHata.AutoEllipsis = true;
            this.lblHata.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblHata.Name = "lblHata";
            this.lblHata.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // btnGiris
            //
            this.btnGiris.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F);
            this.btnGiris.Name = "btnGiris";
            this.btnGiris.TabIndex = 3;
            this.btnGiris.Text = "Giriş yap";
            this.btnGiris.UseVisualStyleBackColor = true;
            this.btnGiris.Click += new System.EventHandler(this.btnGiris_Click);
            //
            // lblVeya
            //
            this.lblVeya.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.lblVeya.Name = "lblVeya";
            this.lblVeya.Text = "veya";
            this.lblVeya.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // btnGoogle
            //
            this.btnGoogle.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F);
            this.btnGoogle.Name = "btnGoogle";
            this.btnGoogle.TabIndex = 4;
            this.btnGoogle.Text = "Google ile giriş";
            this.btnGoogle.UseVisualStyleBackColor = true;
            this.btnGoogle.Click += new System.EventHandler(this.btnGoogle_Click);
            //
            // btnQr
            //
            this.btnQr.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F);
            this.btnQr.Name = "btnQr";
            this.btnQr.TabIndex = 5;
            this.btnQr.Text = "Telefonla giriş (QR + Bluetooth)";
            this.btnQr.UseVisualStyleBackColor = true;
            this.btnQr.Click += new System.EventHandler(this.btnQr_Click);
            //
            // lblIpucu
            //
            this.lblIpucu.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblIpucu.Name = "lblIpucu";
            this.lblIpucu.Text = "Demo kullanıcıları: acente · uzman · yonetici   (şifre: 1234)";
            this.lblIpucu.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lnkUnuttum
            //
            this.lnkUnuttum.Name = "lnkUnuttum";
            this.lnkUnuttum.TabIndex = 2;
            this.lnkUnuttum.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lnkKayit
            //
            this.lnkKayit.Name = "lnkKayit";
            this.lnkKayit.TabIndex = 6;
            this.lnkKayit.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // GirisForm
            //
            this.AcceptButton = this.btnGiris;
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(960, 568);
            this.Controls.Add(this.pnlForm);     // Fill önce eklenir: önce sol panel yerleşir, kalan alan sağa kalır
            this.Controls.Add(this.pnlBaslik);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "GirisForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Sigorta360 – Giriş";
            ((System.ComponentModel.ISupportInitialize)(this.picLogo)).EndInit();
            this.pnlBaslik.ResumeLayout(false);
            this.pnlBaslik.PerformLayout();
            this.pnlForm.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlBaslik;
        private System.Windows.Forms.PictureBox picLogo;
        private System.Windows.Forms.Label lblLogo;
        private System.Windows.Forms.Label lblSlogan;
        private System.Windows.Forms.Panel pnlForm;
        private System.Windows.Forms.Label lblGirisBaslik;
        private System.Windows.Forms.Label lblAltBaslik;
        private System.Windows.Forms.Label lblKullanici;
        private System.Windows.Forms.TextBox txtKullanici;
        private System.Windows.Forms.Label lblSifre;
        private System.Windows.Forms.TextBox txtSifre;
        private System.Windows.Forms.Label lblHata;
        private System.Windows.Forms.Button btnGiris;
        private System.Windows.Forms.Label lblVeya;
        private System.Windows.Forms.Button btnGoogle;
        private System.Windows.Forms.Button btnQr;
        private System.Windows.Forms.Label lblIpucu;
        private SigortaPoliceYonetimi.Forms.BaglantiYazisi lnkUnuttum;
        private SigortaPoliceYonetimi.Forms.BaglantiYazisi lnkKayit;
    }
}
