namespace WizardControl.Controls
{
    partial class WizardControlsHost
    {
        private TableLayoutPanel _layout;
        private ImageBox _surface;
        private ImageBoxEditorHost _editor;
        private PropertyGrid _grid;

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            _surface = new ImageBox();
            _editor = new ImageBoxEditorHost();
            _grid = new PropertyGrid();
            _layout = new TableLayoutPanel();
            _layout.SuspendLayout();
            SuspendLayout();
            //
            // _layout
            //
            _layout.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            _layout.ColumnCount = 3;
            _layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            _layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 460F));
            _layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 240F));
            _layout.Controls.Add(_surface, 0, 0);
            _layout.Controls.Add(_editor, 1, 0);
            _layout.Controls.Add(_grid, 2, 0);
            _layout.Dock = System.Windows.Forms.DockStyle.Fill;
            _layout.Location = new System.Drawing.Point(0, 0);
            _layout.Name = "layoutPanel";
            _layout.RowCount = 1;
            _layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            _layout.Size = new System.Drawing.Size(850, 450);
            _layout.TabIndex = 0;
            //
            // _surface
            //
            _surface.Dock = System.Windows.Forms.DockStyle.Fill;
            _surface.Margin = new System.Windows.Forms.Padding(8);
            _surface.MinimumSize = new System.Drawing.Size(180, 140);
            _surface.Name = "imageBoxSurface1";
            _surface.Size = new System.Drawing.Size(334, 434);
            _surface.TabIndex = 0;
            //
            // _editor
            //
            _editor.Dock = System.Windows.Forms.DockStyle.Fill;
            _editor.Margin = new System.Windows.Forms.Padding(0, 8, 8, 8);
            _editor.Name = "editorHost1";
            _editor.Size = new System.Drawing.Size(444, 434);
            _editor.TabIndex = 1;
            _editor.TargetImageBox = _surface;
            //
            // _grid
            //
            _grid.Dock = System.Windows.Forms.DockStyle.Fill;
            _grid.Margin = new System.Windows.Forms.Padding(0, 8, 8, 8);
            _grid.Name = "propertyGrid1";
            _grid.Size = new System.Drawing.Size(224, 434);
            _grid.TabIndex = 2;
            //
            // WizardControlsHost
            //
            Controls.Add(_layout);
            _layout.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
    }
}
