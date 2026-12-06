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
        tableLayoutPanel1 = new TableLayoutPanel();
        imageBox1 = new ImageBox();
        imageBoxEditorHost1 = new ImageBoxEditorHost();
        propertyGrid1 = new PropertyGrid();
        ((System.ComponentModel.ISupportInitialize)propertyGrid1).BeginInit();
        tableLayoutPanel1.SuspendLayout();
        SuspendLayout();
        // 
        // tableLayoutPanel1
        // 
        tableLayoutPanel1.BackColor = Color.FromArgb(15, 23, 42);
        tableLayoutPanel1.ColumnCount = 3;
        tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 460F));
        tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240F));
        tableLayoutPanel1.Controls.Add(imageBox1, 0, 0);
        tableLayoutPanel1.Controls.Add(imageBoxEditorHost1, 1, 0);
        tableLayoutPanel1.Controls.Add(propertyGrid1, 2, 0);
        tableLayoutPanel1.Dock = DockStyle.Fill;
        tableLayoutPanel1.Location = new Point(0, 0);
        tableLayoutPanel1.Name = "tableLayoutPanel1";
        tableLayoutPanel1.RowCount = 1;
        tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tableLayoutPanel1.Size = new Size(993, 720);
        tableLayoutPanel1.TabIndex = 0;
        // 
        // imageBox1
        // 
        imageBox1.Dock = DockStyle.Fill;
        imageBox1.Margin = new Padding(8);
        imageBox1.Name = "imageBox1";
        imageBox1.Size = new Size(297, 704);
        imageBox1.TabIndex = 0;
        // 
        // imageBoxEditorHost1
        // 
        imageBoxEditorHost1.Dock = DockStyle.Fill;
        imageBoxEditorHost1.Margin = new Padding(0, 8, 8, 8);
        imageBoxEditorHost1.Name = "imageBoxEditorHost1";
        imageBoxEditorHost1.Size = new Size(444, 704);
        imageBoxEditorHost1.TabIndex = 1;
        imageBoxEditorHost1.TargetImageBox = imageBox1;
        // 
        // propertyGrid1
        // 
        propertyGrid1.Dock = DockStyle.Fill;
        propertyGrid1.Margin = new Padding(0, 8, 8, 8);
        propertyGrid1.Name = "propertyGrid1";
        propertyGrid1.Size = new Size(224, 704);
        propertyGrid1.TabIndex = 2;
        // 
        // ImageBoxDesignForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(15, 23, 42);
        ClientSize = new Size(993, 720);
        Controls.Add(tableLayoutPanel1);
        Name = "ImageBoxDesignForm";
        Text = "ImageBoxSurface — Design Surface";
        ((System.ComponentModel.ISupportInitialize)propertyGrid1).EndInit();
        tableLayoutPanel1.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel tableLayoutPanel1;
    private ImageBox imageBox1;
    private ImageBoxEditorHost imageBoxEditorHost1;
    private PropertyGrid propertyGrid1;
}
