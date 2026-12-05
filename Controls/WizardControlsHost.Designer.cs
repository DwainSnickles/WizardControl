namespace WizardControl.Controls
{
    partial class WizardControlsHost
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            rbNoBackground = new RadioButton();
            radioButton2 = new RadioButton();
            rbColorbackground = new RadioButton();
            pgImageBox = new PropertyGrid();
            label1 = new Label();
            SuspendLayout();
            // 
            // rbNoBackground
            // 
            rbNoBackground.AutoSize = true;
            rbNoBackground.Checked = true;
            rbNoBackground.Location = new Point(554, 116);
            rbNoBackground.Name = "rbNoBackground";
            rbNoBackground.Size = new Size(54, 19);
            rbNoBackground.TabIndex = 0;
            rbNoBackground.TabStop = true;
            rbNoBackground.Text = "None";
            rbNoBackground.UseVisualStyleBackColor = true;
            // 
            // radioButton2
            // 
            radioButton2.AutoSize = true;
            radioButton2.Location = new Point(681, 115);
            radioButton2.Name = "radioButton2";
            radioButton2.Size = new Size(58, 19);
            radioButton2.TabIndex = 2;
            radioButton2.TabStop = true;
            radioButton2.Text = "Image";
            radioButton2.UseVisualStyleBackColor = true;
            // 
            // rbColorbackground
            // 
            rbColorbackground.AutoSize = true;
            rbColorbackground.Location = new Point(610, 116);
            rbColorbackground.Name = "rbColorbackground";
            rbColorbackground.Size = new Size(67, 19);
            rbColorbackground.TabIndex = 1;
            rbColorbackground.TabStop = true;
            rbColorbackground.Text = "Color(s)";
            rbColorbackground.UseVisualStyleBackColor = true;
            // 
            // pgImageBox
            // 
            pgImageBox.BackColor = Color.White;
            pgImageBox.Dock = DockStyle.Right;
            pgImageBox.Location = new Point(777, 0);
            pgImageBox.Name = "pgImageBox";
            pgImageBox.Size = new Size(210, 561);
            pgImageBox.TabIndex = 8;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(408, 119);
            label1.Name = "label1";
            label1.Size = new Size(133, 15);
            label1.TabIndex = 10;
            label1.Text = "Select Background Style";
            // 
            // WizardControlsHost
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            Controls.Add(label1);
            Controls.Add(rbNoBackground);
            Controls.Add(rbColorbackground);
            Controls.Add(radioButton2);
            Controls.Add(pgImageBox);
            Name = "WizardControlsHost";
            Size = new Size(987, 561);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private RadioButton radioButton2;
        private RadioButton rbColorbackground;
        private RadioButton rbNoBackground;
        private PropertyGrid pgImageBox;
        private Label label1;
    }
}
