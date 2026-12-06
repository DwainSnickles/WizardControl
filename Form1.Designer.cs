namespace WizardControl
{
    partial class Form1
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            imageBox1 = new WizardControl.Controls.ImageBox();
            SuspendLayout();
            // 
            // imageBox1
            // 
            imageBox1.BackColor = Color.FromArgb(35, 48, 68);
            imageBox1.ForeColor = Color.White;
            imageBox1.Location = new Point(0, 0);
            imageBox1.MinimumSize = new Size(180, 140);
            imageBox1.Name = "imageBox1";
            imageBox1.Size = new Size(512, 512);
            imageBox1.TabIndex = 0;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(imageBox1);
            Name = "Form1";
            Text = "Form1";
            ResumeLayout(false);
        }

        #endregion

        private Controls.ImageBox imageBox1;
    }
}