using System;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;

namespace TouchClass_TimeMoneyCounter
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Timer timer1;

        private Label lblTime;
        private TextBox txtTitle;
        private NumericUpDown numRate;
        private Button btnStartPause;
        private Button btnReset;
        private TextBox textBox1;
        private Label lblAmount;
        private TextBox textBox2;
        private TextBox textBox3;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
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
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            lblTime = new Label();
            txtTitle = new TextBox();
            numRate = new NumericUpDown();
            btnStartPause = new Button();
            btnReset = new Button();
            timer1 = new System.Windows.Forms.Timer(components);
            textBox1 = new TextBox();
            lblAmount = new Label();
            textBox2 = new TextBox();
            textBox3 = new TextBox();
            lblPersianDateTime = new Label();
            timerClock = new System.Windows.Forms.Timer(components);
            btnSave = new Button();
            textBox5 = new TextBox();
            btnPin = new Button();
            ((System.ComponentModel.ISupportInitialize)numRate).BeginInit();
            SuspendLayout();
            // 
            // lblTime
            // 
            lblTime.AutoSize = true;
            lblTime.Font = new Font("Segoe UI", 36F);
            lblTime.Location = new Point(16, 219);
            lblTime.Name = "lblTime";
            lblTime.Size = new Size(266, 65);
            lblTime.TabIndex = 0;
            lblTime.Text = "00:00:00:00";
            lblTime.Click += lblTime_Click_1;
            // 
            // txtTitle
            // 
            txtTitle.BorderStyle = BorderStyle.FixedSingle;
            txtTitle.Font = new Font("B Titr", 18F, FontStyle.Bold, GraphicsUnit.Point, 178);
            txtTitle.Location = new Point(9, 50);
            txtTitle.Name = "txtTitle";
            txtTitle.RightToLeft = RightToLeft.Yes;
            txtTitle.Size = new Size(280, 50);
            txtTitle.TabIndex = 2;
            txtTitle.Text = "نام استاد :";
            txtTitle.TextAlign = HorizontalAlignment.Center;
            // 
            // numRate
            // 
            numRate.BorderStyle = BorderStyle.FixedSingle;
            numRate.Font = new Font("Segoe UI", 18.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            numRate.Location = new Point(9, 109);
            numRate.Name = "numRate";
            numRate.Size = new Size(86, 41);
            numRate.TabIndex = 3;
            numRate.ValueChanged += numRate_ValueChanged_1;
            // 
            // btnStartPause
            // 
            btnStartPause.BackColor = Color.FromArgb(128, 255, 255);
            btnStartPause.Font = new Font("B Titr", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            btnStartPause.Location = new Point(9, 156);
            btnStartPause.Name = "btnStartPause";
            btnStartPause.Size = new Size(86, 50);
            btnStartPause.TabIndex = 4;
            btnStartPause.Text = "شروع";
            btnStartPause.UseVisualStyleBackColor = false;
            // 
            // btnReset
            // 
            btnReset.BackColor = Color.Salmon;
            btnReset.Font = new Font("B Titr", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            btnReset.ForeColor = SystemColors.ActiveCaptionText;
            btnReset.Location = new Point(99, 156);
            btnReset.Name = "btnReset";
            btnReset.Size = new Size(66, 50);
            btnReset.TabIndex = 5;
            btnReset.Text = "مجدد";
            btnReset.UseVisualStyleBackColor = false;
            // 
            // timer1
            // 
            timer1.Interval = 10;
            timer1.Tick += timer1_Tick;
            // 
            // textBox1
            // 
            textBox1.BackColor = SystemColors.ControlLightLight;
            textBox1.BorderStyle = BorderStyle.None;
            textBox1.Font = new Font("B Titr", 18F, FontStyle.Bold, GraphicsUnit.Point, 178);
            textBox1.Location = new Point(27, 280);
            textBox1.Name = "textBox1";
            textBox1.ReadOnly = true;
            textBox1.Size = new Size(178, 43);
            textBox1.TabIndex = 6;
            textBox1.Text = "ثانیه : دقیقه : ساعت";
            // 
            // lblAmount
            // 
            lblAmount.BackColor = Color.FromArgb(192, 255, 192);
            lblAmount.BorderStyle = BorderStyle.FixedSingle;
            lblAmount.Font = new Font("B Titr", 20.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            lblAmount.Location = new Point(99, 397);
            lblAmount.Name = "lblAmount";
            lblAmount.Size = new Size(167, 64);
            lblAmount.TabIndex = 1;
            lblAmount.Text = "0000000";
            lblAmount.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // textBox2
            // 
            textBox2.BackColor = Color.FromArgb(192, 255, 192);
            textBox2.BorderStyle = BorderStyle.FixedSingle;
            textBox2.Font = new Font("B Titr", 26.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            textBox2.Location = new Point(23, 329);
            textBox2.Name = "textBox2";
            textBox2.ReadOnly = true;
            textBox2.Size = new Size(243, 69);
            textBox2.TabIndex = 7;
            textBox2.Text = ": مبلغ نهایی";
            textBox2.TextAlign = HorizontalAlignment.Center;
            // 
            // textBox3
            // 
            textBox3.BackColor = Color.FromArgb(192, 255, 192);
            textBox3.BorderStyle = BorderStyle.FixedSingle;
            textBox3.Font = new Font("B Titr", 24F, FontStyle.Bold, GraphicsUnit.Point, 178);
            textBox3.Location = new Point(23, 397);
            textBox3.Name = "textBox3";
            textBox3.ReadOnly = true;
            textBox3.Size = new Size(77, 64);
            textBox3.TabIndex = 8;
            textBox3.Text = "تومان";
            // 
            // lblPersianDateTime
            // 
            lblPersianDateTime.Anchor = AnchorStyles.Top;
            lblPersianDateTime.BackColor = Color.FromArgb(255, 255, 128);
            lblPersianDateTime.BorderStyle = BorderStyle.FixedSingle;
            lblPersianDateTime.Font = new Font("B Koodak", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            lblPersianDateTime.ImageAlign = ContentAlignment.TopCenter;
            lblPersianDateTime.Location = new Point(0, 0);
            lblPersianDateTime.Name = "lblPersianDateTime";
            lblPersianDateTime.RightToLeft = RightToLeft.No;
            lblPersianDateTime.Size = new Size(294, 39);
            lblPersianDateTime.TabIndex = 10;
            lblPersianDateTime.Text = "درحال دریافت زمان";
            lblPersianDateTime.TextAlign = ContentAlignment.TopCenter;
            // 
            // timerClock
            // 
            timerClock.Enabled = true;
            timerClock.Interval = 1000;
            timerClock.Tick += timerClock_Tick_1;
            // 
            // btnSave
            // 
            btnSave.BackColor = Color.FromArgb(255, 128, 255);
            btnSave.Font = new Font("B Titr", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            btnSave.Location = new Point(168, 156);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(121, 50);
            btnSave.TabIndex = 11;
            btnSave.Text = "ذخیره گزارش";
            btnSave.UseVisualStyleBackColor = false;
            btnSave.Click += btnSave_Click;
            // 
            // textBox5
            // 
            textBox5.BackColor = Color.PaleGreen;
            textBox5.BorderStyle = BorderStyle.FixedSingle;
            textBox5.Font = new Font("B Titr", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 178);
            textBox5.Location = new Point(101, 109);
            textBox5.Name = "textBox5";
            textBox5.ReadOnly = true;
            textBox5.Size = new Size(188, 41);
            textBox5.TabIndex = 12;
            textBox5.Text = ": قیمت با ازای هر دقیقه";
            textBox5.TextAlign = HorizontalAlignment.Center;
            textBox5.WordWrap = false;
            // 
            // btnPin
            // 
            btnPin.Image = (Image)resources.GetObject("btnPin.Image");
            btnPin.Location = new Point(270, 454);
            btnPin.Name = "btnPin";
            btnPin.Size = new Size(25, 25);
            btnPin.TabIndex = 14;
            btnPin.UseVisualStyleBackColor = true;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(294, 478);
            Controls.Add(lblAmount);
            Controls.Add(btnPin);
            Controls.Add(textBox5);
            Controls.Add(btnSave);
            Controls.Add(lblPersianDateTime);
            Controls.Add(textBox3);
            Controls.Add(textBox2);
            Controls.Add(textBox1);
            Controls.Add(btnReset);
            Controls.Add(btnStartPause);
            Controls.Add(numRate);
            Controls.Add(txtTitle);
            Controls.Add(lblTime);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            Name = "Form1";
            Text = "زمان سنج تاچ کلاس";
            ((System.ComponentModel.ISupportInitialize)numRate).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblPersianDateTime;
        private System.Windows.Forms.Timer timerClock;
        private Button btnSave;
        private TextBox textBox5;
        private Button btnPin;
    }
}
