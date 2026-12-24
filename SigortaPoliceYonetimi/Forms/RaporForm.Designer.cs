namespace SigortaPoliceYonetimi.Forms
{
    partial class RaporForm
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
            this.tabRaporlar = new System.Windows.Forms.TabControl();
            this.tabMusteri = new System.Windows.Forms.TabPage();
            this.dgvMusteriler = new System.Windows.Forms.DataGridView();
            this.lblMusteriDetay = new System.Windows.Forms.Label();
            this.dgvMusteriPoliceleri = new System.Windows.Forms.DataGridView();
            this.pnlMusteriUst = new System.Windows.Forms.Panel();
            this.lblMusteriAra = new System.Windows.Forms.Label();
            this.txtMusteriAra = new System.Windows.Forms.TextBox();
            this.lblMusteriOzet = new System.Windows.Forms.Label();
            this.tabBitis = new System.Windows.Forms.TabPage();
            this.dgvBitis = new System.Windows.Forms.DataGridView();
            this.pnlBitisUst = new System.Windows.Forms.Panel();
            this.lblGun1 = new System.Windows.Forms.Label();
            this.nudGun = new System.Windows.Forms.NumericUpDown();
            this.lblGun2 = new System.Windows.Forms.Label();
            this.chkDolmus = new System.Windows.Forms.CheckBox();
            this.lblBitisOzet = new System.Windows.Forms.Label();
            this.tabHasar = new System.Windows.Forms.TabPage();
            this.dgvHasarOrani = new System.Windows.Forms.DataGridView();
            this.dgvToplam = new System.Windows.Forms.DataGridView();
            this.lblHasarOzet = new System.Windows.Forms.Label();
            this.pnlHasarUst = new System.Windows.Forms.Panel();
            this.lblHasarAciklama = new System.Windows.Forms.Label();
            this.pnlAlt = new System.Windows.Forms.Panel();
            this.btnYenile = new System.Windows.Forms.Button();
            this.btnKapat = new System.Windows.Forms.Button();
            this.tabRaporlar.SuspendLayout();
            this.tabMusteri.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMusteriler)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMusteriPoliceleri)).BeginInit();
            this.pnlMusteriUst.SuspendLayout();
            this.tabBitis.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBitis)).BeginInit();
            this.pnlBitisUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudGun)).BeginInit();
            this.tabHasar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHasarOrani)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvToplam)).BeginInit();
            this.pnlHasarUst.SuspendLayout();
            this.pnlAlt.SuspendLayout();
            this.SuspendLayout();
            //
            // tabRaporlar
            //
            this.tabRaporlar.Controls.Add(this.tabMusteri);
            this.tabRaporlar.Controls.Add(this.tabBitis);
            this.tabRaporlar.Controls.Add(this.tabHasar);
            this.tabRaporlar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabRaporlar.Location = new System.Drawing.Point(0, 0);
            this.tabRaporlar.Name = "tabRaporlar";
            this.tabRaporlar.Padding = new System.Drawing.Point(12, 5);
            this.tabRaporlar.SelectedIndex = 0;
            this.tabRaporlar.Size = new System.Drawing.Size(1084, 567);
            this.tabRaporlar.TabIndex = 0;
            //
            // tabMusteri
            //
            this.tabMusteri.Controls.Add(this.dgvMusteriler);
            this.tabMusteri.Controls.Add(this.lblMusteriDetay);
            this.tabMusteri.Controls.Add(this.dgvMusteriPoliceleri);
            this.tabMusteri.Controls.Add(this.pnlMusteriUst);
            this.tabMusteri.Location = new System.Drawing.Point(4, 26);
            this.tabMusteri.Name = "tabMusteri";
            this.tabMusteri.Size = new System.Drawing.Size(1076, 537);
            this.tabMusteri.TabIndex = 0;
            this.tabMusteri.Text = "Müşteri bazlı prim";
            this.tabMusteri.UseVisualStyleBackColor = true;
            //
            // dgvMusteriler
            //
            this.dgvMusteriler.AllowUserToAddRows = false;
            this.dgvMusteriler.AllowUserToDeleteRows = false;
            this.dgvMusteriler.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvMusteriler.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMusteriler.MultiSelect = false;
            this.dgvMusteriler.Name = "dgvMusteriler";
            this.dgvMusteriler.ReadOnly = true;
            this.dgvMusteriler.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvMusteriler.TabIndex = 1;
            this.dgvMusteriler.SelectionChanged += new System.EventHandler(this.dgvMusteriler_SelectionChanged);
            //
            // lblMusteriDetay
            //
            this.lblMusteriDetay.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblMusteriDetay.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F);
            this.lblMusteriDetay.Name = "lblMusteriDetay";
            this.lblMusteriDetay.Size = new System.Drawing.Size(1076, 30);
            this.lblMusteriDetay.TabIndex = 2;
            this.lblMusteriDetay.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // dgvMusteriPoliceleri
            //
            this.dgvMusteriPoliceleri.AllowUserToAddRows = false;
            this.dgvMusteriPoliceleri.AllowUserToDeleteRows = false;
            this.dgvMusteriPoliceleri.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvMusteriPoliceleri.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.dgvMusteriPoliceleri.Name = "dgvMusteriPoliceleri";
            this.dgvMusteriPoliceleri.ReadOnly = true;
            this.dgvMusteriPoliceleri.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvMusteriPoliceleri.Size = new System.Drawing.Size(1076, 180);
            this.dgvMusteriPoliceleri.TabIndex = 3;
            //
            // pnlMusteriUst
            //
            this.pnlMusteriUst.Controls.Add(this.lblMusteriAra);
            this.pnlMusteriUst.Controls.Add(this.txtMusteriAra);
            this.pnlMusteriUst.Controls.Add(this.lblMusteriOzet);
            this.pnlMusteriUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlMusteriUst.Name = "pnlMusteriUst";
            this.pnlMusteriUst.Size = new System.Drawing.Size(1076, 46);
            this.pnlMusteriUst.TabIndex = 0;
            //
            // lblMusteriAra
            //
            this.lblMusteriAra.AutoSize = true;
            this.lblMusteriAra.Location = new System.Drawing.Point(10, 16);
            this.lblMusteriAra.Name = "lblMusteriAra";
            this.lblMusteriAra.TabIndex = 0;
            this.lblMusteriAra.Text = "Müşteri ara (ad / TC):";
            //
            // txtMusteriAra
            //
            this.txtMusteriAra.Location = new System.Drawing.Point(140, 12);
            this.txtMusteriAra.Name = "txtMusteriAra";
            this.txtMusteriAra.Size = new System.Drawing.Size(220, 20);
            this.txtMusteriAra.TabIndex = 1;
            //
            // lblMusteriOzet
            //
            this.lblMusteriOzet.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblMusteriOzet.Location = new System.Drawing.Point(380, 15);
            this.lblMusteriOzet.Name = "lblMusteriOzet";
            this.lblMusteriOzet.Size = new System.Drawing.Size(686, 18);
            this.lblMusteriOzet.TabIndex = 2;
            this.lblMusteriOzet.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // tabBitis
            //
            this.tabBitis.Controls.Add(this.dgvBitis);
            this.tabBitis.Controls.Add(this.pnlBitisUst);
            this.tabBitis.Location = new System.Drawing.Point(4, 26);
            this.tabBitis.Name = "tabBitis";
            this.tabBitis.Size = new System.Drawing.Size(1076, 537);
            this.tabBitis.TabIndex = 1;
            this.tabBitis.Text = "Bitişi yaklaşan poliçeler";
            this.tabBitis.UseVisualStyleBackColor = true;
            //
            // dgvBitis
            //
            this.dgvBitis.AllowUserToAddRows = false;
            this.dgvBitis.AllowUserToDeleteRows = false;
            this.dgvBitis.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvBitis.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvBitis.MultiSelect = false;
            this.dgvBitis.Name = "dgvBitis";
            this.dgvBitis.ReadOnly = true;
            this.dgvBitis.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvBitis.TabIndex = 1;
            this.dgvBitis.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvBitis_CellFormatting);
            //
            // pnlBitisUst
            //
            this.pnlBitisUst.Controls.Add(this.lblGun1);
            this.pnlBitisUst.Controls.Add(this.nudGun);
            this.pnlBitisUst.Controls.Add(this.lblGun2);
            this.pnlBitisUst.Controls.Add(this.chkDolmus);
            this.pnlBitisUst.Controls.Add(this.lblBitisOzet);
            this.pnlBitisUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlBitisUst.Name = "pnlBitisUst";
            this.pnlBitisUst.Size = new System.Drawing.Size(1076, 46);
            this.pnlBitisUst.TabIndex = 0;
            //
            // lblGun1
            //
            this.lblGun1.AutoSize = true;
            this.lblGun1.Location = new System.Drawing.Point(10, 16);
            this.lblGun1.Name = "lblGun1";
            this.lblGun1.TabIndex = 0;
            this.lblGun1.Text = "Önümüzdeki";
            //
            // nudGun
            //
            this.nudGun.Location = new System.Drawing.Point(84, 12);
            this.nudGun.Maximum = new decimal(new int[] { 365, 0, 0, 0 });
            this.nudGun.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudGun.Name = "nudGun";
            this.nudGun.Size = new System.Drawing.Size(60, 20);
            this.nudGun.TabIndex = 1;
            this.nudGun.Value = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudGun.ValueChanged += new System.EventHandler(this.BitisFiltre_Changed);
            //
            // lblGun2
            //
            this.lblGun2.AutoSize = true;
            this.lblGun2.Location = new System.Drawing.Point(150, 16);
            this.lblGun2.Name = "lblGun2";
            this.lblGun2.TabIndex = 2;
            this.lblGun2.Text = "gün içinde bitecek aktif poliçeler";
            //
            // chkDolmus
            //
            this.chkDolmus.AutoSize = true;
            this.chkDolmus.Checked = true;
            this.chkDolmus.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkDolmus.Location = new System.Drawing.Point(350, 14);
            this.chkDolmus.Name = "chkDolmus";
            this.chkDolmus.TabIndex = 3;
            this.chkDolmus.Text = "Süresi dolup yenilenmeyenleri de göster";
            this.chkDolmus.UseVisualStyleBackColor = true;
            this.chkDolmus.CheckedChanged += new System.EventHandler(this.BitisFiltre_Changed);
            //
            // lblBitisOzet
            //
            this.lblBitisOzet.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblBitisOzet.Location = new System.Drawing.Point(866, 15);
            this.lblBitisOzet.Name = "lblBitisOzet";
            this.lblBitisOzet.Size = new System.Drawing.Size(200, 18);
            this.lblBitisOzet.TabIndex = 4;
            this.lblBitisOzet.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // tabHasar
            //
            this.tabHasar.Controls.Add(this.dgvToplam);
            this.tabHasar.Controls.Add(this.dgvHasarOrani);
            this.tabHasar.Controls.Add(this.lblHasarOzet);
            this.tabHasar.Controls.Add(this.pnlHasarUst);
            this.tabHasar.Location = new System.Drawing.Point(4, 26);
            this.tabHasar.Name = "tabHasar";
            this.tabHasar.Size = new System.Drawing.Size(1076, 537);
            this.tabHasar.TabIndex = 2;
            this.tabHasar.Text = "Hasar oranı";
            this.tabHasar.UseVisualStyleBackColor = true;
            //
            // dgvHasarOrani
            //
            this.dgvHasarOrani.AllowUserToAddRows = false;
            this.dgvHasarOrani.AllowUserToDeleteRows = false;
            this.dgvHasarOrani.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvHasarOrani.Dock = System.Windows.Forms.DockStyle.Top;
            this.dgvHasarOrani.MultiSelect = false;
            this.dgvHasarOrani.Name = "dgvHasarOrani";
            this.dgvHasarOrani.ReadOnly = true;
            this.dgvHasarOrani.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHasarOrani.TabIndex = 1;
            this.dgvHasarOrani.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvHasarOrani_CellFormatting);
            //
            // dgvToplam
            //
            this.dgvToplam.AllowUserToAddRows = false;
            this.dgvToplam.AllowUserToDeleteRows = false;
            this.dgvToplam.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvToplam.ColumnHeadersVisible = false;
            this.dgvToplam.Dock = System.Windows.Forms.DockStyle.Top;
            this.dgvToplam.MultiSelect = false;
            this.dgvToplam.Name = "dgvToplam";
            this.dgvToplam.ReadOnly = true;
            this.dgvToplam.ScrollBars = System.Windows.Forms.ScrollBars.None;
            this.dgvToplam.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvToplam.Size = new System.Drawing.Size(1076, 45);
            this.dgvToplam.TabIndex = 3;
            this.dgvToplam.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvHasarOrani_CellFormatting);
            //
            // lblHasarOzet
            //
            this.lblHasarOzet.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblHasarOzet.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblHasarOzet.Name = "lblHasarOzet";
            this.lblHasarOzet.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.lblHasarOzet.Size = new System.Drawing.Size(1076, 40);
            this.lblHasarOzet.TabIndex = 2;
            this.lblHasarOzet.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // pnlHasarUst
            //
            this.pnlHasarUst.Controls.Add(this.lblHasarAciklama);
            this.pnlHasarUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHasarUst.Name = "pnlHasarUst";
            this.pnlHasarUst.Size = new System.Drawing.Size(1076, 46);
            this.pnlHasarUst.TabIndex = 0;
            //
            // lblHasarAciklama
            //
            this.lblHasarAciklama.AutoSize = true;
            this.lblHasarAciklama.Location = new System.Drawing.Point(10, 16);
            this.lblHasarAciklama.Name = "lblHasarAciklama";
            this.lblHasarAciklama.TabIndex = 0;
            this.lblHasarAciklama.Text = "Hasar oranı = ödenen hasar ÷ toplam prim × 100. İptal edilen poliçelerin primi sayılmaz, ödenmiş hasarı sayılır.";
            //
            // pnlAlt
            //
            this.pnlAlt.Controls.Add(this.btnYenile);
            this.pnlAlt.Controls.Add(this.btnKapat);
            this.pnlAlt.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlAlt.Name = "pnlAlt";
            this.pnlAlt.Size = new System.Drawing.Size(1084, 44);
            this.pnlAlt.TabIndex = 1;
            //
            // btnYenile
            //
            this.btnYenile.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnYenile.Location = new System.Drawing.Point(864, 8);
            this.btnYenile.Name = "btnYenile";
            this.btnYenile.Size = new System.Drawing.Size(100, 28);
            this.btnYenile.TabIndex = 0;
            this.btnYenile.Text = "Yenile";
            this.btnYenile.UseVisualStyleBackColor = true;
            this.btnYenile.Click += new System.EventHandler(this.btnYenile_Click);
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
            // RaporForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1084, 611);
            this.Controls.Add(this.tabRaporlar);
            this.Controls.Add(this.pnlAlt);
            this.MinimumSize = new System.Drawing.Size(900, 500);
            this.Name = "RaporForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Raporlar";
            this.Load += new System.EventHandler(this.RaporForm_Load);
            this.tabRaporlar.ResumeLayout(false);
            this.tabMusteri.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvMusteriler)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMusteriPoliceleri)).EndInit();
            this.pnlMusteriUst.ResumeLayout(false);
            this.pnlMusteriUst.PerformLayout();
            this.tabBitis.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvBitis)).EndInit();
            this.pnlBitisUst.ResumeLayout(false);
            this.pnlBitisUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudGun)).EndInit();
            this.tabHasar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvHasarOrani)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvToplam)).EndInit();
            this.pnlHasarUst.ResumeLayout(false);
            this.pnlHasarUst.PerformLayout();
            this.pnlAlt.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl tabRaporlar;
        private System.Windows.Forms.TabPage tabMusteri;
        private System.Windows.Forms.DataGridView dgvMusteriler;
        private System.Windows.Forms.Label lblMusteriDetay;
        private System.Windows.Forms.DataGridView dgvMusteriPoliceleri;
        private System.Windows.Forms.Panel pnlMusteriUst;
        private System.Windows.Forms.Label lblMusteriAra;
        private System.Windows.Forms.TextBox txtMusteriAra;
        private System.Windows.Forms.Label lblMusteriOzet;
        private System.Windows.Forms.TabPage tabBitis;
        private System.Windows.Forms.DataGridView dgvBitis;
        private System.Windows.Forms.Panel pnlBitisUst;
        private System.Windows.Forms.Label lblGun1;
        private System.Windows.Forms.NumericUpDown nudGun;
        private System.Windows.Forms.Label lblGun2;
        private System.Windows.Forms.CheckBox chkDolmus;
        private System.Windows.Forms.Label lblBitisOzet;
        private System.Windows.Forms.TabPage tabHasar;
        private System.Windows.Forms.DataGridView dgvHasarOrani;
        private System.Windows.Forms.DataGridView dgvToplam;
        private System.Windows.Forms.Label lblHasarOzet;
        private System.Windows.Forms.Panel pnlHasarUst;
        private System.Windows.Forms.Label lblHasarAciklama;
        private System.Windows.Forms.Panel pnlAlt;
        private System.Windows.Forms.Button btnYenile;
        private System.Windows.Forms.Button btnKapat;
    }
}
