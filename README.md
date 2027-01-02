<img src="logo-with-text.png" alt="StaadPro.Interop" width="400" />

# StaadPro.Interop

[![Build and Test](https://github.com/StruXllence/StaadPro.Interop/actions/workflows/build-and-test.yml/badge.svg)](https://github.com/StruXllence/StaadPro.Interop/actions/workflows/build-and-test.yml) [![NuGet preview](https://img.shields.io/nuget/vpre/StaadPro.Interop?style=flat-square)](https://www.nuget.org/packages/StaadPro.Interop) [![License: Apache-2.0](https://img.shields.io/badge/License-Apache%202.0-blue?style=flat-square)](LICENSE) [![Runtime: .NET Framework 4.8.1](https://img.shields.io/badge/.NET_Framework-4.8.1-512BD4?style=flat-square)](docs/Installation.md)

**More from StruXllence**

[![Draftzy](https://img.shields.io/badge/Draftzy-CAD-2563EB?style=flat-square)](https://struxllence.com/apps/windows/draftzy/) [![DiskContour](https://img.shields.io/badge/DiskContour-Storage%20analyzer-087E8B?style=flat-square)](https://struxllence.com/software/#diskcontour) [![Typluency](https://img.shields.io/badge/Typluency-Typing%20tutor-6D28D9?style=flat-square)](https://struxllence.com/apps/windows/typluency/)

Explore [ReInventCapture](https://struxllence.com/apps/windows/reinventcapture/), whose Windows installer is pending, and follow [ReInventAudio](https://struxllence.com/software/#reinventaudio) and [ReInventVideo](https://struxllence.com/software/#reinventvideo) in development. [Windows software catalog](https://struxllence.com/software/).

**Automate Bentley STAAD.Pro from C#.** Read or update analytical geometry, work with loads and supports, and retrieve analysis results through typed OpenSTAAD APIs with XML IntelliSense.

Use `StaadPro.Interop` for **.NET Framework 4.8.1** applications on Windows. For modern .NET applications on Windows, use [StaadPro.Interop.Core](https://github.com/StruXllence/StaadPro.Interop.Core). Live automation uses a separately installed and licensed STAAD.Pro session.

[NuGet](https://www.nuget.org/packages/StaadPro.Interop) · [API guides](#api-guides) · [Release notes](docs/Release-Notes.md) · [Report an issue](https://github.com/StruXllence/StaadPro.Interop/issues/new/choose)

## Installation and runtime

In Visual Studio, open **Tools → NuGet Package Manager → Package Manager Console**. Replace `YourApp` with the name of your .NET Framework 4.8.1 project and run:

~~~powershell
Install-Package StaadPro.Interop -ProjectName YourApp -IncludePrerelease
~~~

In the graphical NuGet Package Manager, select **Include prerelease** and search for `StaadPro.Interop`. The [installation guide](docs/Installation.md) covers SDK-style projects, exact versions and local feeds.

## Quick start

Open an analytical model in STAAD.Pro and run this console example to print its primary load cases.

~~~csharp
using System;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Services;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using (var wrapper = OpenStaadWrapperProvider.GetRunning())
        {
            if (wrapper?.Load == null)
                throw new InvalidOperationException("Open a STAAD model exposing OpenSTAAD first.");

            foreach (var loadCase in wrapper.Load.GetLoadCasesOfType(LoadCaseType.PrimaryLoad))
                Console.WriteLine(loadCase.Id + ": " + loadCase.Title);
        }
    }
}
~~~
Call OpenSTAAD on the application's established STA thread. For a specific model path or a different acquisition mode, see [connection and lifecycle guidance](docs/Installation.md#acquire-a-specific-model).

## API guides

| Area | Explore |
| --- | --- |
| Connect and manage models | [Wrapper](docs/Wrapper.md) · [Root](docs/Root.md) |
| Nodes, beams, plates and groups | [Geometry](docs/Geometry.md) |
| Load cases and assignments | [Load](docs/Load.md) · [query contracts](docs/Load-Queries.md) |
| Materials, sections and specifications | [Property](docs/Property.md) |
| Analysis results and steel-design observations | [Output](docs/Output.md) |
| Supports and analysis commands | [Support and Commands](docs/Commands-and-Support.md) |
| Design briefs and assignments | [Design](docs/Design.md) |
| Report tables and formatting | [Table](docs/Table-Report-Foundations.md) |
| Graphical orientation, zoom, visibility and selection | [View](docs/View-Entity-Visibility.md) |

## Latest preview — 1.0.0-preview.20270102

Use `wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces` to include the connected plates' corner actions at the requested joint. The result shows each plate's contribution, the combined joint action, and the transferred and converted member-face action. [Connected plate force examples](docs/IdeaStatiCa-Member-End-Forces.md#include-connected-plate-corner-forces).

## 1.0.0-preview.20270101

Use `wrapper.IdeaStatiCa.GetMemberEndForces` to read local and global end actions for an analytical member, an incidence joint and solved load cases. The result includes the joint moment transfer and converted IDEA StatiCa force components. [Member-end force examples](docs/IdeaStatiCa-Member-End-Forces.md).

## 1.0.0-preview.20261231

Use `wrapper.IdeaStatiCa.GetPlatesConnectedToMember` with an analytical member number or a `Beam` to retrieve plates whose corners include both member endpoints. [Member-to-plate connectivity examples](docs/Geometry.md#find-plates-that-contain-both-member-endpoints).

## Detached geometry diagnostics

Use `GetBeamsWithinRadius(...)`, `GetBoundingBox(...)` and `IsConnectedToBeam(...)` for detached radial filtering, named bounds and endpoint connectivity. Nearest searches, duplicate-node groups and zero-length checks are also available. These helpers inspect supplied entities without native model changes. See [geometry diagnostics](docs/Geometry-Diagnostics.md) for identity, tolerance, materialization and error contracts.

## Compatibility and preview status

The package is a preview. The Windows build runs offline tests and verifies that a fresh NuGet consumer can install the package and use its XML IntelliSense. [Release notes](docs/Release-Notes.md) identify the implemented APIs and validation scope. Earlier public packages retain the license terms shipped with them.

## Contribute and get help

Documentation improvements, offline regression tests, examples and reproducible bug reports are welcome. Read [CONTRIBUTING](CONTRIBUTING.md), fork the repository for your change, or [propose a focused issue](https://github.com/StruXllence/StaadPro.Interop/issues/new/choose). A STAAD license is needed only for live integration work.

~~~powershell
git clone https://github.com/StruXllence/StaadPro.Interop.git
cd StaadPro.Interop
dotnet build StaadPro.Interop.sln -c Release
dotnet test tests/StaadPro.Interop.Tests/StaadPro.Interop.Tests.csproj -c Release --no-build
~~~
Use the [primary forum](https://forum.struxllence.com) for engineering discussions and [GitHub Issues](https://github.com/StruXllence/StaadPro.Interop/issues) for package defects. Read the [code of conduct](CODE_OF_CONDUCT.md).

## StruXllence resources

[![YouTube @StruXllence](https://img.shields.io/badge/YouTube-%40StruXllence-FF0000?style=flat-square&logo=youtube&logoColor=white)](https://www.youtube.com/@StruXllence) [![Website — live](https://img.shields.io/badge/Website-Live-16A34A?style=flat-square)](https://struxllence.com) [![Community forum](https://img.shields.io/badge/Community-Forum-0866C6?style=flat-square)](https://forum.struxllence.com) [![Revamp forum — preview](https://img.shields.io/badge/Revamp%20forum-Preview-7657B5?style=flat-square)](https://new-forum.struxllence.com)

The [StruXllence website](https://struxllence.com) is live. Join the community forum for structural-engineering discussions, explore the forum preview, or follow @StruXllence on YouTube. Report package defects through [GitHub Issues](https://github.com/StruXllence/StaadPro.Interop/issues).

By **Srinivasa Rao Masanam**. Published by **StruXllence**.

## StruXllence themes for Visual Studio Code

[![Install StruXllence Themes from Visual Studio Marketplace](https://img.shields.io/badge/StruXllence%20Themes-Install-007ACC?style=flat-square)](https://marketplace.visualstudio.com/items?itemName=StruXllence.struxllence-themes)

Code your C# and OpenSTAAD tools with **StruXllence Themes**, a dark and light Visual Studio Code theme suite with matching file and product icons by Srinivasa Rao Masanam.

[Install StruXllence Themes from the Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=StruXllence.struxllence-themes) or use the command line:

~~~powershell
code --install-extension StruXllence.struxllence-themes
# For VS Code Insiders:
code-insiders --install-extension StruXllence.struxllence-themes
~~~

After installation, run **Preferences: Color Theme** and select **StruXllence Dark** or **StruXllence Light**. See the [theme previews and icon setup](https://github.com/StruXllence/struxllence-themes). The editor theme is optional and is installed separately from the NuGet library.

## License and attribution

[Apache License 2.0](LICENSE). **Copyright (c) 2026 StruXllence**. Original author: **Srinivasa Rao Masanam**. Keep applicable license and attribution notices and mark modified files as required. The retained [MIT-origin notice](LICENSES/MIT-legacy.txt) applies where relevant. See [licensing guidance](docs/Licensing.md), [NOTICE](NOTICE.md), [citation](CITATION.cff) and [name/logo guidance](TRADEMARKS.md).

## Independence and trademarks

StaadPro.Interop is independent and is not affiliated with, sponsored by, endorsed by or officially supported by Bentley Systems, Incorporated or its subsidiaries or affiliates. Bentley, STAAD, STAAD.Pro and OpenSTAAD are trademarks or registered trademarks of their respective owners. Names identify interoperability and do not imply endorsement. A separately licensed STAAD.Pro installation is required; see [NOTICE](NOTICE.md).

Ported `GetUnwrappedAngles(nodes, origin)` and detached `GetBeamsWithNoGroupAssignment(beamsCollection, groups)` with complete XML IntelliSense. Angle results use immutable named `UnwrappedNodeAngle` records in outward XZ radians; group filtering captures analytical IDs and returns owned, read-only results without native queries. See [geometry diagnostics](docs/Geometry-Diagnostics.md) for seam/order, equality and snapshot behavior.
