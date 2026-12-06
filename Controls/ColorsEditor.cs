using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using WizardControl.Services;

namespace WizardControl.Controls
{

    /// <summary>
    /// Editor panel for an <see cref="ImageBoxSurface"/>'s generated image. Everything
    /// it edits is a design-time property on the control, so values set here
    /// serialize back through the PropertyGrid.
    /// </summary>
    /// <remarks>
    /// It is in the toolbox: drop it on a form that holds an
    /// <see cref="ImageBox"/>, or inside one, and it binds to the first
    /// <see cref="ImageBoxSurface"/> it finds; set <see cref="TargetImageBox"/>
    /// to point it at a specific surface instead. The panel edits the control's
    /// own design-time properties, so the Properties window does the same job.
    /// </remarks>
    [ToolboxItem(true)]
    public class ColorsEditor : UserControl
    {
        internal static readonly Color Back = Color.FromArgb(15, 23, 42);
        internal static readonly Color Panel = Color.FromArgb(30, 41, 59);
        internal static readonly Color Edge = Color.FromArgb(51, 65, 85);
        internal static readonly Color Fg = Color.FromArgb(226, 232, 240);
        internal static readonly Color Dim = Color.FromArgb(148, 163, 184);
        internal static readonly Color Accent = Color.FromArgb(56, 189, 248);

        private const int ColorRows = 5;

        // Compact metrics: everything the panel offers fits inside
        // 629 x 375, so there is no scrollbar and no cut-off section.
        private const int GenerationRowHeight = 26;
        private const int EditorRowHeight = 24;
        private const int SectionHeight = 20;
        private const int ToolbarHeight = 26;
        private const int BlockGap = 6;
        private const int ColorBlockHeight = SectionHeight + ColorRows * EditorRowHeight;
        private const int FilterBlockHeight = SectionHeight + 3 * EditorRowHeight;
        private const int ViewBlockHeight = SectionHeight + EditorRowHeight;

        private ImageBoxSurface? _box;
        private bool _syncing;

        private readonly ComboBox _modeBox = new();
        private readonly NumericUpDown _seedBox = new();
        private readonly Button _randomButton = new();
        private readonly Button _browseButton = new();
        private readonly Button _useImageButton = new();
        private readonly Button _clearImageButton = new();
        private readonly Button _resetButton = new();

        private readonly Color?[] _rowColors = new Color?[ColorRows];
        private readonly Button[] _swatches = new Button[ColorRows];
        private readonly Label[] _hexLabels = new Label[ColorRows];
        private readonly TechTrackBar[] _weightBars = new TechTrackBar[ColorRows];
        private readonly Label[] _weightLabels = new Label[ColorRows];

        private readonly TechTrackBar _brightness = new();
        private readonly TechTrackBar _contrast = new();
        private readonly TechTrackBar _saturation = new();
        private readonly TechTrackBar _sharpness = new();
        private readonly TechTrackBar _blur = new();
        private readonly TechTrackBar _zoom = new();
        private readonly TechTrackBar _panX = new();
        private readonly TechTrackBar _panY = new();

        /// <summary>Parameterless constructor so the control can be dropped on a form in the designer.</summary>
        public ColorsEditor()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = Back;
            ForeColor = Fg;
            Font = new Font("Segoe UI", 9F);
            Size = new Size(629, 375);
            BuildLayout();
            // Nothing is loaded yet, so the picture verbs start disabled.
            UpdateImageVerbs();
        }

        public ColorsEditor(ImageBoxSurface box) : this()
        {
            TargetImageBox = box;
        }

        /// <summary>
        /// The ImageBoxSurface this panel edits. When left null the panel binds to
        /// the first ImageBoxSurface found under its parent (or the host form).
        /// </summary>
        [Category("ImageBox")]
        [Description("The ImageBox this editor controls.")]
        [DesignerSerializationVisibility(
            DesignerSerializationVisibility.Visible)]
        public ImageBoxSurface? TargetImageBox
        {
            get => _box;
            set
            {
                _box = value;
                SyncFromBox();
            }
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            if (_box is null)
            {
                _box = FindSiblingImageBox();
            }

            SyncFromBox();
        }

        private ImageBoxSurface? FindSiblingImageBox()
        {
            for (Control? p = Parent; p != null; p = p.Parent)
            {
                ImageBoxSurface? found = FindImageBox(p);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static ImageBoxSurface? FindImageBox(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is ImageBoxSurface box)
                    return box;

                ImageBoxSurface? nested = FindImageBox(c);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        // =========================================================
        // LAYOUT
        // =========================================================

        private void BuildLayout()
        {
            // Two columns instead of one stack: this panel sits under the L,
            // so its height is the scarce dimension. Palette and generation
            // on the left, filters and zoom/pan on the right.
            var left = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Back,
                Margin = new Padding(0, 0, 4, 0)
            };
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, ToolbarHeight));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, BlockGap));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, GenerationRowHeight));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, BlockGap));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            left.Controls.Add(BuildToolbar(), 0, 0);
            left.Controls.Add(BuildGenerationRow(), 0, 2);
            left.Controls.Add(BuildColorBlock(), 0, 4);

            var right = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Back,
                Margin = new Padding(4, 0, 0, 0)
            };
            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, FilterBlockHeight));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, BlockGap));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, ViewBlockHeight));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, BlockGap));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            right.Controls.Add(BuildFilterBlock(), 0, 0);
            right.Controls.Add(BuildViewBlock(), 0, 2);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Back,
                Padding = new Padding(6),
                Margin = new Padding(0)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            root.Controls.Add(left, 0, 0);
            root.Controls.Add(right, 1, 0);

            Controls.Add(root);
        }

        /// <summary>Mode, seed and randomize on one compact line.</summary>
        private Control BuildGenerationRow()
        {
            var genRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                BackColor = Back,
                Margin = new Padding(0)
            };
            genRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
            genRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            genRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
            genRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            genRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));

            genRow.Controls.Add(MakeLabel("Mode"), 0, 0);
            _modeBox.Dock = DockStyle.Fill;
            _modeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _modeBox.BackColor = Panel;
            _modeBox.ForeColor = Fg;
            _modeBox.FlatStyle = FlatStyle.Flat;
            foreach (ColorArtMode m in Enum.GetValues<ColorArtMode>())
                _modeBox.Items.Add(m);
            _modeBox.SelectedIndexChanged += (_, _) =>
            {
                if (!_syncing && _modeBox.SelectedItem is ColorArtMode mode &&
                    _box is { } b)
                    b.GeneratedMode = mode;
            };
            genRow.Controls.Add(_modeBox, 1, 0);

            genRow.Controls.Add(MakeLabel("Seed"), 2, 0);
            _seedBox.Dock = DockStyle.Fill;
            _seedBox.Minimum = 0;
            _seedBox.Maximum = int.MaxValue;
            _seedBox.BackColor = Panel;
            _seedBox.ForeColor = Fg;
            _seedBox.ValueChanged += (_, _) =>
            {
                if (!_syncing && _box is { } b)
                    b.GeneratedSeed = (int)_seedBox.Value;
            };
            genRow.Controls.Add(_seedBox, 3, 0);

            _randomButton.Text = "Randomize";
            _randomButton.Dock = DockStyle.Fill;
            StyleButton(_randomButton);
            _randomButton.Click += (_, _) =>
            {
                _seedBox.Value = Random.Shared.Next(0, int.MaxValue);
            };
            genRow.Controls.Add(_randomButton, 4, 0);

            return genRow;
        }

        /// <summary>
        /// A block with a section heading on top and equal-height rows beneath
        /// it, so every block's height is known before it is added.
        /// </summary>
        private static TableLayoutPanel Block(int columns, int rows)
        {
            var block = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = columns,
                RowCount = rows,
                BackColor = Back,
                Margin = new Padding(0)
            };

            for (int c = 0; c < columns; c++)
                block.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));

            block.RowStyles.Add(new RowStyle(SizeType.Absolute, SectionHeight));
            for (int r = 1; r < rows; r++)
                block.RowStyles.Add(new RowStyle(SizeType.Absolute, EditorRowHeight));

            return block;
        }

        /// <summary>COLOR MIX heading plus the five swatch / weight rows.</summary>
        private Control BuildColorBlock()
        {
            TableLayoutPanel block = Block(1, 1 + ColorRows);
            block.Controls.Add(MakeSection(
                "COLOR MIX \u2014 click a swatch to pick a color, drag to set its blend weight"), 0, 0);

            for (int i = 0; i < ColorRows; i++)
                block.Controls.Add(BuildColorRow(i), 0, i + 1);

            return block;
        }

        /// <summary>Five filters, two to a line, so the block stays compact.</summary>
        private Control BuildFilterBlock()
        {
            TableLayoutPanel block = Block(2, 4);

            Label header = MakeSection("FILTERS");
            block.Controls.Add(header, 0, 0);
            block.SetColumnSpan(header, 2);

            block.Controls.Add(BuildFilterRow("Brightness", _brightness, -100, 100,
                v => Apply(box => box.GeneratedBrightness = v)), 0, 1);
            block.Controls.Add(BuildFilterRow("Contrast", _contrast, -100, 100,
                v => Apply(box => box.GeneratedContrast = v)), 1, 1);
            block.Controls.Add(BuildFilterRow("Saturation", _saturation, -100, 100,
                v => Apply(box => box.GeneratedSaturation = v)), 0, 2);
            block.Controls.Add(BuildFilterRow("Sharpen", _sharpness, 0, 100,
                v => Apply(box => box.GeneratedSharpness = v)), 1, 2);
            block.Controls.Add(BuildFilterRow("Blur", _blur, 0, 100,
                v => Apply(box => box.GeneratedBlur = v)), 0, 3);

            return block;
        }

        /// <summary>Zoom and both pan axes sharing a single line.</summary>
        private Control BuildViewBlock()
        {
            TableLayoutPanel block = Block(3, 2);

            Label header = MakeSection("ZOOM & PAN");
            block.Controls.Add(header, 0, 0);
            block.SetColumnSpan(header, 3);

            block.Controls.Add(BuildFilterRow("Zoom %", _zoom, 25, 400,
                v => Apply(box => box.GeneratedZoom = v)), 0, 1);
            block.Controls.Add(BuildFilterRow("Pan X", _panX, -100, 100,
                v => Apply(box => box.GeneratedPanX = v)), 1, 1);
            block.Controls.Add(BuildFilterRow("Pan Y", _panY, -100, 100,
                v => Apply(box => box.GeneratedPanY = v)), 2, 1);

            return block;
        }

        /// <summary>
        /// The verbs, on one line above the controls they act on: load a
        /// picture, show the loaded picture, drop it, and reset the sliders.
        /// Flat buttons rather than a ribbon strip so they stay legible in the
        /// 629 px the panel is designed for.
        /// </summary>
        private Control BuildToolbar()
        {
            var bar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Back,
                Margin = new Padding(0)
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));

            _browseButton.Text = "Browse\u2026";
            StyleVerb(_browseButton);
            _browseButton.Click += (_, _) => BrowseImage();
            bar.Controls.Add(_browseButton, 1, 0);

            _useImageButton.Text = "Use Image";
            StyleVerb(_useImageButton);
            _useImageButton.Click += (_, _) => ShowLoadedImage();
            bar.Controls.Add(_useImageButton, 2, 0);

            _clearImageButton.Text = "Remove Image";
            StyleVerb(_clearImageButton);
            _clearImageButton.Click += (_, _) => RemoveImage();
            bar.Controls.Add(_clearImageButton, 3, 0);

            _resetButton.Text = "Reset All";
            StyleVerb(_resetButton);
            _resetButton.Click += (_, _) => ResetSliders();
            bar.Controls.Add(_resetButton, 4, 0);

            return bar;
        }

        /// <summary>Opens the file dialog and loads the chosen picture.</summary>
        private void BrowseImage()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.webp|All files|*.*",
                Title = "Load an image into the ImageBox"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                _box?.LoadImage(dialog.FileName);
            }
            catch (Exception error)
            {
                MessageBox.Show(
                    this,
                    $"That file could not be loaded as an image.\n\n{error.Message}",
                    "Load Image",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            SyncFromBox();
        }

        /// <summary>Switches the surface back to the picture already loaded.</summary>
        private void ShowLoadedImage()
        {
            if (_box is { } box && box.SourceImage is not null)
                box.Content = ImageBoxContent.SourceImage;
        }

        /// <summary>Drops the loaded picture; the generated art stays.</summary>
        private void RemoveImage()
        {
            _box?.ClearImage();
            SyncFromBox();
        }

        /// <summary>Puts every slider back to its neutral value.</summary>
        private void ResetSliders()
        {
            _syncing = true;
            SetBar(_brightness, 0);
            SetBar(_contrast, 0);
            SetBar(_saturation, 0);
            SetBar(_sharpness, 0);
            SetBar(_blur, 0);
            SetBar(_zoom, 100);
            SetBar(_panX, 0);
            SetBar(_panY, 0);
            _syncing = false;

            if (_box is { } b)
            {
                b.GeneratedBrightness = 0;
                b.GeneratedContrast = 0;
                b.GeneratedSaturation = 0;
                b.GeneratedSharpness = 0;
                b.GeneratedBlur = 0;
                b.GeneratedZoom = 100;
                b.GeneratedPanX = 0;
                b.GeneratedPanY = 0;
            }
        }

        /// <summary>The two picture verbs only make sense once one is loaded.</summary>
        private void UpdateImageVerbs()
        {
            bool hasImage = _box?.SourceImage is not null;
            _useImageButton.Enabled = hasImage;
            _clearImageButton.Enabled = hasImage;
        }

        /// <summary>Runs a property write against the bound box, if any.</summary>
        private void Apply(Action<ImageBoxSurface> write)
        {
            if (_syncing)
                return;

            if (_box is { } b)
                write(b);
        }

        private Control BuildColorRow(int index)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                BackColor = Back,
                Margin = new Padding(0)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34));

            var swatch = new Button
            {
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = Panel,
                ForeColor = Dim,
                Text = "–",
                Margin = new Padding(0, 3, 6, 3)
            };
            swatch.FlatAppearance.BorderColor = Edge;
            swatch.Click += (_, _) => PickColor(index);
            _swatches[index] = swatch;
            row.Controls.Add(swatch, 0, 0);

            var hex = new Label
            {
                Dock = DockStyle.Fill,
                Text = "unused",
                ForeColor = Dim,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 0, 6, 0)
            };
            _hexLabels[index] = hex;
            row.Controls.Add(hex, 1, 0);

            var weight = new TechTrackBar
            {
                Dock = DockStyle.Fill,
                MinValue = 0,
                MaxValue = 100,
                Value = 100,
                Margin = new Padding(0, 3, 6, 3),
                Enabled = false
            };
            weight.ValueChanged += (_, _) =>
            {
                if (!_syncing)
                {
                    _weightLabels[index].Text = weight.Value.ToString();
                    PushPalette();
                }
            };
            _weightBars[index] = weight;
            row.Controls.Add(weight, 2, 0);

            var wVal = new Label
            {
                Dock = DockStyle.Fill,
                Text = "100",
                ForeColor = Dim,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 0, 0, 0)
            };
            _weightLabels[index] = wVal;
            row.Controls.Add(wVal, 3, 0);

            return row;
        }

        private Control BuildFilterRow(
            string name,
            TechTrackBar bar,
            int min,
            int max,
            Action<int> apply)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                BackColor = Back,
                Margin = new Padding(0)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));

            row.Controls.Add(MakeLabel(name), 0, 0);

            var valueLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "0",
                ForeColor = Dim,
                TextAlign = ContentAlignment.MiddleCenter
            };

            bar.Dock = DockStyle.Fill;
            bar.MinValue = min;
            bar.MaxValue = max;
            bar.Margin = new Padding(0, 3, 6, 3);
            bar.ValueChanged += (_, _) =>
            {
                valueLabel.Text = bar.Value.ToString();
                apply(bar.Value);
            };
            row.Controls.Add(bar, 1, 0);
            row.Controls.Add(valueLabel, 2, 0);

            return row;
        }

        private void PickColor(int index)
        {
            using var dialog = new ColorDialog
            {
                FullOpen = true,
                Color = _rowColors[index] ?? Color.DodgerBlue
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            _rowColors[index] = dialog.Color;
            _swatches[index].BackColor = dialog.Color;
            _swatches[index].ForeColor =
                dialog.Color.GetBrightness() > 0.55f
                    ? Color.Black
                    : Color.White;
            _swatches[index].Text = "";
            _hexLabels[index].Text = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
            _hexLabels[index].ForeColor = Fg;

            _weightBars[index].Enabled = true;
            PushPalette();
        }

        /// <summary>
        /// Writes the non-empty color rows back to the control as the palette
        /// and per-color weights.
        /// </summary>
        private void PushPalette()
        {
            var colors = new List<Color>();
            var weights = new List<int>();

            for (int i = 0; i < ColorRows; i++)
            {
                if (_rowColors[i] is { } c)
                {
                    colors.Add(c);
                    weights.Add(_weightBars[i].Value);
                }
            }

            if (_box is { } b)
                b.SetGeneratedPalette(colors, weights);
        }

        // =========================================================
        // SYNC
        // =========================================================

        private void SyncFromBox()
        {
            ImageBoxSurface? box = _box;
            UpdateImageVerbs();

            if (box is null)
                return;

            _syncing = true;
            try
            {
                _modeBox.SelectedItem = box.GeneratedMode;
                _seedBox.Value = Math.Clamp(
                    box.GeneratedSeed, 0, int.MaxValue);

                Color[] palette = box.GetGeneratedPalette();
                int[] weights = box.GetGeneratedWeights();

                for (int i = 0; i < ColorRows; i++)
                {
                    if (i < palette.Length)
                    {
                        _rowColors[i] = palette[i];
                        _swatches[i].BackColor = palette[i];
                        _swatches[i].ForeColor =
                            palette[i].GetBrightness() > 0.55f
                                ? Color.Black
                                : Color.White;
                        _swatches[i].Text = "";
                        _hexLabels[i].Text =
                            $"#{palette[i].R:X2}{palette[i].G:X2}{palette[i].B:X2}";
                        _hexLabels[i].ForeColor = Fg;
                        _weightBars[i].Enabled = true;
                        SetBar(_weightBars[i],
                               i < weights.Length ? weights[i] : 100);
                        _weightLabels[i].Text = _weightBars[i].Value.ToString();
                    }
                    else
                    {
                        _rowColors[i] = null;
                        _swatches[i].BackColor = Panel;
                        _swatches[i].ForeColor = Dim;
                        _swatches[i].Text = "–";
                        _hexLabels[i].Text = "unused";
                        _hexLabels[i].ForeColor = Dim;
                        _weightBars[i].Enabled = false;
                        SetBar(_weightBars[i], 100);
                        _weightLabels[i].Text = "100";
                    }
                }

                SetBar(_brightness, box.GeneratedBrightness);
                SetBar(_contrast, box.GeneratedContrast);
                SetBar(_saturation, box.GeneratedSaturation);
                SetBar(_sharpness, box.GeneratedSharpness);
                SetBar(_blur, box.GeneratedBlur);
                SetBar(_zoom, box.GeneratedZoom);
                SetBar(_panX, box.GeneratedPanX);
                SetBar(_panY, box.GeneratedPanY);
            }
            finally
            {
                _syncing = false;
            }
        }

        private static void SetBar(TechTrackBar bar, int value)
        {
            bar.Value = value;
        }

        // =========================================================
        // HELPERS
        // =========================================================

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            ForeColor = Dim,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 8, 0)
        };

        private static Label MakeSection(string text) => new()
        {
            Text = text,
            ForeColor = Accent,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(2, 0, 0, 0),
            Margin = new Padding(0)
        };

        private static void StyleVerb(Button b)
        {
            StyleButton(b);
            b.Dock = DockStyle.Fill;
            b.Font = new Font("Segoe UI", 8.25F);
            b.Margin = new Padding(4, 3, 0, 3);
        }

        private static void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Panel;
            b.ForeColor = Fg;
            b.FlatAppearance.BorderColor = Edge;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
        }
    }


    /// <summary>
    /// Editor panel for the photograph loaded into an <see cref="ImageBoxSurface"/> —
    /// the "Image" mode of the Surface editor, as opposed to the generated
    /// colour panel (<see cref="ColorsEditor"/>). It only touches the source
    /// picture; the generated art keeps its own settings.
    ///
    /// Everything it writes is a design-time property on the control
    /// (<see cref="ImageBoxSurface.ImageBrightness"/> … <see cref="ImageBoxSurface.ImageBlur"/>),
    /// so the same values show up in the PropertyGrid and serialize with the
    /// form. The picture itself is never modified: the control paints a
    /// filtered copy, so moving a slider back to 0 restores the original.
    /// </summary>
    /// <remarks>
    /// It is in the toolbox: drop it on a form that holds an
    /// <see cref="ImageBox"/>, or inside one, and it binds to the first
    /// <see cref="ImageBoxSurface"/> it finds; set <see cref="TargetImageBox"/>
    /// to point it at a specific surface instead.
    /// </remarks>
    [ToolboxItem(true)]
    public class ImageBoxImageEditor : UserControl
    {
        private ImageBoxSurface? _box;
        private bool _syncing;

        private readonly Label _status = new();
        private readonly TechTrackBar _brightness = new();
        private readonly TechTrackBar _contrast = new();
        private readonly TechTrackBar _saturation = new();
        private readonly TechTrackBar _sharpen = new();
        private readonly TechTrackBar _blur = new();

        /// <summary>Parameterless constructor used by <see cref="ImageBoxEditorHost"/>.</summary>
        public ImageBoxImageEditor()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = ColorsEditor.Back;
            ForeColor = ColorsEditor.Fg;
            Font = new Font("Segoe UI", 9F);
            BuildLayout();
        }

        public ImageBoxImageEditor(ImageBoxSurface box) : this()
        {
            TargetImageBox = box;
        }

        /// <summary>The ImageBoxSurface whose source picture this panel edits.</summary>
        [Category("ImageBox")]
        [Description("The ImageBox whose source image this panel edits.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public ImageBoxSurface? TargetImageBox
        {
            get => _box;
            set
            {
                if (!ReferenceEquals(_box, value))
                {
                    if (_box is not null)
                        _box.ImageChanged -= OnImageChanged;

                    _box = value;

                    if (_box is not null)
                        _box.ImageChanged += OnImageChanged;
                }

                SyncFromBox();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _box is not null)
                _box.ImageChanged -= OnImageChanged;

            base.Dispose(disposing);
        }

        private void OnImageChanged(object? sender, EventArgs e) => SyncFromBox();

        // =========================================================
        // LAYOUT
        // =========================================================

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 0,
                BackColor = ColorsEditor.Back,
                Padding = new Padding(8),
                AutoScroll = true
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // ---- Loaded picture ----
            _status.Dock = DockStyle.Top;
            _status.Height = 28;
            _status.Text = "No image loaded";
            _status.ForeColor = ColorsEditor.Dim;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(_status);

            var buttons = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 34,
                ColumnCount = 2,
                BackColor = ColorsEditor.Back
            };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            var load = new Button
            {
                Text = "Load Image…",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 4, 2)
            };
            StyleButton(load);
            load.Click += (_, _) => LoadPicture();
            buttons.Controls.Add(load, 0, 0);

            var clear = new Button
            {
                Text = "Clear",
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 2, 0, 2)
            };
            StyleButton(clear);
            clear.Click += (_, _) =>
            {
                _box?.ClearImage();
                SyncFromBox();
            };
            buttons.Controls.Add(clear, 1, 0);

            root.Controls.Add(buttons);

            // ---- Filters ----
            root.Controls.Add(MakeSection("FILTERS — these change the picture, not the generated art"));

            root.Controls.Add(BuildFilterRow("Brightness", _brightness, -100, 100,
                v => Apply(box => box.ImageBrightness = v)));
            root.Controls.Add(BuildFilterRow("Contrast", _contrast, -100, 100,
                v => Apply(box => box.ImageContrast = v)));
            root.Controls.Add(BuildFilterRow("Saturation", _saturation, -100, 100,
                v => Apply(box => box.ImageSaturation = v)));
            root.Controls.Add(BuildFilterRow("Sharpen", _sharpen, 0, 100,
                v => Apply(box => box.ImageSharpen = v)));
            root.Controls.Add(BuildFilterRow("Blur", _blur, 0, 100,
                v => Apply(box => box.ImageBlur = v)));

            // ---- Fit note ----
            root.Controls.Add(MakeSection("FIT"));

            var fit = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                Text = "Cover fit: the picture fills the whole L, centred, and is clipped to the shape.",
                ForeColor = ColorsEditor.Dim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            root.Controls.Add(fit);

            // ---- Footer ----
            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = ColorsEditor.Back,
                Padding = new Padding(0, 2, 0, 0)
            };

            var reset = new Button { Text = "Reset All", Width = 100 };
            StyleButton(reset);
            reset.Click += (_, _) => ResetFilters();
            footer.Controls.Add(reset);

            root.Controls.Add(footer);
            Controls.Add(root);
        }

        private Control BuildFilterRow(
            string name,
            TechTrackBar bar,
            int min,
            int max,
            Action<int> apply)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 28,
                ColumnCount = 3,
                BackColor = ColorsEditor.Back
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));

            row.Controls.Add(MakeLabel(name), 0, 0);

            var valueLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "0",
                ForeColor = ColorsEditor.Dim,
                TextAlign = ContentAlignment.MiddleCenter
            };

            bar.Dock = DockStyle.Fill;
            bar.MinValue = min;
            bar.MaxValue = max;
            bar.Margin = new Padding(0, 4, 6, 4);
            bar.ValueChanged += (_, _) =>
            {
                valueLabel.Text = bar.Value.ToString();
                apply(bar.Value);
            };
            row.Controls.Add(bar, 1, 0);
            row.Controls.Add(valueLabel, 2, 0);

            return row;
        }

        // =========================================================
        // ACTIONS
        // =========================================================

        private void Apply(Action<ImageBoxSurface> write)
        {
            if (_syncing)
                return;

            if (_box is { } b)
                write(b);
        }

        private void ResetFilters()
        {
            _syncing = true;
            _brightness.Value = 0;
            _contrast.Value = 0;
            _saturation.Value = 0;
            _sharpen.Value = 0;
            _blur.Value = 0;
            _syncing = false;

            if (_box is { } b)
            {
                b.ImageBrightness = 0;
                b.ImageContrast = 0;
                b.ImageSaturation = 0;
                b.ImageSharpen = 0;
                b.ImageBlur = 0;
            }

            SyncFromBox();
        }

        private void LoadPicture()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.webp|All files|*.*",
                Title = "Load an image into the ImageBox"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                // LoadImage switches the control's Content to SourceImage, so
                // the picture shows and the mode radios follow.
                _box?.LoadImage(dialog.FileName);
            }
            catch (Exception error)
            {
                MessageBox.Show(
                    this,
                    $"That file could not be loaded as an image.\n\n{error.Message}",
                    "Load Image",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            SyncFromBox();
        }

        // =========================================================
        // SYNC
        // =========================================================

        private void SyncFromBox()
        {
            ImageBoxSurface? box = _box;
            if (box is null)
                return;

            _syncing = true;
            try
            {
                _brightness.Value = box.ImageBrightness;
                _contrast.Value = box.ImageContrast;
                _saturation.Value = box.ImageSaturation;
                _sharpen.Value = box.ImageSharpen;
                _blur.Value = box.ImageBlur;

                if (box.SourceImage is { } image)
                {
                    _status.Text = $"{image.Width} × {image.Height} px loaded";
                    _status.ForeColor = ColorsEditor.Fg;
                }
                else
                {
                    _status.Text = "No image loaded — use Load Image…";
                    _status.ForeColor = ColorsEditor.Dim;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        // =========================================================
        // HELPERS
        // =========================================================

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            ForeColor = ColorsEditor.Dim,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 8, 0)
        };

        private static Label MakeSection(string text) => new()
        {
            Text = text,
            ForeColor = ColorsEditor.Accent,
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(2, 2, 0, 0)
        };

        private static void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = ColorsEditor.Panel;
            b.ForeColor = ColorsEditor.Fg;
            b.FlatAppearance.BorderColor = ColorsEditor.Edge;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
        }
    }


    /// <summary>
    /// The editor stack for an <see cref="ImageBoxSurface"/>: a Surface group box with
    /// None / Color / Image radios above the editor that matches — nothing for
    /// None, the generated-colour panel (<see cref="ColorsEditor"/>) for
    /// Color, and the loaded-picture panel (<see cref="ImageBoxImageEditor"/>)
    /// for Image.
    ///
    /// It is an ordinary <see cref="UserControl"/>, and it is hidden from the
    /// toolbox: <see cref="ImageBox"/> no longer lays out radios or panels, and
    /// the two editors are dropped separately when a host for the radios is
    /// wanted. The same radios and
    /// <see cref="ImageBoxSurface.Content"/> track each other in both directions, so
    /// loading a picture anywhere flips them to Image by itself.
    /// </summary>
    [ToolboxItem(false)]
    public class ImageBoxEditorHost : UserControl
    {
        private readonly ColorsEditor _colorEditor = new();
        private readonly ImageBoxImageEditor _imageEditor = new();
        private readonly Label _emptyHint = new();

        private GroupBox? _modeGroup;

        private readonly RadioButton _modeNone = new();
        private readonly RadioButton _modeColor = new();
        private readonly RadioButton _modeImage = new();

        private ImageBoxSurface? _box;
        private bool _syncing;

        /// <summary>Parameterless constructor used by <see cref="WizardControlsHost"/>.</summary>
        public ImageBoxEditorHost()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = ColorsEditor.Back;
            ForeColor = ColorsEditor.Fg;
            Font = new Font("Segoe UI", 9F);
            BuildLayout();
            SyncModes();
        }

        public ImageBoxEditorHost(ImageBoxSurface box) : this()
        {
            TargetImageBox = box;
        }

        /// <summary>The Surface group box holding the None / Color / Image radios.</summary>
        internal GroupBox? ModeGroup => _modeGroup;

        /// <summary>The generated-colour panel.</summary>
        internal ColorsEditor ColorEditor => _colorEditor;

        /// <summary>The loaded-picture panel.</summary>
        internal ImageBoxImageEditor ImageEditor => _imageEditor;

        /// <summary>The ImageBoxSurface these editors control.</summary>
        [Category("ImageBox")]
        [Description("The ImageBox these editors control.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public ImageBoxSurface? TargetImageBox
        {
            get => _box;
            set
            {
                if (ReferenceEquals(_box, value))
                    return;

                if (_box is not null)
                    _box.ContentChanged -= OnContentChanged;

                _box = value;

                if (_box is not null)
                    _box.ContentChanged += OnContentChanged;

                _colorEditor.TargetImageBox = value;
                _imageEditor.TargetImageBox = value;

                SyncModes();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _box is not null)
                _box.ContentChanged -= OnContentChanged;

            base.Dispose(disposing);
        }

        // =========================================================
        // LAYOUT
        // =========================================================

        private void BuildLayout()
        {
            _emptyHint.Dock = DockStyle.Fill;
            _emptyHint.Text =
                "No editor.\r\nPick Color for generated art or Image for the loaded picture.";
            _emptyHint.ForeColor = ColorsEditor.Dim;
            _emptyHint.TextAlign = ContentAlignment.MiddleCenter;
            _emptyHint.Visible = false;

            _colorEditor.Dock = DockStyle.Fill;
            _colorEditor.Visible = false;

            _imageEditor.Dock = DockStyle.Fill;
            _imageEditor.Visible = false;

            // Only one of these is visible at a time, so they can share the area.
            var host = new Panel { Dock = DockStyle.Fill, BackColor = ColorsEditor.Back };
            host.Controls.Add(_emptyHint);
            host.Controls.Add(_imageEditor);
            host.Controls.Add(_colorEditor);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = ColorsEditor.Back,
                Padding = new Padding(6, 2, 6, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            layout.Controls.Add(BuildModeGroup(), 0, 0);
            layout.Controls.Add(host, 0, 1);
            Controls.Add(layout);
        }

        /// <summary>The None / Color / Image radios that choose the editor.</summary>
        private GroupBox BuildModeGroup()
        {
            var group = new GroupBox
            {
                Text = "Surface",
                Dock = DockStyle.Fill,
                ForeColor = ColorsEditor.Dim,
                BackColor = ColorsEditor.Back,
                // Fill the whole 46 px band: the default margin would leave the
                // frame too short for the radios.
                Margin = new Padding(0),
                Padding = new Padding(6, 4, 6, 2)
            };

            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = ColorsEditor.Back
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));

            row.Controls.Add(ConfigureRadio(_modeNone, "None", ImageBoxContent.None), 0, 0);
            row.Controls.Add(ConfigureRadio(_modeColor, "Color", ImageBoxContent.GeneratedColor), 1, 0);
            row.Controls.Add(ConfigureRadio(_modeImage, "Image", ImageBoxContent.SourceImage), 2, 0);

            group.Controls.Add(row);
            _modeGroup = group;
            return group;
        }

        private RadioButton ConfigureRadio(
            RadioButton radio,
            string text,
            ImageBoxContent mode)
        {
            radio.Text = text;
            radio.AutoSize = false;
            radio.Dock = DockStyle.Fill;
            radio.BackColor = ColorsEditor.Back;
            radio.ForeColor = ColorsEditor.Fg;
            radio.Margin = new Padding(0, 1, 0, 0);

            radio.CheckedChanged += (_, _) =>
            {
                if (_syncing || !radio.Checked)
                    return;

                if (_box is { } box)
                    box.Content = mode;

                ShowEditor(mode);
            };

            return radio;
        }

        /// <summary>Shows only the panel that matches the mode; None shows the hint.</summary>
        private void ShowEditor(ImageBoxContent mode)
        {
            _colorEditor.Visible = mode == ImageBoxContent.GeneratedColor;
            _imageEditor.Visible = mode == ImageBoxContent.SourceImage;
            _emptyHint.Visible = mode == ImageBoxContent.None;
        }

        /// <summary>
        /// Pulls the mode out of the control into the radios and panels. A
        /// host with no <see cref="TargetImageBox"/> yet shows the colour
        /// editor, so it is not an empty box in the designer.
        /// </summary>
        private void SyncModes()
        {
            _syncing = true;
            try
            {
                ImageBoxContent mode =
                    _box?.Content ?? ImageBoxContent.GeneratedColor;

                _modeNone.Checked = mode == ImageBoxContent.None;
                _modeColor.Checked = mode == ImageBoxContent.GeneratedColor;
                _modeImage.Checked = mode == ImageBoxContent.SourceImage;

                ShowEditor(mode);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnContentChanged(object? sender, EventArgs e) => SyncModes();
    }
}
