using System.ComponentModel;

namespace WizardControl.Controls
{
    /// <summary>
    /// Legacy name for <see cref="ImageBox"/>. The gallery layout (surface,
    /// Surface editor and property grid) now lives on the <see cref="ImageBox"/>
    /// control itself, so dropping that one control is the whole stack. This
    /// type is kept, hidden from the toolbox, so forms and code written against
    /// <c>WizardControlsHost</c> keep compiling and behave the same.
    /// </summary>
    [ToolboxItem(false)]
    public class WizardControlsHost : ImageBox
    {
    }
}
