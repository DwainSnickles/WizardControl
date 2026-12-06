using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;

namespace WizardControl.Controls
{
    /// <summary>
    /// Design-time support for an <see cref="ImageBox"/> dropped on a form, or
    /// inside a <see cref="WizardControlsHost"/> container.
    ///
    /// It is a plain <see cref="ControlDesigner"/>, not a
    /// <see cref="DocumentDesigner"/>: a document designer is the root of a
    /// design surface and is only correct for a control opened as its own
    /// document. Instantiating one for a child control makes it try to install
    /// the root services a second time and the designer refuses to create the
    /// component, which is the "does not have a site" error Visual Studio
    /// shows when such a control is dragged from the toolbox.
    ///
    /// <see cref="ImageBox"/> names this designer next to
    /// <see cref="ImageBoxDesigner"/>, so the designer host picks by role: the
    /// document designer when the control is a design root, this one when it
    /// is a child.
    ///
    /// <see cref="GetHitTest"/> lets a press that lands on an A-H handle reach
    /// the control, which is what makes the handles draggable in the designer
    /// instead of the press being taken as a move of the whole control. The
    /// verbs move the same handles from the menu, and "Edit Shape…" opens the
    /// live shape editor.
    /// </summary>
    public sealed class ImageBoxChildDesigner : ControlDesigner
    {
        private DesignerVerbCollection? _verbs;

        private Adorner? _glyphAdorner;

        /// <summary>
        /// Puts the badges on the design surface's adorner window, which always
        /// receives the mouse: the drag then belongs to the surface instead of
        /// depending on this control being sent the messages.
        /// </summary>
        private static void Log(string message)
        {
            try
            {
                System.IO.File.AppendAllText(
                    @"E:\Github Repos\designer-probe\designer-log.txt",
                    $"{DateTime.Now:HH:mm:ss.fff} {message}\n");
            }
            catch { }
        }

        public override void Initialize(IComponent component)
        {
            base.Initialize(component);

            var bs = GetService(typeof(BehaviorService)) as BehaviorService;
            Log($"ChildDesigner.Initialize component={component?.GetType().Name} behaviorService={(bs == null ? "NULL" : "ok")}");
            _glyphAdorner = DesignerHandleGlyphs.Attach(bs, ImageBoxDesigner.SurfaceOf(component));
            Log($"  adorner={( _glyphAdorner == null ? "null" : "attached")}");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DesignerHandleGlyphs.Detach(
                    GetService(typeof(BehaviorService)) as BehaviorService,
                    _glyphAdorner);

                _glyphAdorner = null;
            }

            base.Dispose(disposing);
        }

        protected override bool GetHitTest(Point point) =>
            ImageBoxDesigner.IsHandleHit(Component, point) || base.GetHitTest(point);

        public override DesignerVerbCollection Verbs
        {
            get
            {
                Log("ChildDesigner.Verbs queried");
                return _verbs ??= ImageBoxDesigner.CreateVerbs(Component, ImageBoxDesigner.SurfaceOf(Component));
            }
        }
    }
}
