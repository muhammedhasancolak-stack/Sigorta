namespace SigortaPoliceYonetimi.Forms
{
    partial class PrimListesiForm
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
            this.lblAra = new System.Windows.Forms.Label();
            this.txtAra = new System.Windows.Forms.TextBox();
            this.chkYalnizAktif = new System.Windows.Forms.CheckBox();
            this.lblHasarTutari = new System.Windows.Forms.Label();
            this.txtHasarTutari = new System.Windows.Forms.TextBox();
            this.dgvPrimler = new System.Windows.Forms.DataGridView();
            this.pnlAlt = new System.Windows.Forms.Panel();
            this.lblOzet = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPrimler)).BeginInit();
            this.pnlAlt.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlUst
            //
            this.pnlUst.Controls.Add(this.lblAra);
            this.pnlUst.Controls.Add(this.txtAra);
            this.pnlUst.Controls.Add(this.chkYalnizAktif);
            this.pnlUst.Controls.Add(this.lblHasarTutari);
            this.pnlUst.Controls.Add(this.txtHasarTutari);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Location = new System.Drawing.Point(0, 0);
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(1184, 46);
            this.pnlUst.TabIndex = 0;
            //
            // lblAra
            //
            this.lblAra.AutoSize = true;
            this.lblAra.Location = new System.Drawing.Point(12, 16);
            this.lblAra.Name = "lblAra";
            this.lblAra.TabIndex = 0;
            this.lblAra.Text = "Ara (poliçe no, müşteri, plaka):";
            //
            // txtAra
            //
            this.txtAra.Location = new System.Drawing.Point(180, 13);
            this.txtAra.Name = "txtAra";
            this.txtAra.Size = new System.Drawing.Size(200, 20);
            this.txtAra.TabIndex = 1;
            //
            // chkYalnizAktif
            //
            this.chkYalnizAktif.AutoSize = true;
            this.chkYalnizAktif.Checked = true;
            this.chkYalnizAktif.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkYalnizAktif.Location = new System.Drawing.Point(400, 15);
            this.chkYalnizAktif.Name = "chkYalnizAktif";
            this.chkYalnizAktif.TabIndex = 2;
            this.chkYalnizAktif.Text = "Yalnız aktif poliçeler";
            this.chkYalnizAktif.UseVisualStyleBackColor = true;
            this.chkYalnizAktif.CheckedChanged += new System.EventHandler(this.chkYalnizAktif_CheckedChanged);
            //
            // lblHasarTutari
            //
            this.lblHasarTutari.AutoSize = true;
            this.lblHasarTutari.Location = new System.Drawing.Point(12, 16);
            this.lblHasarTutari.Name = "lblHasarTutari";
            this.lblHasarTutari.Size = new System.Drawing.Size(197, 13);
            this.lblHasarTutari.TabIndex = 3;
            this.lblHasarTutari.Text = "Örnek hasar tutarı (TL):";
            //
            // txtHasarTutari
            //
            this.txtHasarTutari.Location = new System.Drawing.Point(215, 13);
            this.txtHasarTutari.MaxLength = 15;
            this.txtHasarTutari.Name = "txtHasarTutari";
            this.txtHasarTutari.Size = new System.Drawing.Size(140, 20);
            this.txtHasarTutari.TabIndex = 4;
            this.txtHasarTutari.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.txtHasarTutari.TextChanged += new System.EventHandler(this.txtHasarTutari_TextChanged);
            this.txtHasarTutari.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.txtHasarTutari_KeyPress);
            this.txtHasarTutari.Leave += new System.EventHandler(this.txtHasarTutari_Leave);
            //
            // dgvPrimler
            //
            this.dgvPrimler.AllowUserToAddRows = false;
            this.dgvPrimler.AllowUserToDeleteRows = false;
            this.dgvPrimler.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.None;
            this.dgvPrimler.BackgroundColor = System.Drawing.Color.White;
            this.dgvPrimler.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPrimler.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPrimler.Location = new System.Drawing.Point(0, 46);
            this.dgvPrimler.MultiSelect = false;
            this.dgvPrimler.Name = "dgvPrimler";
            this.dgvPrimler.ReadOnly = true;
            this.dgvPrimler.RowHeadersVisible = false;
            this.dgvPrimler.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPrimler.Size = new System.Drawing.Size(1184, 425);
            this.dgvPrimler.TabIndex = 1;
            this.dgvPrimler.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvPrimler_CellFormatting);
            this.dgvPrimler.CellToolTipTextNeeded += new System.Windows.Forms.DataGridViewCellToolTipTextNeededEventHandler(this.dgvPrimler_CellToolTipTextNeeded);
            //
            // pnlAlt
            //
            this.pnlAlt.Controls.Add(this.lblOzet);
            this.pnlAlt.Controls.Add(this.btnKapat);
            this.pnlAlt.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlAlt.Location = new System.Drawing.Point(0, 471);
            this.pnlAlt.Name = "pnlAlt";
            this.pnlAlt.Size = new System.Drawing.Size(1184, 44);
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
            this.btnKapat.Location = new System.Drawing.Point(1072, 8);
            this.btnKapat.Name = "btnKapat";
            this.btnKapat.Size = new System.Drawing.Size(100, 28);
            this.btnKapat.TabIndex = 1;
            this.btnKapat.Text = "Kapat";
            this.btnKapat.UseVisualStyleBackColor = true;
            this.btnKapat.Click += new System.EventHandler(this.btnKapat_Click);
            //
            // PrimListesiForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1184, 511);
            this.Controls.Add(this.dgvPrimler);
            this.Controls.Add(this.pnlAlt);
            this.Controls.Add(this.pnlUst);
            this.Name = "PrimListesiForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Prim listesi";
            this.Load += new System.EventHandler(this.PrimListesiForm_Load);
            this.pnlUst.ResumeLayout(false);
            this.pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPrimler)).EndInit();
            this.pnlAlt.ResumeLayout(false);
            this.pnlAlt.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlUst;
        private System.Windows.Forms.Label lblAra;
        private System.Windows.Forms.TextBox txtAra;
        private System.Windows.Forms.CheckBox chkYalnizAktif;
        private System.Windows.Forms.Label lblHasarTutari;
        private System.Windows.Forms.TextBox txtHasarTutari;
        private System.Windows.Forms.DataGridView dgvPrimler;
        private System.Windows.Forms.Panel pnlAlt;
        private System.Windows.Forms.Label lblOzet;
        private System.Windows.Forms.Button btnKapat;
    }
}
