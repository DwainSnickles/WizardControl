using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Windows.Forms;

namespace WizardControl.Controls
{
    /// <summary>
    /// The live shape editor behind the designer's "Edit Shape…" verb: a copy of
    /// the control with its handles switched on, so dragging runs exactly the
    /// code that works at run time. OK copies the six shape values back to the
    /// designed control; nothing is written until then, so Cancel really is a
    /// cancel.
    /// </summary>
    internal sealed class ShapeEditorDialog : Form
    {
        private readonly ImageBoxSurface _source;
        private readonly ImageBoxSurface _preview = new();
        private readonly Label _readout = new();

        public ShapeEditorDialog(ImageBoxSurface source)
        {
            _source = source;

            Text = "ImageBox — Shape";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(660, 520);
            MinimumSize = new Size(460, 380);
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Segoe UI", 9F);
            ShowIcon = false;
            MinimizeBox = false;
            MaximizeBox = false;

            var hint = new Label
            {
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(12, 0, 12, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(148, 163, 184),
                Text = "Drag the lettered handles: D top height, F side width, " +
                       "A / C / G corner radii, E the intersection."
            };

            _readout.Dock = DockStyle.Bottom;
            _readout.Height = 26;
            _readout.Padding = new Padding(12, 0, 0, 0);
            _readout.TextAlign = ContentAlignment.MiddleLeft;
            _readout.ForeColor = Color.FromArgb(56, 189, 248);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10, 7, 10, 7)
            };

            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 92 };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 92 };
            var reset = new Button { Text = "Reset", Width = 92 };
            reset.Click += (_, _) => CopyFrom(_source);

            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(reset);

            AcceptButton = ok;
            CancelButton = cancel;

            _preview.Dock = DockStyle.Fill;
            _preview.BackColor = source.BackColor;
            _preview.ShowHandles = true;
            // The designer already resizes the selected control with its own
            // border, so this editor leaves the two whole-control handles out.
            _preview.ShowSizeHandles = false;
            _preview.Content = ImageBoxContent.None;
            _preview.GeometryChanged += (_, _) => UpdateReadout();

            CopyFrom(source);

            var canvas = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = BackColor
            };
            canvas.Controls.Add(_preview);

            Controls.Add(canvas);
            Controls.Add(hint);
            Controls.Add(_readout);
            Controls.Add(buttons);
        }

        /// <summary>
        /// Writes the edited shape back to the designed component. The target
        /// is the component the designer is editing — the surface itself, or a
        /// composite host whose forwarded properties carry the same names — so
        /// the change notifications land on the component the form serialises.
        /// </summary>
        public void ApplyTo(IComponent target, IComponentChangeService? changes)
        {
            Set(target, changes, nameof(ImageBoxSurface.TopHeight), _preview.TopHeight);
            Set(target, changes, nameof(ImageBoxSurface.SideWidth), _preview.SideWidth);
            Set(target, changes, nameof(ImageBoxSurface.TopRightRadius), _preview.TopRightRadius);
            Set(target, changes, nameof(ImageBoxSurface.TopSectionBottomRightRadius),
                _preview.TopSectionBottomRightRadius);
            Set(target, changes, nameof(ImageBoxSurface.BottomRightRadius), _preview.BottomRightRadius);
            Set(target, changes, nameof(ImageBoxSurface.InsideRadius), _preview.InsideRadius);
        }

        /// <summary>
        /// One property write, wrapped in the change notifications the designer
        /// needs to record an undo step and mark the form modified.
        /// </summary>
        private static void Set(
            IComponent target,
            IComponentChangeService? changes,
            string name,
            int value)
        {
            PropertyDescriptor? property = TypeDescriptor.GetProperties(target)[name];

            if (property is null || property.GetValue(target) is not int current || current == value)
                return;

            changes?.OnComponentChanging(target, property);
            property.SetValue(target, value);
            changes?.OnComponentChanged(target, property, current, value);
        }

        private void CopyFrom(ImageBoxSurface source)
        {
            _preview.TopHeight = source.TopHeight;
            _preview.SideWidth = source.SideWidth;
            _preview.TopRightRadius = source.TopRightRadius;
            _preview.TopSectionBottomRightRadius = source.TopSectionBottomRightRadius;
            _preview.BottomRightRadius = source.BottomRightRadius;
            _preview.InsideRadius = source.InsideRadius;

            UpdateReadout();
        }

        private void UpdateReadout() =>
            _readout.Text =
                $"TopHeight {_preview.TopHeight}    SideWidth {_preview.SideWidth}    " +
                $"TopRight {_preview.TopRightRadius}    TopSection {_preview.TopSectionBottomRightRadius}    " +
                $"BottomRight {_preview.BottomRightRadius}    Inside {_preview.InsideRadius}";
    }
}
