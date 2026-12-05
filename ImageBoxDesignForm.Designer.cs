using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WizardControl.Controls;

namespace WizardControl;

partial class ImageBoxDesignForm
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
        wizardControlsHost1 = new WizardControlsHost();
        SuspendLayout();
        // 
        // wizardControlsHost1
        // 
        wizardControlsHost1.Dock = DockStyle.Fill;
        wizardControlsHost1.Location = new Point(0, 0);
        wizardControlsHost1.Name = "wizardControlsHost1";
        wizardControlsHost1.Size = new Size(993, 720);
        wizardControlsHost1.TabIndex = 0;
        // 
        // ImageBoxDesignForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(993, 720);
        Controls.Add(wizardControlsHost1);
        Name = "ImageBoxDesignForm";
        Text = "ImageBoxSurface — Design Surface";
        ResumeLayout(false);
    }

    #endregion

    private WizardControlsHost wizardControlsHost1;
}
