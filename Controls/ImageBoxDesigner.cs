using System;
using System.ComponentModel.Design;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace WizardControl.Controls
{
    /// <summary>
    /// Design-time support for <see cref="ImageBox"/>. The control already paints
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
            if (Component is ImageBox box)
            {
                Point clientPoint = box.PointToClient(point);

                if (box.IsDesignHandleAt(clientPoint))
                    return true;
            }

            return base.GetHitTest(point);
        }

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
            if (Component is not ImageBox box)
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
