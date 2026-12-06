using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;

namespace WizardControl.Controls
{
    /// <summary>
    /// Design-time support for the <see cref="WizardControlsHost"/> gallery.
    ///
    /// A <see cref="ParentControlDesigner"/> for two reasons: on the host's
    /// OWN design surface its children — the surface, the editor stack and the
    /// property grid — are real components that can be selected, moved and
    /// re-serialized into <c>WizardControlsHost.Designer.cs</c>; and on a
    /// consumer's form it lets galleries be dropped inside the host as well.
    ///
    /// The A–H verbs and "Edit Shape…" are offered from the host and act on
    /// the first gallery inside. B and H resize the host itself (the surface
    /// is docked and has no size of its own to serialise); the other letters
    /// nudge the surface, whose change notifications land on whichever
    /// component is sited — the surface on the host's own design surface, the
    /// host on a consumer's form.
    /// </summary>
    public sealed class WizardControlsHostDesigner : ParentControlDesigner
    {
        private Adorner? _glyphAdorner;
        private ImageBoxSurface? _glyphSurface;

        /// <summary>
        /// Keeps the badges of the gallery inside the host on the design
        /// surface's adorner window, re-aimed as children come and go.
        /// </summary>
        public override void Initialize(IComponent component)
        {
            base.Initialize(component);
            SyncGlyphs();

            if (Control is { } host)
            {
                host.ControlAdded += OnHostControlChanged;
                host.ControlRemoved += OnHostControlChanged;
            }
        }

        private void OnHostControlChanged(object? sender, ControlEventArgs e) => SyncGlyphs();

        /// <summary>
        /// Keeps exactly one adorner attached, aimed at the gallery currently
        /// inside the host. The inner gallery has its own designer, which
        /// attaches the same glyphs — the shared adorner makes that a no-op
        /// rather than a duplicate.
        /// </summary>
        private void SyncGlyphs()
        {
            ImageBoxSurface? surface = ImageBoxDesigner.FindSurface(Control);
            if (ReferenceEquals(surface, _glyphSurface))
            {
                return;
            }

            BehaviorService? behavior = GetService(typeof(BehaviorService)) as BehaviorService;
            DesignerHandleGlyphs.Detach(behavior, _glyphAdorner);
            _glyphAdorner = DesignerHandleGlyphs.Attach(behavior, surface);
            _glyphSurface = surface;
        }

        // Not cached: the gallery inside can be dropped, moved or removed, and
        // the verbs have to follow whatever surface is there when asked.
        public override DesignerVerbCollection Verbs
        {
            get
            {
                ImageBoxSurface? surface = ImageBoxDesigner.FindSurface(Control);

                // "Edit Shape…" writes through the component that is actually
                // sited: the surface on the host's own design surface, the
                // host on a consumer's form.
                IComponent? editTarget = surface is { Site: not null } ? surface : Component;

                return ImageBoxDesigner.CreateVerbs(editTarget, surface, Verb);
            }
        }

        /// <summary>
        /// Routes a handle verb: B and H resize the whole host (the inner
        /// surface is docked and has no size of its own to serialise), every
        /// other letter nudges the surface.
        /// </summary>
        private void Verb(string label, int step)
        {
            if (Component is not WizardControlsHost host)
            {
                return;
            }

            switch (label)
            {
                case "B": host.NudgeWidth(step); return;
                case "H": host.NudgeHeight(step); return;
                default: host.Surface.NudgeHandle(label, step); return;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DesignerHandleGlyphs.Detach(
                    GetService(typeof(BehaviorService)) as BehaviorService,
                    _glyphAdorner);

                _glyphAdorner = null;
                _glyphSurface = null;

                if (Control is { } host)
                {
                    host.ControlAdded -= OnHostControlChanged;
                    host.ControlRemoved -= OnHostControlChanged;
                }
            }

            base.Dispose(disposing);
        }
    }
}
