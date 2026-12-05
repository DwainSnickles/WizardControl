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
    /// In the Visual Studio designer all three columns are shown, so the whole
    /// stack can be set up in place. When the application runs the editor
    /// columns are hidden and only the surface is left, so a dropped host is
    /// the L design itself.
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
        private readonly TableLayoutPanel _layout = new();

        /// <summary>
        /// True while the editor columns are on screen: always in a designer
        /// host, never in a running application. Starts true because the
        /// layout below is built with all three columns.
        /// </summary>
        private bool _showsEditors = true;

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

            _layout.Dock = DockStyle.Fill;
            _layout.ColumnCount = 3;
            _layout.RowCount = 1;
            _layout.BackColor = BackColor;
            _layout.Margin = new Padding(0);
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, EditorWidth));
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, GridWidth));
            _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _layout.Controls.Add(_surface, 0, 0);
            _layout.Controls.Add(_editor, 1, 0);
            _layout.Controls.Add(_grid, 2, 0);

            Controls.Add(_layout);

            ApplyMode();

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

        /// <summary>
        /// True while the host is being shown by a designer. A nested control
        /// reports <see cref="Control.DesignMode"/> as false until its parent
        /// or site is assigned, so this is re-checked once the host is parented
        /// (see <see cref="OnParentChanged"/> and <see cref="OnLoad"/>).
        /// </summary>
        private bool DesignSurface
        {
            get
            {
                if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                {
                    return true;
                }

                for (Control? host = Parent; host is not null; host = host.Parent)
                {
                    if (host.Site is { DesignMode: true })
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Designer: surface plus both editor columns. Running app: the surface
        /// alone, docked over the whole host.
        /// </summary>
        private void ApplyMode()
        {
            bool designTime = DesignSurface;
            if (designTime == _showsEditors)
            {
                return;
            }

            _showsEditors = designTime;
            _editor.Visible = designTime;
            _grid.Visible = designTime;
            _layout.ColumnStyles[1].Width = designTime ? EditorWidth : 0f;
            _layout.ColumnStyles[2].Width = designTime ? GridWidth : 0f;
        }

        private void RestartGridRefresh()
        {
            _gridRefresh.Stop();
            _gridRefresh.Start();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            ApplyMode();
        }

        protected override void OnLoad(EventArgs e)
        {
            ApplyMode();
            base.OnLoad(e);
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
