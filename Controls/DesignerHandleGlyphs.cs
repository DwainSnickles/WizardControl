using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;

namespace WizardControl.Controls
{
    /// <summary>
    /// One A–H badge, offered to a design host as an adorner glyph.
    ///
    /// A glyph lives on the design surface's adorner window, so that window —
    /// not the control — receives the press, the moves and the cursor. That is
    /// what makes a handle draggable in Visual Studio: a design host only
    /// forwards mouse messages it decides to forward, so a drag that starts on
    /// the badge but ends up over the form never came back to the control.
    /// With a glyph, the surface keeps the mouse for the whole gesture, and
    /// <see cref="GetHitTest"/> is what puts the resize cursor on the badge.
    ///
    /// The glyph draws nothing: the control paints its own lettered badges, and
    /// the glyph only covers the same spot to catch the mouse.
    /// </summary>
    internal sealed class HandleGlyph : Glyph
    {
        /// <summary>Half the hot spot, in pixels, around the badge centre.</summary>
        private const int HitRadius = 8;

        private readonly ImageBoxSurface _surface;
        private readonly BehaviorService _behavior;

        public HandleGlyph(ImageBoxSurface surface, string label, BehaviorService behavior, Behavior drag)
            : base(drag)
        {
            _surface = surface;
            _behavior = behavior;
            Label = label;
        }

        /// <summary>The letter this badge moves, A–H.</summary>
        public string Label { get; }

        /// <summary>
        /// The badge's current spot, in the adorner window's coordinates, so the
        /// hot spot follows the handle as it is dragged or the control is moved.
        /// </summary>
        public override Rectangle Bounds
        {
            get
            {
                try
                {
                    Point origin = _behavior.ControlToAdornerWindow(_surface);
                    Point badge = _surface.BadgePoint(Label);

                    // Empty means the surface does not offer this handle —
                    // e.g. the size badges a docked surface hides — so the
                    // glyph must not leave a dead hot spot behind.
                    if (badge == Point.Empty)
                    {
                        return Rectangle.Empty;
                    }

                    return new Rectangle(
                        origin.X + badge.X - HitRadius,
                        origin.Y + badge.Y - HitRadius,
                        HitRadius * 2,
                        HitRadius * 2);
                }
                catch (InvalidOperationException)
                {
                    // The control has no window yet (or no longer has one).
                    return Rectangle.Empty;
                }
            }
        }

        /// <summary>
        /// Answers the surface's hit test. A cursor here means "the mouse is on
        /// this badge": it shows it and makes this glyph's behavior the active
        /// one, which is how the drag starts.
        /// </summary>
        public override Cursor? GetHitTest(Point p) =>
            Bounds.Contains(p) ? _surface.HandleCursor(Label) : null;

        /// <summary>
        /// Draws the badge on the adorner layer. The control paints its own
        /// badges too, but the adorner copy is what stays visible and grabbable
        /// on every design surface — this is the same trick the original
        /// working designer used.
        /// </summary>
        public override void Paint(PaintEventArgs pe)
        {
            Rectangle hit = Bounds;
            if (hit.IsEmpty)
            {
                return;
            }

            // 9x9 badge centred on the 16x16 hit rect.
            var box = new Rectangle(
                hit.X + (hit.Width - 9) / 2,
                hit.Y + (hit.Height - 9) / 2,
                9,
                9);

            using var fill = new SolidBrush(Color.FromArgb(215, 16, 20, 28));
            using var border = new Pen(Color.FromArgb(235, 120, 190, 255));
            using var text = new SolidBrush(Color.FromArgb(240, 226, 240, 255));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            pe.Graphics.FillRectangle(fill, box);
            pe.Graphics.DrawRectangle(border, box);
            pe.Graphics.DrawString(Label, ImageBoxSurface.LabelFont, text, box, format);
        }
    }

    /// <summary>
    /// Runs an A–H drag from the messages the design surface sends the adorner
    /// window, and hands the positions to the control in its own coordinates.
    /// </summary>
    internal sealed class HandleGlyphBehavior : Behavior
    {
        private readonly ImageBoxSurface _surface;
        private readonly BehaviorService _behavior;
        private bool _captured;

        public HandleGlyphBehavior(ImageBoxSurface surface, BehaviorService behavior)
        {
            _surface = surface;
            _behavior = behavior;
        }

        /// <summary>Adorner-window point → the control's client point.</summary>
        private Point ToClient(Point adornerPoint) =>
            _surface.PointToClient(_behavior.AdornerWindowPointToScreen(adornerPoint));

        public override bool OnMouseDown(Glyph? g, MouseButtons button, Point mouseLoc)
        {
            if (button != MouseButtons.Left || g is not HandleGlyph glyph)
            {
                return false;
            }

            if (!_surface.TryBeginHandleDrag(glyph.Label, ToClient(mouseLoc)))
            {
                return false;
            }

            // Take the mouse for the whole gesture: without capture the
            // adorner window only sends moves while the pointer is over this
            // glyph, so the drag would die a few pixels in. This is what the
            // original working designer did.
            _behavior.PushCaptureBehavior(this);
            _captured = true;
            return true;
        }

        public override bool OnMouseMove(Glyph? g, MouseButtons button, Point mouseLoc)
        {
            if (!_surface.IsDragging)
            {
                return false;
            }

            // A move with the button already up means the capture was lost
            // somewhere the surface did not report; close the drag here.
            if ((button & MouseButtons.Left) == 0)
            {
                Release();
                return true;
            }

            _surface.ContinueHandleDrag(ToClient(mouseLoc));
            return true;
        }

        public override bool OnMouseUp(Glyph? g, MouseButtons button)
        {
            if (!_surface.IsDragging && !_captured)
            {
                return false;
            }

            Release();
            return true;
        }

        private void Release()
        {
            _surface.EndHandleDrag();

            if (_captured)
            {
                _behavior.PopBehavior(this);
                _captured = false;
            }
        }
    }

    /// <summary>
    /// The adorner a designer adds to a design surface for the badges. One
    /// adorner serves every designer that targets the same surface — the
    /// gallery's own designer and the host container's designer would
    /// otherwise each paint a second, identical set of glyphs.
    /// </summary>
    internal static class DesignerHandleGlyphs
    {
        /// <summary>The bookkeeping that lets designers share one adorner.</summary>
        private sealed class Attachment
        {
            public required Adorner Adorner { get; init; }
            public required ImageBoxSurface Surface { get; init; }
            public required BehaviorService Service { get; init; }
            public int References { get; set; }
        }

        private static readonly System.Runtime.CompilerServices
            .ConditionalWeakTable<ImageBoxSurface, Attachment> BySurface = new();

        private static readonly System.Runtime.CompilerServices
            .ConditionalWeakTable<Adorner, Attachment> ByAdorner = new();

        /// <summary>
        /// Adds one glyph per letter to the design surface's adorner window and
        /// returns the adorner, or null when the surface has no behavior
        /// service. Repeated calls for the same surface on the same design
        /// surface share one adorner; each caller must pair its
        /// <see cref="Attach"/> with a <see cref="Detach"/>.
        /// </summary>
        public static Adorner? Attach(BehaviorService? behavior, ImageBoxSurface? box)
        {
            if (behavior is null || box is null)
            {
                return null;
            }

            if (BySurface.TryGetValue(box, out Attachment? existing) &&
                ReferenceEquals(existing.Service, behavior))
            {
                existing.References++;
                return existing.Adorner;
            }

            var adorner = new Adorner();
            var drag = new HandleGlyphBehavior(box, behavior);

            foreach (char label in "ABCDEFGH")
            {
                adorner.Glyphs.Add(new HandleGlyph(box, label.ToString(), behavior, drag));
            }

            behavior.Adorners.Add(adorner);

            var attachment = new Attachment
            {
                Adorner = adorner,
                Surface = box,
                Service = behavior,
                References = 1
            };

            BySurface.Remove(box);
            BySurface.Add(box, attachment);
            ByAdorner.Add(adorner, attachment);
            return adorner;
        }

        /// <summary>Takes the adorner off the design surface again.</summary>
        public static void Detach(BehaviorService? behavior, Adorner? adorner)
        {
            if (behavior is null || adorner is null ||
                !ByAdorner.TryGetValue(adorner, out Attachment? attachment) ||
                !ReferenceEquals(attachment.Service, behavior))
            {
                return;
            }

            if (--attachment.References > 0)
            {
                return;
            }

            behavior.Adorners.Remove(adorner);
            ByAdorner.Remove(adorner);

            if (BySurface.TryGetValue(attachment.Surface, out Attachment? current) &&
                ReferenceEquals(current, attachment))
            {
                BySurface.Remove(attachment.Surface);
            }
        }
    }
}
