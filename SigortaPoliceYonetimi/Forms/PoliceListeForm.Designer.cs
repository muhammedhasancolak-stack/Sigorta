namespace SigortaPoliceYonetimi.Forms
{
    partial class PoliceListeForm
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
            this.pnlUst = new System.Windows.Forms.Panel();
            this.lblTur = new System.Windows.Forms.Label();
            this.cmbTur = new System.Windows.Forms.ComboBox();
            this.lblAra = new System.Windows.Forms.Label();
            this.txtAra = new System.Windows.Forms.TextBox();
            this.chkTarih = new System.Windows.Forms.CheckBox();
            this.dtpBas = new System.Windows.Forms.DateTimePicker();
            this.lblTire = new System.Windows.Forms.Label();
            this.dtpSon = new System.Windows.Forms.DateTimePicker();
            this.btnYeni = new System.Windows.Forms.Button();
            this.btnDuzenle = new System.Windows.Forms.Button();
            this.btnSil = new System.Windows.Forms.Button();
            this.dgvPoliceler = new System.Windows.Forms.DataGridView();
            this.pnlAlt = new System.Windows.Forms.Panel();
            this.lblKayitSayisi = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.btnIptal = new System.Windows.Forms.Button();
            this.btnPoliceYenile = new System.Windows.Forms.Button();
            this.pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPoliceler)).BeginInit();
            this.pnlAlt.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlUst
            //
            this.pnlUst.Controls.Add(this.lblTur);
            this.pnlUst.Controls.Add(this.cmbTur);
            this.pnlUst.Controls.Add(this.lblAra);
            this.pnlUst.Controls.Add(this.txtAra);
            this.pnlUst.Controls.Add(this.chkTarih);
            this.pnlUst.Controls.Add(this.dtpBas);
            this.pnlUst.Controls.Add(this.lblTire);
            this.pnlUst.Controls.Add(this.dtpSon);
            this.pnlUst.Controls.Add(this.btnYeni);
            this.pnlUst.Controls.Add(this.btnDuzenle);
            this.pnlUst.Controls.Add(this.btnSil);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Location = new System.Drawing.Point(0, 0);
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(1084, 84);
            this.pnlUst.TabIndex = 0;
            //
            // lblTur
            //
            this.lblTur.AutoSize = true;
            this.lblTur.Location = new System.Drawing.Point(12, 18);
            this.lblTur.Name = "lblTur";
            this.lblTur.Size = new System.Drawing.Size(26, 13);
            this.lblTur.TabIndex = 0;
            this.lblTur.Text = "Tür:";
            //
            // cmbTur
            //
            this.cmbTur.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTur.Location = new System.Drawing.Point(44, 15);
            this.cmbTur.Name = "cmbTur";
            this.cmbTur.Size = new System.Drawing.Size(110, 21);
            this.cmbTur.TabIndex = 1;
            this.cmbTur.SelectedIndexChanged += new System.EventHandler(this.Filtre_Changed);
            //
            // lblAra
            //
            this.lblAra.AutoSize = true;
            this.lblAra.Location = new System.Drawing.Point(172, 18);
            this.lblAra.Name = "lblAra";
            this.lblAra.Size = new System.Drawing.Size(203, 13);
            this.lblAra.TabIndex = 2;
            this.lblAra.Text = "Ara (poliçe no / müşteri / TC / plaka):";
            //
            // txtAra
            //
            this.txtAra.Location = new System.Drawing.Point(381, 15);
            this.txtAra.Name = "txtAra";
            this.txtAra.Size = new System.Drawing.Size(220, 20);
            this.txtAra.TabIndex = 3;
            //
            // chkTarih
            //
            this.chkTarih.AutoSize = true;
            this.chkTarih.Location = new System.Drawing.Point(15, 54);
            this.chkTarih.Name = "chkTarih";
            this.chkTarih.TabIndex = 7;
            this.chkTarih.Text = "Bitiş tarihi aralığı:";
            this.chkTarih.UseVisualStyleBackColor = true;
            this.chkTarih.CheckedChanged += new System.EventHandler(this.Filtre_Changed);
            //
            // dtpBas
            //
            this.dtpBas.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpBas.Location = new System.Drawing.Point(140, 52);
            this.dtpBas.Name = "dtpBas";
            this.dtpBas.Size = new System.Drawing.Size(110, 20);
            this.dtpBas.TabIndex = 8;
            this.dtpBas.ValueChanged += new System.EventHandler(this.Filtre_Changed);
            //
            // lblTire
            //
            this.lblTire.AutoSize = true;
            this.lblTire.Location = new System.Drawing.Point(256, 56);
            this.lblTire.Name = "lblTire";
            this.lblTire.Text = "–";
            //
            // dtpSon
            //
            this.dtpSon.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpSon.Location = new System.Drawing.Point(272, 52);
            this.dtpSon.Name = "dtpSon";
            this.dtpSon.Size = new System.Drawing.Size(110, 20);
            this.dtpSon.TabIndex = 9;
            this.dtpSon.ValueChanged += new System.EventHandler(this.Filtre_Changed);
            //
            // btnYeni
            //
            this.btnYeni.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnYeni.Location = new System.Drawing.Point(760, 11);
            this.btnYeni.Name = "btnYeni";
            this.btnYeni.Size = new System.Drawing.Size(100, 30);
            this.btnYeni.TabIndex = 4;
            this.btnYeni.Text = "Yeni poliçe";
            this.btnYeni.UseVisualStyleBackColor = true;
            this.btnYeni.Click += new System.EventHandler(this.btnYeni_Click);
            //
            // btnDuzenle
            //
            this.btnDuzenle.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnDuzenle.Location = new System.Drawing.Point(866, 11);
            this.btnDuzenle.Name = "btnDuzenle";
            this.btnDuzenle.Size = new System.Drawing.Size(100, 30);
            this.btnDuzenle.TabIndex = 5;
            this.btnDuzenle.Text = "Düzenle";
            this.btnDuzenle.UseVisualStyleBackColor = true;
            this.btnDuzenle.Click += new System.EventHandler(this.btnDuzenle_Click);
            //
            // btnSil
            //
            this.btnSil.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSil.Location = new System.Drawing.Point(972, 11);
            this.btnSil.Name = "btnSil";
            this.btnSil.Size = new System.Drawing.Size(100, 30);
            this.btnSil.TabIndex = 6;
            this.btnSil.Text = "Sil";
            this.btnSil.UseVisualStyleBackColor = true;
            this.btnSil.Click += new System.EventHandler(this.btnSil_Click);
            //
            // dgvPoliceler
            //
            this.dgvPoliceler.AllowUserToAddRows = false;
            this.dgvPoliceler.AllowUserToDeleteRows = false;
            this.dgvPoliceler.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.None;
            this.dgvPoliceler.BackgroundColor = System.Drawing.Color.White;
            this.dgvPoliceler.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPoliceler.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPoliceler.Location = new System.Drawing.Point(0, 84);
            this.dgvPoliceler.MultiSelect = false;
            this.dgvPoliceler.Name = "dgvPoliceler";
            this.dgvPoliceler.ReadOnly = true;
            this.dgvPoliceler.RowHeadersVisible = false;
            this.dgvPoliceler.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPoliceler.Size = new System.Drawing.Size(1084, 421);
            this.dgvPoliceler.TabIndex = 1;
            this.dgvPoliceler.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvPoliceler_CellDoubleClick);
            this.dgvPoliceler.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvPoliceler_CellFormatting);
            //
            // pnlAlt
            //
            this.pnlAlt.Controls.Add(this.lblKayitSayisi);
            this.pnlAlt.Controls.Add(this.btnKapat);
            this.pnlAlt.Controls.Add(this.btnIptal);
            this.pnlAlt.Controls.Add(this.btnPoliceYenile);
            this.pnlAlt.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlAlt.Location = new System.Drawing.Point(0, 471);
            this.pnlAlt.Name = "pnlAlt";
            this.pnlAlt.Size = new System.Drawing.Size(1084, 44);
            this.pnlAlt.TabIndex = 2;
            //
            // lblKayitSayisi
            //
            this.lblKayitSayisi.AutoSize = true;
            this.lblKayitSayisi.Location = new System.Drawing.Point(12, 16);
            this.lblKayitSayisi.Name = "lblKayitSayisi";
            this.lblKayitSayisi.Size = new System.Drawing.Size(0, 13);
            this.lblKayitSayisi.TabIndex = 0;
            //
            // btnIptal
            //
            this.btnIptal.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnIptal.Location = new System.Drawing.Point(836, 8);
            this.btnIptal.Name = "btnIptal";
            this.btnIptal.Size = new System.Drawing.Size(128, 28);
            this.btnIptal.TabIndex = 2;
            this.btnIptal.Text = "Poliçeyi iptal et";
            this.btnIptal.UseVisualStyleBackColor = true;
            this.btnIptal.Click += new System.EventHandler(this.btnIptal_Click);
            //
            // btnPoliceYenile
            //
            this.btnPoliceYenile.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPoliceYenile.Location = new System.Drawing.Point(700, 8);
            this.btnPoliceYenile.Name = "btnPoliceYenile";
            this.btnPoliceYenile.Size = new System.Drawing.Size(128, 28);
            this.btnPoliceYenile.TabIndex = 3;
            this.btnPoliceYenile.Text = "Poliçeyi yenile";
            this.btnPoliceYenile.UseVisualStyleBackColor = true;
            this.btnPoliceYenile.Click += new System.EventHandler(this.btnPoliceYenile_Click);
            //
            // btnKapat
            //
            this.btnKapat.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnKapat.Location = new System.Drawing.Point(972, 8);
            this.btnKapat.Name = "btnKapat";
            this.btnKapat.Size = new System.Drawing.Size(100, 28);
            this.btnKapat.TabIndex = 1;
            this.btnKapat.Text = "Kapat";
            this.btnKapat.UseVisualStyleBackColor = true;
            this.btnKapat.Click += new System.EventHandler(this.btnKapat_Click);
            //
            // PoliceListeForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1084, 511);
            this.Controls.Add(this.dgvPoliceler);
            this.Controls.Add(this.pnlAlt);
            this.Controls.Add(this.pnlUst);
            this.Name = "PoliceListeForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Poliçe Listesi";
            this.Load += new System.EventHandler(this.PoliceListeForm_Load);
            this.pnlUst.ResumeLayout(false);
            this.pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPoliceler)).EndInit();
            this.pnlAlt.ResumeLayout(false);
            this.pnlAlt.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlUst;
        private System.Windows.Forms.Label lblTur;
        private System.Windows.Forms.ComboBox cmbTur;
        private System.Windows.Forms.Label lblAra;
        private System.Windows.Forms.TextBox txtAra;
        private System.Windows.Forms.CheckBox chkTarih;
        private System.Windows.Forms.DateTimePicker dtpBas;
        private System.Windows.Forms.Label lblTire;
        private System.Windows.Forms.DateTimePicker dtpSon;
        private System.Windows.Forms.Button btnYeni;
        private System.Windows.Forms.Button btnDuzenle;
        private System.Windows.Forms.Button btnSil;
        private System.Windows.Forms.DataGridView dgvPoliceler;
        private System.Windows.Forms.Panel pnlAlt;
        private System.Windows.Forms.Label lblKayitSayisi;
        private System.Windows.Forms.Button btnKapat;
        private System.Windows.Forms.Button btnIptal;
        private System.Windows.Forms.Button btnPoliceYenile;
    }
}
