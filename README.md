# Wizard Controls for WinForms

[![NuGet](https://img.shields.io/nuget/v/WizardControls.WinForms.svg)](https://www.nuget.org/packages/WizardControls.WinForms)
[![NuGet downloads](https://img.shields.io/nuget/dt/WizardControls.WinForms.svg)](https://www.nuget.org/packages/WizardControls.WinForms)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A dark-themed Windows Forms control pack. The centrepiece is `ImageBox`: a single
L-shaped surface that clips one image across both arms, with lettered drag handles
for every corner radius and arm length, plus editors for generated colour art and
source-image filters.

Targets `net10.0-windows` (Windows Forms).

![ImageBox as it drops on a form: the L surface with lettered handles, the Surface editor with colour mix and filter sliders, and a property grid over the same control. At run time the editors hide and only the surface is left.](https://raw.githubusercontent.com/DwainSnickles/WizardControl/main/docs/wizardcontrol-host.png)

![The surface on its own: an L-shaped area filled with generated colour art, outlined by a thin border with handles A to H](https://raw.githubusercontent.com/DwainSnickles/WizardControl/main/docs/wizardcontrol-imagebox.png)

Both pictures are rendered straight from the controls by `DrawToBitmap` — no mockups.

## Install

```
dotnet add package WizardControls.WinForms
```

## What's in the box

| Type | Namespace | What it does |
| --- | --- | --- |
| `ImageBox` | `WizardControl.Controls` | The control you drop. Builds the whole stack itself: the L surface with handles A–H, the Surface editor and a `PropertyGrid` in the designer, and just the L at run time. The gallery settings (`TopHeight`, `SideWidth`, the four corner radii, `Content`, the generated art and the picture filters) live on it and forward to `Surface`, so code talks to the control it dropped. |
| `ImageBoxSurface` | `WizardControl.Controls` | The bare L surface: geometry, painting, the A–H drag handles. `ImageBox.Surface` is one of these; construct it directly when you want the surface with no editor around it. |
| `WizardControlsHost` | `WizardControl.Controls` | Legacy alias for `ImageBox`, hidden from the toolbox. Kept so forms and code written against the old name still compile and behave the same. |
| `ColorsEditor` | `WizardControl.Controls` | Panel for the generated colour art: palette, weights, seed, brightness/contrast/saturation/sharpness and zoom/pan. |
| `ImageBoxDesignForm` | `WizardControl` | The built-in design surface for `ImageBox`. Show it yourself to get the same view. |
| `TechTrackBar` | `WizardControl.Controls` | Small dark slider with a cyan-to-indigo fill. |
| `ShapeEditorDialog` | `WizardControl.Controls` | Live copy of an `ImageBox` opened from the designer's **Edit Shape…** verb. |
| `ColorArtGenerator`, `ImageFilters` | `WizardControl.Services` | The generators behind the colour art and the filter stack. |

`ImageBox` is the only control in the Visual Studio toolbox. `ImageBoxSurface`,
the editor panels (`ColorsEditor`, `ImageBoxImageEditor`, `ImageBoxEditorHost`),
`TechTrackBar`, `ImageBoxDesignForm` and the `WizardControlsHost` alias are all
marked `[ToolboxItem(false)]`: `ImageBox` builds them itself, so dropping that
one control gives you the surface and every editor at once.

## Quick start

Drop `ImageBox` on a form. The designer shows the surface with its editors so
you can set the control up in place; when the app runs the editor columns hide
themselves and only the L design is left:

```csharp
using WizardControl.Controls;

var box = new ImageBox { Dock = DockStyle.Fill };
Controls.Add(box);

box.Content = ImageBoxContent.SourceImage;
box.LoadImage(@"C:\pictures\hero.jpg");
```

The gallery properties are on the control itself, and they edit the surface
underneath:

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

When you want the bare L with no editor around it, use the surface directly:

```csharp
var surface = new ImageBoxSurface { Dock = DockStyle.Fill, ShowHandles = true };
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
