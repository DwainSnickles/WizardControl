using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using WizardControl.Services;

namespace WizardControl.Controls
{
    /// <summary>
    /// A single-surface, L-shaped WinForms control with editable geometry and labeled draggable
    /// design handles. One source image is clipped to the whole L rather than split into two arms,
    /// so it runs unbroken through the intersection and stops at every rounded corner.
    /// </summary>
    /// <remarks>
    /// In a designer every handle drag announces the properties it changes to
    /// the host's <see cref="IComponentChangeService"/>, so the new shape — and
    /// the control size the B and H handles set — is one undo step and is
    /// written into the form instead of only being repainted.
    /// <para>
    /// Hidden from the toolbox: <see cref="ImageBox"/> and its
    /// <see cref="WizardControlsHost"/> alias are this type under the names the
    /// toolbox and both design views use. Construct it directly when you want
    /// the bare control without those names.
    /// </para>
    /// </remarks>
    [ToolboxItem(false)]
    [DefaultEvent(nameof(GeometryChanged))]
    [DefaultProperty(nameof(TopHeight))]
    [Designer(typeof(ImageBoxDesigner), typeof(IRootDesigner))]
    public class ImageBoxSurface : UserControl
    {
        private const int HandleSize = 9;
        private const int HitSize = 13;
        private const int HandleInset = 8;
        private const int SideColumnInset = 12;
        private const int MinimumPanel = 32;
        private const int MaximumRadius = 160;
        private const float Diagonal = 0.7071F;

        internal static readonly Font LabelFont = new("Segoe UI", 6.75F, FontStyle.Bold);

        private int _topHeight = 110;
        private int _sideWidth = 150;
        private int _topRightRadius = 18;
        private int _topSectionBottomRightRadius = 18;
        private int _insideRadius = 18;
        private int _bottomRightRadius = 18;
        private DragHandle _activeHandle;
        private Point _lastMouse;
        private bool _updatingRegion;
        private bool _showHandles;

        /// <summary>
        /// The properties a drag announced to the designer's change service
        /// when it started, with the values they had then. Closing the drag
        /// reports the new values against the same descriptors, which is what
        /// makes one undo step and one form update per drag.
        /// </summary>
        private readonly List<(PropertyDescriptor Property, object? OldValue)> _pendingChanges = new();

        /// <summary>
        /// Whether the two whole-control handles (B and H) are offered. The
        /// designer's shape editor turns them off, because the design surface
        /// already resizes the selected control with its own border.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal bool ShowSizeHandles { get; set; } = true;
        private Image? _sourceImage;

        // =========================================================
        // CONTENT MODE + SOURCE-IMAGE FILTERS
        // =========================================================

        private ImageBoxContent _content = ImageBoxContent.None;
        private int _imageBrightness;
        private int _imageContrast;
        private int _imageSaturation;
        private int _imageSharpen;
        private int _imageBlur;
        private Bitmap? _filteredImage;
        private Bitmap? _filteredPreview;
        private Bitmap? _previewSource;

        // =========================================================
        // GENERATED IMAGE STATE
        // =========================================================

        private ColorArtMode _generatedMode = ColorArtMode.MixedColors;
        private int _generatedSeed;
        private string _generatedColors = "0B3D91,4CC9F0,A78BFA,F97316,EC4899";
        private string _generatedWeights = "";
        private int _generatedBrightness;
        private int _generatedContrast;
        private int _generatedSaturation;
        private int _generatedSharpness;
        private int _generatedBlur;
        private int _generatedZoom = 100;
        private int _generatedPanX;
        private int _generatedPanY;
        private Image? _generatedImage;

        /// <summary>The draggable points. C1 (InsideRadius) has no badge.</summary>
        private enum DragHandle
        {
            None, OverallWidth, TopHeight, Intersection, SideWidth,
            OverallHeight, TopRightRadius, TopSectionBottomRightRadius, InsideRadius, BottomRightRadius
        }

        public ImageBoxSurface()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.FromArgb(35, 48, 68);
            ForeColor = Color.White;
            MinimumSize = new Size(180, 140);

            Size = new Size(512, 512);
            Cursor = Cursors.Default;
            UpdateShapeRegion();
        }

        /// <summary>Raised after any geometry change, whether it came from a drag or the designer.</summary>
        public event EventHandler? GeometryChanged;

        /// <summary>Raised when the displayed source image is loaded, replaced, or cleared.</summary>
        public event EventHandler? ImageChanged;

        /// <summary>
        /// Raised when a palette, filter, zoom or pan value changes, so a
        /// PropertyGrid bound to the control re-reads it without polling.
        /// </summary>
        public event EventHandler? SettingsChanged;

        /// <summary>
        /// Raised when <see cref="Content"/> changes — including when loading
        /// a picture switches the surface over to it — so an editor can keep
        /// its mode radios in step.
        /// </summary>
        public event EventHandler? ContentChanged;

        /// <summary>
        /// Gets the image currently displayed by the control. Set this property to replace the
        /// image. The control keeps its own copy, so the caller's image can be disposed.
        /// </summary>
        [Category("ImageBox")]
        [Description("The single source image displayed across the complete L-shaped surface.")]
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? SourceImage
        {
            get => _sourceImage;
            set
            {
                Image? replacement = value is null ? null : new Bitmap(value);
                Image? oldImage = _sourceImage;
                Bitmap? oldFiltered = _filteredImage;
                Bitmap? oldPreview = _previewSource;

                _sourceImage = replacement;
                _filteredImage = null;
                _filteredPreview = null;
                _previewSource = null;

                oldImage?.Dispose();
                oldFiltered?.Dispose();
                oldPreview?.Dispose();

                // A real picture takes the surface: generated art must not
                // keep painting over it. The mode can be switched back from
                // the editor's radios or the PropertyGrid.
                if (replacement is not null)
                {
                    Content = ImageBoxContent.SourceImage;
                }
                else if (_content == ImageBoxContent.SourceImage)
                {
                    Content = ImageBoxContent.None;
                }

                Invalidate();
                ImageChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>Height of the top horizontal panel — handle D.</summary>
        [Category("ImageBox")]
        [Description("Height of the top horizontal panel.")]
        [DefaultValue(110)]
        public int TopHeight
        {
            get => _topHeight;
            set
            {
                int clamped = Math.Clamp(value, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));

                if (clamped == _topHeight)
                {
                    return;
                }

                _topHeight = clamped;
                OnGeometryChanged();
            }
        }

        /// <summary>Width of the vertical side panel — handle F.</summary>
        [Category("ImageBox")]
        [Description("Width of the vertical side panel.")]
        [DefaultValue(150)]
        public int SideWidth
        {
            get => _sideWidth;
            set
            {
                int clamped = Math.Clamp(value, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));

                if (clamped == _sideWidth)
                {
                    return;
                }

                _sideWidth = clamped;
                OnGeometryChanged();
            }
        }

        /// <summary>Upper-right outside corner radius — handle A.</summary>
        [Category("ImageBox")]
        [Description("Upper-right outside corner radius.")]
        [DefaultValue(18)]
        public int TopRightRadius
        {
            get => _topRightRadius;
            set => SetRadius(ref _topRightRadius, value);
        }

        /// <summary>Lower-right corner radius of the top horizontal panel — handle C.</summary>
        [Category("ImageBox")]
        [Description("Lower-right corner radius of the top horizontal panel.")]
        [DefaultValue(18)]
        public int TopSectionBottomRightRadius
        {
            get => _topSectionBottomRightRadius;
            set => SetRadius(ref _topSectionBottomRightRadius, value);
        }

        /// <summary>Inside intersection corner radius, set in code or the designer; no badge draws it.</summary>
        [Category("ImageBox")]
        [Description("Inside intersection corner radius.")]
        [DefaultValue(18)]
        public int InsideRadius
        {
            get => _insideRadius;
            set => SetRadius(ref _insideRadius, value);
        }

        /// <summary>Lower-right corner radius of the vertical section — handle G.</summary>
        [Category("ImageBox")]
        [Description("Lower-right corner radius of the vertical section.")]
        [DefaultValue(18)]
        public int BottomRightRadius
        {
            get => _bottomRightRadius;
            set => SetRadius(ref _bottomRightRadius, value);
        }

        /// <summary>
        /// Where badge A is drawn, as a nudge from its computed spot. Set these
        /// in the Properties window to place the badges where they read best;
        /// the hotspot and its drag move with the badge, and what the drag does
        /// does not change.
        /// </summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge A's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeAOffset { get; set; }

        /// <summary>Where badge B is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge B's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeBOffset { get; set; }

        /// <summary>Where badge C is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge C's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeCOffset { get; set; }

        /// <summary>Where badge D is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge D's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeDOffset { get; set; }

        /// <summary>Where badge E is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge E's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeEOffset { get; set; }

        /// <summary>Where badge F is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge F's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeFOffset { get; set; }

        /// <summary>Where badge G is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge G's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeGOffset { get; set; }

        /// <summary>Where badge H is drawn, as a nudge from its computed spot.</summary>
        [Category("ImageBox")]
        [Description("Nudge applied to badge H's drawn position and hit spot.")]
        [DefaultValue(typeof(Point), "0, 0")]
        public Point BadgeHOffset { get; set; }

        /// <summary>Shows the labeled drag handles. They always appear on the design surface, so this only
        /// affects a running app. The drag hot spots and their cursors work either way.
        /// </summary>
        [Category("ImageBox")]
        [Description("Shows the labeled drag handles in a running app. Design surfaces always show them.")]
        [DefaultValue(false)]
        public bool ShowHandles
        {
            get => _showHandles;
            set
            {
                if (_showHandles == value)
                {
                    return;
                }

                _showHandles = value;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        /// <summary>
        /// True while the control is being laid out or painted in a designer
        /// host. A nested control reports <see cref="Control.DesignMode"/> as
        /// false until the designer assigns its site, which is why the
        /// hosting form is checked too — otherwise the A-H badges vanish from
        /// the Visual Studio design surface.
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

        private bool BadgesVisible => _showHandles || DesignSurface;

        // =========================================================
        // GENERATED IMAGE PROPERTIES
        // =========================================================

        /// <summary>
        /// What the surface paints: nothing, the generated colour art, or the
        /// loaded picture. This is what the editor's None / Color / Image
        /// radios set, and it decides which editor panel they show.
        /// </summary>
        [Category("ImageBox")]
        [Description("What the surface shows: None, generated Color art, or the loaded Image.")]
        [DefaultValue(ImageBoxContent.None)]
        public ImageBoxContent Content
        {
            get => _content;
            set
            {
                if (_content == value)
                    return;

                _content = value;

                // Only one style is on screen at a time, so whatever the
                // other one was holding is released instead of staying
                // cached: the generated art when you leave Color(s), and the
                // filtered copies of the picture when you leave Image. The
                // source picture and the palette settings survive, so either
                // style can be picked again and rebuilds itself.
                if (value != ImageBoxContent.GeneratedColor)
                    ReleaseGeneratedArt();

                if (value != ImageBoxContent.SourceImage)
                    ReleaseFilteredCopies();

                if (value == ImageBoxContent.GeneratedColor)
                    RegenerateImage();
                else
                    Invalidate();

                ContentChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Convenience view of <see cref="Content"/> kept for existing code:
        /// true selects the generated colour art, false goes back to the
        /// loaded picture (or to nothing when no picture is loaded).
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseGeneratedImage
        {
            get => _content == ImageBoxContent.GeneratedColor;
            set => Content = value
                ? ImageBoxContent.GeneratedColor
                : _sourceImage is null
                    ? ImageBoxContent.None
                    : ImageBoxContent.SourceImage;
        }

        /// <summary>Generation style: mixed color blobs or a gradient.</summary>
        [Category("ImageBox")]
        [Description("How the generated palette is rendered.")]
        [DefaultValue(ColorArtMode.MixedColors)]
        public ColorArtMode GeneratedMode
        {
            get => _generatedMode;
            set
            {
                if (_generatedMode == value)
                    return;

                _generatedMode = value;
                RegenerateImage();
            }
        }

        /// <summary>Seed for the mixed-colors blob layout. Same seed = same image.</summary>
        [Category("ImageBox")]
        [Description("Random seed for the generated color mix.")]
        [DefaultValue(0)]
        public int GeneratedSeed
        {
            get => _generatedSeed;
            set
            {
                if (_generatedSeed == value)
                    return;

                _generatedSeed = value;
                RegenerateImage();
            }
        }

        /// <summary>
        /// Up to five palette colors as comma-separated hex ("RRGGBB") or
        /// color names, e.g. "0B3D91,4CC9F0,A78BFA,F97316,EC4899".
        /// </summary>
        [Category("ImageBox")]
        [Description("Palette colors for the generated image (up to five, comma separated).")]
        [DefaultValue("0B3D91,4CC9F0,A78BFA,F97316,EC4899")]
        public string GeneratedColors
        {
            get => _generatedColors;
            set
            {
                if (_generatedColors == value)
                    return;

                _generatedColors = value ?? "";
                RegenerateImage();
            }
        }

        /// <summary>
        /// Optional per-color blend weights (0-100, comma separated, same
        /// order as <see cref="GeneratedColors"/>). Empty = all weights 100.
        /// Only affects <see cref="ColorArtMode.MixedColors"/>.
        /// </summary>
        [Category("ImageBox")]
        [Description("Per-color blend weights for MixedColors mode (0-100 each).")]
        [DefaultValue("")]
        public string GeneratedWeights
        {
            get => _generatedWeights;
            set
            {
                if (_generatedWeights == value)
                    return;

                _generatedWeights = value ?? "";
                RegenerateImage();
            }
        }

        /// <summary>Brightness adjustment, -100 (darkest) to 100 (brightest).</summary>
        [Category("ImageBox")]
        [Description("Brightness of the generated image.")]
        [DefaultValue(0)]
        public int GeneratedBrightness
        {
            get => _generatedBrightness;
            set => SetFilter(ref _generatedBrightness, value, -100, 100);
        }

        /// <summary>Contrast adjustment, -100 to 100.</summary>
        [Category("ImageBox")]
        [Description("Contrast of the generated image.")]
        [DefaultValue(0)]
        public int GeneratedContrast
        {
            get => _generatedContrast;
            set => SetFilter(ref _generatedContrast, value, -100, 100);
        }

        /// <summary>Saturation adjustment, -100 (grayscale) to 100.</summary>
        [Category("ImageBox")]
        [Description("Saturation of the generated image.")]
        [DefaultValue(0)]
        public int GeneratedSaturation
        {
            get => _generatedSaturation;
            set => SetFilter(ref _generatedSaturation, value, -100, 100);
        }

        /// <summary>Sharpen amount, 0 (off) to 100.</summary>
        [Category("ImageBox")]
        [Description("Sharpen amount of the generated image.")]
        [DefaultValue(0)]
        public int GeneratedSharpness
        {
            get => _generatedSharpness;
            set => SetFilter(ref _generatedSharpness, value, 0, 100);
        }

        /// <summary>Blur amount, 0 (off) to 100.</summary>
        [Category("ImageBox")]
        [Description("Blur amount of the generated image.")]
        [DefaultValue(0)]
        public int GeneratedBlur
        {
            get => _generatedBlur;
            set => SetFilter(ref _generatedBlur, value, 0, 100);
        }

        /// <summary>
        /// Zoom of the generated image as a percentage, 25-400. 100 fills the
        /// control exactly like <see cref="SourceImage"/> cover-fit does;
        /// higher values magnify and enable <see cref="GeneratedPanX"/>/
        /// <see cref="GeneratedPanY"/>.
        /// </summary>
        [Category("ImageBox")]
        [Description("Zoom percentage of the generated image (25-400).")]
        [DefaultValue(100)]
        public int GeneratedZoom
        {
            get => _generatedZoom;
            set
            {
                int v = Math.Clamp(value, 25, 400);
                if (_generatedZoom == v)
                    return;

                _generatedZoom = v;
                Invalidate();
            }
        }

        /// <summary>
        /// Horizontal pan of the zoomed generated image, -100 (fully left) to
        /// 100 (fully right). Only has a visible effect while
        /// <see cref="GeneratedZoom"/> exceeds the cover-fit scale.
        /// </summary>
        [Category("ImageBox")]
        [Description("Horizontal pan of the generated image (-100 to 100).")]
        [DefaultValue(0)]
        public int GeneratedPanX
        {
            get => _generatedPanX;
            set
            {
                int v = Math.Clamp(value, -100, 100);
                if (_generatedPanX == v)
                    return;

                _generatedPanX = v;
                Invalidate();
            }
        }

        /// <summary>
        /// Vertical pan of the zoomed generated image, -100 (fully up) to
        /// 100 (fully down). Only has a visible effect while
        /// <see cref="GeneratedZoom"/> exceeds the cover-fit scale.
        /// </summary>
        [Category("ImageBox")]
        [Description("Vertical pan of the generated image (-100 to 100).")]
        [DefaultValue(0)]
        public int GeneratedPanY
        {
            get => _generatedPanY;
            set
            {
                int v = Math.Clamp(value, -100, 100);
                if (_generatedPanY == v)
                    return;

                _generatedPanY = v;
                Invalidate();
            }
        }

        // =========================================================
        // SOURCE-IMAGE FILTERS (the "Image" mode of the editor)
        // =========================================================

        /// <summary>Brightness of the loaded picture, -100 (darkest) to 100.</summary>
        [Category("ImageBox")]
        [Description("Brightness applied to the loaded source image.")]
        [DefaultValue(0)]
        public int ImageBrightness
        {
            get => _imageBrightness;
            set => SetSourceFilter(ref _imageBrightness, value, -100, 100);
        }

        /// <summary>Contrast of the loaded picture, -100 to 100.</summary>
        [Category("ImageBox")]
        [Description("Contrast applied to the loaded source image.")]
        [DefaultValue(0)]
        public int ImageContrast
        {
            get => _imageContrast;
            set => SetSourceFilter(ref _imageContrast, value, -100, 100);
        }

        /// <summary>Saturation of the loaded picture, -100 (grayscale) to 100.</summary>
        [Category("ImageBox")]
        [Description("Saturation applied to the loaded source image.")]
        [DefaultValue(0)]
        public int ImageSaturation
        {
            get => _imageSaturation;
            set => SetSourceFilter(ref _imageSaturation, value, -100, 100);
        }

        /// <summary>Sharpen amount for the loaded picture, 0 (off) to 100.</summary>
        [Category("ImageBox")]
        [Description("Sharpen amount applied to the loaded source image.")]
        [DefaultValue(0)]
        public int ImageSharpen
        {
            get => _imageSharpen;
            set => SetSourceFilter(ref _imageSharpen, value, 0, 100);
        }

        /// <summary>Blur amount for the loaded picture, 0 (off) to 100.</summary>
        [Category("ImageBox")]
        [Description("Blur amount applied to the loaded source image.")]
        [DefaultValue(0)]
        public int ImageBlur
        {
            get => _imageBlur;
            set => SetSourceFilter(ref _imageBlur, value, 0, 100);
        }

        private void SetSourceFilter(ref int field, int value, int min, int max)
        {
            int v = Math.Clamp(value, min, max);
            if (field == v)
                return;

            field = v;

            // Only the filtered copy is retired here: the downscaled preview
            // below it is reused, which is what keeps a slider drag cheap on
            // a full-resolution photo.
            _filteredImage?.Dispose();
            _filteredImage = null;

            Invalidate();
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        private bool HasSourceFilters =>
            _imageBrightness != 0 || _imageContrast != 0 ||
            _imageSaturation != 0 || _imageSharpen != 0 || _imageBlur != 0;

        /// <summary>
        /// Longest side of the filtered preview. The picture is painted
        /// cover-fit, so detail beyond the surface never reaches the screen;
        /// filtering a copy this size keeps a slider drag responsive on a
        /// full-resolution photo instead of re-filtering every pixel.
        /// </summary>
        private const int MaxPreviewSide = 1600;

        /// <summary>
        /// The source picture as painted: the untouched original while every
        /// slider sits at 0, otherwise the filter chain applied to a
        /// downscaled preview at display resolution.
        /// </summary>
        private Image? FilteredSource
        {
            get
            {
                if (_sourceImage is null)
                    return null;

                if (!HasSourceFilters)
                    return _sourceImage;

                Bitmap preview = PreviewBase();

                // Rebuild only when the values or the preview itself changed;
                // that is what makes dragging a slider a few milliseconds.
                if (_filteredImage is null ||
                    !ReferenceEquals(_filteredPreview, preview))
                {
                    _filteredImage?.Dispose();
                    _filteredImage = ImageFilters.Apply(
                        preview,
                        _imageBrightness,
                        _imageContrast,
                        _imageSaturation,
                        _imageSharpen,
                        _imageBlur);
                    _filteredPreview = preview;
                }

                return _filteredImage;
            }
        }

        /// <summary>
        /// The picture at (at most) the size it is drawn, so the filter chain
        /// runs over a few hundred thousand pixels instead of tens of
        /// millions. Never upscales a small picture, and is reused across
        /// slider changes and while the control shrinks — only replaced when
        /// the surface needs a meaningfully bigger one.
        /// </summary>
        private Bitmap PreviewBase()
        {
            Size target = PreviewSize();

            // The 10% slack means a resize drag rebuilds this a handful of
            // times instead of on every mouse move, and an upscale that small
            // is invisible.
            if (_previewSource is not null &&
                _previewSource.Width >= target.Width * 0.9f &&
                _previewSource.Height >= target.Height * 0.9f)
            {
                return _previewSource;
            }

            _previewSource?.Dispose();
            _previewSource = Downscale(_sourceImage!, target);
            _filteredPreview = null;

            return _previewSource;
        }

        /// <summary>The preview's size: the cover-fit footprint, capped and never enlarged.</summary>
        private Size PreviewSize()
        {
            int sw = Math.Max(1, _sourceImage!.Width);
            int sh = Math.Max(1, _sourceImage.Height);

            // Cover fit: one scale for both axes, the larger of the two ratios.
            float scale = Math.Min(
                Math.Max((float)Width / sw, (float)Height / sh),
                1f);

            int w = Math.Max(1, (int)Math.Round(sw * scale));
            int h = Math.Max(1, (int)Math.Round(sh * scale));

            // Bound the work even on a very large surface.
            float cap = (float)MaxPreviewSide / Math.Max(w, h);
            if (cap < 1f)
            {
                w = Math.Max(1, (int)Math.Round(w * cap));
                h = Math.Max(1, (int)Math.Round(h * cap));
            }

            return new Size(w, h);
        }

        /// <summary>
        /// High-quality downscale into a 32bpp ARGB copy — the format the
        /// filter chain reads, whatever the file's own pixel format was.
        /// </summary>
        private static Bitmap Downscale(Image source, Size target)
        {
            var copy = new Bitmap(target.Width, target.Height, PixelFormat.Format32bppArgb);

            using (var graphics = Graphics.FromImage(copy))
            using (var attributes = new ImageAttributes())
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.SmoothingMode = SmoothingMode.HighQuality;

                // Tile the edges so bicubic sampling does not darken the border.
                attributes.SetWrapMode(WrapMode.TileFlipXY);

                graphics.DrawImage(
                    source,
                    new Rectangle(0, 0, target.Width, target.Height),
                    0, 0, source.Width, source.Height,
                    GraphicsUnit.Pixel,
                    attributes);
            }

            return copy;
        }

        private void SetFilter(ref int field, int value, int min, int max)
        {
            int v = Math.Clamp(value, min, max);
            if (field == v)
                return;

            field = v;
            RegenerateImage();
        }

        /// <summary>
        /// Loads one picture from disk as the source image. The file is read and closed straight
        /// away, so it can be overwritten or deleted while the control is still showing it.
        /// </summary>
        public void LoadImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is needed to load an image.", nameof(path));
            }

            using Image loaded = Image.FromFile(path);

            SourceImage = loaded;
        }

        /// <summary>Removes the picture and leaves the L-shaped surface on its own.</summary>
        public void ClearImage() => SourceImage = null;

        // =========================================================
        // GENERATED IMAGE PIPELINE
        // =========================================================

        /// <summary>The image actually painted for the current <see cref="Content"/> mode.</summary>
        private Image? ActiveImage => _content switch
        {
            ImageBoxContent.GeneratedColor => _generatedImage,
            ImageBoxContent.SourceImage => FilteredSource,
            _ => null
        };

        /// <summary>
        /// Drops the generated bitmap. The palette and filter settings that
        /// produced it stay, so picking Color(s) again regenerates it.
        /// </summary>
        private void ReleaseGeneratedArt()
        {
            _generatedImage?.Dispose();
            _generatedImage = null;
        }

        /// <summary>
        /// Drops the filtered copy and the downscaled preview of the loaded
        /// picture. The source picture itself is kept - both caches are
        /// rebuilt from it the next time Image mode paints.
        /// </summary>
        private void ReleaseFilteredCopies()
        {
            _filteredImage?.Dispose();
            _filteredImage = null;

            _previewSource?.Dispose();
            _previewSource = null;

            _filteredPreview = null;
        }

        /// <summary>
        /// Rebuilds the generated bitmap from the current properties and runs
        /// the filter chain over it. No-op unless <see cref="Content"/> is
        /// <see cref="ImageBoxContent.GeneratedColor"/>, so property sets stay
        /// cheap in normal use.
        /// </summary>
        private void RegenerateImage()
        {
            if (_content != ImageBoxContent.GeneratedColor)
                return;

            List<Color> colors = ParseGeneratedColors(_generatedColors);

            _generatedImage?.Dispose();
            _generatedImage = null;

            if (colors.Count > 0)
            {
                float[] weights =
                    ParseGeneratedWeights(_generatedWeights, colors.Count);

                using Bitmap art = ColorArtGenerator.Generate(
                    colors,
                    _generatedMode,
                    ColorArtGenerator.DefaultSize,
                    _generatedSeed,
                    wrap: true,
                    weights: weights);

                _generatedImage = ImageFilters.Apply(
                    art,
                    _generatedBrightness,
                    _generatedContrast,
                    _generatedSaturation,
                    _generatedSharpness,
                    _generatedBlur);
            }

            Invalidate();
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Parses the GeneratedColors string: hex ("RRGGBB"/"#RRGGBB") or color names.</summary>
        private static List<Color> ParseGeneratedColors(string? text)
        {
            var colors = new List<Color>();
            if (string.IsNullOrWhiteSpace(text))
                return colors;

            foreach (string part in text.Split(','))
            {
                if (colors.Count >= ColorArtGenerator.MaxColors)
                    break;

                string t = part.Trim();
                if (t.Length == 0)
                    continue;

                try
                {
                    Color c;
                    bool hexish =
                        t.Length is 6 or 8 &&
                        t.All(Uri.IsHexDigit);

                    if (hexish)
                        c = ColorTranslator.FromHtml("#" + t);
                    else if (t.StartsWith('#'))
                        c = ColorTranslator.FromHtml(t);
                    else
                        c = Color.FromName(t);

                    // Skip entries that resolved to fully transparent —
                    // they'd render as black blobs in the generator anyway.
                    if (c.A == 0)
                        continue;

                    colors.Add(c);
                }
                catch
                {
                    // Unparseable entry: skip it rather than fail the whole palette.
                }
            }

            return colors;
        }

        /// <summary>Parses GeneratedWeights into per-color multipliers (0..1).</summary>
        private static float[] ParseGeneratedWeights(string? text, int count)
        {
            var weights = new float[count];
            for (int i = 0; i < count; i++)
                weights[i] = 1f;

            if (string.IsNullOrWhiteSpace(text) || count == 0)
                return weights;

            string[] parts = text.Split(',');
            for (int i = 0; i < count && i < parts.Length; i++)
            {
                if (int.TryParse(parts[i].Trim(), out int v))
                    weights[i] = Math.Clamp(v, 0, 100) / 100f;
            }

            return weights;
        }

        // =========================================================
        // EDITOR API (used by the Surface editor)
        // =========================================================

        /// <summary>The parsed palette colors currently configured.</summary>
        [Browsable(false)]
        public Color[] GetGeneratedPalette() =>
            ParseGeneratedColors(_generatedColors).ToArray();

        /// <summary>Per-color blend weights as 0-100 ints, one per palette color.</summary>
        [Browsable(false)]
        public int[] GetGeneratedWeights()
        {
            int count = GetGeneratedPalette().Length;
            float[] f = ParseGeneratedWeights(_generatedWeights, count);

            var ints = new int[count];
            for (int i = 0; i < count; i++)
                ints[i] = (int)Math.Round(f[i] * 100f);

            return ints;
        }

        /// <summary>
        /// Replaces the palette and blend weights programmatically — the same
        /// thing the Surface editor writes. Up to five colors; weights are
        /// 0-100 and optional (missing entries default to 100).
        /// </summary>
        [Browsable(false)]
        public void SetGeneratedPalette(
            IReadOnlyList<Color> colors,
            IReadOnlyList<int>? weights = null)
        {
            Color[] list =
                (colors ?? Array.Empty<Color>())
                .Take(ColorArtGenerator.MaxColors)
                .ToArray();

            _generatedColors = string.Join(
                ",",
                list.Select(c =>
                    $"{c.R:X2}{c.G:X2}{c.B:X2}"));

            if (weights != null)
            {
                _generatedWeights = string.Join(
                    ",",
                    list.Select((_, i) =>
                        Math.Clamp(
                            i < weights.Count ? weights[i] : 100,
                            0, 100)));
            }
            else
            {
                _generatedWeights = "";
            }

            RegenerateImage();
        }

        /// <summary>
        /// Generates a procedural 512x512 image from up to five colors and shows it across
        /// the L, the same way <see cref="LoadImage"/> would — no file needed. The generated
        /// bitmap is copied into the control like any other source image.
        /// </summary>
        public void SetGeneratedImage(
            IReadOnlyList<Color> colors,
            ColorArtMode mode = ColorArtMode.MixedColors,
            int seed = 0,
            bool wrap = true)
        {
            using Bitmap art = ColorArtGenerator.Generate(
                colors, mode, ColorArtGenerator.DefaultSize, seed, wrap);

            SourceImage = art;
        }

        /// <summary>
        /// The panel sizes the shape actually uses. Both are clamped against the control size on
        /// every read, so a resize can never leave the panels wider than the surface.
        /// </summary>
        private int ShapeTopHeight => Math.Clamp(_topHeight, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));

        private int ShapeSideWidth => Math.Clamp(_sideWidth, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));

        private int RadiusTopRight => Math.Min(_topRightRadius, Math.Min(ShapeTopHeight, Width) / 2);

        private int RadiusTopSection => Math.Min(_topSectionBottomRightRadius, Math.Min(ShapeTopHeight, Width) / 2);

        private int RadiusInside => Math.Min(_insideRadius,
            Math.Min(Width - ShapeSideWidth, Height - ShapeTopHeight) / 2);

        private int RadiusBottomRight => Math.Min(_bottomRightRadius,
            Math.Min(ShapeSideWidth, Height - ShapeTopHeight) / 2);

        private void SetRadius(ref int field, int value)
        {
            int clamped = Math.Clamp(value, 0, MaximumRadius);

            if (clamped == field)
            {
                return;
            }

            field = clamped;
            OnGeometryChanged();
        }

        private void OnGeometryChanged()
        {
            UpdateShapeRegion();
            Invalidate();
            GeometryChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// The window itself is cut to the L, which is what clips the picture at the rounded
        /// corners and leaves the notch genuinely empty instead of painted over.
        /// </summary>
        private void UpdateShapeRegion()
        {
            if (_updatingRegion || Width <= 0 || Height <= 0)
            {
                return;
            }

            _updatingRegion = true;

            try
            {
                using GraphicsPath path = BuildShapePath();
                Region next = new(path);

                Region? old = Region;
                Region = next;
                old?.Dispose();
            }
            finally
            {
                _updatingRegion = false;
            }
        }

        /// <summary>
        /// The L as one closed figure: along the top, down the right of the top panel, into the
        /// intersection, down the arm and back along the bottom.
        /// </summary>
        private GraphicsPath BuildShapePath()
        {
            var path = new GraphicsPath();

            int w = Math.Max(2, Width - 1);
            int h = Math.Max(2, Height - 1);
            int sx = Math.Min(ShapeSideWidth, w - 1);
            int ty = Math.Min(ShapeTopHeight, h - 1);

            int a = RadiusTopRight;
            int c = RadiusTopSection;
            int c1 = RadiusInside;
            int g = RadiusBottomRight;

            path.AddLine(0, 0, w - a, 0);

            if (a > 0)
            {
                path.AddArc(w - (2 * a), 0, 2 * a, 2 * a, 270, 90);
            }

            path.AddLine(w, a, w, ty - c);

            if (c > 0)
            {
                path.AddArc(w - (2 * c), ty - (2 * c), 2 * c, 2 * c, 0, 90);
            }

            path.AddLine(w - c, ty, sx + c1, ty);

            if (c1 > 0)
            {
                path.AddArc(sx, ty, 2 * c1, 2 * c1, 270, -90);
            }

            path.AddLine(sx, ty + c1, sx, h - g);

            if (g > 0)
            {
                path.AddArc(sx - (2 * g), h - (2 * g), 2 * g, 2 * g, 0, 90);
            }

            path.AddLine(sx - g, h, 0, h);
            path.CloseFigure();

            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Image? active = ActiveImage;

            if (active is not null)
            {
                e.Graphics.DrawImage(active, CoverBounds());
            }

            using GraphicsPath path = BuildShapePath();
            using var outline = new Pen(ControlPaint.Light(ForeColor, 0.45F));

            e.Graphics.DrawPath(outline, path);

            if (BadgesVisible)
            {
                DrawHandles(e.Graphics);
            }
        }

        /// <summary>
        /// Where the picture goes: scaled to cover the control without stretching, centred, and
        /// clipped to the L by the window region. One scale for both arms is what makes the image
        /// continuous through the intersection.
        /// </summary>
        private Rectangle CoverBounds()
        {
            Image? image = ActiveImage;

            if (image is null || image.Width <= 0 || image.Height <= 0)
            {
                return Rectangle.Empty;
            }

            // Zoom and pan belong to the generated art only; the loaded
            // picture is always plain cover fit.
            bool generated = ReferenceEquals(image, _generatedImage);

            float scale =
                Math.Max((float)Width / image.Width,
                         (float)Height / image.Height) *
                (generated ? _generatedZoom / 100f : 1f);

            int w = (int)Math.Round(image.Width * scale);
            int h = (int)Math.Round(image.Height * scale);

            int x = (Width - w) / 2;
            int y = (Height - h) / 2;

            if (generated)
            {
                // Pan range is capped at half the overflow on each axis, so
                // the image always keeps covering the whole L — it just
                // slides which part of the artwork is visible.
                x += (int)Math.Round(
                    _generatedPanX / 100f *
                    Math.Max(0, w - Width) / 2f);
                y += (int)Math.Round(
                    _generatedPanY / 100f *
                    Math.Max(0, h - Height) / 2f);
            }

            return new Rectangle(x, y, w, h);
        }

        /// <summary>
        /// Every draggable point with its legend label, nudged inside the L so the whole handle is
        /// painted. A handle parked on an edge or on the notch boundary would be half cut away by
        /// the window region, so each one is pulled into the painted surface instead.
        /// </summary>
        private (DragHandle Handle, string Label, Point Position)[] HandlePoints()
        {
            int w = Math.Max(2, Width - 1);
            int h = Math.Max(2, Height - 1);
            int sx = Math.Min(ShapeSideWidth, w - 1);
            int ty = Math.Min(ShapeTopHeight, h - 1);

            int a = RadiusTopRight;
            int c = RadiusTopSection;
            int inset = HandleInset;

            var points = new (DragHandle, string, Point)[]
            {
                // A — on the outer top-right arc, pulled in along the diagonal.
                (DragHandle.TopRightRadius, "A",
                    new Point(w - a + (int)(a * Diagonal) - inset, a - (int)(a * Diagonal) + inset)),

                // B — middle of the top panel's right edge.
                (DragHandle.OverallWidth, "B", new Point(w - inset, ty / 2)),

                // C — on the top panel's lower-right arc, pulled in.
                (DragHandle.TopSectionBottomRightRadius, "C",
                    new Point(w - c + (int)(c * Diagonal) - inset, ty - c + (int)(c * Diagonal) - inset)),

                // D — middle of the notch edge, sitting inside the top panel.
                (DragHandle.TopHeight, "D", new Point((sx + w) / 2, ty - inset)),

                // E — intersection adjustment, just inside the inside corner.
                (DragHandle.Intersection, "E", new Point(sx - 6, ty + 2)),

                // F — centred vertically between E and the bottom row that G
                // sits on, so the arm reads as three even rows.
                (DragHandle.SideWidth, "F", new Point(sx - SideColumnInset, (ty + 2 + h - SideColumnInset) / 2)),

                // G — on the arm's bottom edge, at the corner the L rounds.
                (DragHandle.BottomRightRadius, "G", new Point(sx - (SideColumnInset + 6), h - SideColumnInset)),

                // H — on the same bottom row as G, centred in the arm.
                (DragHandle.OverallHeight, "H", new Point(sx / 2, h - SideColumnInset))
            };

            if (!ShowSizeHandles)
            {
                var shapeOnly = new List<(DragHandle, string, Point)>(points.Length);

                foreach ((DragHandle handle, string text, Point position) in points)
                {
                    if (handle is DragHandle.OverallWidth or DragHandle.OverallHeight)
                        continue;

                    shapeOnly.Add((handle, text, position));
                }

                points = shapeOnly.ToArray();
            }

            // The designer's offsets are applied last, so a badge can be lifted
            // off an edge or moved onto the corner it rounds without changing
            // what dragging it does.
            for (int i = 0; i < points.Length; i++)
            {
                Point offset = BadgeOffset(points[i].Item1);

                if (offset != Point.Empty)
                {
                    Point moved = points[i].Item3;
                    points[i].Item3 = new Point(moved.X + offset.X, moved.Y + offset.Y);
                }
            }

            // Last guard: keep every centre inside the painted L, whatever the panels were dragged to.
            for (int i = 0; i < points.Length; i++)
            {
                Point point = points[i].Item3;
                int x = Math.Clamp(point.X, HandleSize, Math.Max(HandleSize, Width - HandleSize));
                int y = Math.Clamp(point.Y, HandleSize, Math.Max(HandleSize, Height - HandleSize));

                if (y > ty)
                {
                    x = Math.Min(x, sx - inset);
                }

                if (x > sx)
                {
                    y = Math.Min(y, ty - inset);
                }

                points[i].Item3 = new Point(x, y);
            }

            return points;
        }

        private void DrawHandles(Graphics graphics)
        {
            using var fill = new SolidBrush(Color.FromArgb(215, 16, 20, 28));
            using var border = new Pen(Color.FromArgb(235, 120, 190, 255));
            using var label = new SolidBrush(Color.FromArgb(240, 226, 240, 255));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            foreach ((DragHandle _, string text, Point position) in HandlePoints())
            {
                var box = new Rectangle(
                    position.X - (HandleSize / 2),
                    position.Y - (HandleSize / 2),
                    HandleSize,
                    HandleSize);

                graphics.FillRectangle(fill, box);
                graphics.DrawRectangle(border, box);

                var textBox = new Rectangle(box.X - 12, box.Y - 6, box.Width + 24, box.Height + 12);

                graphics.DrawString(text, LabelFont, label, textBox, format);
            }
        }

        /// <summary>The designer's nudge for one badge.</summary>
        private Point BadgeOffset(DragHandle handle) => handle switch
        {
            DragHandle.TopRightRadius => BadgeAOffset,
            DragHandle.OverallWidth => BadgeBOffset,
            DragHandle.TopSectionBottomRightRadius => BadgeCOffset,
            DragHandle.TopHeight => BadgeDOffset,
            DragHandle.Intersection => BadgeEOffset,
            DragHandle.SideWidth => BadgeFOffset,
            DragHandle.BottomRightRadius => BadgeGOffset,
            DragHandle.OverallHeight => BadgeHOffset,
            _ => Point.Empty
        };

        private DragHandle HitTest(Point location)
        {
            DragHandle found = DragHandle.None;
            int closest = HitSize * HitSize;

            foreach ((DragHandle handle, string _, Point position) in HandlePoints())
            {
                int dx = location.X - position.X;
                int dy = location.Y - position.Y;
                int distance = (dx * dx) + (dy * dy);

                if (distance <= closest)
                {
                    closest = distance;
                    found = handle;
                }
            }

            return found;
        }

        internal bool IsDesignHandleAt(Point location)
        {
            return BadgesVisible && HitTest(location) != DragHandle.None;
        }

        /// <summary>True while a handle drag is in progress.</summary>
        internal bool IsDragging => _activeHandle != DragHandle.None;

        /// <summary>Whether the badges are painted, which is always true in a designer.</summary>
        internal bool ShowsBadges => BadgesVisible;

        /// <summary>The client position of one badge, for a designer's glyphs.</summary>
        internal Point BadgePoint(string label)
        {
            foreach ((DragHandle _, string text, Point position) in HandlePoints())
            {
                if (string.Equals(text, label, StringComparison.Ordinal))
                {
                    return position;
                }
            }

            return Point.Empty;
        }

        /// <summary>The cursor one badge shows.</summary>
        internal Cursor HandleCursor(string label) => CursorFor(HandleFor(label));

        /// <summary>
        /// Whether <paramref name="location"/> (this control's coordinates) is
        /// inside the painted L. A designer has to keep that whole area live,
        /// not just the badges: it stops forwarding mouse moves as soon as its
        /// hit test says no, which is what cut a drag short as soon as the
        /// pointer left the badge.
        /// </summary>
        internal bool ContainsShapePoint(Point location)
        {
            if (location.X < 0 || location.Y < 0 || location.X >= Width || location.Y >= Height)
            {
                return false;
            }

            using GraphicsPath path = BuildShapePath();
            return path.IsVisible(location);
        }

        private static Cursor CursorFor(DragHandle handle) => handle switch
        {
            // One axis each: the width handles travel left-right, the height
            // handles up-down.
            DragHandle.OverallWidth or DragHandle.SideWidth => Cursors.SizeWE,
            DragHandle.TopHeight or DragHandle.OverallHeight => Cursors.SizeNS,

            // A grows the top-right radius towards the SW, so it lives on the
            // NE-SW diagonal; C and G are bottom-right arcs, which grow towards
            // the NW, so they sit on the NW-SE one.
            DragHandle.TopRightRadius => Cursors.SizeNESW,
            DragHandle.TopSectionBottomRightRadius or DragHandle.BottomRightRadius
                => Cursors.SizeNWSE,

            // E moves the intersection on both axes at once, so neither
            // diagonal tells the truth - it needs the four-way cursor.
            DragHandle.Intersection or DragHandle.InsideRadius => Cursors.SizeAll,

            _ => Cursors.Default
        };

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (TryBeginHandleDrag(e.Location))
            {
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ContinueHandleDrag(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            EndHandleDrag();
            Cursor = CursorFor(HitTest(e.Location));
        }

        // =========================================================
        // DRAG API
        //
        // The mouse handlers above are one caller; the gallery that hosts
        // this surface is another. A designer forwards a press that lands on
        // a handle to the dropped control itself rather than to this child,
        // so the gallery starts and runs the same drag from its own mouse
        // events instead of losing the gesture.
        // =========================================================

        /// <summary>
        /// Grabs the handle under <paramref name="location"/> (this control's
        /// coordinates) and returns true when there was one to grab. In a
        /// designer the properties the handle is about to change are announced
        /// to the change service here, so the drag is one undo step and its
        /// result is serialised with the form.
        /// </summary>
        internal bool TryBeginHandleDrag(Point location) => BeginHandleDrag(HitTest(location), location);

        /// <summary>
        /// Grabs one named badge, for a designer glyph that already knows which
        /// handle the press belongs to.
        /// </summary>
        internal bool TryBeginHandleDrag(string label, Point location) =>
            BeginHandleDrag(HandleFor(label), location);

        private static DragHandle HandleFor(string label) => label switch
        {
            "A" => DragHandle.TopRightRadius,
            "B" => DragHandle.OverallWidth,
            "C" => DragHandle.TopSectionBottomRightRadius,
            "D" => DragHandle.TopHeight,
            "E" => DragHandle.Intersection,
            "F" => DragHandle.SideWidth,
            "G" => DragHandle.BottomRightRadius,
            "H" => DragHandle.OverallHeight,
            _ => DragHandle.None
        };

        private bool BeginHandleDrag(DragHandle handle, Point location)
        {
            if (handle == DragHandle.None || !BeginChangeNotification(handle))
            {
                _activeHandle = DragHandle.None;
                return false;
            }

            _activeHandle = handle;
            _lastMouse = location;

            // The drag cursor belongs to the gesture, not only to a move: a
            // press that arrives before any mouse-move still shows it.
            Cursor = CursorFor(handle);
            return true;
        }

        /// <summary>
        /// Moves one lettered handle by <paramref name="delta"/> in the
        /// direction a drag of it would — what the designer's per-handle verbs
        /// call. It opens and closes the same change a drag does, so the step
        /// is undoable and serialized with the form.
        /// </summary>
        internal void NudgeHandle(string label, int delta)
        {
            (DragHandle handle, int dx, int dy) = label switch
            {
                "A" => (DragHandle.TopRightRadius, -delta, delta),
                "B" => (DragHandle.OverallWidth, delta, 0),
                "C" => (DragHandle.TopSectionBottomRightRadius, -delta, -delta),
                "D" => (DragHandle.TopHeight, 0, delta),
                "E" => (DragHandle.Intersection, delta, delta),
                "F" => (DragHandle.SideWidth, delta, 0),
                "G" => (DragHandle.BottomRightRadius, -delta, -delta),
                "H" => (DragHandle.OverallHeight, 0, delta),
                _ => (DragHandle.None, 0, 0)
            };

            if (handle == DragHandle.None || !BeginChangeNotification(handle))
            {
                return;
            }

            Drag(handle, dx, dy);
            EndChangeNotification();
        }

        /// <summary>Applies one drag step towards <paramref name="location"/>.</summary>
        internal void ContinueHandleDrag(Point location)
        {
            if (_activeHandle == DragHandle.None)
            {
                Cursor = CursorFor(HitTest(location));
                return;
            }

            // Keep the drag cursor while the button is down, even if the pointer leaves the badge.
            Cursor = CursorFor(_activeHandle);

            int dx = location.X - _lastMouse.X;
            int dy = location.Y - _lastMouse.Y;

            _lastMouse = location;

            Drag(_activeHandle, dx, dy);
        }

        /// <summary>Releases the grabbed handle, if any, and reports the change it made.</summary>
        internal void EndHandleDrag()
        {
            _activeHandle = DragHandle.None;
            Capture = false;
            EndChangeNotification();
        }

        // =========================================================
        // COMPONENT CHANGE SERVICE
        //
        // A design surface only serialises a property if it hears about the
        // change, and only offers undo for it if it was told the old value
        // first. Both handles and the Properties window go through the same
        // descriptors, so the form ends up with the shape the user dragged.
        // =========================================================

        /// <summary>
        /// The component designer notifications are reported against. Null —
        /// the usual case — means this control itself, which is a sited
        /// component on the design surface. A composite host sets this to
        /// itself so a drag on the inner surface announces the host's
        /// forwarded properties to the change service instead: the surface is
        /// built in code and is no component of the consuming form, so only
        /// the host's properties can be serialised.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal IComponent? ChangeTarget { get; set; }

        /// <summary>
        /// The component notifications are reported for: this control when it
        /// is sited (its own design surface, or dropped on a form), otherwise
        /// <see cref="ChangeTarget"/> — the composite host it lives inside.
        /// </summary>
        private IComponent NotifyTarget => Site is not null ? this : ChangeTarget ?? this;

        private IComponentChangeService? ChangeService =>
            NotifyTarget.Site?.GetService(typeof(IComponentChangeService)) as IComponentChangeService;

        /// <summary>The properties a drag of <paramref name="handle"/> changes.</summary>
        private PropertyDescriptor[] ChangedProperties(DragHandle handle)
        {
            string[] names = handle switch
            {
                DragHandle.OverallWidth => new[] { nameof(Width) },
                DragHandle.OverallHeight => new[] { nameof(Height) },
                DragHandle.TopHeight => new[] { nameof(TopHeight) },
                DragHandle.SideWidth => new[] { nameof(SideWidth) },
                DragHandle.Intersection => new[] { nameof(SideWidth), nameof(TopHeight) },
                DragHandle.TopRightRadius => new[] { nameof(TopRightRadius) },
                DragHandle.TopSectionBottomRightRadius => new[] { nameof(TopSectionBottomRightRadius) },
                DragHandle.InsideRadius => new[] { nameof(InsideRadius) },
                DragHandle.BottomRightRadius => new[] { nameof(BottomRightRadius) },
                _ => Array.Empty<string>()
            };

            if (names.Length == 0)
            {
                return Array.Empty<PropertyDescriptor>();
            }

            // The descriptors come from the notified component, so a host's
            // forwarded properties are what the designer serialises.
            PropertyDescriptorCollection all = TypeDescriptor.GetProperties(NotifyTarget);
            var found = new List<PropertyDescriptor>(names.Length);

            foreach (string name in names)
            {
                if (all[name] is { } property)
                {
                    found.Add(property);
                }
            }

            return found.ToArray();
        }

        /// <summary>
        /// Opens one change for every property the handle moves. Returns false
        /// when the change service refuses the change — a cancelled checkout —
        /// so the drag never starts instead of moving a control it cannot save.
        /// </summary>
        private bool BeginChangeNotification(DragHandle handle)
        {
            _pendingChanges.Clear();

            if (ChangeService is not { } service)
            {
                return true;
            }

            try
            {
                foreach (PropertyDescriptor property in ChangedProperties(handle))
                {
                    service.OnComponentChanging(NotifyTarget, property);
                    _pendingChanges.Add((property, property.GetValue(NotifyTarget)));
                }
            }
            catch (CheckoutException)
            {
                _pendingChanges.Clear();
                return false;
            }

            return true;
        }

        /// <summary>Closes the changes a drag opened, with the values it ended on.</summary>
        private void EndChangeNotification()
        {
            if (_pendingChanges.Count == 0)
            {
                return;
            }

            IComponentChangeService? service = ChangeService;

            foreach ((PropertyDescriptor property, object? oldValue) in _pendingChanges)
            {
                service?.OnComponentChanged(NotifyTarget, property, oldValue, property.GetValue(NotifyTarget));
            }

            _pendingChanges.Clear();
        }

        /// <summary>
        /// Whether a press at <paramref name="location"/> would start a drag,
        /// used by the gallery to decide if it should take the gesture.
        /// </summary>
        internal bool HasHandleAt(Point location) =>
            BadgesVisible && HitTest(location) != DragHandle.None;

        /// <summary>
        /// Applies one drag step. Sizes are moved by the delta rather than set from the pointer, so
        /// the panel keeps up with the mouse even while the control is being resized under it.
        /// </summary>
        private void Drag(DragHandle handle, int dx, int dy)
        {
            switch (handle)
            {
                case DragHandle.OverallWidth:
                    Width = Math.Max(MinimumSize.Width, Width + dx);
                    break;

                case DragHandle.OverallHeight:
                    Height = Math.Max(MinimumSize.Height, Height + dy);
                    break;

                case DragHandle.TopHeight:
                    _topHeight = Math.Clamp(_topHeight + dy, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));
                    OnGeometryChanged();
                    break;

                case DragHandle.SideWidth:
                    _sideWidth = Math.Clamp(_sideWidth + dx, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));
                    OnGeometryChanged();
                    break;

                case DragHandle.Intersection:
                    _sideWidth = Math.Clamp(_sideWidth + dx, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));
                    _topHeight = Math.Clamp(_topHeight + dy, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));
                    OnGeometryChanged();
                    break;

                case DragHandle.TopRightRadius:
                    SetRadius(ref _topRightRadius, _topRightRadius + ((dy - dx) / 2));
                    break;

                case DragHandle.TopSectionBottomRightRadius:
                    SetRadius(ref _topSectionBottomRightRadius, _topSectionBottomRightRadius - ((dy + dx) / 2));
                    break;

                case DragHandle.BottomRightRadius:
                    SetRadius(ref _bottomRightRadius, _bottomRightRadius - ((dy + dx) / 2));
                    break;

                case DragHandle.InsideRadius:
                    SetRadius(ref _insideRadius, _insideRadius + ((dy + dx) / 2));
                    break;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateShapeRegion();
        }

        /// <summary>
        /// A drag that loses capture — an Alt-Tab, the host taking over — still
        /// has to close the change it opened, or the designer is left holding
        /// an unfinished one.
        /// </summary>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (!Capture && _activeHandle != DragHandle.None)
            {
                _activeHandle = DragHandle.None;
                EndChangeNotification();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Image? image = _sourceImage;
                Image? generated = _generatedImage;
                Bitmap? filtered = _filteredImage;
                Bitmap? preview = _previewSource;

                _sourceImage = null;
                _generatedImage = null;
                _filteredImage = null;
                _filteredPreview = null;
                _previewSource = null;

                image?.Dispose();
                generated?.Dispose();
                filtered?.Dispose();
                preview?.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {

        }
    }
}
