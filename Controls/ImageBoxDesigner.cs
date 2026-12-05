using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace WizardControl.Controls
{
    /// <summary>
    /// Design-time support for <see cref="ImageBoxSurface"/>. The control already paints
    /// its lettered handles on the design surface, but the Visual Studio design
    /// surface takes every mouse press for selecting and moving the component, so
    /// the handles can never be dragged there directly (that needs an adorner
    /// overlay). Instead this designer adds an "Edit Shape…" verb that opens
    /// <see cref="ShapeEditorDialog"/>: a live copy of the control where the same
    /// drag code runs, written back to the component through the change service
    /// so the designer can undo it and serialize it into the form.
    /// </summary>
    internal sealed class ImageBoxDesigner : ControlDesigner
    {
        private DesignerVerbCollection? _verbs;

        protected override bool GetHitTest(Point point)
        {
            ImageBoxSurface? box = SurfaceOf(Component);

            if (box is not null)
            {
                Point clientPoint = box.PointToClient(point);

                if (box.IsDesignHandleAt(clientPoint))
                    return true;
            }

            return base.GetHitTest(point);
        }

        /// <summary>
        /// The surface a designer hit-test or verb acts on: the child surface
        /// when the dropped component is the gallery <see cref="ImageBox"/>, or
        /// the component itself when it is a bare surface.
        /// </summary>
        private static ImageBoxSurface? SurfaceOf(IComponent? component) =>
            component switch
            {
                ImageBox gallery => gallery.Surface,
                ImageBoxSurface surface => surface,
                _ => null
            };

        public override DesignerVerbCollection Verbs
        {
            get
            {
                _verbs ??= new DesignerVerbCollection
                {
                    new DesignerVerb("Edit Shape…", OnEditShape)
                };

                return _verbs;
            }
        }

        private void OnEditShape(object? sender, EventArgs e)
        {
            if (SurfaceOf(Component) is not { } box)
                return;

            using var editor = new ShapeEditorDialog(box);

            if (editor.ShowDialog() != DialogResult.OK)
                return;

            editor.ApplyTo(
                box,
                GetService(typeof(IComponentChangeService)) as IComponentChangeService);
        }
    }
}
