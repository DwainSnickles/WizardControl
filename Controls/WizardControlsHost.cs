using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Windows.Forms;
using WizardControl.Services;

namespace WizardControl.Controls
{
    /// <summary>
    /// The control you drop on a form: the whole gallery in one — the
    /// L-shaped <see cref="ImageBox"/> surface with its A–H drag handles on the
    /// left, the editor stack (None / Color / Image radios over the matching
    /// panel) in the middle, and a <see cref="PropertyGrid"/> holding every
    /// design-time property on the right.
    ///
    /// In the Visual Studio designer all three columns are shown, so the whole
    /// stack can be set up in place. When the application runs the editor
    /// columns hide themselves and only the L is left, so a dropped control is
    /// the design itself — nothing to switch off by hand. The control can be
    /// sized down to a small square once the L is laid out, to get out of the
    /// way of the rest of the form.
    ///
    /// The layout lives in <c>WizardControlsHost.Designer.cs</c> — the
    /// control's own designer file — so the whole stack can be seen and edited
    /// on the host's own design surface. To a consumer's designer the children
    /// are implementation detail: they are created by this control's
    /// constructor, so the consumer's serializer never sees them. The gallery
    /// properties forward to <see cref="Surface"/>, so code and the designer
    /// talk to the control they dropped, not to a child — which is also what
    /// lets the A–H verbs and handle drags write back through this component's
    /// change service (<see cref="ImageBoxSurface.ChangeTarget"/>).
    /// </summary>
    [Designer(typeof(WizardControlsHostDesigner))]
    [ToolboxItem(true)]
    public partial class WizardControlsHost : UserControl
    {
        private const int EditorWidth = 460;
        private const int GridWidth = 240;

        /// <summary>
        /// True while the editor columns are on screen: always in a designer
        /// host, never in a running application. Starts true because the
        /// layout is built with all three columns.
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
            InitializeComponent();

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(226, 232, 240);
            Size = new Size(987, 561);
            MinimumSize = new Size(32, 32);

            // The surface runs a drag on its own handles, so they have to be
            // offered here: this is the running-app view, not a design surface.
            _surface.ShowHandles = true;
            // The surface fills this control, so it has no size of its own to
            // drag: the B and H badges are hidden and their verbs resize the
            // host instead (see NudgeWidth / NudgeHeight).
            _surface.ShowSizeHandles = false;

            // On a consumer's design surface the surface is no component of
            // the form that dropped this control, so designer notifications
            // for its properties are reported against this host instead,
            // whose forwarded properties are what the form serialises. When
            // the host itself is being designed the surface IS sited and
            // notifies itself (see ImageBoxSurface.NotifyTarget).
            _surface.ChangeTarget = this;

            ApplyMode();

            // The designer must not hold a live object in the grid, or it
            // would try to serialise the surface into the hosting form.
            // Binding the composite itself is what makes a designer edit
            // survive: the grid writes the forwarded properties, and the
            // form's own serializer reads them back off this control.
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            _grid.SelectedObject = this;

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
        /// The L-shaped surface inside this control. It is the design itself;
        /// everything on it is edited through this control's forwarded
        /// properties.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImageBoxSurface Surface => _surface;

        /// <summary>The Surface editor stack (None / Color / Image panels).</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImageBoxEditorHost Editor => _editor;

        /// <summary>Raised after any geometry change, from a drag or the designer.</summary>
        public event EventHandler? GeometryChanged
        {
            add => _surface.GeometryChanged += value;
            remove => _surface.GeometryChanged -= value;
        }

        /// <summary>Raised when the displayed source image is loaded, replaced, or cleared.</summary>
        public event EventHandler? ImageChanged
        {
            add => _surface.ImageChanged += value;
            remove => _surface.ImageChanged -= value;
        }

        /// <summary>Raised when a palette, filter, zoom or pan value changes.</summary>
        public event EventHandler? SettingsChanged
        {
            add => _surface.SettingsChanged += value;
            remove => _surface.SettingsChanged -= value;
        }

        /// <summary>Raised when <see cref="Content"/> changes.</summary>
        public event EventHandler? ContentChanged
        {
            add => _surface.ContentChanged += value;
            remove => _surface.ContentChanged -= value;
        }

        // =========================================================
        // GALLERY PROPERTIES — forwarded to the surface so code and the
        // designer talk to the control they dropped, not to a child.
        // =========================================================

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? SourceImage
        {
            get => _surface.SourceImage;
            set => _surface.SourceImage = value;
        }

        [Category("ImageBox")]
        [Description("Height of the top arm of the L.")]
        [DefaultValue(110)]
        public int TopHeight
        {
            get => _surface.TopHeight;
            set => _surface.TopHeight = value;
        }

        [Category("ImageBox")]
        [Description("Width of the side arm of the L.")]
        [DefaultValue(150)]
        public int SideWidth
        {
            get => _surface.SideWidth;
            set => _surface.SideWidth = value;
        }

        [Category("ImageBox")]
        [Description("Radius of handle A, the outer top-right corner.")]
        [DefaultValue(18)]
        public int TopRightRadius
        {
            get => _surface.TopRightRadius;
            set => _surface.TopRightRadius = value;
        }

        [Category("ImageBox")]
        [Description("Radius of handle C, the top section's lower-right corner.")]
        [DefaultValue(18)]
        public int TopSectionBottomRightRadius
        {
            get => _surface.TopSectionBottomRightRadius;
            set => _surface.TopSectionBottomRightRadius = value;
        }

        [Category("ImageBox")]
        [Description("Radius of handle E, the inside corner of the notch.")]
        [DefaultValue(18)]
        public int InsideRadius
        {
            get => _surface.InsideRadius;
            set => _surface.InsideRadius = value;
        }

        [Category("ImageBox")]
        [Description("Radius of handle G, the outer bottom-right corner.")]
        [DefaultValue(18)]
        public int BottomRightRadius
        {
            get => _surface.BottomRightRadius;
            set => _surface.BottomRightRadius = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge A's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeAOffset
        {
            get => _surface.BadgeAOffset;
            set => _surface.BadgeAOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge B's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeBOffset
        {
            get => _surface.BadgeBOffset;
            set => _surface.BadgeBOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge C's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeCOffset
        {
            get => _surface.BadgeCOffset;
            set => _surface.BadgeCOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge D's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeDOffset
        {
            get => _surface.BadgeDOffset;
            set => _surface.BadgeDOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge E's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeEOffset
        {
            get => _surface.BadgeEOffset;
            set => _surface.BadgeEOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge F's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeFOffset
        {
            get => _surface.BadgeFOffset;
            set => _surface.BadgeFOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge G's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeGOffset
        {
            get => _surface.BadgeGOffset;
            set => _surface.BadgeGOffset = value;
        }

        [Category("ImageBox")]
        [Description("Nudge applied to badge H's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeHOffset
        {
            get => _surface.BadgeHOffset;
            set => _surface.BadgeHOffset = value;
        }

        [Category("ImageBox")]
        [Description("Draws the lettered drag handles over the surface.")]
        [DefaultValue(false)]
        public bool ShowHandles
        {
            get => _surface.ShowHandles;
            set => _surface.ShowHandles = value;
        }

        [Category("ImageBox")]
        [Description("What the surface shows: None, generated Color art, or the loaded Image.")]
        [DefaultValue(ImageBoxContent.None)]
        public ImageBoxContent Content
        {
            get => _surface.Content;
            set => _surface.Content = value;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseGeneratedImage
        {
            get => _surface.UseGeneratedImage;
            set => _surface.UseGeneratedImage = value;
        }

        [Category("ImageBox")]
        [Description("How the generated palette is rendered.")]
        [DefaultValue(ColorArtMode.MixedColors)]
        public ColorArtMode GeneratedMode
        {
            get => _surface.GeneratedMode;
            set => _surface.GeneratedMode = value;
        }

        [Category("ImageBox")]
        [Description("Seed for the generated colour art; the same seed gives the same art.")]
        [DefaultValue(0)]
        public int GeneratedSeed
        {
            get => _surface.GeneratedSeed;
            set => _surface.GeneratedSeed = value;
        }

        [Category("ImageBox")]
        [Description("Comma-separated palette, up to five RRGGBB values.")]
        [DefaultValue("0B3D91,4CC9F0,A78BFA,F97316,EC4899")]
        public string GeneratedColors
        {
            get => _surface.GeneratedColors;
            set => _surface.GeneratedColors = value;
        }

        [Category("ImageBox")]
        [Description("Per-colour blend weights, 0-100, one per palette colour.")]
        [DefaultValue("")]
        public string GeneratedWeights
        {
            get => _surface.GeneratedWeights;
            set => _surface.GeneratedWeights = value;
        }

        [Category("ImageBox")]
        [Description("Brightness offset applied to the generated art.")]
        [DefaultValue(0)]
        public int GeneratedBrightness
        {
            get => _surface.GeneratedBrightness;
            set => _surface.GeneratedBrightness = value;
        }

        [Category("ImageBox")]
        [Description("Contrast offset applied to the generated art.")]
        [DefaultValue(0)]
        public int GeneratedContrast
        {
            get => _surface.GeneratedContrast;
            set => _surface.GeneratedContrast = value;
        }

        [Category("ImageBox")]
        [Description("Saturation offset applied to the generated art.")]
        [DefaultValue(0)]
        public int GeneratedSaturation
        {
            get => _surface.GeneratedSaturation;
            set => _surface.GeneratedSaturation = value;
        }

        [Category("ImageBox")]
        [Description("Sharpness applied to the generated art.")]
        [DefaultValue(0)]
        public int GeneratedSharpness
        {
            get => _surface.GeneratedSharpness;
            set => _surface.GeneratedSharpness = value;
        }

        [Category("ImageBox")]
        [Description("Blur applied to the generated art.")]
        [DefaultValue(0)]
        public int GeneratedBlur
        {
            get => _surface.GeneratedBlur;
            set => _surface.GeneratedBlur = value;
        }

        [Category("ImageBox")]
        [Description("Zoom of the generated art, 100 = fit.")]
        [DefaultValue(100)]
        public int GeneratedZoom
        {
            get => _surface.GeneratedZoom;
            set => _surface.GeneratedZoom = value;
        }

        [Category("ImageBox")]
        [Description("Horizontal pan of the generated art.")]
        [DefaultValue(0)]
        public int GeneratedPanX
        {
            get => _surface.GeneratedPanX;
            set => _surface.GeneratedPanX = value;
        }

        [Category("ImageBox")]
        [Description("Vertical pan of the generated art.")]
        [DefaultValue(0)]
        public int GeneratedPanY
        {
            get => _surface.GeneratedPanY;
            set => _surface.GeneratedPanY = value;
        }

        [Category("ImageBox")]
        [Description("Brightness offset applied to the loaded picture.")]
        [DefaultValue(0)]
        public int ImageBrightness
        {
            get => _surface.ImageBrightness;
            set => _surface.ImageBrightness = value;
        }

        [Category("ImageBox")]
        [Description("Contrast offset applied to the loaded picture.")]
        [DefaultValue(0)]
        public int ImageContrast
        {
            get => _surface.ImageContrast;
            set => _surface.ImageContrast = value;
        }

        [Category("ImageBox")]
        [Description("Saturation offset applied to the loaded picture.")]
        [DefaultValue(0)]
        public int ImageSaturation
        {
            get => _surface.ImageSaturation;
            set => _surface.ImageSaturation = value;
        }

        [Category("ImageBox")]
        [Description("Sharpness applied to the loaded picture.")]
        [DefaultValue(0)]
        public int ImageSharpen
        {
            get => _surface.ImageSharpen;
            set => _surface.ImageSharpen = value;
        }

        [Category("ImageBox")]
        [Description("Blur applied to the loaded picture.")]
        [DefaultValue(0)]
        public int ImageBlur
        {
            get => _surface.ImageBlur;
            set => _surface.ImageBlur = value;
        }

        /// <summary>
        /// The designer's B verb: the inner surface is docked, so overall
        /// width is the host's own size, reported through the host's change
        /// service so the new value serialises with the form.
        /// </summary>
        internal void NudgeWidth(int delta) => NudgeSize(horizontal: true, delta);

        /// <summary>The designer's H verb; see <see cref="NudgeWidth"/>.</summary>
        internal void NudgeHeight(int delta) => NudgeSize(horizontal: false, delta);

        private void NudgeSize(bool horizontal, int delta)
        {
            PropertyDescriptor? size = TypeDescriptor.GetProperties(this)[nameof(Size)];
            if (size is null)
            {
                return;
            }

            IComponentChangeService? changes =
                Site?.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
            object? oldValue = size.GetValue(this);
            try
            {
                changes?.OnComponentChanging(this, size);
            }
            catch (CheckoutException)
            {
                return;
            }

            Size = horizontal
                ? new Size(Math.Max(MinimumSize.Width, Width + delta), Height)
                : new Size(Width, Math.Max(MinimumSize.Height, Height + delta));
            changes?.OnComponentChanged(this, size, oldValue, size.GetValue(this));
        }

        /// <summary>Loads a picture into the surface and switches it to show it.</summary>
        public void LoadImage(string path) => _surface.LoadImage(path);

        /// <summary>Clears the loaded picture.</summary>
        public void ClearImage() => _surface.ClearImage();

        /// <summary>The parsed palette colors currently configured.</summary>
        [Browsable(false)]
        public Color[] GetGeneratedPalette() => _surface.GetGeneratedPalette();

        /// <summary>Per-color blend weights as 0-100 ints, one per palette color.</summary>
        [Browsable(false)]
        public int[] GetGeneratedWeights() => _surface.GetGeneratedWeights();

        /// <summary>Replaces the palette and blend weights programmatically.</summary>
        [Browsable(false)]
        public void SetGeneratedPalette(
            IReadOnlyList<Color> colors,
            IReadOnlyList<int>? weights = null) => _surface.SetGeneratedPalette(colors, weights);

        /// <summary>
        /// Generates a procedural image from up to five colours and shows it
        /// across the L, the same way <see cref="LoadImage"/> would.
        /// </summary>
        public void SetGeneratedImage(
            IReadOnlyList<Color> colors,
            ColorArtMode mode = ColorArtMode.MixedColors,
            int seed = 0,
            bool wrap = true) => _surface.SetGeneratedImage(colors, mode, seed, wrap);

        // =========================================================
        // DESIGN TIME / RUN TIME
        // =========================================================

        /// <summary>
        /// True while the control is being shown by a designer. A nested
        /// control reports <see cref="Control.DesignMode"/> as false until its
        /// parent or site is assigned, so this is re-checked once the control
        /// is parented (see <see cref="OnParentChanged"/> and <see cref="OnLoad"/>).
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
        /// alone, docked over the whole control.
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
    }
}
