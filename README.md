# Wizard Controls for WinForms

[![NuGet](https://img.shields.io/nuget/v/WizardControls.WinForms.svg)](https://www.nuget.org/packages/WizardControls.WinForms)
[![NuGet downloads](https://img.shields.io/nuget/dt/WizardControls.WinForms.svg)](https://www.nuget.org/packages/WizardControls.WinForms)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A dark-themed Windows Forms control pack. The centrepiece is `ImageBox`: a single
L-shaped surface that clips one image across both arms, with lettered drag handles
for every corner radius and arm length, plus editors for generated colour art and
source-image filters.

Targets `net10.0-windows` (Windows Forms).

![ImageBox as it drops on a form: the L-shaped surface with its lettered drag handles.](https://raw.githubusercontent.com/DwainSnickles/WizardControl/main/docs/wizardcontrol-host.png)

![The surface on its own: an L-shaped area filled with generated colour art, outlined by a thin border with handles A to H](https://raw.githubusercontent.com/DwainSnickles/WizardControl/main/docs/wizardcontrol-imagebox.png)

Both pictures are rendered straight from the controls by `DrawToBitmap` — no mockups.

## Install

```
dotnet add package WizardControls.WinForms
```

## What's in the box

| Type | Namespace | What it does |
| --- | --- | --- |
| `ImageBox` | `WizardControl.Controls` | The L itself, in the toolbox: geometry, painting, the A–H drag handles, the generated art and the picture filters. It contains no editor panels and no property grid, so the L is the whole control at design time and at run time. |
| `ImageBoxSurface` | `WizardControl.Controls` | The base control: geometry, painting, the A–H drag handles. `ImageBox` and `WizardControlsHost` are this type, so `ImageBox.Surface` is the control itself; construct it directly when you want the bare control without those names. |
| `WizardControlsHost` | `WizardControl.Controls` | An empty dark container for building the gallery by hand: drop an `ImageBox` and the editors into it at design time. It carries no gallery of its own, so every child is yours to place. Not a toolbox item: the design host refuses to nest a type in a design view of that same type. |
| `ColorsEditor` | `WizardControl.Controls` | Panel for the generated colour art, in the toolbox: palette, weights, seed, brightness/contrast/saturation/sharpness and zoom/pan. Drop it on a form that holds an `ImageBox` and it binds to the surface it finds. |
| `ImageBoxImageEditor` | `WizardControl.Controls` | Panel for the loaded picture, in the toolbox: brightness, contrast, saturation, sharpen, blur and the picture verbs. Binds the same way. |
| `ImageBoxDesignForm` | `WizardControl` | The built-in design surface for `ImageBox`. Show it yourself to get the same view. |
| `TechTrackBar` | `WizardControl.Controls` | Small dark slider with a cyan-to-indigo fill. |
| `ShapeEditorDialog` | `WizardControl.Controls` | Live copy of an `ImageBox` opened from the designer's **Edit Shape…** verb. |
| `ColorArtGenerator`, `ImageFilters` | `WizardControl.Services` | The generators behind the colour art and the filter stack. |

`ImageBox` is the control in the Visual Studio toolbox: drop it on a form, or
into a `WizardControlsHost` container, and the A–H handles shape the L in
place. It carries two designers, and the design host picks by role: the
document designer when the control is opened on its own, and an ordinary
control designer when it is dropped on a form. `WizardControlsHost` is an empty
container for assembling the gallery by hand, and `ColorsEditor` and
`ImageBoxImageEditor` are in the toolbox too, so every piece is placed where
you want it. `ImageBoxSurface`, `ImageBoxEditorHost`, `WizardControlsHost`,
`TechTrackBar` and `ImageBoxDesignForm` are marked `[ToolboxItem(false)]`; the
host is left out of the toolbox because dropping one into its own design view
is refused by the design host as a circular dependency.

In the designer an A–H drag announces the properties it changes to the design
surface's change service, so one drag is one undo step and the new arm lengths,
radii and control size are written into the form instead of only being
repainted. Every handle also has a verb — `A: top-right radius +4` through
`H: height +8` — that moves it one step exactly as a drag would, next to
`Edit Shape…`. The verbs are offered on the gallery and on the
`WizardControlsHost` that contains it.

## Quick start

Drop `ImageBox` on a form (or into a `WizardControlsHost` container): the
lettered handles shape the L in the designer. Everything the editors set is a property on the
control, so the Properties window, a dropped `ColorsEditor` /
`ImageBoxImageEditor`, and code all do the same thing:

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
