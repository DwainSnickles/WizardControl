using System;
using System.ComponentModel;
using System.Windows.Forms;
using WizardControl.Controls;

namespace WizardControl;

/// <summary>
/// The built-in design surface for <see cref="ImageBoxSurface"/>: the control with
/// its drag handles, a <see cref="PropertyGrid"/> docked on the right for
/// every design-time property, and the editor the control hosts in the notch
/// of the L. That editor is a child of the <see cref="ImageBoxSurface"/> itself, so
/// this form only has to place the one control: the group box, the radios and
/// the editor panels come with it, in the Visual Studio designer as well.
/// Consumers can also show this form themselves to get that same surface.
/// </summary>
[ToolboxItem(false)]
public partial class ImageBoxDesignForm : Form
{
    public ImageBoxDesignForm()
    {
        InitializeComponent();


    }
}
