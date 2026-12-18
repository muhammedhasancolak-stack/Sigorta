namespace SigortaPoliceYonetimi.Forms
{
    partial class PoliceDetayForm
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
            this.grpGenel = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.lblTur = new System.Windows.Forms.Label();
            this.cmbTur = new System.Windows.Forms.ComboBox();
            this.lblPoliceNo = new System.Windows.Forms.Label();
            this.txtPoliceNo = new System.Windows.Forms.TextBox();
            this.lblMusteri = new System.Windows.Forms.Label();
            this.cmbMusteri = new System.Windows.Forms.ComboBox();
            this.lblBaslangic = new System.Windows.Forms.Label();
            this.dtpBaslangic = new System.Windows.Forms.DateTimePicker();
            this.lblBitis = new System.Windows.Forms.Label();
            this.dtpBitis = new System.Windows.Forms.DateTimePicker();
            this.lblTeminat = new System.Windows.Forms.Label();
            this.nudTeminat = new System.Windows.Forms.NumericUpDown();
            this.lblDurum = new System.Windows.Forms.Label();
            this.cmbDurum = new System.Windows.Forms.ComboBox();
            this.grpKasko = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.grpTrafik = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.grpKonut = new SigortaPoliceYonetimi.Forms.KartPanel();
            this.lblKaskoPlaka = new System.Windows.Forms.Label();
            this.txtKaskoPlaka = new System.Windows.Forms.TextBox();
            this.lblMarkaModel = new System.Windows.Forms.Label();
            this.txtMarkaModel = new System.Windows.Forms.TextBox();
            this.lblModelYili = new System.Windows.Forms.Label();
            this.nudModelYili = new System.Windows.Forms.NumericUpDown();
            this.lblAracDegeri = new System.Windows.Forms.Label();
            this.nudAracDegeri = new System.Windows.Forms.NumericUpDown();
            this.lblHasarsizlik = new System.Windows.Forms.Label();
            this.nudHasarsizlik = new System.Windows.Forms.NumericUpDown();
            this.lblKaskoNot = new System.Windows.Forms.Label();
            this.lblTrafikPlaka = new System.Windows.Forms.Label();
            this.txtTrafikPlaka = new System.Windows.Forms.TextBox();
            this.lblAracTuru = new System.Windows.Forms.Label();
            this.cmbAracTuru = new System.Windows.Forms.ComboBox();
            this.lblTrafikNot = new System.Windows.Forms.Label();
            this.lblIl = new System.Windows.Forms.Label();
            this.cmbIl = new System.Windows.Forms.ComboBox();
            this.lblBasamak = new System.Windows.Forms.Label();
            this.nudBasamak = new System.Windows.Forms.NumericUpDown();
            this.lblKonutAdres = new System.Windows.Forms.Label();
            this.txtKonutAdres = new System.Windows.Forms.TextBox();
            this.lblMetrekare = new System.Windows.Forms.Label();
            this.nudMetrekare = new System.Windows.Forms.NumericUpDown();
            this.lblDeprem = new System.Windows.Forms.Label();
            this.nudDeprem = new System.Windows.Forms.NumericUpDown();
            this.lblBinaYasi = new System.Windows.Forms.Label();
            this.nudBinaYasi = new System.Windows.Forms.NumericUpDown();
            this.lblKonutNot = new System.Windows.Forms.Label();
            this.lblYapiTarzi = new System.Windows.Forms.Label();
            this.cmbYapiTarzi = new System.Windows.Forms.ComboBox();
            this.btnHesapla = new System.Windows.Forms.Button();
            this.lblPrimBaslik = new System.Windows.Forms.Label();
            this.lblPrim = new System.Windows.Forms.Label();
            this.txtBilgi = new System.Windows.Forms.TextBox();
            this.btnKaydet = new System.Windows.Forms.Button();
            this.btnVazgec = new System.Windows.Forms.Button();
            this.grpGenel.SuspendLayout();
            this.grpKasko.SuspendLayout();
            this.grpTrafik.SuspendLayout();
            this.grpKonut.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudTeminat)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudModelYili)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudAracDegeri)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudHasarsizlik)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMetrekare)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDeprem)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBinaYasi)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBasamak)).BeginInit();
            this.SuspendLayout();
            //
            // grpGenel
            //
            this.grpGenel.Controls.Add(this.lblTur);
            this.grpGenel.Controls.Add(this.cmbTur);
            this.grpGenel.Controls.Add(this.lblPoliceNo);
            this.grpGenel.Controls.Add(this.txtPoliceNo);
            this.grpGenel.Controls.Add(this.lblMusteri);
            this.grpGenel.Controls.Add(this.cmbMusteri);
            this.grpGenel.Controls.Add(this.lblBaslangic);
            this.grpGenel.Controls.Add(this.dtpBaslangic);
            this.grpGenel.Controls.Add(this.lblBitis);
            this.grpGenel.Controls.Add(this.dtpBitis);
            this.grpGenel.Controls.Add(this.lblTeminat);
            this.grpGenel.Controls.Add(this.nudTeminat);
            this.grpGenel.Controls.Add(this.lblDurum);
            this.grpGenel.Controls.Add(this.cmbDurum);
            this.grpGenel.Location = new System.Drawing.Point(15, 12);
            this.grpGenel.Size = new System.Drawing.Size(355, 250);
            this.grpGenel.TabIndex = 1;
            this.grpGenel.TabStop = false;
            this.grpGenel.Text = "Genel bilgiler";
            this.grpGenel.Name = "grpGenel";
            //
            // lblTur
            //
            this.lblTur.AutoSize = true;
            this.lblTur.Location = new System.Drawing.Point(12, 28);
            this.lblTur.TabIndex = 2;
            this.lblTur.Text = "Poliçe türü *";
            this.lblTur.Name = "lblTur";
            //
            // cmbTur
            //
            this.cmbTur.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTur.Location = new System.Drawing.Point(120, 25);
            this.cmbTur.Size = new System.Drawing.Size(220, 21);
            this.cmbTur.TabIndex = 3;
            this.cmbTur.Name = "cmbTur";
            this.cmbTur.SelectedIndexChanged += new System.EventHandler(this.cmbTur_SelectedIndexChanged);
            //
            // lblPoliceNo
            //
            this.lblPoliceNo.AutoSize = true;
            this.lblPoliceNo.Location = new System.Drawing.Point(12, 58);
            this.lblPoliceNo.TabIndex = 4;
            this.lblPoliceNo.Text = "Poliçe no";
            this.lblPoliceNo.Name = "lblPoliceNo";
            //
            // txtPoliceNo
            //
            this.txtPoliceNo.Location = new System.Drawing.Point(120, 55);
            this.txtPoliceNo.Size = new System.Drawing.Size(220, 20);
            this.txtPoliceNo.TabIndex = 5;
            this.txtPoliceNo.ReadOnly = true;
            this.txtPoliceNo.Name = "txtPoliceNo";
            this.txtPoliceNo.TabStop = false;   // salt okunur: açılışta odak buraya düşmesin
            //
            // lblMusteri
            //
            this.lblMusteri.AutoSize = true;
            this.lblMusteri.Location = new System.Drawing.Point(12, 88);
            this.lblMusteri.TabIndex = 6;
            this.lblMusteri.Text = "Müşteri *";
            this.lblMusteri.Name = "lblMusteri";
            //
            // cmbMusteri
            //
            this.cmbMusteri.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbMusteri.Location = new System.Drawing.Point(120, 85);
            this.cmbMusteri.Size = new System.Drawing.Size(220, 21);
            this.cmbMusteri.TabIndex = 7;
            this.cmbMusteri.Name = "cmbMusteri";
            //
            // lblBaslangic
            //
            this.lblBaslangic.AutoSize = true;
            this.lblBaslangic.Location = new System.Drawing.Point(12, 118);
            this.lblBaslangic.TabIndex = 8;
            this.lblBaslangic.Text = "Başlangıç *";
            this.lblBaslangic.Name = "lblBaslangic";
            //
            // dtpBaslangic
            //
            this.dtpBaslangic.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpBaslangic.Location = new System.Drawing.Point(120, 115);
            this.dtpBaslangic.Size = new System.Drawing.Size(120, 20);
            this.dtpBaslangic.TabIndex = 9;
            this.dtpBaslangic.Name = "dtpBaslangic";
            //
            // lblBitis
            //
            this.lblBitis.AutoSize = true;
            this.lblBitis.Location = new System.Drawing.Point(12, 148);
            this.lblBitis.TabIndex = 10;
            this.lblBitis.Text = "Bitiş *";
            this.lblBitis.Name = "lblBitis";
            //
            // dtpBitis
            //
            this.dtpBitis.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpBitis.Location = new System.Drawing.Point(120, 145);
            this.dtpBitis.Size = new System.Drawing.Size(120, 20);
            this.dtpBitis.TabIndex = 11;
            this.dtpBitis.Name = "dtpBitis";
            //
            // lblTeminat
            //
            this.lblTeminat.AutoSize = true;
            this.lblTeminat.Location = new System.Drawing.Point(12, 178);
            this.lblTeminat.TabIndex = 12;
            this.lblTeminat.Text = "Teminat (TL)";
            this.lblTeminat.Name = "lblTeminat";
            //
            // nudTeminat
            //
            this.nudTeminat.Location = new System.Drawing.Point(120, 175);
            this.nudTeminat.Size = new System.Drawing.Size(150, 20);
            this.nudTeminat.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            this.nudTeminat.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudTeminat.Value = new decimal(new int[] { 300000, 0, 0, 0 });
            this.nudTeminat.TabIndex = 13;
            this.nudTeminat.ThousandsSeparator = true;
            this.nudTeminat.Name = "nudTeminat";
            //
            // lblDurum
            //
            this.lblDurum.AutoSize = true;
            this.lblDurum.Location = new System.Drawing.Point(12, 208);
            this.lblDurum.TabIndex = 14;
            this.lblDurum.Text = "Durum";
            this.lblDurum.Name = "lblDurum";
            //
            // cmbDurum
            //
            this.cmbDurum.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbDurum.Location = new System.Drawing.Point(120, 205);
            this.cmbDurum.Size = new System.Drawing.Size(150, 21);
            this.cmbDurum.TabIndex = 15;
            this.cmbDurum.Name = "cmbDurum";
            //
            // grpKasko
            //
            this.grpKasko.Controls.Add(this.lblKaskoPlaka);
            this.grpKasko.Controls.Add(this.txtKaskoPlaka);
            this.grpKasko.Controls.Add(this.lblMarkaModel);
            this.grpKasko.Controls.Add(this.txtMarkaModel);
            this.grpKasko.Controls.Add(this.lblModelYili);
            this.grpKasko.Controls.Add(this.nudModelYili);
            this.grpKasko.Controls.Add(this.lblAracDegeri);
            this.grpKasko.Controls.Add(this.nudAracDegeri);
            this.grpKasko.Controls.Add(this.lblHasarsizlik);
            this.grpKasko.Controls.Add(this.nudHasarsizlik);
            this.grpKasko.Controls.Add(this.lblKaskoNot);
            this.grpKasko.Location = new System.Drawing.Point(385, 12);
            this.grpKasko.Size = new System.Drawing.Size(360, 250);
            this.grpKasko.TabIndex = 16;
            this.grpKasko.TabStop = false;
            this.grpKasko.Text = "Kasko bilgileri";
            this.grpKasko.Name = "grpKasko";
            //
            // grpTrafik
            //
            this.grpTrafik.Controls.Add(this.lblTrafikPlaka);
            this.grpTrafik.Controls.Add(this.txtTrafikPlaka);
            this.grpTrafik.Controls.Add(this.lblAracTuru);
            this.grpTrafik.Controls.Add(this.cmbAracTuru);
            this.grpTrafik.Controls.Add(this.lblIl);
            this.grpTrafik.Controls.Add(this.cmbIl);
            this.grpTrafik.Controls.Add(this.lblBasamak);
            this.grpTrafik.Controls.Add(this.nudBasamak);
            this.grpTrafik.Controls.Add(this.lblTrafikNot);
            this.grpTrafik.Location = new System.Drawing.Point(385, 12);
            this.grpTrafik.Size = new System.Drawing.Size(360, 250);
            this.grpTrafik.TabIndex = 17;
            this.grpTrafik.TabStop = false;
            this.grpTrafik.Text = "Trafik bilgileri";
            this.grpTrafik.Visible = false;
            this.grpTrafik.Name = "grpTrafik";
            //
            // grpKonut
            //
            this.grpKonut.Controls.Add(this.lblKonutAdres);
            this.grpKonut.Controls.Add(this.txtKonutAdres);
            this.grpKonut.Controls.Add(this.lblMetrekare);
            this.grpKonut.Controls.Add(this.nudMetrekare);
            this.grpKonut.Controls.Add(this.lblDeprem);
            this.grpKonut.Controls.Add(this.nudDeprem);
            this.grpKonut.Controls.Add(this.lblBinaYasi);
            this.grpKonut.Controls.Add(this.nudBinaYasi);
            this.grpKonut.Controls.Add(this.lblYapiTarzi);
            this.grpKonut.Controls.Add(this.cmbYapiTarzi);
            this.grpKonut.Controls.Add(this.lblKonutNot);
            this.grpKonut.Location = new System.Drawing.Point(385, 12);
            this.grpKonut.Size = new System.Drawing.Size(360, 250);
            this.grpKonut.TabIndex = 18;
            this.grpKonut.TabStop = false;
            this.grpKonut.Text = "Konut bilgileri";
            this.grpKonut.Visible = false;
            this.grpKonut.Name = "grpKonut";
            //
            // lblKaskoPlaka
            //
            this.lblKaskoPlaka.AutoSize = true;
            this.lblKaskoPlaka.Location = new System.Drawing.Point(12, 28);
            this.lblKaskoPlaka.TabIndex = 19;
            this.lblKaskoPlaka.Text = "Plaka *";
            this.lblKaskoPlaka.Name = "lblKaskoPlaka";
            //
            // txtKaskoPlaka
            //
            this.txtKaskoPlaka.Location = new System.Drawing.Point(120, 25);
            this.txtKaskoPlaka.Size = new System.Drawing.Size(150, 20);
            this.txtKaskoPlaka.TabIndex = 20;
            this.txtKaskoPlaka.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtKaskoPlaka.MaxLength = 12;
            this.txtKaskoPlaka.Name = "txtKaskoPlaka";
            //
            // lblMarkaModel
            //
            this.lblMarkaModel.AutoSize = true;
            this.lblMarkaModel.Location = new System.Drawing.Point(12, 58);
            this.lblMarkaModel.TabIndex = 21;
            this.lblMarkaModel.Text = "Marka / model *";
            this.lblMarkaModel.Name = "lblMarkaModel";
            //
            // txtMarkaModel
            //
            this.txtMarkaModel.Location = new System.Drawing.Point(120, 55);
            this.txtMarkaModel.Size = new System.Drawing.Size(220, 20);
            this.txtMarkaModel.TabIndex = 22;
            this.txtMarkaModel.MaxLength = 60;
            this.txtMarkaModel.Name = "txtMarkaModel";
            //
            // lblModelYili
            //
            this.lblModelYili.AutoSize = true;
            this.lblModelYili.Location = new System.Drawing.Point(12, 88);
            this.lblModelYili.TabIndex = 23;
            this.lblModelYili.Text = "Model yılı *";
            this.lblModelYili.Name = "lblModelYili";
            //
            // nudModelYili
            //
            this.nudModelYili.Location = new System.Drawing.Point(120, 85);
            this.nudModelYili.Size = new System.Drawing.Size(80, 20);
            this.nudModelYili.Maximum = new decimal(new int[] { 2100, 0, 0, 0 });
            this.nudModelYili.Minimum = new decimal(new int[] { 1980, 0, 0, 0 });
            this.nudModelYili.Value = new decimal(new int[] { 2022, 0, 0, 0 });
            this.nudModelYili.TabIndex = 24;
            this.nudModelYili.Name = "nudModelYili";
            //
            // lblAracDegeri
            //
            this.lblAracDegeri.AutoSize = true;
            this.lblAracDegeri.Location = new System.Drawing.Point(12, 118);
            this.lblAracDegeri.TabIndex = 25;
            this.lblAracDegeri.Text = "Araç değeri (TL) *";
            this.lblAracDegeri.Name = "lblAracDegeri";
            //
            // nudAracDegeri
            //
            this.nudAracDegeri.Location = new System.Drawing.Point(120, 115);
            this.nudAracDegeri.Size = new System.Drawing.Size(150, 20);
            this.nudAracDegeri.Maximum = new decimal(new int[] { 100000000, 0, 0, 0 });
            this.nudAracDegeri.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this.nudAracDegeri.Value = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.nudAracDegeri.TabIndex = 26;
            this.nudAracDegeri.ThousandsSeparator = true;
            this.nudAracDegeri.Name = "nudAracDegeri";
            //
            // lblHasarsizlik
            //
            this.lblHasarsizlik.AutoSize = true;
            this.lblHasarsizlik.Location = new System.Drawing.Point(12, 148);
            this.lblHasarsizlik.TabIndex = 27;
            this.lblHasarsizlik.Text = "Hasarsız yıl";
            this.lblHasarsizlik.Name = "lblHasarsizlik";
            //
            // nudHasarsizlik
            //
            this.nudHasarsizlik.Location = new System.Drawing.Point(120, 145);
            this.nudHasarsizlik.Size = new System.Drawing.Size(80, 20);
            this.nudHasarsizlik.Maximum = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudHasarsizlik.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this.nudHasarsizlik.Value = new decimal(new int[] { 0, 0, 0, 0 });
            this.nudHasarsizlik.TabIndex = 28;
            this.nudHasarsizlik.Name = "nudHasarsizlik";
            //
            // lblKaskoNot
            //
            this.lblKaskoNot.AutoSize = true;
            this.lblKaskoNot.Location = new System.Drawing.Point(12, 178);
            this.lblKaskoNot.TabIndex = 29;
            this.lblKaskoNot.Text = "Her hasarsız yıl %10 indirim (en fazla %50)";
            this.lblKaskoNot.Name = "lblKaskoNot";
            //
            // lblTrafikPlaka
            //
            this.lblTrafikPlaka.AutoSize = true;
            this.lblTrafikPlaka.Location = new System.Drawing.Point(12, 28);
            this.lblTrafikPlaka.TabIndex = 30;
            this.lblTrafikPlaka.Text = "Plaka *";
            this.lblTrafikPlaka.Name = "lblTrafikPlaka";
            //
            // txtTrafikPlaka
            //
            this.txtTrafikPlaka.Location = new System.Drawing.Point(120, 25);
            this.txtTrafikPlaka.Size = new System.Drawing.Size(150, 20);
            this.txtTrafikPlaka.TabIndex = 31;
            this.txtTrafikPlaka.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtTrafikPlaka.MaxLength = 12;
            this.txtTrafikPlaka.Name = "txtTrafikPlaka";
            //
            // lblAracTuru
            //
            this.lblAracTuru.AutoSize = true;
            this.lblAracTuru.Location = new System.Drawing.Point(12, 58);
            this.lblAracTuru.TabIndex = 32;
            this.lblAracTuru.Text = "Araç türü *";
            this.lblAracTuru.Name = "lblAracTuru";
            //
            // cmbAracTuru
            //
            this.cmbAracTuru.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbAracTuru.Location = new System.Drawing.Point(120, 55);
            this.cmbAracTuru.Size = new System.Drawing.Size(150, 21);
            this.cmbAracTuru.TabIndex = 33;
            this.cmbAracTuru.Name = "cmbAracTuru";
            //
            // lblTrafikNot
            //
            this.lblTrafikNot.AutoSize = true;
            this.lblTrafikNot.Location = new System.Drawing.Point(12, 150);
            this.lblTrafikNot.TabIndex = 34;
            this.lblTrafikNot.Text = "Prim = tavan prim × il × basamak katsayısı (SEDDK)";
            this.lblTrafikNot.Name = "lblTrafikNot";
            //
            // lblIl
            //
            this.lblIl.AutoSize = true;
            this.lblIl.Location = new System.Drawing.Point(12, 88);
            this.lblIl.Name = "lblIl";
            this.lblIl.Text = "İl *";
            //
            // cmbIl
            //
            this.cmbIl.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbIl.Location = new System.Drawing.Point(120, 85);
            this.cmbIl.Name = "cmbIl";
            this.cmbIl.Size = new System.Drawing.Size(150, 21);
            this.cmbIl.TabIndex = 50;
            //
            // lblBasamak
            //
            this.lblBasamak.AutoSize = true;
            this.lblBasamak.Location = new System.Drawing.Point(12, 118);
            this.lblBasamak.Name = "lblBasamak";
            this.lblBasamak.Text = "Basamak (0-8) *";
            //
            // nudBasamak
            //
            this.nudBasamak.Location = new System.Drawing.Point(120, 115);
            this.nudBasamak.Maximum = new decimal(new int[] { 8, 0, 0, 0 });
            this.nudBasamak.Name = "nudBasamak";
            this.nudBasamak.Size = new System.Drawing.Size(60, 20);
            this.nudBasamak.TabIndex = 51;
            this.nudBasamak.Value = new decimal(new int[] { 4, 0, 0, 0 });
            //
            // lblYapiTarzi
            //
            this.lblYapiTarzi.AutoSize = true;
            this.lblYapiTarzi.Location = new System.Drawing.Point(12, 178);
            this.lblYapiTarzi.Name = "lblYapiTarzi";
            this.lblYapiTarzi.Text = "Yapı tarzı *";
            //
            // cmbYapiTarzi
            //
            this.cmbYapiTarzi.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbYapiTarzi.Location = new System.Drawing.Point(120, 175);
            this.cmbYapiTarzi.Name = "cmbYapiTarzi";
            this.cmbYapiTarzi.Size = new System.Drawing.Size(120, 21);
            this.cmbYapiTarzi.TabIndex = 52;
            //
            // lblKonutAdres
            //
            this.lblKonutAdres.AutoSize = true;
            this.lblKonutAdres.Location = new System.Drawing.Point(12, 28);
            this.lblKonutAdres.TabIndex = 35;
            this.lblKonutAdres.Text = "Adres *";
            this.lblKonutAdres.Name = "lblKonutAdres";
            //
            // txtKonutAdres
            //
            this.txtKonutAdres.Location = new System.Drawing.Point(120, 25);
            this.txtKonutAdres.Size = new System.Drawing.Size(220, 20);
            this.txtKonutAdres.TabIndex = 36;
            this.txtKonutAdres.MaxLength = 250;
            this.txtKonutAdres.Multiline = true;
            this.txtKonutAdres.Size = new System.Drawing.Size(220, 50);
            this.txtKonutAdres.Name = "txtKonutAdres";
            //
            // lblMetrekare
            //
            this.lblMetrekare.AutoSize = true;
            this.lblMetrekare.Location = new System.Drawing.Point(12, 88);
            this.lblMetrekare.TabIndex = 37;
            this.lblMetrekare.Text = "Metrekare *";
            this.lblMetrekare.Name = "lblMetrekare";
            //
            // nudMetrekare
            //
            this.nudMetrekare.Location = new System.Drawing.Point(120, 85);
            this.nudMetrekare.Size = new System.Drawing.Size(80, 20);
            this.nudMetrekare.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.nudMetrekare.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudMetrekare.Value = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudMetrekare.TabIndex = 38;
            this.nudMetrekare.Name = "nudMetrekare";
            //
            // lblDeprem
            //
            this.lblDeprem.AutoSize = true;
            this.lblDeprem.Location = new System.Drawing.Point(12, 118);
            this.lblDeprem.TabIndex = 39;
            this.lblDeprem.Text = "Risk grubu (1-7) *";
            this.lblDeprem.Name = "lblDeprem";
            //
            // nudDeprem
            //
            this.nudDeprem.Location = new System.Drawing.Point(120, 115);
            this.nudDeprem.Size = new System.Drawing.Size(80, 20);
            this.nudDeprem.Maximum = new decimal(new int[] { 7, 0, 0, 0 });
            this.nudDeprem.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudDeprem.Value = new decimal(new int[] { 3, 0, 0, 0 });
            this.nudDeprem.TabIndex = 40;
            this.nudDeprem.Name = "nudDeprem";
            //
            // lblBinaYasi
            //
            this.lblBinaYasi.AutoSize = true;
            this.lblBinaYasi.Location = new System.Drawing.Point(12, 148);
            this.lblBinaYasi.TabIndex = 41;
            this.lblBinaYasi.Text = "Bina yaşı";
            this.lblBinaYasi.Name = "lblBinaYasi";
            //
            // nudBinaYasi
            //
            this.nudBinaYasi.Location = new System.Drawing.Point(120, 145);
            this.nudBinaYasi.Size = new System.Drawing.Size(80, 20);
            this.nudBinaYasi.Maximum = new decimal(new int[] { 200, 0, 0, 0 });
            this.nudBinaYasi.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this.nudBinaYasi.Value = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudBinaYasi.TabIndex = 42;
            this.nudBinaYasi.Name = "nudBinaYasi";
            //
            // lblKonutNot
            //
            this.lblKonutNot.AutoSize = true;
            this.lblKonutNot.Location = new System.Drawing.Point(12, 208);
            this.lblKonutNot.TabIndex = 43;
            this.lblKonutNot.Text = "DASK: 1. grup en riskli; teminat = m² × birim bedel";
            this.lblKonutNot.Name = "lblKonutNot";
            //
            // btnHesapla
            //
            this.btnHesapla.Location = new System.Drawing.Point(15, 275);
            this.btnHesapla.Size = new System.Drawing.Size(130, 30);
            this.btnHesapla.TabIndex = 44;
            this.btnHesapla.Text = "Primi Hesapla";
            this.btnHesapla.UseVisualStyleBackColor = true;
            this.btnHesapla.Name = "btnHesapla";
            this.btnHesapla.Click += new System.EventHandler(this.btnHesapla_Click);
            //
            // lblPrimBaslik
            //
            this.lblPrimBaslik.AutoSize = true;
            this.lblPrimBaslik.Location = new System.Drawing.Point(160, 284);
            this.lblPrimBaslik.TabIndex = 45;
            this.lblPrimBaslik.Text = "Hesaplanan prim:";
            this.lblPrimBaslik.Name = "lblPrimBaslik";
            //
            // lblPrim
            //
            this.lblPrim.AutoSize = true;
            this.lblPrim.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
            this.lblPrim.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(58)))), ((int)(((byte)(96)))));
            this.lblPrim.Location = new System.Drawing.Point(258, 276);
            this.lblPrim.TabIndex = 46;
            this.lblPrim.Text = "-";
            this.lblPrim.Name = "lblPrim";
            //
            // txtBilgi
            //
            this.txtBilgi.Location = new System.Drawing.Point(15, 315);
            this.txtBilgi.Multiline = true;
            this.txtBilgi.ReadOnly = true;
            this.txtBilgi.Size = new System.Drawing.Size(730, 55);
            this.txtBilgi.TabIndex = 47;
            this.txtBilgi.Name = "txtBilgi";
            //
            // btnKaydet
            //
            this.btnKaydet.Location = new System.Drawing.Point(539, 385);
            this.btnKaydet.Size = new System.Drawing.Size(100, 30);
            this.btnKaydet.TabIndex = 48;
            this.btnKaydet.Text = "Kaydet";
            this.btnKaydet.UseVisualStyleBackColor = true;
            this.btnKaydet.Name = "btnKaydet";
            this.btnKaydet.Click += new System.EventHandler(this.btnKaydet_Click);
            //
            // btnVazgec
            //
            this.btnVazgec.Location = new System.Drawing.Point(645, 385);
            this.btnVazgec.Size = new System.Drawing.Size(100, 30);
            this.btnVazgec.TabIndex = 49;
            this.btnVazgec.Text = "İptal";
            this.btnVazgec.UseVisualStyleBackColor = true;
            this.btnVazgec.Name = "btnVazgec";
            this.btnVazgec.Click += new System.EventHandler(this.btnVazgec_Click);
            //
            // PoliceDetayForm
            //
            this.AcceptButton = this.btnKaydet;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnVazgec;
            this.ClientSize = new System.Drawing.Size(760, 430);
            this.Controls.Add(this.grpGenel);
            this.Controls.Add(this.grpKasko);
            this.Controls.Add(this.grpTrafik);
            this.Controls.Add(this.grpKonut);
            this.Controls.Add(this.btnHesapla);
            this.Controls.Add(this.lblPrimBaslik);
            this.Controls.Add(this.lblPrim);
            this.Controls.Add(this.txtBilgi);
            this.Controls.Add(this.btnKaydet);
            this.Controls.Add(this.btnVazgec);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "PoliceDetayForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Poliçe";
            this.Load += new System.EventHandler(this.PoliceDetayForm_Load);
            this.grpGenel.ResumeLayout(false);
            this.grpGenel.PerformLayout();
            this.grpKasko.ResumeLayout(false);
            this.grpKasko.PerformLayout();
            this.grpTrafik.ResumeLayout(false);
            this.grpTrafik.PerformLayout();
            this.grpKonut.ResumeLayout(false);
            this.grpKonut.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudTeminat)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudModelYili)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudAracDegeri)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudHasarsizlik)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMetrekare)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDeprem)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBinaYasi)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBasamak)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private SigortaPoliceYonetimi.Forms.KartPanel grpGenel;
        private System.Windows.Forms.Label lblTur;
        private System.Windows.Forms.ComboBox cmbTur;
        private System.Windows.Forms.Label lblPoliceNo;
        private System.Windows.Forms.TextBox txtPoliceNo;
        private System.Windows.Forms.Label lblMusteri;
        private System.Windows.Forms.ComboBox cmbMusteri;
        private System.Windows.Forms.Label lblBaslangic;
        private System.Windows.Forms.DateTimePicker dtpBaslangic;
        private System.Windows.Forms.Label lblBitis;
        private System.Windows.Forms.DateTimePicker dtpBitis;
        private System.Windows.Forms.Label lblTeminat;
        private System.Windows.Forms.NumericUpDown nudTeminat;
        private System.Windows.Forms.Label lblDurum;
        private System.Windows.Forms.ComboBox cmbDurum;
        private SigortaPoliceYonetimi.Forms.KartPanel grpKasko;
        private SigortaPoliceYonetimi.Forms.KartPanel grpTrafik;
        private SigortaPoliceYonetimi.Forms.KartPanel grpKonut;
        private System.Windows.Forms.Label lblKaskoPlaka;
        private System.Windows.Forms.TextBox txtKaskoPlaka;
        private System.Windows.Forms.Label lblMarkaModel;
        private System.Windows.Forms.TextBox txtMarkaModel;
        private System.Windows.Forms.Label lblModelYili;
        private System.Windows.Forms.NumericUpDown nudModelYili;
        private System.Windows.Forms.Label lblAracDegeri;
        private System.Windows.Forms.NumericUpDown nudAracDegeri;
        private System.Windows.Forms.Label lblHasarsizlik;
        private System.Windows.Forms.NumericUpDown nudHasarsizlik;
        private System.Windows.Forms.Label lblKaskoNot;
        private System.Windows.Forms.Label lblTrafikPlaka;
        private System.Windows.Forms.TextBox txtTrafikPlaka;
        private System.Windows.Forms.Label lblAracTuru;
        private System.Windows.Forms.ComboBox cmbAracTuru;
        private System.Windows.Forms.Label lblTrafikNot;
        private System.Windows.Forms.Label lblIl;
        private System.Windows.Forms.ComboBox cmbIl;
        private System.Windows.Forms.Label lblBasamak;
        private System.Windows.Forms.NumericUpDown nudBasamak;
        private System.Windows.Forms.Label lblYapiTarzi;
        private System.Windows.Forms.ComboBox cmbYapiTarzi;
        private System.Windows.Forms.Label lblKonutAdres;
        private System.Windows.Forms.TextBox txtKonutAdres;
        private System.Windows.Forms.Label lblMetrekare;
        private System.Windows.Forms.NumericUpDown nudMetrekare;
        private System.Windows.Forms.Label lblDeprem;
        private System.Windows.Forms.NumericUpDown nudDeprem;
        private System.Windows.Forms.Label lblBinaYasi;
        private System.Windows.Forms.NumericUpDown nudBinaYasi;
        private System.Windows.Forms.Label lblKonutNot;
        private System.Windows.Forms.Button btnHesapla;
        private System.Windows.Forms.Label lblPrimBaslik;
        private System.Windows.Forms.Label lblPrim;
        private System.Windows.Forms.TextBox txtBilgi;
        private System.Windows.Forms.Button btnKaydet;
        private System.Windows.Forms.Button btnVazgec;
    }
}
