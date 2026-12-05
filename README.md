# Wizard Controls for WinForms

[![NuGet](https://img.shields.io/nuget/v/WizardControls.WinForms.svg)](https://www.nuget.org/packages/WizardControls.WinForms)
[![NuGet downloads](https://img.shields.io/nuget/dt/WizardControls.WinForms.svg)](https://www.nuget.org/packages/WizardControls.WinForms)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A dark-themed Windows Forms control pack. The centrepiece is `ImageBox`: a single
L-shaped surface that clips one image across both arms, with lettered drag handles
for every corner radius and arm length, plus editors for generated colour art and
source-image filters.

Targets `net10.0-windows` (Windows Forms).

![The gallery host in the designer: an ImageBox surface with lettered handles, the Surface editor with colour mix and filter sliders, and a property grid over the same control. At run time the editors hide and only the surface is left.](https://raw.githubusercontent.com/DwainSnickles/WizardControl/main/docs/wizardcontrol-host.png)

![ImageBox on its own: an L-shaped surface filled with generated colour art, outlined by a thin border with handles A to H](https://raw.githubusercontent.com/DwainSnickles/WizardControl/main/docs/wizardcontrol-imagebox.png)

Both pictures are rendered straight from the controls by `DrawToBitmap` — no mockups.

## Install

```
dotnet add package WizardControls.WinForms
```

## What's in the box

| Type | Namespace | What it does |
| --- | --- | --- |
| `ImageBox` | `WizardControl.Controls` | L-shaped image surface. Geometry (`TopHeight`, `SideWidth`, the four corner radii) is editable by dragging handles A–H, or in the `PropertyGrid`. Paints either a source image or generated colour art. |
| `WizardControlsHost` | `WizardControl.Controls` | Drop-in gallery: the `ImageBox` with its handles, plus the Surface editor and a `PropertyGrid` in the designer. At run time the editors hide and only the L surface remains. |
| `ColorsEditor` | `WizardControl.Controls` | Panel for the generated colour art: palette, weights, seed, brightness/contrast/saturation/sharpness and zoom/pan. |
| `ImageBoxDesignForm` | `WizardControl` | The built-in design surface for `ImageBox`. Show it yourself to get the same view. |
| `TechTrackBar` | `WizardControl.Controls` | Small dark slider with a cyan-to-indigo fill. |
| `ShapeEditorDialog` | `WizardControl.Controls` | Live copy of an `ImageBox` opened from the designer's **Edit Shape…** verb. |
| `ColorArtGenerator`, `ImageFilters` | `WizardControl.Services` | The generators behind the colour art and the filter stack. |

`WizardControlsHost` is the only control in the Visual Studio toolbox. `ImageBox`,
the editor panels (`ColorsEditor`, `ImageBoxImageEditor`, `ImageBoxEditorHost`),
`TechTrackBar` and `ImageBoxDesignForm` are marked `[ToolboxItem(false)]`:
`WizardControlsHost` builds them itself, so dropping that one control gives you
the surface and every editor at once. Create `ImageBox` in code when you want it
alone.

## Quick start

Drop `WizardControlsHost` on a form (it builds its own layout), then reach the
surface through `Surface`. The designer shows the surface with its editors so
you can set the control up in place; when the app runs the editor columns are
hidden and only the L design is left:

```csharp
using WizardControl.Controls;

var host = new WizardControlsHost { Dock = DockStyle.Fill };
Controls.Add(host);

host.Surface.Content = ImageBoxContent.SourceImage;
host.Surface.LoadImage(@"C:\pictures\hero.jpg");
```

Or use `ImageBox` on its own:

```csharp
var box = new ImageBox
{
    Dock = DockStyle.Fill,
    TopHeight = 140,
    SideWidth = 180,
    ShowHandles = true,
    Content = ImageBoxContent.GeneratedColor
};

box.GeometryChanged += (_, _) => { /* handle new arm lengths / radii */ };
```

## Building

```
dotnet build WizardControl.slnx
dotnet pack  WizardControl.csproj -c Release -o artifacts
```

This project is a class library, so `dotnet run` does not apply. The design
surface demo runs from `../Wizard Control Test`, a local WinForms harness that
is not part of this repository; to launch `ImageBoxDesignForm` from here
instead, set `<OutputType>` back to `WinExe`.

## License

MIT — see [LICENSE](LICENSE).
