namespace WizardControl.Controls
{
    /// <summary>
    /// What an <see cref="ImageBoxSurface"/> paints, and therefore which editor the
    /// Surface panel shows: nothing, procedurally generated colour art, or
    /// the loaded source picture.
    /// </summary>
    public enum ImageBoxContent
    {
        /// <summary>Nothing is painted and no editor is shown.</summary>
        None,

        /// <summary>Generated colour art, edited by <see cref="ColorsEditor"/>.</summary>
        GeneratedColor,

        /// <summary>The loaded picture, edited by <see cref="ImageBoxImageEditor"/>.</summary>
        SourceImage
    }
}
