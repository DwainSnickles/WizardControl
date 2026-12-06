using System;
using System.ComponentModel;
using System.Windows.Forms;
using WizardControl.Controls;

namespace WizardControl;

/// <summary>
/// The built-in design surface for the gallery: the L-shaped
/// <see cref="ImageBox"/>, the editor stack (None / Color / Image) and a
/// <see cref="PropertyGrid"/> sit directly on this form — every panel is a real
/// component, so all of them are selectable in the designer and the A–H verbs
/// work on the surface.
///
/// In the Visual Studio designer all three columns are shown. When the form
/// runs, the editor columns collapse and only the L is left, matching how the
/// gallery behaves inside a consumer's application.
/// </summary>
[ToolboxItem(false)]
public partial class ImageBoxDesignForm : Form
{
    public ImageBoxDesignForm()
    {
        InitializeComponent();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        propertyGrid1.SelectedObject = imageBox1;

        imageBoxEditorHost1.Visible = false;
        propertyGrid1.Visible = false;
        tableLayoutPanel1.ColumnStyles[1].Width = 0f;
        tableLayoutPanel1.ColumnStyles[2].Width = 0f;
    }
}
