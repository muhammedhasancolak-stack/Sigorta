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
            this.lblAciklama = new System.Windows.Forms.Label();
            this.lblHasarTutari = new System.Windows.Forms.Label();
            this.nudHasarTutari = new System.Windows.Forms.NumericUpDown();
            this.dgvPrimler = new System.Windows.Forms.DataGridView();
            this.pnlAlt = new System.Windows.Forms.Panel();
            this.lblOzet = new System.Windows.Forms.Label();
            this.btnKapat = new System.Windows.Forms.Button();
            this.pnlUst.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudHasarTutari)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPrimler)).BeginInit();
            this.pnlAlt.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlUst
            //
            this.pnlUst.Controls.Add(this.lblAciklama);
            this.pnlUst.Controls.Add(this.lblHasarTutari);
            this.pnlUst.Controls.Add(this.nudHasarTutari);
            this.pnlUst.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlUst.Location = new System.Drawing.Point(0, 0);
            this.pnlUst.Name = "pnlUst";
            this.pnlUst.Size = new System.Drawing.Size(1184, 60);
            this.pnlUst.TabIndex = 0;
            //
            // lblAciklama
            //
            this.lblAciklama.AutoSize = true;
            this.lblAciklama.Location = new System.Drawing.Point(12, 10);
            this.lblAciklama.Name = "lblAciklama";
            this.lblAciklama.Size = new System.Drawing.Size(600, 13);
            this.lblAciklama.TabIndex = 0;
            this.lblAciklama.Text = "Tüm poliçeler tek bir List<Police> içinde. Döngüde aynı metotlar çağrılır; prim ve hasar kuralını nesnenin kendi sınıfı belirler.";
            //
            // lblHasarTutari
            //
            this.lblHasarTutari.AutoSize = true;
            this.lblHasarTutari.Location = new System.Drawing.Point(12, 35);
            this.lblHasarTutari.Name = "lblHasarTutari";
            this.lblHasarTutari.Size = new System.Drawing.Size(197, 13);
            this.lblHasarTutari.TabIndex = 1;
            this.lblHasarTutari.Text = "Örnek hasar tutarı (HasarKarsilanirMi):";
            //
            // nudHasarTutari
            //
            this.nudHasarTutari.Increment = new decimal(new int[] { 10000, 0, 0, 0 });
            this.nudHasarTutari.Location = new System.Drawing.Point(215, 32);
            this.nudHasarTutari.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            this.nudHasarTutari.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudHasarTutari.Name = "nudHasarTutari";
            this.nudHasarTutari.Size = new System.Drawing.Size(120, 20);
            this.nudHasarTutari.TabIndex = 2;
            this.nudHasarTutari.ThousandsSeparator = true;
            this.nudHasarTutari.Value = new decimal(new int[] { 40000, 0, 0, 0 });
            this.nudHasarTutari.ValueChanged += new System.EventHandler(this.nudHasarTutari_ValueChanged);
            //
            // dgvPrimler
            //
            this.dgvPrimler.AllowUserToAddRows = false;
            this.dgvPrimler.AllowUserToDeleteRows = false;
            this.dgvPrimler.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.AllCells;
            this.dgvPrimler.BackgroundColor = System.Drawing.Color.White;
            this.dgvPrimler.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPrimler.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPrimler.Location = new System.Drawing.Point(0, 60);
            this.dgvPrimler.Name = "dgvPrimler";
            this.dgvPrimler.ReadOnly = true;
            this.dgvPrimler.RowHeadersVisible = false;
            this.dgvPrimler.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPrimler.Size = new System.Drawing.Size(1184, 411);
            this.dgvPrimler.TabIndex = 1;
            this.dgvPrimler.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvPrimler_CellFormatting);
            //
            // pnlAlt
            //
            this.pnlAlt.Controls.Add(this.lblOzet);
            this.pnlAlt.Controls.Add(this.btnKapat);
            this.pnlAlt.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlAlt.Location = new System.Drawing.Point(0, 471);
            this.pnlAlt.Name = "pnlAlt";
            this.pnlAlt.Size = new System.Drawing.Size(1184, 40);
            this.pnlAlt.TabIndex = 2;
            //
            // lblOzet
            //
            this.lblOzet.AutoSize = true;
            this.lblOzet.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold);
            this.lblOzet.Location = new System.Drawing.Point(12, 14);
            this.lblOzet.Name = "lblOzet";
            this.lblOzet.Size = new System.Drawing.Size(0, 13);
            this.lblOzet.TabIndex = 0;
            //
            // btnKapat
            //
            this.btnKapat.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnKapat.Location = new System.Drawing.Point(1072, 7);
            this.btnKapat.Name = "btnKapat";
            this.btnKapat.Size = new System.Drawing.Size(100, 27);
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
            this.Text = "Çok Şekilli Prim Listesi";
            this.Load += new System.EventHandler(this.PrimListesiForm_Load);
            this.pnlUst.ResumeLayout(false);
            this.pnlUst.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudHasarTutari)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPrimler)).EndInit();
            this.pnlAlt.ResumeLayout(false);
            this.pnlAlt.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlUst;
        private System.Windows.Forms.Label lblAciklama;
        private System.Windows.Forms.Label lblHasarTutari;
        private System.Windows.Forms.NumericUpDown nudHasarTutari;
        private System.Windows.Forms.DataGridView dgvPrimler;
        private System.Windows.Forms.Panel pnlAlt;
        private System.Windows.Forms.Label lblOzet;
        private System.Windows.Forms.Button btnKapat;
    }
}
