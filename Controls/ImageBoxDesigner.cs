using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;

namespace WizardControl.Controls
{
    /// <summary>
    /// Design-time support for a control opened as its own document. The
    /// gallery types are <see cref="ImageBoxSurface"/>s (<see cref="ImageBox"/>
    /// is one), so this is the design view of the L itself, handles and all.
    ///
    /// It is a <see cref="DocumentDesigner"/> because that is what a root
    /// designer has to be: it builds the design view whose content is selected
    /// and moved with the mouse. It must not be used for a control dropped on
    /// a form — a document designer installs the root services, and a second
    /// one on the same surface fails to create the component. A dropped
    /// gallery therefore gets <see cref="ImageBoxChildDesigner"/>, and a
    /// <see cref="WizardControlsHost"/> gets
    /// <see cref="WizardControlsHostDesigner"/>; the verbs and helpers below
    /// are shared by all three.
    ///
    /// Every lettered handle also has a verb, so the shape can be moved from
    /// the designer's menu — one click, one step — and "Edit Shape…" opens
    /// <see cref="ShapeEditorDialog"/>, a live copy of the control where the
    /// drag code runs. Both write through the change service, so they undo and
    /// serialize exactly like a drag.
    /// </summary>
    public sealed class ImageBoxDesigner : DocumentDesigner
    {
        /// <summary>
        /// The lettered handles, what each one moves and the step its verb
        /// takes. Each step matches the direction a drag of that handle goes.
        /// </summary>
        private static readonly (string Label, string Name, int Step)[] HandleSteps =
        {
            ("A", "top-right radius", 4),
            ("B", "width", 8),
            ("C", "top lower radius", 4),
            ("D", "top height", 8),
            ("E", "notch", 8),
            ("F", "side width", 8),
            ("G", "bottom radius", 4),
            ("H", "height", 8)
        };

        private DesignerVerbCollection? _verbs;

        private Adorner? _glyphAdorner;

        /// <summary>
        /// Puts the badges on the design surface's adorner window. That window
        /// is the one place the mouse is always delivered, whether or not the
        /// host forwards messages to this control, so the handles drag and show
        /// their cursors there.
        /// </summary>
        public override void Initialize(IComponent component)
        {
            base.Initialize(component);

            _glyphAdorner = DesignerHandleGlyphs.Attach(
                GetService(typeof(BehaviorService)) as BehaviorService,
                SurfaceOf(component));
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
            IsHandleHit(Component, point) || base.GetHitTest(point);

        public override DesignerVerbCollection Verbs =>
            _verbs ??= CreateVerbs(Component, SurfaceOf(Component));

        /// <summary>
        /// The verbs every designer of a gallery offers: one per lettered
        /// handle, then the shape editor.
        /// </summary>
        internal static DesignerVerbCollection CreateVerbs(
            IComponent? component,
            ImageBoxSurface? box,
            Action<string, int>? verb = null)
        {
            var verbs = new DesignerVerbCollection();

            foreach ((string label, string name, int step) in HandleSteps)
            {
                verbs.Add(new DesignerVerb(
                    $"{label}: {name} +{step}",
                    (_, _) =>
                    {
                        if (verb is not null)
                            verb(label, step);
                        else
                            box?.NudgeHandle(label, step);
                    }));
            }

            verbs.Add(new DesignerVerb("Edit Shape…", (_, _) => EditShape(box, component)));
            return verbs;
        }

        /// <summary>
        /// The surface a designer acts on: the component itself when it is an
        /// <see cref="ImageBoxSurface"/>, otherwise the first
        /// <see cref="ImageBox"/> found beneath the component's control.
        /// </summary>
        internal static ImageBoxSurface? SurfaceOf(IComponent? component) =>
            component as ImageBoxSurface
            ?? (component as Control is { } control ? FindSurface(control) : null);

        /// <summary>The first gallery found in <paramref name="root"/>'s children.</summary>
        internal static ImageBoxSurface? FindSurface(Control? root)
        {
            if (root is null)
            {
                return null;
            }

            foreach (Control child in root.Controls)
            {
                if (child is ImageBoxSurface surface)
                {
                    return surface;
                }

                if (FindSurface(child) is { } nested)
                {
                    return nested;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether <paramref name="point"/> is part of the surface the control
        /// should handle itself. That is the whole painted L, not only the
        /// badges: the design host forwards a mouse move only where this says
        /// yes, so a drag would stop as soon as the pointer left the badge. The
        /// design host documents screen coordinates; a host that hands the
        /// point through in client space is handled too.
        /// </summary>
        internal static bool IsHandleHit(IComponent? component, Point point) =>
            SurfaceOf(component) is { } box && IsHandleHit(box, point);

        /// <summary>
        /// Whether <paramref name="point"/> is live for the surface: a handle,
        /// the painted L, or anywhere at all while a drag is running.
        /// </summary>
        internal static bool IsHandleHit(ImageBoxSurface box, Point point)
        {
            if (box.IsDragging)
            {
                return true;
            }

            Point client = box.PointToClient(point);

            if (!box.ClientRectangle.Contains(client) && box.ClientRectangle.Contains(point))
            {
                client = point;
            }

            return box.IsDesignHandleAt(client) || box.ContainsShapePoint(client);
        }

        /// <summary>Opens the shape editor for the surface.</summary>
        internal static void EditShape(IComponent? component) => EditShape(SurfaceOf(component), component);

        private static void EditShape(ImageBoxSurface? box, IComponent? component)
        {
            if (box is null)
            {
                return;
            }

            using var editor = new ShapeEditorDialog(box);

            if (editor.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            editor.ApplyTo(
                component ?? box!,
                component?.Site?.GetService(typeof(IComponentChangeService)) as IComponentChangeService);
        }
    }
}
