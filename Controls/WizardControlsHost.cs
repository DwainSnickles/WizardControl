using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace WizardControl.Controls
{
    /// <summary>
    /// The gallery host for the ImageBox stack: the L-shaped surface with its
    /// A-H drag handles on the left, the Surface editor (None / Color / Image
    /// plus the panel that matches) in the middle, and a
    /// <see cref="PropertyGrid"/> holding every design-time property on the
    /// right.
    ///
    /// The layout is built in code rather than by the designer, so the control
    /// can be dropped on a form and still show the whole stack without
    /// serialising the three children into that form.
    /// </summary>
    public class WizardControlsHost : UserControl
    {
        private const int EditorWidth = 460;
        private const int GridWidth = 240;

        private readonly ImageBox _surface = new();
        private readonly ImageBoxEditorHost _editor = new();
        private readonly PropertyGrid _grid = new();

        /// <summary>
        /// Coalesces the refresh storm a handle drag produces: the grid is
        /// refreshed once, 150 ms after the last geometry or settings change.
        /// </summary>
        private readonly System.Windows.Forms.Timer _gridRefresh =
            new() { Interval = 150 };

        public WizardControlsHost()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(226, 232, 240);
            Size = new Size(987, 561);

            // The surface runs a drag on its own handles, so they have to be
            // offered here: this is the running-app view, not a design surface.
            _surface.Dock = DockStyle.Fill;
            _surface.Margin = new Padding(8);
            _surface.MinimumSize = new Size(180, 140);
            _surface.ShowHandles = true;

            _editor.Dock = DockStyle.Fill;
            _editor.Margin = new Padding(0, 8, 8, 8);
            _editor.TargetImageBox = _surface;

            _grid.Dock = DockStyle.Fill;
            _grid.Margin = new Padding(0, 8, 8, 8);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = BackColor,
                Margin = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, EditorWidth));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, GridWidth));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            layout.Controls.Add(_surface, 0, 0);
            layout.Controls.Add(_editor, 1, 0);
            layout.Controls.Add(_grid, 2, 0);

            Controls.Add(layout);

            // The designer must not hold a live object in the grid, or it
            // would try to serialise the surface into the hosting form.
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            _grid.SelectedObject = _surface;

            _gridRefresh.Tick += (_, _) =>
            {
                _gridRefresh.Stop();
                _grid.Refresh();
            };

            _surface.ContentChanged += (_, _) => _grid.Refresh();
            _surface.ImageChanged += (_, _) => _grid.Refresh();
            _surface.GeometryChanged += (_, _) => RestartGridRefresh();
            _surface.SettingsChanged += (_, _) => RestartGridRefresh();
        }

        private void RestartGridRefresh()
        {
            _gridRefresh.Stop();
            _gridRefresh.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            _gridRefresh.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _gridRefresh.Stop();
                _gridRefresh.Dispose();
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// The ImageBox this host carries. The PropertyGrid is bound to it,
        /// and an outside form can load/clear pictures through it.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImageBox Surface => _surface;

        /// <summary>The Surface editor stack (None / Color / Image panels).</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImageBoxEditorHost Editor => _editor;
    }
}
