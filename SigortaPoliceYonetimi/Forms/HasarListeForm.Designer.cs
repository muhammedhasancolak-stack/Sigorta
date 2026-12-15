namespace SigortaPoliceYonetimi.Forms
{
    partial class HasarListeForm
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
            this.lblDurum = new System.Windows.Forms.Label();
            this.cmbDurum = new System.Windows.Forms.ComboBox();
            this.lblAra = new System.Windows.Forms.Label();
            this.txtAra = new System.Windows.Forms.TextBox();
            this.btnYeni = new System.Windows.Forms.Button();
            this.btnIncele = new System.Windows.Forms.Button();
            this.btnTelefon = new System.Windows.Forms.Button();
            this.dgvHasarlar = new System.Windows.Forms.DataGridView();
            this.pnlAlt = new System.Windows.Forms.Panel();
            this.lblOzet = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHasarlar)).BeginInit();
            this.pnlAlt.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlUst
            //
            this.pnlUst.Controls.Add(this.lblDurum);
            this.pnlUst.Controls.Add(this.cmbDurum);
            this.pnlUst.Controls.Add(this.lblAra);
            this.pnlUst.Controls.Add(this.txtAra);
            this.pnlUst.Controls.Add(this.btnYeni);
            this.pnlUst.Controls.Add(this.btnIncele);
            this.pnlUst.Controls.Add(this.btnTelefon);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Location = new System.Drawing.Point(0, 0);
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(1084, 52);
            this.pnlUst.TabIndex = 0;
            //
            // lblDurum
            //
            this.lblDurum.AutoSize = true;
            this.lblDurum.Location = new System.Drawing.Point(12, 19);
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new System.Drawing.Size(41, 13);
            this.lblDurum.TabIndex = 0;
            this.lblDurum.Text = "Durum:";
            //
            // cmbDurum
            //
            this.cmbDurum.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbDurum.FormattingEnabled = true;
            this.cmbDurum.Location = new System.Drawing.Point(62, 15);
            this.cmbDurum.Name = "cmbDurum";
            this.cmbDurum.Size = new System.Drawing.Size(120, 21);
            this.cmbDurum.TabIndex = 1;
            this.cmbDurum.SelectedIndexChanged += new System.EventHandler(this.Filtre_Changed);
            //
            // lblAra
            //
            this.lblAra.AutoSize = true;
            this.lblAra.Location = new System.Drawing.Point(200, 19);
            this.lblAra.Name = "lblAra";
            this.lblAra.Size = new System.Drawing.Size(180, 13);
            this.lblAra.TabIndex = 2;
            this.lblAra.Text = "Ara (poliçe no, müşteri, açıklama):";
            //
            // txtAra
            //
            this.txtAra.Location = new System.Drawing.Point(390, 15);
            this.txtAra.Name = "txtAra";
            this.txtAra.Size = new System.Drawing.Size(240, 20);
            this.txtAra.TabIndex = 3;
            this.txtAra.TextChanged += new System.EventHandler(this.Filtre_Changed);
            //
            // btnYeni
            //
            this.btnYeni.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnYeni.Location = new System.Drawing.Point(812, 11);
            this.btnYeni.Name = "btnYeni";
            this.btnYeni.Size = new System.Drawing.Size(126, 30);
            this.btnYeni.TabIndex = 4;
            this.btnYeni.Text = "Hasar Bildir";
            this.btnYeni.UseVisualStyleBackColor = true;
            this.btnYeni.Click += new System.EventHandler(this.btnYeni_Click);
            //
            // btnIncele
            //
            this.btnIncele.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnIncele.Location = new System.Drawing.Point(946, 11);
            this.btnIncele.Name = "btnIncele";
            this.btnIncele.Size = new System.Drawing.Size(126, 30);
            this.btnIncele.TabIndex = 5;
            this.btnIncele.Text = "İncele / Karar Ver";
            this.btnIncele.UseVisualStyleBackColor = true;
            this.btnIncele.Click += new System.EventHandler(this.btnIncele_Click);
            //
            // btnTelefon
            //
            this.btnTelefon.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnTelefon.Location = new System.Drawing.Point(660, 11);
            this.btnTelefon.Name = "btnTelefon";
            this.btnTelefon.Size = new System.Drawing.Size(144, 30);
            this.btnTelefon.TabIndex = 6;
            this.btnTelefon.Text = "Telefonla Bildir (QR)";
            this.btnTelefon.UseVisualStyleBackColor = true;
            this.btnTelefon.Click += new System.EventHandler(this.btnTelefon_Click);
            //
            // dgvHasarlar
            //
            this.dgvHasarlar.AllowUserToAddRows = false;
            this.dgvHasarlar.AllowUserToDeleteRows = false;
            this.dgvHasarlar.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.DisplayedCells;
            this.dgvHasarlar.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvHasarlar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHasarlar.Location = new System.Drawing.Point(0, 52);
            this.dgvHasarlar.MultiSelect = false;
            this.dgvHasarlar.Name = "dgvHasarlar";
            this.dgvHasarlar.ReadOnly = true;
            this.dgvHasarlar.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHasarlar.Size = new System.Drawing.Size(1084, 419);
            this.dgvHasarlar.TabIndex = 1;
            this.dgvHasarlar.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvHasarlar_CellDoubleClick);
            this.dgvHasarlar.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvHasarlar_CellFormatting);
            //
            // pnlAlt
            //
            this.pnlAlt.Controls.Add(this.lblOzet);
            this.pnlAlt.Controls.Add(this.btnKapat);
            this.pnlAlt.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlAlt.Location = new System.Drawing.Point(0, 471);
            this.pnlAlt.Name = "pnlAlt";
            this.pnlAlt.Size = new System.Drawing.Size(1084, 44);
            this.pnlAlt.TabIndex = 2;
            //
            // lblOzet
            //
            this.lblOzet.AutoSize = true;
            this.lblOzet.Location = new System.Drawing.Point(12, 16);
            this.lblOzet.Name = "lblOzet";
            this.lblOzet.Size = new System.Drawing.Size(0, 13);
            this.lblOzet.TabIndex = 0;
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
            // HasarListeForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1084, 515);
            this.Controls.Add(this.dgvHasarlar);
            this.Controls.Add(this.pnlAlt);
            this.Controls.Add(this.pnlUst);
            this.MinimumSize = new System.Drawing.Size(900, 400);
            this.Name = "HasarListeForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Hasar Kayıtları";
            this.Load += new System.EventHandler(this.HasarListeForm_Load);
            this.pnlUst.ResumeLayout(false);
            this.pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHasarlar)).EndInit();
            this.pnlAlt.ResumeLayout(false);
            this.pnlAlt.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlUst;
        private System.Windows.Forms.Label lblDurum;
        private System.Windows.Forms.ComboBox cmbDurum;
        private System.Windows.Forms.Label lblAra;
        private System.Windows.Forms.TextBox txtAra;
        private System.Windows.Forms.Button btnYeni;
        private System.Windows.Forms.Button btnIncele;
        private System.Windows.Forms.Button btnTelefon;
        private System.Windows.Forms.DataGridView dgvHasarlar;
        private System.Windows.Forms.Panel pnlAlt;
        private System.Windows.Forms.Label lblOzet;
        private System.Windows.Forms.Button btnKapat;
    }
}
