namespace SigortaPoliceYonetimi.Forms
{
    partial class TarifeForm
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
            this.lblBilgi = new System.Windows.Forms.Label();
            this.btnGuncelle = new System.Windows.Forms.Button();
            this.dgvTarifeler = new System.Windows.Forms.DataGridView();
            this.pnlAlt = new System.Windows.Forms.Panel();
            this.lblKayit = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTarifeler)).BeginInit();
            this.pnlAlt.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlUst
            //
            this.pnlUst.Controls.Add(this.lblTur);
            this.pnlUst.Controls.Add(this.cmbTur);
            this.pnlUst.Controls.Add(this.lblBilgi);
            this.pnlUst.Controls.Add(this.btnGuncelle);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(1084, 52);
            this.pnlUst.TabIndex = 0;
            //
            // lblTur
            //
            this.lblTur.AutoSize = true;
            this.lblTur.Location = new System.Drawing.Point(12, 19);
            this.lblTur.Name = "lblTur";
            this.lblTur.TabIndex = 0;
            this.lblTur.Text = "Tür:";
            //
            // cmbTur
            //
            this.cmbTur.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTur.Location = new System.Drawing.Point(48, 15);
            this.cmbTur.Name = "cmbTur";
            this.cmbTur.Size = new System.Drawing.Size(120, 21);
            this.cmbTur.TabIndex = 1;
            this.cmbTur.SelectedIndexChanged += new System.EventHandler(this.cmbTur_SelectedIndexChanged);
            //
            // lblBilgi
            //
            this.lblBilgi.AutoSize = true;
            this.lblBilgi.Location = new System.Drawing.Point(190, 19);
            this.lblBilgi.Name = "lblBilgi";
            this.lblBilgi.TabIndex = 2;
            this.lblBilgi.Text = "Piyasa değerleri her ay değişir; güncellemek için satıra çift tıklayın. Kayıtlı poliçelerin primi değişmez.";
            //
            // btnGuncelle
            //
            this.btnGuncelle.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnGuncelle.Location = new System.Drawing.Point(932, 11);
            this.btnGuncelle.Name = "btnGuncelle";
            this.btnGuncelle.Size = new System.Drawing.Size(140, 30);
            this.btnGuncelle.TabIndex = 3;
            this.btnGuncelle.Text = "Değeri güncelle";
            this.btnGuncelle.UseVisualStyleBackColor = true;
            this.btnGuncelle.Click += new System.EventHandler(this.btnGuncelle_Click);
            //
            // dgvTarifeler
            //
            this.dgvTarifeler.AllowUserToAddRows = false;
            this.dgvTarifeler.AllowUserToDeleteRows = false;
            this.dgvTarifeler.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.None;
            this.dgvTarifeler.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvTarifeler.MultiSelect = false;
            this.dgvTarifeler.Name = "dgvTarifeler";
            this.dgvTarifeler.ReadOnly = true;
            this.dgvTarifeler.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvTarifeler.TabIndex = 1;
            this.dgvTarifeler.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvTarifeler_CellDoubleClick);
            this.dgvTarifeler.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvTarifeler_CellFormatting);
            //
            // pnlAlt
            //
            this.pnlAlt.Controls.Add(this.lblKayit);
            this.pnlAlt.Controls.Add(this.btnKapat);
            this.pnlAlt.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlAlt.Name = "pnlAlt";
            this.pnlAlt.Size = new System.Drawing.Size(1084, 44);
            this.pnlAlt.TabIndex = 2;
            //
            // lblKayit
            //
            this.lblKayit.AutoSize = true;
            this.lblKayit.Location = new System.Drawing.Point(12, 16);
            this.lblKayit.Name = "lblKayit";
            this.lblKayit.TabIndex = 0;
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
            // TarifeForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1084, 600);
            this.Controls.Add(this.dgvTarifeler);
            this.Controls.Add(this.pnlAlt);
            this.Controls.Add(this.pnlUst);
            this.MinimumSize = new System.Drawing.Size(900, 400);
            this.Name = "TarifeForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Prim tarifeleri";
            this.Load += new System.EventHandler(this.TarifeForm_Load);
            this.pnlUst.ResumeLayout(false);
            this.pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTarifeler)).EndInit();
            this.pnlAlt.ResumeLayout(false);
            this.pnlAlt.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlUst;
        private System.Windows.Forms.Label lblTur;
        private System.Windows.Forms.ComboBox cmbTur;
        private System.Windows.Forms.Label lblBilgi;
        private System.Windows.Forms.Button btnGuncelle;
        private System.Windows.Forms.DataGridView dgvTarifeler;
        private System.Windows.Forms.Panel pnlAlt;
        private System.Windows.Forms.Label lblKayit;
        private System.Windows.Forms.Button btnKapat;
    }
}
