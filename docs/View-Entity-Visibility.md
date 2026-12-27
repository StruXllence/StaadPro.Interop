# Hiding plates, solids and surfaces

Preview `1.0.0-preview.20261109` adds `HidePlate(Plate plate)`, `HideSolid(int solidId)` and `HideSurface(int surfaceId)` to `IOSView` and `OSViewAdapter`, with matching detailed XML IntelliSense. Each requests a graphical visibility change for one analytical entity and returns the existing `ViewOperationResult` receipt.

| Managed call | Native input | Display request |
| --- | --- | --- |
| `HidePlate(plate)` | One Int32 snapshot of `plate.Id` | Hide the identified plate |
| `HideSolid(solidId)` | The supplied Int32 `solidId` | Hide the identified solid |
| `HideSurface(surfaceId)` | The supplied Int32 `surfaceId` | Hide the identified surface |

## Hide a sequence of plates

Pass plate records to `HidePlates(plates)` when they belong to the current analytical model. The adapter captures and validates every ID before requesting any graphical changes. It calls OpenSTAAD once per ID in the supplied order, including repeats. The empty sequence makes no native calls.

```csharp
var platesToHide = new[] { new StaadPro.Interop.Entities.Plate { Id = 17 }, new StaadPro.Interop.Entities.Plate { Id = 21 } };
wrapper.View.HidePlates(platesToHide);
```

The method stops at the first native failure or replaced binding. Earlier plates can already be hidden. Use `HidePlate` to submit one request with a managed completion receipt.

## Hide a sequence of solids

Call `HideSolids(solidIds)` with the analytical numbers in the acquired model. The adapter validates and snapshots all numbers first, then issues one native request per ID in the supplied order. Repeated IDs stay in the sequence, and an empty input makes no native calls.

```csharp
var solidIdsToHide = new[] { 14, 27 };
wrapper.View.HideSolids(solidIdsToHide);
```

If a native call or binding fails, the batch stops there. Earlier solids can already be hidden.

## Hide surfaces and individual entities

Use `HideSurfaces(surfaceIds)` with analytical surface numbers in the acquired model. The adapter captures and validates the full sequence, then issues a separate native request per ID in input order. An empty sequence makes no native calls. The batch stops at the first native or binding failure. Earlier requests can already have affected the view.

Pass an `IEntity` to `HideEntity(entity)` for one native request using its positive numeric ID. OpenSTAAD resolves the identifier as a beam, plate, solid or surface. Both commands return void. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
wrapper.View.HideSurfaces(surfaceIds: new[] { 63, 71 });
wrapper.View.HideEntity(entity: new StaadPro.Interop.Entities.Plate { Id = 17 });
```

## Select entities and groups

Use `SelectEntities(entityType, entities)` with analytical node, beam, plate, solid or surface IDs from the acquired model. Supply a single type for the whole sequence. The adapter reads each ID once, preserves order and repetitions, and submits the complete selection in one `SelectByItemList` call. An empty sequence makes no native calls. The public `EntityType` values map to OpenSTAAD's selection codes.

Use `SelectGroup(groupName)` with the existing group name as written in the model. The adapter passes it verbatim and throws `InvalidOperationException` if OpenSTAAD rejects the request or supplies an invalid acknowledgement. Call both methods on the session's COM apartment and read the model's selection separately when it needs verification. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
var selectedPlates = new[] { new StaadPro.Interop.Entities.Plate { Id = 17 }, new StaadPro.Interop.Entities.Plate { Id = 29 } };
wrapper.View.SelectEntities(entityType: StaadPro.Interop.Enums.EntityType.Plate, entities: selectedPlates);
wrapper.View.SelectGroup(groupName: "_FLOOR_PLATES");
```

## Invert the selection

Call `SelectInverse(entityType)` to request the complement of the acquired view's current selection for nodes, beams, plates, solids or surfaces. The adapter uses the same native type mapping as `SelectEntities`. The request completes without a native acknowledgement. Query the resulting selection if you need to confirm it.

```csharp
wrapper.View.SelectInverse(entityType: StaadPro.Interop.Enums.EntityType.Plate);
```

## Select entities with a missing attribute

Call `SelectByMissingAttribute` to let the acquired View locate entities with a missing property, elastic modulus, material density, thermal expansion coefficient or Poisson ratio. Use `SelectEntities` when you already have entity IDs or `SelectInverse` when you need the complement of the current selection. To confirm what matched, read the selection after the request.

```csharp
wrapper.View.SelectByMissingAttribute(missingAttribute: StaadPro.Interop.Enums.MissingAttribute.Property);
```

## Select parallel members and connected entities

Call `SelectMembersParallelTo(globalAxis)` to request selection of members parallel to global X, Y or Z. The adapter translates the enum value to the axis string required by OpenSTAAD. [Bentley parallel selection guide](https://bentleysystems.service-now.com/community?id=kb_article_view&sysparm_article=KB0115782).

Call `SelectEntitiesConnectedToMember(entityType, beam)` with a beam from the acquired model and a positive `Id`. Use `EntityType.Beam`, `EntityType.Plate` or `EntityType.Solid` for the desired connected entities. The adapter sends the captured member number and the corresponding native code. OpenSTAAD resolves connectivity. Both methods issue one void request on the session's COM apartment. Read the current selection separately when it needs verification. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
wrapper.View.SelectMembersParallelTo(globalAxis: StaadPro.Interop.Enums.GlobalAxis.Z);

var referenceBeam = new StaadPro.Interop.Entities.Beam { Id = 17 };
wrapper.View.SelectEntitiesConnectedToMember(
    entityType: StaadPro.Interop.Enums.EntityType.Plate, beam: referenceBeam);
```

## Select entities connected to a node or plate

Use `SelectEntitiesConnectedToNode(entityType, node)` to select entities meeting at an analytical node. Use `SelectEntitiesConnectedToPlate(entityType, plate)` to select entities connected to a plate. Supply a positive `Id` from the current model. OpenSTAAD resolves the connections, so you can omit node coordinates and plate corners.

The examples below are independent. Replace each example ID with one from the acquired model and run the call you need.

```csharp
var referenceNode = new StaadPro.Interop.Entities.Node { Id = 31 };
wrapper.View.SelectEntitiesConnectedToNode(
    entityType: StaadPro.Interop.Enums.EntityType.Beam, node: referenceNode);

var referencePlate = new StaadPro.Interop.Entities.Plate { Id = 42 };
wrapper.View.SelectEntitiesConnectedToPlate(
    entityType: StaadPro.Interop.Enums.EntityType.Solid, plate: referencePlate);
```

The target can be `EntityType.Beam`, `EntityType.Plate` or `EntityType.Solid`. The native methods use code zero for general geometry. To avoid a broader selection, the adapter rejects `EntityType.Node`, which also has the value zero. Each call runs on the session's COM apartment and returns void. Check the selected entities separately if the next step depends on the result. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

## Select entities connected to a solid

Pass the analytical solid number in the acquired model to `SelectEntitiesConnectedToSolid`. Select connected entities using `EntityType.Beam`, `EntityType.Plate` or `EntityType.Solid`. The number must be positive and belong to the model. OpenSTAAD resolves the connectivity.

```csharp
wrapper.View.SelectEntitiesConnectedToSolid(entityType: StaadPro.Interop.Enums.EntityType.Plate, solidId: 73);
```

Replace `73` with the solid number in your model. The native code zero selects general geometry, so this operation rejects `EntityType.Node`. Use the current selection to verify what the void request selected.

## Annotate beam result diagrams

After analysis, enter Postprocessing and display the beam result diagram you want to annotate. Pass the diagram type and the values to display to `SetBeamAnnotationMode`. Choose `EndValues`, `MaxAbsoluteValues` or `MidSpanValues`. Setting `refreshView` to true asks STAAD.Pro to refresh its viewing windows immediately.

```csharp
wrapper.View.SetBeamAnnotationMode(
    annotationType: StaadPro.Interop.Enums.AnnotationType.MomentDiagram,
    displayMode: StaadPro.Interop.Enums.DiagramValueDisplayMode.EndValues,
    refreshView: true);
```

The example displays bending moment values at beam ends. The request changes the display of available analysis results. Call it on the session's COM apartment. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

## Annotate node displacements and support reactions

Run analysis and enter Postprocessing before setting annotations. Use `SetNodeAnnotationMode` for the X, Y or Z displacement or the resultant displacement magnitude. Use `SetReactionAnnotationMode` for an axis reaction, an axis rotation annotation or the reaction value-only mode.

```csharp
wrapper.View.SetNodeAnnotationMode(
    nodeAnnotationType: StaadPro.Interop.Enums.NodeAnnotationType.ResultantDisplacement,
    refresh: false);
wrapper.View.SetReactionAnnotationMode(
    reactionAnnotationType: StaadPro.Interop.Enums.ReactionAnnotationType.YReaction,
    refresh: true);
```

Display the results you want to annotate. The first call leaves refresh timing to the caller. The second asks STAAD.Pro to refresh its viewing windows. Both send one request and return void. Check the view to verify the annotations. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

## Show or hide diagram labels

Use `SetDiagramMode` when you want to turn the label or display flag for a STAAD diagram on or off. Use a named `DiagramType` value. Pass `refreshView: true` to request a viewing-window refresh. Use the beam, node or reaction annotation methods to select the placement or component of result values.

```csharp
wrapper.View.SetDiagramMode(
    diagramType: StaadPro.Interop.Enums.DiagramType.Displacement,
    showLabel: true,
    refreshView: true);
```

STAAD.Pro 2024 and 2025 use the original diagram codes. STAAD.Pro 2026 shifts the codes from `HidePiping` through `DeckVehicles` down by one. The adapter uses the captured native version for that translation. A missing or unrecognized version raises `NotSupportedException` for those modes. The earlier diagram codes are shared.

In 2026, choose a stress type in STAAD.Pro before showing plate or solid stress. Deck diagrams require STAAD.beava. The call uses the active view and returns void. Check the view to confirm the change.

## Display design results and structure labels

Load the model's design results and activate the view you want to update. Use `SetDesignResults` to select the utilization ratio, color mode and numeric value visibility. Use `SetLabel` for a structure label category such as node numbers.

```csharp
int designDisplayStatus = wrapper.View.SetDesignResults(
    urType: StaadPro.Interop.Enums.UtilizationRatioType.ActualRatio,
    colorMode: StaadPro.Interop.Enums.ColorMode.DetailedColored,
    showValues: true);
System.Console.WriteLine(designDisplayStatus);

wrapper.View.SetLabel(labelType: StaadPro.Interop.Enums.LabelType.NodeNumber, showLabel: true);
```

| Design display status | Meaning |
| --- | --- |
| `1` | Display options applied |
| `0` | Request unsuccessful |
| `-1` | General error |
| `-2` | Design results unavailable |
| `-100` | Invalid argument |

`SetDesignResults` returns the native status unchanged. `SetLabel` returns void and uses the same label codes in STAAD.Pro 2024, 2025 and 2026. Check the view when later steps depend on the displayed labels. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

## Create a section view and read the scale count

Activate the desired structure view and call `SetSectionView` with a plane and two finite, ordered coordinates. The coordinates use the current view's length units along the axis normal to the plane. For XY use Z coordinates, for YZ use X coordinates, and for XZ use Y coordinates. Negative coordinates and equal limits are passed as supplied. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
wrapper.View.SetSectionView(plane: StaadPro.Interop.Enums.Plane.YZ, minValue: -0.4, maxValue: 0.6);
int diagramScaleCount = wrapper.View.GetScaleCount();
if (diagramScaleCount > 0)
    System.Console.WriteLine(diagramScaleCount);
```

Check the resulting section in STAAD.Pro before relying on the display. `GetScaleCount` returns the native number of scale types available for the display of loads and results. Zero and negative results indicate an unsuccessful query.

## Read the display scale values

Call `GetScaleValueByType` with a native ID from 0 through 13 to read one diagram scale. Call `GetScaleValues` to read all 14 values as named properties. They use STAAD.Pro base units. Bending Z is at ID 6, between Bending Y and Shear Y. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
double bendingZScale = wrapper.View.GetScaleValueByType(scaleTypeId: 6);
var allDisplayScales = wrapper.View.GetScaleValues();
System.Console.WriteLine(bendingZScale);
System.Console.WriteLine(allDisplayScales.ResultsDisplacement);
```

The methods throw when STAAD.Pro reports a failed read or leaves a value unwritten. `GetScaleValues` also checks that the reported count and output array match the documented 14-slot layout. Use `Scales.ToArray()` to copy the managed values in native scale ID order.

## Update display scales

Use `SetScaleValueByType` with a native ID from 0 through 13 and a finite value in STAAD.Pro base units. For several edits, use `GetScaleValues` to read the current settings, update the required properties and submit them together with `SetScaleValues`. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
int updateScaleStatus = wrapper.View.SetScaleValueByType(scaleTypeId: 6, scaleValue: 2.0);
var updatedScales = wrapper.View.GetScaleValues();
updatedScales.ResultsBendingZ = 2.5;
updatedScales.ResultsShearY = 1.5;
int updateAllScalesStatus = wrapper.View.SetScaleValues(scales: updatedScales);
System.Console.WriteLine(updateScaleStatus);
System.Console.WriteLine(updateAllScalesStatus);
```

Both setters return one for success and zero for a rejected update. The bulk setter also preserves the native array error status of -1. It checks the scale count and sends all values in native scale ID order, including Bending Z at index 6.

## Read the interface mode and change the workflow

Use `GetInterfaceMode` to read the current visual mode. Use `SetWorkflowMode` to request an available workflow. The same workflow can have different codes in the two tables. Post-processing has observation code 1 and request code 5. Use the corresponding enum for each call. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
var previousInterfaceMode = wrapper.View.GetInterfaceMode();
int switchWorkflowStatus = wrapper.View.SetWorkflowMode(StaadPro.Interop.Enums.WorkflowMode.PostProcessing);
System.Console.WriteLine(previousInterfaceMode);
if (switchWorkflowStatus == 1)
    System.Console.WriteLine(wrapper.View.GetInterfaceMode());
```

The setter returns one for an acknowledged switch and zero when the requested workflow is unavailable in the panel. The getter preserves new integer codes so consumers can inspect modes added by other STAAD.Pro versions.

## Set active view units and copy a picture

Call `SetUnitsForActiveView` with a display quantity and a STAAD.Pro unit string. Supply the text STAAD.Pro uses for that quantity. Call `CopyPicture` in an interactive Windows session to copy the active structure, graph or 3D rendered view to the clipboard. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
wrapper.View.SetUnitsForActiveView(StaadPro.Interop.Enums.QuantityType.Dimension, "cm");
var activeViewPicture = wrapper.View.CopyPicture();
if (activeViewPicture.Succeeded)
    System.Console.WriteLine($"{activeViewPicture.WidthPixels} × {activeViewPicture.HeightPixels} pixels");
```

The unit request targets the active view. The clipboard copy reports zero dimensions when OpenSTAAD rejects the request, including when the active view is a table. A successful copy replaces the current clipboard contents.

## Export the active graphical view

Use `ExportActiveView` with an existing folder and image name or with an absolute image path. Choose `ImageExportType.Bitmap`, `JPEG`, `TGA` or `TIFF`. STAAD.Pro determines the file extension from the format. The adapter accepts a base name or a matching extension and passes the base name to OpenSTAAD. [Bentley export example](https://bentleysystems.service-now.com/community?id=kb_article_view&sysparm_article=KB0041477).

```csharp
int exportStatus = wrapper.View.ExportActiveView(
    filePath: @"C:\Exports\frame.jpg",
    imageExportType: StaadPro.Interop.Enums.ImageExportType.JPEG,
    overwrite: false);
System.Console.WriteLine(exportStatus);
```

The default permits replacement of an existing image. Pass `overwrite: false` to request preservation of an existing file. The wrapper returns OpenSTAAD's integer status. Success is `1`. Native failures include `-1` for a general error, `-100` for invalid arguments such as a missing directory, and `-1003` when replacement is disabled and the image already exists. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

## Read the beams in the active view

Use `GetNumberOfBeamsInView` for the count alone. Use `GetBeamsInView` for a detached snapshot of analytical member numbers in native order. OpenSTAAD determines which members belong to the active view. The list read checks the returned and rechecked counts for a nonempty view. For an empty view it returns an empty sequence. [Bentley OpenSTAAD View reference](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20openstaadpy-v2026.0.2/Help/en/topics/OpenStaadPy/view.html).

```csharp
foreach (int viewMemberId in wrapper.View.GetBeamsInView())
    System.Console.WriteLine(viewMemberId);
```

## Entity identity and validation

`HidePlate` needs a non-null `Plate` with a positive analytical plate number. Only `Id` is read, once before dispatch. `A`, `B`, `C`, `D`, connectivity and other geometry fields are not required or queried. The managed object is not modified or sent to COM. A later change to the caller's object cannot change the captured ID, but the caller must coordinate concurrent edits while it is being captured.

`HideSolid` and `HideSurface` accept positive Int32 numbers belonging to the corresponding entity type in the acquired model. IDs are passed unchanged, including `Int32.MaxValue`. They are not collection positions or IDs from another model. No geometry lookup, existence check, type inference or cross-model mapping occurs. A positive number alone does not prove membership or native readiness.

| Invalid input | Exception | Parameter |
| --- | --- | --- |
| Null plate | `ArgumentNullException` | `plate` |
| Plate ID zero or negative | `ArgumentOutOfRangeException` | `plate` |
| Solid ID zero or negative | `ArgumentOutOfRangeException` | `solidId` |
| Surface ID zero or negative | `ArgumentOutOfRangeException` | `surfaceId` |

Validation finishes before native dispatch. An invalid request makes no native call. Each valid request invokes exactly its matching native function once. Repeated calls remain separate requests; no visibility cache or deduplication is added.

## Completion and effects

All three native functions return void. The receipt identifies `HidePlate`, `HideSolid` or `HideSurface`, has `Status = InvokedWithoutAcknowledgement`, `NativeReturnCode = null` and `IsSuccessful = false`. False means no success acknowledgement was provided; it is not a reported native failure. Normal return does not verify hidden state, repaint completion, visible effect, graphical readiness or persistence.

These methods request display changes. They do not delete or renumber entities, change geometry, connectivity, loads or results, select or isolate geometry, zoom, orient the camera, run analysis or save. Native STAAD defines display scope and interactions between graphical entity types. The library does not capture prior visibility or supply automatic restoration or undo.

## Example

With an acquired `wrapper` on its established COM apartment, supply IDs belonging to its current model:

```csharp
bool changeVisibility = false;
if (changeVisibility)
{
    var plate = new StaadPro.Interop.Entities.Plate { Id = 17 };
    int solidId = 41;
    int surfaceId = 63;
    var hiddenPlate = wrapper.View.HidePlate(plate);
    var hiddenSolid = wrapper.View.HideSolid(solidId);
    var hiddenSurface = wrapper.View.HideSurface(surfaceId);
    System.Console.WriteLine(hiddenSurface.NativeFunction + ": " + hiddenSurface.Status);
}
```

Choose IDs for entities that actually exist; the numbers above are illustrative. The three requests are independent and do not form a transaction. An error in a later call does not undo earlier graphical changes.

## Lifetime, apartment and errors

The shared View service invokes its captured `RawView` on the caller's thread under the existing per-adapter gate. It checks binding identity before and after dispatch. Reacquire `wrapper.View` after refresh. A disposed or replaced binding throws `InvalidOperationException`; a post-call check can throw after an actual UI effect. Native `COMException` and missing-member binding errors propagate unchanged, without retry, alternate-instance acquisition or rollback.

The gate serializes calls made through that adapter. It does not marshal the caller to a COM thread, enforce every apartment rule, or coordinate external UI, raw objects, other adapters or wrappers. Call from the established session apartment and coordinate shared native access. No background dispatch, implicit launch, save or effect read-back is supplied.

## Close the active window

Use `wrapper.View.CloseActiveWindow()` for the active graphical or table window. STAAD protects the first window and keeps at least one graphical window open. A true return acknowledges a close. A false return reports that STAAD could not close the active window. Use the Root adapter for closing a model and invoke View on the existing COM apartment.

## Read window count and titles

Call `GetWindowCount()` for the number of open graphical and table windows. OpenSTAAD uses zero to report an error. `GetWindowTitle(windowId)` takes a one-based window ID in creation order and returns the title as supplied. An absent ID yields an empty string, including when COM marshals the missing title as a null value.

Both methods query the current View on the established COM apartment. A window can close or change position in the list between the count and title calls. Call the methods separately when you already have the window ID.

```csharp
var modelView = wrapper.View;
int count = modelView.GetWindowCount();
if (count > 0)
{
    string firstTitle = modelView.GetWindowTitle(windowId: 1);
    System.Console.WriteLine(firstTitle);
}
```

## Select the active window

Call `SetActiveWindow(windowId)` to switch focus to a graphical or table window in the acquired STAAD.Pro instance. Pass a positive one-based ID. A return of `1` confirms activation and `0` reports native rejection. Check the current list with `GetWindowCount()` and `GetWindowTitle(windowId)` if you need to choose a window by its title. The list can change before activation.

```csharp
int windowId = 1;
if (wrapper.View.SetActiveWindow(windowId) == 1)
    System.Console.WriteLine(wrapper.View.GetWindowTitle(windowId));
```

Bentley documents the same `SetActiveWindow(long id)` contract for STAAD.Pro 2024, 2025 and 2026. The wrapper makes one native call on the existing COM apartment and validates its Boolean or integral acknowledgement.

## Move and resize the active window

Call `SetActiveWindowPositionAndSize(left, top, pxWidth, pxHeight)` with nonnegative offsets from the application desktop's upper-left corner and positive dimensions in pixels. The entire rectangle must fit inside the STAAD.Pro application desktop. OpenSTAAD applies the change to the active graphical or table window and can restore a minimized or maximized window before placing it. A result of `1` means OpenSTAAD accepted placement. A result of `0` means it rejected placement.

```csharp
int placementStatus = wrapper.View.SetActiveWindowPositionAndSize(left: 20, top: 30, pxWidth: 640, pxHeight: 480);
System.Console.WriteLine(placementStatus);
```

## Contract evidence and verification

The installed STAAD.Pro 2025 help describes a Boolean acknowledgement and two 32-bit pixel outputs for the desktop-size query. It also describes `CreateNewViewForSelections` as a void request for the selected objects currently displayed in the active view.

The installed STAAD.Pro 2025 help documents void `HidePlate`, `HideSolid` and `HideSurface` functions, each with one input VARIANT containing its entity number. These agree with the previously recorded 2024/2025/2026 signatures. Native const VARIANT references describe automation inputs; the managed signatures expose no public reference outputs. The source function names, parameter names, types and order are preserved. Returning a named void-completion receipt follows the other View operations in this package.

Managed tests cover entity ID boundaries, correct native routes, boxed Int32 inputs, caller-thread dispatch, native acknowledgements and binding lifetime. Installed-package verification checks matching expanded XML, compiles the guide and View examples, and exercises the native call shapes with managed fixtures. Live graphical effects across STAAD.Pro builds require separate qualification.

## Read the application desktop size

`GetApplicationDesktopSize()` returns `WidthPixels` and `HeightPixels` for the area that holds STAAD.Pro child windows. Use the dimensions for placement with `SetActiveWindowPositionAndSize`. The query requires native confirmation and two positive dimensions.

```csharp
var desktopSize = wrapper.View.GetApplicationDesktopSize();
System.Console.WriteLine(desktopSize.WidthPixels + " x " + desktopSize.HeightPixels);
```

## Open a view of selected objects

Select entities in the active graphical window, then call `CreateNewViewForSelections()` to request a new window showing the selection. OpenSTAAD returns void. Inspect the window list if you need to confirm the result.

```csharp
wrapper.View.CreateNewViewForSelections();
```

Use `CreateNewViewForSelections(ViewOptions.ViewInActiveWindow)` to display the selection in the active window. Pass `ViewOptions.ViewInNewWindow` to open another window with an acknowledged request. The overload throws if OpenSTAAD rejects creation. [Bentley OpenSTAAD release notes](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20Readme-v16/en/GUID-26663003-A71E-43E4-AC17-605F829CDDC9.html).

## Open a saved view

Call `OpenView(viewName)` to open a saved graphical view in a new window. Pass `ViewOptions.ViewInActiveWindow` to use the active window instead. The adapter sends the nonblank name as supplied. A status of `1` confirms the open, `2` indicates a missing name, `0` signals failure, `-1` signals a general error and `-100` signals an invalid argument reported by OpenSTAAD.

```csharp
int openViewStatus = wrapper.View.OpenView(viewName: "Framing plan");
System.Console.WriteLine(openViewStatus);
```

## Save and rename a view

Call `SaveView(viewName, overwrite)` with the graphical window active. Pass `false` to preserve a saved view with that name. Pass `true` when you want to replace it. [Bentley saved-view workflow](https://bentleysystems.service-now.com/community?id=kb_article_view&sysparm_article=KB0041476).

Use `RenameActiveView(newName)` after opening the saved view and making it active. Choose an unused name. STAAD.Pro treats Whole Structure and untitled views as ineligible. Both operations return `1` for success, `2` for a duplicate name, `0` for failure, `-1` for a general error and `-100` for an invalid native argument.

```csharp
int saveStatus = wrapper.View.SaveView(viewName: "Framing plan", overwrite: false);
if (saveStatus == 1 && wrapper.View.OpenView(viewName: "Framing plan") == 1)
{
    int renameStatus = wrapper.View.RenameActiveView(newName: "Detailed framing");
    System.Console.WriteLine(renameStatus);
}
```

## Detach and refresh a view

Open the saved view and make its window active before calling `DetachActiveView()`. A confirmed detachment removes the name from the saved collection and leaves the graphical window open as untitled. STAAD.Pro treats Whole Structure and untitled views as ineligible. The method throws if OpenSTAAD returns a status other than integer `1`.

Call `RefreshView()` when the active graphical window should redraw, for example after changing geometry. The native redraw command returns void.

```csharp
if (wrapper.View.OpenView(viewName: "Temporary detail") == 1)
{
    wrapper.View.DetachActiveView();
    wrapper.View.RefreshView();
}
```
