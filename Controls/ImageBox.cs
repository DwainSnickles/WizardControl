using System.ComponentModel;
using System.ComponentModel.Design;

namespace WizardControl.Controls
{
    /// <summary>
    /// The gallery: the L-shaped surface itself, where the A–H handles resize
    /// the arms and the corner radii. There is no child surface inside it —
    /// the control is the L — so a designer that hands mouse input to the
    /// sited control hands it to the same code that draws the handles.
    ///
    /// It carries no editor panels and no property grid. The colour and
    /// picture editors are ordinary controls (<see cref="ColorsEditor"/> and
    /// <see cref="ImageBoxImageEditor"/>) that can be dropped on the form
    /// beside it, and everything they edit is a design-time property here, so
    /// the Properties window does the same job.
    ///
    /// This is the control in the toolbox: drop it on a form, or into a
    /// <see cref="WizardControlsHost"/> container. Both designers are declared
    /// here so the designer host can pick by role:
    /// <see cref="ImageBoxDesigner"/> builds the design view of this control as
    /// its own document, and <see cref="ImageBoxChildDesigner"/> is the
    /// child-safe one an instance dropped on a form gets, since a document
    /// designer cannot be used for a root's child.
    /// </summary>
    [Designer(typeof(ImageBoxDesigner), typeof(IRootDesigner))]
    [Designer(typeof(ImageBoxChildDesigner))]
    [ToolboxItem(true)]
    public class ImageBox : ImageBoxSurface
    {
        public ImageBox()
        {
            // Colour art out of the box, so the L shows the design and the
            // palette editor has something to edit.
            Content = ImageBoxContent.GeneratedColor;
        }

        /// <summary>
        /// The surface this control draws, which is the control itself. It is
        /// kept so code written against the old composite — where the L was a
        /// child — still compiles and reaches the same properties.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImageBoxSurface Surface => this;
    }
}
