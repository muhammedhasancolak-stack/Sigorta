namespace SigortaPoliceYonetimi.Forms
{
    partial class MusteriDetayForm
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
            this.lblAd = new System.Windows.Forms.Label();
            this.txtAd = new System.Windows.Forms.TextBox();
            this.lblSoyad = new System.Windows.Forms.Label();
            this.txtSoyad = new System.Windows.Forms.TextBox();
            this.lblTc = new System.Windows.Forms.Label();
            this.txtTc = new System.Windows.Forms.TextBox();
            this.lblTelefon = new System.Windows.Forms.Label();
            this.txtTelefon = new System.Windows.Forms.TextBox();
            this.lblEposta = new System.Windows.Forms.Label();
            this.txtEposta = new System.Windows.Forms.TextBox();
            this.lblDogum = new System.Windows.Forms.Label();
            this.dtpDogum = new System.Windows.Forms.DateTimePicker();
            this.lblAdres = new System.Windows.Forms.Label();
            this.txtAdres = new System.Windows.Forms.TextBox();
            this.btnKaydet = new System.Windows.Forms.Button();
            this.btnVazgec = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // lblAd
            //
            this.lblAd.AutoSize = true;
            this.lblAd.Location = new System.Drawing.Point(20, 23);
            this.lblAd.Name = "lblAd";
            this.lblAd.Size = new System.Drawing.Size(26, 13);
            this.lblAd.TabIndex = 0;
            this.lblAd.Text = "Ad *";
            //
            // txtAd
            //
            this.txtAd.Location = new System.Drawing.Point(130, 20);
            this.txtAd.MaxLength = 50;
            this.txtAd.Name = "txtAd";
            this.txtAd.Size = new System.Drawing.Size(250, 20);
            this.txtAd.TabIndex = 1;
            //
            // lblSoyad
            //
            this.lblSoyad.AutoSize = true;
            this.lblSoyad.Location = new System.Drawing.Point(20, 55);
            this.lblSoyad.Name = "lblSoyad";
            this.lblSoyad.Size = new System.Drawing.Size(44, 13);
            this.lblSoyad.TabIndex = 2;
            this.lblSoyad.Text = "Soyad *";
            //
            // txtSoyad
            //
            this.txtSoyad.Location = new System.Drawing.Point(130, 52);
            this.txtSoyad.MaxLength = 50;
            this.txtSoyad.Name = "txtSoyad";
            this.txtSoyad.Size = new System.Drawing.Size(250, 20);
            this.txtSoyad.TabIndex = 3;
            //
            // lblTc
            //
            this.lblTc.AutoSize = true;
            this.lblTc.Location = new System.Drawing.Point(20, 87);
            this.lblTc.Name = "lblTc";
            this.lblTc.Size = new System.Drawing.Size(80, 13);
            this.lblTc.TabIndex = 4;
            this.lblTc.Text = "TC kimlik no *";
            //
            // txtTc
            //
            this.txtTc.Location = new System.Drawing.Point(130, 84);
            this.txtTc.MaxLength = 11;
            this.txtTc.Name = "txtTc";
            this.txtTc.Size = new System.Drawing.Size(250, 20);
            this.txtTc.TabIndex = 5;
            //
            // lblTelefon
            //
            this.lblTelefon.AutoSize = true;
            this.lblTelefon.Location = new System.Drawing.Point(20, 119);
            this.lblTelefon.Name = "lblTelefon";
            this.lblTelefon.Size = new System.Drawing.Size(43, 13);
            this.lblTelefon.TabIndex = 6;
            this.lblTelefon.Text = "Telefon";
            //
            // txtTelefon
            //
            this.txtTelefon.Location = new System.Drawing.Point(130, 116);
            this.txtTelefon.MaxLength = 15;
            this.txtTelefon.Name = "txtTelefon";
            this.txtTelefon.Size = new System.Drawing.Size(250, 20);
            this.txtTelefon.TabIndex = 7;
            //
            // lblEposta
            //
            this.lblEposta.AutoSize = true;
            this.lblEposta.Location = new System.Drawing.Point(20, 151);
            this.lblEposta.Name = "lblEposta";
            this.lblEposta.Size = new System.Drawing.Size(43, 13);
            this.lblEposta.TabIndex = 8;
            this.lblEposta.Text = "E-posta";
            //
            // txtEposta
            //
            this.txtEposta.Location = new System.Drawing.Point(130, 148);
            this.txtEposta.MaxLength = 100;
            this.txtEposta.Name = "txtEposta";
            this.txtEposta.Size = new System.Drawing.Size(250, 20);
            this.txtEposta.TabIndex = 9;
            //
            // lblDogum
            //
            this.lblDogum.AutoSize = true;
            this.lblDogum.Location = new System.Drawing.Point(20, 183);
            this.lblDogum.Name = "lblDogum";
            this.lblDogum.Size = new System.Drawing.Size(73, 13);
            this.lblDogum.TabIndex = 10;
            this.lblDogum.Text = "Doğum tarihi";
            //
            // dtpDogum
            //
            this.dtpDogum.Checked = false;
            this.dtpDogum.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpDogum.CustomFormat = "dd.MM.yyyy";
            this.dtpDogum.Location = new System.Drawing.Point(130, 180);
            this.dtpDogum.Name = "dtpDogum";
            this.dtpDogum.ShowCheckBox = true;
            this.dtpDogum.Size = new System.Drawing.Size(150, 20);
            this.dtpDogum.TabIndex = 11;
            //
            // lblAdres
            //
            this.lblAdres.AutoSize = true;
            this.lblAdres.Location = new System.Drawing.Point(20, 215);
            this.lblAdres.Name = "lblAdres";
            this.lblAdres.Size = new System.Drawing.Size(34, 13);
            this.lblAdres.TabIndex = 12;
            this.lblAdres.Text = "Adres";
            //
            // txtAdres
            //
            this.txtAdres.Location = new System.Drawing.Point(130, 212);
            this.txtAdres.MaxLength = 250;
            this.txtAdres.Multiline = true;
            this.txtAdres.AcceptsReturn = true;
            this.txtAdres.Name = "txtAdres";
            this.txtAdres.Size = new System.Drawing.Size(250, 60);
            this.txtAdres.TabIndex = 13;
            //
            // btnKaydet
            //
            this.btnKaydet.Location = new System.Drawing.Point(174, 290);
            this.btnKaydet.Name = "btnKaydet";
            this.btnKaydet.Size = new System.Drawing.Size(100, 30);
            this.btnKaydet.TabIndex = 14;
            this.btnKaydet.Text = "Kaydet";
            this.btnKaydet.UseVisualStyleBackColor = true;
            this.btnKaydet.Click += new System.EventHandler(this.btnKaydet_Click);
            //
            // btnVazgec
            //
            this.btnVazgec.Location = new System.Drawing.Point(280, 290);
            this.btnVazgec.Name = "btnVazgec";
            this.btnVazgec.Size = new System.Drawing.Size(100, 30);
            this.btnVazgec.TabIndex = 15;
            this.btnVazgec.Text = "Vazgeç";
            this.btnVazgec.UseVisualStyleBackColor = true;
            this.btnVazgec.Click += new System.EventHandler(this.btnVazgec_Click);
            //
            // MusteriDetayForm
            //
            this.AcceptButton = this.btnKaydet;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnVazgec;
            this.ClientSize = new System.Drawing.Size(404, 336);
            this.Controls.Add(this.lblAd);
            this.Controls.Add(this.txtAd);
            this.Controls.Add(this.lblSoyad);
            this.Controls.Add(this.txtSoyad);
            this.Controls.Add(this.lblTc);
            this.Controls.Add(this.txtTc);
            this.Controls.Add(this.lblTelefon);
            this.Controls.Add(this.txtTelefon);
            this.Controls.Add(this.lblEposta);
            this.Controls.Add(this.txtEposta);
            this.Controls.Add(this.lblDogum);
            this.Controls.Add(this.dtpDogum);
            this.Controls.Add(this.lblAdres);
            this.Controls.Add(this.txtAdres);
            this.Controls.Add(this.btnKaydet);
            this.Controls.Add(this.btnVazgec);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "MusteriDetayForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Müşteri";
            this.Load += new System.EventHandler(this.MusteriDetayForm_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblAd;
        private System.Windows.Forms.TextBox txtAd;
        private System.Windows.Forms.Label lblSoyad;
        private System.Windows.Forms.TextBox txtSoyad;
        private System.Windows.Forms.Label lblTc;
        private System.Windows.Forms.TextBox txtTc;
        private System.Windows.Forms.Label lblTelefon;
        private System.Windows.Forms.TextBox txtTelefon;
        private System.Windows.Forms.Label lblEposta;
        private System.Windows.Forms.TextBox txtEposta;
        private System.Windows.Forms.Label lblDogum;
        private System.Windows.Forms.DateTimePicker dtpDogum;
        private System.Windows.Forms.Label lblAdres;
        private System.Windows.Forms.TextBox txtAdres;
        private System.Windows.Forms.Button btnKaydet;
        private System.Windows.Forms.Button btnVazgec;
    }
}
