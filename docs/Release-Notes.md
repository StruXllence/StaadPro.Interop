# StaadPro.Interop release notes

## 1.0.0-preview.20270102 - 2 January 2027

Added both `GetMemberEndForcesWithConnectedPlateForces` overloads. The queries preserve the native member observations, add each selected plate's global corner action at the target joint, and report the combined action at the joint and member face with IDEA force conversion. [Connected plate force examples](IdeaStatiCa-Member-End-Forces.md#include-connected-plate-corner-forces).

## 1.0.0-preview.20270101 - 1 January 2027

Added both IDEA StatiCa `GetMemberEndForces` overloads for numbered analytical entities or supplied member and case records. Each distinct case returns native local and global actions, global joint actions after offset transfer, and converted IDEA internal forces and Connection load effects. [Member-end force queries](IdeaStatiCa-Member-End-Forces.md).

## 1.0.0-preview.20261231 - 31 December 2026

Added both `GetPlatesConnectedToMember` overloads on the IDEA StatiCa adapter. Look up an analytical member number or supply a beam with populated endpoint IDs. Results contain each plate that includes both nodes once, ordered by plate ID. [Member-to-plate connectivity examples](Geometry.md#find-plates-that-contain-both-member-endpoints).

## 1.0.0-preview.20261230 - 30 December 2026

Added `CreateRolledPropertyFromTable` for standard beam, channel, angle, pipe and tube profiles. The method returns the native creation result. Added `AssignGlobalMemberOffset` for the three global offset components at one analytical member end, with native creation and assignment checks. [Rolled section and offset examples](Property-Sections.md#create-a-standard-rolled-property-and-assign-a-global-offset).

## 1.0.0-preview.20261228 - 28 December 2026

Added the `ILoadCase` overload of `AddAxialThermalGradientTo` for primary and reference cases, with active-case and native status checks. [Thermal load example](Load.md#assign-temperature-to-a-typed-load-case).

Added `GetGoverningMember` to select the physical member with the highest analytical beam utilization. Use STAAD results or already-populated ratios. The first input member with the highest ratio wins a tie. [Governing member example](Output-Managed-Workflows.md#find-the-governing-physical-member).

## 1.0.0-preview.20261227 - 27 December 2026

Added `GetNumberOfBeamsInView` and `GetBeamsInView` for the active STAAD.Pro view. The member list preserves native order and checks the count and returned IDs before exposing a detached snapshot. [View example](View-Entity-Visibility.md#read-the-beams-in-the-active-view).

## 1.0.0-preview.20261226.2 - 26 December 2026

Added both `ExportActiveView` overloads. Supply a folder and image name or an absolute image path to export a bitmap, JPEG, Targa or TIFF. Both overloads accept an overwrite flag and return the native integer status. [View example](View-Entity-Visibility.md#export-the-active-graphical-view).

## 1.0.0-preview.20261226.1 - 26 December 2026

Added `SetUnitsForActiveView` and `CopyPicture`. The clipboard call returns a `PictureCopyResult` with the outcome and image dimensions. [View examples](View-Entity-Visibility.md#set-active-view-units-and-copy-a-picture).

## 1.0.0-preview.20261226 - 26 December 2026

Added `GetInterfaceMode` and `SetWorkflowMode` with separate enums for the current visual mode and the requested workflow. The setter reports whether OpenSTAAD acknowledged the request. [View examples](View-Entity-Visibility.md#read-the-interface-mode-and-change-the-workflow).

## 1.0.0-preview.20261225 - 25 December 2026

Added `SetScaleValueByType` and `SetScaleValues` for updating one diagram scale or applying the full 14-slot scale model in STAAD.Pro base units. [View examples](View-Entity-Visibility.md#update-display-scales).

## 1.0.0-preview.20261224.1 - 24 December 2026

Added `GetScaleValueByType` and `GetScaleValues` for reading display scales in STAAD.Pro base units. The `Scales` model follows the 14-slot native order, including Bending Z at index 6. [View examples](View-Entity-Visibility.md#read-the-display-scale-values).

## 1.0.0-preview.20261224 - 24 December 2026

Added `SetSectionView` for clipping the structure view along a global plane and `GetScaleCount` for reading the number of display scales. [View examples](View-Entity-Visibility.md#create-a-section-view-and-read-the-scale-count).

## 1.0.0-preview.20261223.3 - 23 December 2026

Added `SetDesignResults` for utilization ratios, design-result colors and numeric values. Added `SetLabel` for individual structure label categories. [View examples](View-Entity-Visibility.md#display-design-results-and-structure-labels).

## 1.0.0-preview.20261223.2 - 23 December 2026

Added `SetDiagramMode` to control diagram labels using the acquired STAAD.Pro version. Added `StaadInput.CalculateAxialStopArea` to calculate the auxiliary member area of an elastic sliding stop. [Diagram labels](View-Entity-Visibility.md#show-or-hide-diagram-labels) · [Elastic stop area](Support-Foundations.md#calculate-an-elastic-stops-auxiliary-member-area).

## 1.0.0-preview.20261223.1 - 23 December 2026

Added `SetNodeAnnotationMode` and `SetReactionAnnotationMode` to `IOSView` and `OSViewAdapter`. Both expose the native annotation choices as typed inputs and let the caller request a viewing-window refresh. [View examples](View-Entity-Visibility.md#annotate-node-displacements-and-support-reactions).

## 1.0.0-preview.20261223 - 23 December 2026

Added `SelectEntitiesConnectedToSolid` for selecting connected beams, plates or solids using a positive solid ID. Added `SetBeamAnnotationMode` for choosing the values shown on a beam result diagram and optionally refreshing the view. [View examples](View-Entity-Visibility.md#select-entities-connected-to-a-solid).

## 1.0.0-preview.20261222.4 - 22 December 2026

Added `SelectEntitiesConnectedToNode` and `SelectEntitiesConnectedToPlate` to `IOSView` and `OSViewAdapter`. Both use a positive analytical ID and accept `Beam`, `Plate` or `Solid` as the selection target. [View selection examples](View-Entity-Visibility.md#select-entities-connected-to-a-node-or-plate).

## 1.0.0-preview.20261222.3 - 22 December 2026

Added `SelectMembersParallelTo` for a global X, Y or Z axis and `SelectEntitiesConnectedToMember` for connected beams, plates or solids. The adapter validates each request and translates the managed inputs to the corresponding OpenSTAAD arguments. [View selection examples](View-Entity-Visibility.md#select-parallel-members-and-connected-entities).

## 1.0.0-preview.20261222.2 - 22 December 2026

Added `SelectByMissingAttribute` to select entities with an incomplete section or material assignment. Added `StaadInput.FormatMultilinearSpringPoint` to format the breakpoint of an elastic sliding stop. [Select by missing attribute](View-Entity-Visibility.md#select-entities-with-a-missing-attribute) · [Format an elastic stop breakpoint](Support-Foundations.md#format-a-multilinear-spring-breakpoint).

## 1.0.0-preview.20261222.1 - 22 December 2026

Added `SelectInverse` to invert the current graphical selection for one analytical entity type. Added `StaadInput.FormatSupportDisplacement` for the signed clearance of a rigid sliding stop. [Invert the selection](View-Entity-Visibility.md#invert-the-selection) · [Format rigid-stop displacement](Support-Foundations.md#format-a-rigid-stop-displacement).

## 1.0.0-preview.20261222 - 22 December 2026

Added `SelectEntities` for the ordered IDs of one analytical entity type and `SelectGroup` for a named group. Both use the captured View binding. Entity selection uses one request for a nonempty sequence, and group selection checks the native acknowledgement. [Select entities and groups](View-Entity-Visibility.md#select-entities-and-groups).

## 1.0.0-preview.20261221.2 - 21 December 2026

Added `HideSurfaces` for an ordered sequence of analytical surface numbers and `HideEntity` for the numeric ID of an `IEntity`. Both use the captured View binding and preserve the native void contract. [Hide surfaces and individual entities](View-Entity-Visibility.md#hide-surfaces-and-individual-entities).

## 1.0.0-preview.20261221.1 - 21 December 2026

Added `HideSolids` for a validated sequence of analytical solid numbers. Added `StaadInput.FormatLinearSupport` for a node number and a typed fixed-but definition. [Hide a sequence of solids](View-Entity-Visibility.md#hide-a-sequence-of-solids) · [Format fixed-but supports](Support-Foundations.md#format-a-typed-fixed-but-definition).

## 1.0.0-preview.20261221 - 21 December 2026

Added `HidePlates` to validate a plate selection before requesting each graphical visibility change. Added `StaadInput.BuildOpen` for base restraints and a sliding axis, so the open-state `SUPPORTS` fragment can be prepared directly. [Hide a sequence of plates](View-Entity-Visibility.md#hide-a-sequence-of-plates) · [Format an open sliding support](Support-Foundations.md#format-an-open-sliding-support-from-base-restraints).

## 1.0.0-preview.20261218.3 - 18 December 2026

Added `DetachActiveView` to remove a named view while keeping its untitled window open. The adapter requires native confirmation. Added `RefreshView` to request a redraw of the active graphical window. [Detach and refresh a view](View-Entity-Visibility.md#detach-and-refresh-a-view).

## 1.0.0-preview.20261218.2 - 18 December 2026

Added `SaveView` to name the active graphical view with an explicit overwrite choice. Added `RenameActiveView` to rename the open saved view. Both preserve the native result, including a separate duplicate-name status. [Save and rename a view](View-Entity-Visibility.md#save-and-rename-a-view).

## 1.0.0-preview.20261218.1 - 18 December 2026

Added `CreateNewViewForSelections(ViewOptions viewOptions)` to display selected objects in a new or active window with native acknowledgement checks. Added `OpenView` to open a saved view and return its native status, including a missing-name result. [Open a view of selected objects](View-Entity-Visibility.md#open-a-view-of-selected-objects) · [Open a saved view](View-Entity-Visibility.md#open-a-saved-view).

## 1.0.0-preview.20261218 - 18 December 2026

Added `GetApplicationDesktopSize` with a named pixel-size result and `CreateNewViewForSelections` for graphical objects currently selected in the active window. [Read the application desktop size](View-Entity-Visibility.md#read-the-application-desktop-size) · [Open a view of selected objects](View-Entity-Visibility.md#open-a-view-of-selected-objects).

## 1.0.0-preview.20261217.2 - 17 December 2026

Added `SetActiveWindowPositionAndSize` to move and resize the active STAAD.Pro window and return the native acceptance status. Added `SlotBaseRestraints.ToFixedBut` to export six global release flags and spring stiffnesses as a detached creation definition. [Place the active window](View-Entity-Visibility.md#move-and-resize-the-active-window) · [Export fixed-but restraints](Support-Foundations.md#export-fixed-but-restraints).

## 1.0.0-preview.20261217.1 - 17 December 2026

`SetActiveWindow(windowId)` activates a graphical or table window and returns the native success status as one or zero. `AssignOpenSlidingSupport(slot)` assigns a sliding support’s open-state restraints to an unsupported node and returns the verified support reference. [Activate a window](View-Entity-Visibility.md#select-the-active-window) · [Open sliding supports](Support-Foundations.md#assign-an-open-sliding-support).

## 1.0.0-preview.20261217 - 17 December 2026

Added `GetWindowCount()` and `GetWindowTitle(int windowId)` to inspect graphical and table windows. Both preserve the documented OpenSTAAD return values, including a zero count on error and an empty title for an absent ID. [Read window count and titles](View-Entity-Visibility.md#read-window-count-and-titles).

## 1.0.0-preview.20261216 - 16 December 2026

`CloseActiveWindow` closes the active child window and returns STAAD's acknowledgement. `CheckSlidingState` evaluates an assumed contact state using existing displacement and reaction results. [Close the active window](View-Entity-Visibility.md#close-the-active-window) · [Check a sliding state](Support-Foundations.md#check-a-solved-sliding-support-state).

## 1.0.0-preview.20261215.1 - 15 December 2026

`CreateSteelDesignCommand` submits a validated catalog-backed request. `ReadSlidingReaction` reads the signed reaction along the configured sliding axis. [Submit steel design commands](Commands-and-Support.md#submit-a-steel-design-command) · [Read sliding reactions](Support-Foundations.md#read-a-sliding-support-reaction).

## 1.0.0-preview.20261215 - 15 December 2026

Added `ValidateSteelDesignCommand` for managed catalog and operand checks with ordered values and validation diagnostics. Added `SlotAnalysis.CheckState` to evaluate a solved open, rigid-stop or elastic-stop result from signed displacement and reaction. [Command validation](Commands-and-Support.md#validate-a-steel-design-command) · [Support state checks](Support-Foundations.md#check-a-solved-sliding-support-state).

## 1.0.0-preview.20261214 - 14 December 2026

`GetSteelDesignCommands` lists command identifiers from the embedded STAAD.Pro 2025 catalog. `ReadSlidingDisplacement` reads the signed translation along a support's configured sliding axis. [Steel design command catalog](Commands-and-Support.md#browse-the-steel-design-command-catalog) · [Sliding displacement](Support-Foundations.md#read-the-sliding-axis-displacement).

## 1.0.0-preview.20261212.4 - 12 December 2026

`PopulatePlateMatSupport` refreshes a plate mat with all three reported moduli and its assigned plates. `StaadInput.FormatMultilinearSpringPoint` formats one displacement and stiffness pair for a STAAD spring curve. [Plate mat refresh](Support-Foundations.md#refresh-an-existing-plate-mat) and [Multilinear spring points](Support-Foundations.md#format-a-multilinear-spring-point).

## 1.0.0-preview.20261212.3 - 12 December 2026

`PopulateElasticMatSupport` refreshes an existing elastic mat object with verified definition data and node assignments. `StaadInput.FormatSupportDisplacement` formats a signed global translation for a STAAD input load case. [Elastic mat refresh](Support-Foundations.md#refresh-an-existing-elastic-mat) and [Support displacement text](Support-Foundations.md#format-a-support-displacement-entry).

## 1.0.0-preview.20261212.2 - 12 December 2026

`GetSupportTypesOfNodes` reads the support type for each distinct node ID, including nodes without support. The `SetOneWaySpring2026` overload accepts `OneWaySpringBehavior` for an existing translational spring. [Batch support types](Support-Foundations.md#read-support-types-for-several-nodes) and [One-way spring assignment](Support-Foundations.md#assign-one-way-spring-behavior).

## 1.0.0-preview.20261212.1 - 12 December 2026

`GetSupportNodes(geometry)` reads the current coordinates of nodes with support assignments through the supplied Geometry adapter. `SetOneWaySpring2026` sets compression-only or tension-only behavior for an existing translational spring through a compatible OpenSTAAD binding. [Geometry lookup](Support-Foundations.md#read-supported-nodes-through-geometry) and [One-way spring assignment](Support-Foundations.md#assign-one-way-spring-behavior).

## 1.0.0-preview.20261212 - 12 December 2026

`GetSupportNodes(allNodes)` finds the supplied nodes with support assignments while retaining their object identity. `AddDisplacementToEnforcedSupport` adds a signed global translation to an enforced support in an existing primary case. [Support inventory](Support-Foundations.md#match-supplied-nodes-to-support-assignments) and [Prescribed displacement](Load.md#prescribe-an-enforced-support-displacement).

## 1.0.0-preview.20261211.2 - 11 December 2026

`GetSupport(nId, allSupports)` returns the first supplied object matching a node's ordinary support definition. `AssignNewLinearSupport` creates and assigns a six-degree linear support to an unsupported node and verifies its definition reference. [Support examples](Support-Foundations.md#match-a-support-catalog-and-assign-a-new-support).

## 1.0.0-preview.20261211.1 - 11 December 2026

Added `GetSupport(nodeId)` for a direct read of one ordinary nodal support's native reference and six restraint observations. Added `SlotSupport.GetContactStop` for direct access to a configured travel stop and shared the lookup with the contact formatter. [Support examples](Support-Foundations.md#read-an-ordinary-support-at-one-node).

## 1.0.0-preview.20261211 - 11 December 2026

Added `GetPlateMatSupports(forPlates, allPlates)` to find definitions affecting selected catalog plates while retaining each definition's complete native assignment IDs. Added `StaadInput.BuildContact` for open, rigid and elastic contact input fragments. [Plate mat and contact guide](Support-Foundations.md#read-plate-mats-for-a-selection).

## 1.0.0-preview.20261210.2 - 10 December 2026

Added `GetPlateMatSupports(Func<int, Plate>)` to read and verify every plate mat definition before resolving its assignments. Added `ReadReactions` for the six global support reaction components. [Plate mat inventory](Support-Foundations.md#read-plate-mat-definitions-with-a-resolver) ? [Support reaction arrays](Output.md#read-support-reaction-arrays).

## 1.0.0-preview.20261210.1 - 10 December 2026

Added GetPlateMatSupport for one plate mat definition and its native assignment list, with a caller-supplied plate resolver. Added SlotBaseRestraints.FromVerifiedPlainGlobalObservation to import an ordinary global support and validate its six observed degrees. [Support examples](Support-Foundations.md#read-a-single-plate-mat-and-convert-an-observed-support).


## 1.0.0-preview.20261210 - 10 December 2026

Added `GetNodalSupports` for supplied node selections and `ReadDisplacements` for six owned translation and rotation values. [Support selection](Support-Foundations.md#read-nodal-supports-for-a-selection) ? [Nodal displacements](Output.md#read-nodal-displacements).

## 1.0.0-preview.20261209.2 - 9 December 2026

Added `GetElasticMatSupports(IEnumerable<int>, Func<int, Node>)` to qualify multiple elastic mat definitions before resolving nodes through a shared lookup. Each distinct assignment is resolved once across the batch, and snapshots keep all native assignment IDs. [Support examples](Support-Foundations.md#read-elastic-mats-with-a-shared-node-resolver).

## 1.0.0-preview.20261209.1 - 9 December 2026

Added `GetElasticMatSupport` to qualify one definition and preserve its assignment IDs when resolving nodes from a caller's lookup. Added `SlotBaseRestraints.FromFixedBut` to import all six ordinary global restraints while rejecting conflicting releases and springs. [Support examples](Support-Foundations.md#read-a-single-elastic-mat-and-import-fixed-but-restraints).


## 1.0.0-preview.20261209 - 9 December 2026

Added `GetDistinctSupports` to read definition references and types from the active model's supported-node inventory. [Support definition discovery](Support-Foundations.md#read-distinct-support-definitions).

## 1.0.0-preview.20261208.3 - 8 December 2026

Added `GetAllSupports` to read ordinary nodal and plate mat definitions matched to supplied selections. Plate mat snapshots preserve every native assignment ID and include the matching objects from the supplied plate catalog. [Combined support queries](Support-Foundations.md#read-supports-for-node-and-plate-selections).

## 1.0.0-preview.20261208.2 - 8 December 2026

Added `GetSupportedNodes` to filter a supplied node set using the active model's native support inventory. Matching nodes retain the caller's references and set comparer. [Supported node matching](Support-Foundations.md#filter-a-supplied-node-set).

## 1.0.0-preview.20261208.1 - 8 December 2026

Added GetAllSupportNodes to hydrate the distinct native support nodes from the current Geometry adapter. Added FixedButSupportDefinition.FromSlotRestraints to prepare a managed creation definition from the six ordinary global restraints. [Supported nodes and sliding definitions](Support-Foundations.md#read-supported-nodes-and-prepare-a-sliding-definition).


## 1.0.0-preview.20261208 - 8 December 2026

Added `GetAllPlateMatSupports(IOSGeometry)`. Read plate mat definitions and native assignment IDs with detached assigned plates and their global corner coordinates. [Plate mat support assignments](Support-Foundations.md#read-plate-mat-support-assignments).

## 1.0.0-preview.20261207 - 7 December 2026

Added `GetAllPlateMatSupports(IEnumerable<Plate>)` for plate mat definition and assignment snapshots. Each snapshot includes native direction, subgrade values, spring flags, assigned plate IDs and corresponding supplied plate objects. [Plate mat support assignments](Support-Foundations.md#read-plate-mat-support-assignments).

## 1.0.0-preview.20261206.2 - 6 December 2026

`GetAllNodalSupports(IOSGeometry)` resolves ordinary nodal support assignments from the active model. Each definition snapshot includes detached nodes with global coordinates and the corresponding six native restraint and spring observations. [Nodal support assignments](Support-Foundations.md#read-ordinary-nodal-support-assignments).

## 1.0.0-preview.20261206.1 - 6 December 2026

`GetAllNodalSupports(IEnumerable<Node>)` matches supplied nodes against the native support inventory and groups ordinary nodal supports by their definition reference. Each group preserves its assigned nodes and the six reported restraint states and spring constants for each node. [Nodal support assignments](Support-Foundations.md#read-ordinary-nodal-support-assignments).

## 1.0.0-preview.20261206 - 6 December 2026

`GetAllElasticMatSupports(IOSGeometry, IEnumerable<int>)` reads explicit elastic mat definitions and hydrates assigned nodes through the current Geometry adapter. It retains native assignment order and reads each distinct node's coordinates once per call. [Elastic mat assignment examples](Support-Foundations.md#read-elastic-mat-definitions-with-assigned-nodes).

## 1.0.0-preview.20261205.1 - 5 December 2026

`GetAllElasticMatSupports` reads explicit elastic mat definitions and resolves their assignments against supplied node objects. The snapshots retain all native node IDs, including IDs missing from the supplied collection. [Elastic mat assignment examples](Support-Foundations.md#read-elastic-mat-definitions-with-assigned-nodes).

## 1.0.0-preview.20261205 - 5 December 2026

`CreateSupport(ISupport)` creates a fixed, pinned, fixed-but or foundation definition and records its native reference for assignment. `SlotBaseRestraints.GuidedPin` creates six ordinary global restraints for one node. [Support creation and guided-pin examples](Support-Foundations.md#create-a-support-definition).

## 1.0.0-preview.20261204.1 - 4 December 2026

`AssignSupportToNodes(ISupport, IEnumerable<Node>)` extracts the analytical IDs and assigns the existing support in one native call. `SlotDofRestraint.Spring` creates an elastic restraint from finite positive stiffness. [Support assignment and restraint examples](Support-Foundations.md#assign-a-support-definition-to-one-node).

## 1.0.0-preview.20261204 - 4 December 2026

`AssignSupportToNode` accepts a `Node` and uses its analytical ID. `AssignSupportToNodes` accepts an `ISupport` reference and an ordered sequence of IDs. Both return the adapter after native acknowledgement. The batch overload uses one native call and leaves an empty sequence as a no-op. [Support assignment examples](Support-Foundations.md#assign-a-support-definition-to-one-node).

## 1.0.0-preview.20261203.1 - 3 December 2026

`GetPlateStressAtPoint` reads 32 native stress and resultant components at a supplied point and orientation. `AssignSupportToNode` assigns an existing definition to one analytical node and returns the Support adapter after native acknowledgement. Output provides 134 managed overloads across 50 documented native names. [Plate point stresses](Output-Extended-Queries.md#plate-stress-at-a-point) and [single-node support assignment](Support-Foundations.md#assign-a-support-definition-to-one-node).

## 1.0.0-preview.20261203 - 3 December 2026

Added `GetSupportReactionsAsync` to read the six native signed reaction components for one analyzed case on the caller's COM apartment. Output now exposes 133 overloads across 49 native routes. Added `FixedButSupportDefinition.WithReleasedTranslation` to release one global translation and clear its spring in an independent definition. [Reaction tasks](Output-Managed-Workflows.md#support-reaction-task) and [sliding support definitions](Support-Foundations.md#sliding-support-definitions).

## 1.0.0-preview.20261202.1 - 2 December 2026

Added `GetStaticCheckResultsAsync` for ordered static check observations with duplicate cases and per-case status. Added `GetSupportForcesAsync` for the applied support action, including reversed force and moment components in native units. Both complete native reads on the calling COM apartment. Output exposes 132 managed overloads across 49 documented native names. [Usage and result contracts](Output-Managed-Workflows.md#static-check-batch-and-support-action-tasks).

## 1.0.0-preview.20261202 - 2 December 2026

Added `GetPlatePrincipalStressesAsync` for four normal principal stresses at one plate center and `GetStaticCheckResultAsync` for the applied-load and reaction totals of one analyzed case. Both return typed observations on the calling COM apartment and preserve native rejection as a status. Output provides 130 managed overloads across 49 documented native names. [Usage and result contracts](Output-Managed-Workflows.md#principal-stress-and-static-check-tasks).

## 1.0.0-preview.20261201.2 - 1 December 2026

This preview includes the single-plate `GetPlateCenterResultsAsync(ILoadCase, Plate)` and `GetPlateCenterVonMisesAsync` queries for .NET Framework 4.8.1 on Windows. [Plate-center contracts and examples](Output-Managed-Workflows.md#task-shaped-plate-center-observation).

## 1.0.0-preview.20261201.1 - 1 December 2026

Added `GetPlateCenterResultsAsync(ILoadCase, Plate)` for the four result families at one plate center. The observation retains all four native read outcomes and exposes the composite when all reads succeed.

Added `GetPlateCenterVonMisesAsync` for top and bottom von Mises stresses in native units. Both additions read analyzed results on the calling COM apartment before returning a settled task. Output provides 128 managed overloads across 49 documented native names. [Plate-center task guide](Output-Managed-Workflows.md#task-shaped-plate-center-observation).

## 1.0.0-preview.20261201 - 1 December 2026

Added `GetPlateCenterMomentsAsync` for one case and plate, and `GetPlateCenterResultsAsync` for a case-by-plate selection. The moment query returns three plate-local moments per unit width. The composite returns one observation per pair with stresses, moments, von Mises stress and normal principal stresses. It preserves request order and ordinary native failures. Both task variants finish native work on the calling COM apartment. Output now provides 126 overloads across 49 documented native names. [Plate-center task guide](Output-Managed-Workflows.md#task-shaped-plate-center-observation)

## 1.0.0-preview.20261130.1 - 30 November 2026

Added `GetResultantForceAlongLineForPlateListAsync` for an editable six-component resultant along a cut through selected plates. A rejected cut faults the task. [Plate cut-line contracts and examples](Output-Extended-Queries.md#plate-cut-line-resultants).

Added `GetPlateCenterForcesAsync` for five native plate-center stresses selected by case and plate ID. Inspect the observation's status before accessing data. Native rejection completes the task with `NativeFailure`. [Plate-center contracts and examples](Output-Managed-Workflows.md#task-shaped-plate-center-observation).

Both methods finish validation and the native read on the calling COM apartment before returning a settled task. Awaiting a faulted task rethrows the original error. Output provides 124 managed overloads across 49 documented native names.

## 1.0.0-preview.20261130 - 30 November 2026

Added `QueryPlateCutLineResultant` and `GetResultantForceAlongLineForPlateList` to read force and moment resultants along a cut through supplied plates for one analyzed case. The query keeps the request and native acknowledgement. The required-result method returns an editable six-component `Forces` and throws on a rejected cut.

Both methods read once on the calling COM apartment. They validate cut endpoints and plate IDs, preserve native axes and units, and qualify the complete result buffer. Output provides 122 managed overloads across 49 documented native names. [Plate cut-line contracts and examples](Output-Extended-Queries.md#plate-cut-line-resultants).

## 1.0.0-preview.20261129.1 - 29 November 2026

Added `GetPlateCornerForcesInMemberLocalCoordinatesAsync(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)`. It reads one qualified global plate-corner packet and projects forces and moments from the canonical corner toward the supplied node with zero beta. Native failure remains available through `Status`.

Added the source compatibility name `TransformPlateCornerForcesToMemberLocalPlateResultAsync(PlateCornerForces plateCornerForces, Node otherMemberNode)`. It projects an existing global packet without reading native results. The obsolete warning directs callers to `TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces, otherMemberNode)`.

Both return `Task<OutputQueryResult<PlateCornerMemberForces>>` and finish on the calling COM apartment. Successful results preserve the original global packet, reference point, units and signs. Output provides 120 managed overloads with XML IntelliSense across 48 documented native names. [Member-local corner query and compatibility guide](Output-Plate-Corners.md#member-local-coordinate-queries-and-compatibility).

## 1.0.0-preview.20261129 - 29 November 2026

Added `TransformPlateCornerForcesToMemberLocalAsync(PlateCornerForces plateCornerForces, Node otherMemberNode)`. The transform uses the direction from the captured corner to the supplied node and zero beta.

Added `TransformPlateCornerForcesToMemberLocalAsync(PlateCornerForces plateCornerForces, Beam member)`. The transform uses the beam's supplied start-to-end basis and beta angle and records the end that matches the captured corner.

Both return `Task<OutputQueryResult<PlateCornerMemberForces>>`. They project an existing global packet at its original reference point and complete the calculation before returning. The result retains the original packet and the projected components. Output provides 118 managed overloads with XML IntelliSense across 48 documented native names. [Member-local transformation guide](Output-Plate-Corners.md#task-shaped-member-local-transformations).

## 1.0.0-preview.20261128.3 - 28 November 2026

Added `GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)`. The projection uses the direction from the canonical plate corner to the supplied node and zero beta.

Added `GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member)`. The projection uses the beam's supplied start-to-end orientation and beta angle and records which member end matched the corner.

Both complete on the calling COM apartment and return `Task<OutputQueryResult<PlateCornerMemberForces>>`. Successful observations retain the original global packet and the projected components at the same reference point. Ordinary native failures remain available through `Status`. Output provides 116 managed overloads with XML IntelliSense across 48 documented native names. [Member-local corner query guide](Output-Plate-Corners.md#task-shaped-member-local-corner-queries).

## 1.0.0-preview.20261128.2 - 28 November 2026

Added `GetPlateCornerForcesAsync(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)`. It captures case IDs in first-seen order, resolves metadata through the current Load adapter and reuses successful plate incidence and coordinates. Missing or ambiguous case numbers retain `MetadataUnavailable` in the indexed result.

Added `GetPlateCornerForcesInGlobalCoordinatesAsync(ILoadCase loadCase, Plate plate, Node cornerNode)`. It returns `Task<OutputQueryResult<PlateCornerForces>>` and preserves native global XYZ components, canonical corner coordinates and identified failure status.

Both complete native reads on the calling COM apartment before returning. Output provides 114 managed overloads with XML IntelliSense across 48 documented native names. [Numeric and global corner query guide](Output-Plate-Corners.md#task-shaped-numeric-and-global-queries).

## 1.0.0-preview.20261128.1 - 28 November 2026

Added `GetPlateCornerForcesAsync(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)` and `GetPlateCornerForcesAsync(IEnumerable<PlateCornerForcesRequest> requests)`. Both return `Task<PlateCornerForcesResultSet>` on the calling COM apartment. The Cartesian overload reads supplied incidence in case, plate and corner order. The sparse overload reads each distinct requested corner in first-seen order and can hydrate incomplete incidence through the current Geometry binding.

Ordinary native failures remain indexed with their case, plate and corner identities. Invalid requests, malformed native results and transport failures fault the task. Output provides 112 managed overloads with XML IntelliSense across 48 documented native names. [Cartesian and sparse batch guide](Output-Plate-Corners.md#task-shaped-cartesian-and-sparse-batches).

## 1.0.0-preview.20261128 - 28 November 2026

Added `GetPlateCornerForcesAsync(IEnumerable<ILoadCase> loadCases, Plate plate)` and `GetPlateCornerForcesAsync(ILoadCase loadCase, IEnumerable<Plate> plates)`. Both return `Task<PlateCornerForcesResultSet>` with matching interface and adapter IntelliSense. [All-corner batch guide](Output-Plate-Corners.md#task-shaped-all-corner-batches).

Each overload captures supplied case metadata and finite plate incidence before dispatch. The first reads in case and corner order. The second reads in plate and corner order. Both coalesce repeated requests, retain ordinary failure statuses and complete native work on the calling COM apartment. Invalid selections, malformed native output and transport exceptions fault the task without publishing a partial set. Output provides 110 managed overloads across 48 documented native names.

## 1.0.0-preview.20261127.2 - 27 November 2026

Added `GetPlateCornerForcesAsync(IEnumerable<ILoadCase> loadCases, Plate plate, Node cornerNode)` and `GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate)`. Both return `Task<PlateCornerForcesResultSet>` with matching interface and adapter XML IntelliSense. [Plate-corner selection guide](Output-Plate-Corners.md#task-shaped-corner-selections).

The first overload captures the input sequence once and reads the selected corner in first-seen case and family order. The second reads each unique supplied corner in incidence order. Both keep ordinary native failures in the indexed set and fault the task on invalid selections, binding failures, malformed native output or transport errors. Native reads complete on the calling COM apartment before either method returns. Output now provides 108 managed overloads across 48 documented native names.

## 1.0.0-preview.20261127.1 - 27 November 2026

Added two `GetPlateCornerForcesAsync` overloads for numeric IDs and the acquired wrapper's current Geometry and Load adapters. The automatic overload searches primary, combination and reference metadata and reports an ambiguous case number. The explicit overload searches only the selected metadata family. Both send the numeric case selector to OpenSTAAD. [Plate-corner task guide](Output-Plate-Corners.md#task-shaped-corner-observations)

The overloads reuse the synchronous qualification and complete native work on the calling COM apartment before returning the task. Ordinary unsuccessful observations retain their identities and status. Invalid arguments, stale or foreign adapters, malformed native responses and transport errors fault the task. Output now provides 106 managed overloads across 48 documented native names, with full XML IntelliSense.

## 1.0.0-preview.20261127 - 27 November 2026

`GetPlateCornerForcesAsync` now accepts supplied case, plate and corner entities or their numeric IDs. Both overloads ship matching interface and adapter XML IntelliSense and reuse the synchronous single-corner readers. [Plate-corner task contracts](Output-Plate-Corners.md#task-shaped-corner-observations).

The supplied-entity overload captures case metadata and uses the canonical incidence corner. The numeric overload discovers unambiguous case metadata and hydrates plate incidence with the current Load and Geometry bindings. Ordinary unsuccessful observations retain their identifiers and status. Validation, binding replacement, malformed reported success and native dispatch exceptions fault the task.

Both overloads finish work on the calling COM apartment before returning. Output now provides 104 managed overloads across 48 documented native names.

## 1.0.0-preview.20261126.1 - 26 November 2026

Added `GetMemberSteelUtilizationRatioAsync(int beamId)` and `GetMemberSteelUtilizationRatiosAsync(HashSet<Beam> beams)` with matching interface and adapter XML IntelliSense. Output now exposes 102 managed overloads covering 48 documented native names. [Member task contracts and examples](Output-Managed-Workflows.md#task-shaped-member-observations).

The single-ID overload returns `Task<OutputQueryResult<double>>`. The batch returns `Task<OutputBatchResult<double>>` with one identified observation per captured member ID in the input set's enumeration order. This preserves native failure and design absence statuses alongside successful ratios in the same batch. Ordinary unsuccessful observations allow subsequent members to be queried.

Both calls finish validation and native reads on the calling COM apartment before returning a completed or faulted task. Transport, validation, binding and malformed-output exceptions fault the task. The batch reuses the existing selection and identity checks and leaves each beam's utilization cache intact. Use the existing population operation to update those caches.

The Release build completed with zero warnings and errors. All 7,796 tests passed, including 13 new cases. The installed .NET Framework 4.8.1 consumer verified 102 Output contracts and executed 1,367 XML examples, including 204 Output examples.

## 1.0.0-preview.20261126 - 26 November 2026

Added GetMemberEndForcesAsync(loadCaseTitle, memberId, loadCaseId, memberEnd) and GetMemberSteelUtilizationRatioAsync(beam) with full matching XML IntelliSense. Reused OutputQueryResult, IdentifiedMemberForces and the existing shared readers without adding public data models or services. Output now exposes 100 managed overloads covering 48 documented native names. See [task-shaped member observations](Output-Managed-Workflows.md#task-shaped-member-observations).

Completed validation and native queries synchronously on the caller's established COM apartment before returning settled tasks. Native failure and documented design-absence statuses remain completed query results with inaccessible Data; validation, binding, malformed-output and transport errors fault the task. No Task.Run, worker COM, dispatcher, fallback or native replay is introduced.

Preserved exact supplied case labels, analytical member/case/end identity, native Local force components and independent owned values. Beam ratio queries capture/check identity while leaving the nullable utilization cache and property notifications unchanged. Native units, signs, ratio sentinels, original exceptions and existing binding checks are retained without analysis, save or native mutation.

Release build passed with zero warnings/errors. All **7,783 offline tests** passed, including **28 new cases** covering calling-thread/task completion behavior, status/fault separation, native shape/sentinel qualification, immutable snapshots, ratio absence/cache behavior, invalid metadata, binding changes and original exceptions. Exact installed-package checks execute **1,363 selected XML examples**, including **200 Output examples**, and verify isolated restore/build/runtime/archive equality. Managed native stand-ins do not certify live native or engineering behavior.

## 1.0.0-preview.20261125.1 - 25 November 2026

Added GetBucklingFactor(bucklingMode) and the Node-based GetBucklingModeDisplacements(nativeBucklingModeNumber, node) overload with comprehensive matching interface/adapter XML IntelliSense. Output now exposes 98 managed overloads covering 48 of 60 documented native names. See [buckling query contracts](Output-Extended-Queries.md#buckling-factor-and-node-overload) for overload selection, examples and execution behavior.

Qualified factor retrieval through a by-reference Double NaN sentinel, preserving native Boolean/integral response evidence and written finite factor values. Unwritten or malformed successful output fails explicitly; native false/zero exposes no payload. Retained finite zero and signed factors without coercion, initialized-zero fallback, implicit analysis or retries.

Reused the existing ModeDisplacements model and six-component buckling reader for Node-based queries. Captured node identity before dispatch, preserved all translations/rotations, native normalization, axes and units, and copied values independently without geometry hydration or node mutation. Both functions use the existing synchronous COM apartment and binding checks.

Release build passed with zero warnings/errors. All **7,755 offline tests** passed, including **41 new cases** covering factor transport/status/sentinels, signed finite values, invalid inputs, full mode-shape output, mutable node identity, stale/replaced/disposed bindings, original exceptions and matching XML contracts. Exact installed-package checks execute **1,359 selected XML examples**, including 196 Output examples, and verify isolated restore/build/runtime/archive equality. Managed stand-ins do not certify live native, cross-version runtime or engineering behavior.


## 1.0.0-preview.20261125 - 25 November 2026

Added generic `InYRange<T>(source, yMin, yMax)` and `InZRange<T>(source, zMin, zMax)` in `GeometryDiagnosticsExtensions` with comprehensive XML IntelliSense, retaining the existing `Node`, `Beam` and `Plate` models. See [range selection contracts](Geometry-Diagnostics.md).

Y-range and Z-range selection share whole-extent containment, inclusive ordered open-ended bounds and source-specific set equality: beam/plate IDs, and node ID with Euclidean separation at most 0.000001. Nodes require finite coordinates on all three axes for Euclidean equality, whereas beams and plates validate only participating Y or Z coordinates on the selected axis without reading unselected coordinates. Global entity equality remains unchanged.

Selections enumerate once, validate complete input before returning owned editable sets and retain the first equal qualifying reference. Invalid bounds, unsupported declared types, missing incidence and detected changes to accepted hash-relevant metadata produce explicit errors without leaking partial sets. No native calls, geometry hydration, source writes or model changes occur.

Release build passed with zero warnings/errors. Passed 7,714 offline tests including 25 new cases covering Y/Z extent boundaries, source-versus-global equality, draft IDs, finite extremes/open bounds, malformed input, unselected off-axis coordinates, mutation detection, ownership, enumeration failures, randomized predicate parity and compiled XML contracts. Exact installed-package checks execute twenty-seven geometry examples and 1,355 selected XML examples overall, verify overloads and compile the guide with isolated restore/build/runtime/archive equality checks. No new native or engineering qualification is claimed.

## 1.0.0-preview.20261124.1 - 24 November 2026

Added `HasSameCoordinatesAs(left, right)` and generic `InXRange<T>(source, xMin, xMax)` in `GeometryDiagnosticsExtensions` with comprehensive XML IntelliSense, retaining the existing `Node`, `Beam` and `Plate` models. See [comparison and range contracts](Geometry-Diagnostics.md).

Coordinate coincidence preserves the fixed inclusive 0.0001 per-axis test and null-to-false behavior, independently of IDs. X-range selection preserves whole-extent containment and function-specific set equality: beam/plate IDs, and node ID with Euclidean separation at most 0.000001. Global entity equality remains unchanged. Ordered open-ended bounds are supported; malformed geometry, NaN/inverted bounds and unsupported declared types produce explicit errors.

Selections enumerate once, validate complete input before returning owned editable sets and retain the first equal qualifying reference. Detected changes to accepted hash-relevant metadata fail before publication. The guide explains mutable-key constraints, comparer-preserving rebuilds and differences from coincidence, nearest searches and overlap filters. No native calls, geometry hydration, source writes or model changes are introduced.

Release build passed with zero warnings/errors. Passed 7,689 offline tests including 36 new cases covering tolerance/extent boundaries, source-versus-global equality, draft IDs, finite extremes/open bounds, malformed input, mutation detection, ownership, enumeration failures, randomized predicate parity and XML contracts. Exact installed-package checks execute twenty-five geometry examples and 1,353 selected XML examples overall, verify overloads and compile the guide with isolated restore/build/runtime/archive equality checks. No new native or engineering qualification is claimed.

## 1.0.0-preview.20261124 - 24 November 2026

Added both `FirstNodeWithSameCoordinatesAs` overloads in `GeometryDiagnosticsExtensions`, accepting a reference `Node` or explicit X/Y/Z coordinates with complete XML IntelliSense. Reused the existing `Node` model and retained source function/parameter/return contracts. See [coordinate lookup contracts and examples](Geometry-Diagnostics.md).

Preserved first supplied matching reference selection using the fixed inclusive 0.0001 threshold independently on all three axes. Node IDs, nearest-distance ranking and global entity equality are unused. Reference coordinates are captured before streaming candidates; each visited candidate is validated and captured once. Null/nonfinite visited geometry produces explicit argument errors. Enumeration stops and is disposed at the first match, leaving later entries/failures unobserved. Empty/no-match sequences return null, and returned nodes remain shared editable references. No source/native mutation, geometry hydration or STAAD query occurs.

Release build passed with zero warnings/errors. Passed 7,653 offline tests, including 58 new cases covering axis-box boundaries, first/self matches, streaming/disposal, finite extremes, null/nonfinite data, capture timing, IDs, randomized source-predicate parity and expanded XML contracts. Exact installed-package checks execute twenty-three geometry examples and 1,351 selected XML examples overall, verify signatures/ownership and compile the packaged guide with isolated restore/build/runtime/archive checks. No new live native or engineering qualification is claimed.

## 1.0.0-preview.20261123.1 - 23 November 2026

Added `GetNodesFromBeams(this IEnumerable<Beam> beams)` and `GetNodesFromPlates(this IEnumerable<Plate> plates)` in `GeometryDiagnosticsExtensions` with complete XML IntelliSense. See [node extraction contracts and examples](Geometry-Diagnostics.md).

Both methods preserve source node-ID-only first-reference retention and return owned editable `List<Node>` storage in first-encounter order. Beam traversal visits StartNode then EndNode; plate traversal visits raw A-B-C-D slots, skipping missing corners. Different IDs remain distinct even at coincident coordinates, and same-ID nodes retain the first reference even when coordinates differ. Draft IDs are accepted, while coordinates, entity equality and geometry tolerances are unused.

Input sequences are enumerated once, references/IDs captured per occurrence, and results materialized before return. Missing beam endpoints/null entities produce explicit argument failures, while sparse/empty plates are supported. Enumerator failures expose no partial result. Original nodes remain shared; later ID edits do not rededuplicate results. No STAAD query, hydration or model mutation is introduced.

Release build passed with zero warnings/errors. Passed 7,595 offline tests including 27 new regression cases. Exact installed-package checks verify signatures, extension contracts, first-reference ownership and expanded XML, execute twenty-one geometry examples and 1,349 selected XML examples overall, compile packaged guides and verify isolated archive restore/build/runtime. These detached helpers perform no live STAAD operation.

## 1.0.0-preview.20261123 - 23 November 2026

Ported `BeamGroupingService.GetUnwrappedAngles(nodes, origin)` and the detached `GetBeamsWithNoGroupAssignment(beamsCollection, groups)` extension with full XML IntelliSense and [consumer examples](Geometry-Diagnostics.md).

Unwrapped angles retain the outward XZ-radian convention, stable normalized ordering and strict π suffix adjustments without a final re-sort. Replaced positional tuples with immutable named `UnwrappedNodeAngle` records. Captured and qualified finite coordinates once, including origin-before-enumeration capture and overflow-aware direction arithmetic.

Detached group filtering uses captured beam IDs, preserving source identifier membership independently of endpoint geometry or mutable hash buckets. It reads supplied groups and candidate beams once, preserves unassigned order/repetitions and returns read-only materialized storage. Null/malformed inputs and enumeration failures remain explicit; no native query, assignment hydration or entity mutation is performed.

Passed a zero-warning Release build and **7,568 offline tests**, including **17 new cases**. Installed-package checks verify signatures, the immutable named result and expanded XML, execute **1,347 selected XML examples** including nineteen geometry examples, and compile the consumer guides. No new native or engineering qualification was performed.



## 1.0.0-preview.20261122 - 22 November 2026

Added `BeamGroupingService.GroupBeamsByRadius(IEnumerable<Beam> beams, Node origin, double tolerance = 0.001)` and `BeamGroupingService.GroupBeamsByElevation(IEnumerable<Beam> beams, double tolerance = 0.001)` with complete XML IntelliSense. See [detached geometry contracts and examples](Geometry-Diagnostics.md).

Radius grouping compares captured XZ endpoint distances from origin; elevation grouping compares signed endpoint Y values. Both preserve inclusive absolute length tolerances, start-value fixed seeds, input-order-dependent first matching groups, ascending keys and original ordered duplicate beam occurrences. Seeds are not averaged or moved. Results own editable group/list storage while retaining original beam references.

Every supplied endpoint is captured and finite-validated before grouping, including otherwise ineligible entries. Scaled radii avoid squaring overflow/underflow; a radius that cannot fit a finite Double throws instead of producing an invalid seed. Zero-radius projections, coincident endpoints, negative elevations and exact zero-tolerance comparisons have explicit contracts. Neither method performs native calls, geometry changes, unit conversion or engineering acceptance checks.

Release build passed with zero warnings/errors. Passed 7,551 offline tests including 48 new regression cases. Exact installed-package checks verify signatures/defaults, owned grouping results and expanded XML IntelliSense, execute seventeen geometry examples and 1,345 selected XML examples overall, compile the geometry guide and verify isolated archive restore/build/runtime. No live STAAD operation is needed for these detached helpers; engineering acceptance remains separate.

## 1.0.0-preview.20261121 - 21 November 2026

Added `PlateExtensions.GetPlatesSharingEdgeWith(this Plate plate, IEnumerable<Plate> candidatePlates)` and `BeamGroupingService.GroupBeamsByPlanAngle(IEnumerable<Beam> beams, Node origin, double toleranceDegrees = 0.001)` with complete XML IntelliSense and [detached geometry examples](Geometry-Diagnostics.md).

Neighbour filtering captures and qualifies candidate geometry once, retains original matching occurrences/order/duplicates and skips null or same-plate-ID candidates. It reuses actual consecutive-edge comparison on both loops, including closing edges/either direction, and returns owned read-only membership without deferred native or geometry work. No partial result escapes a later invalid candidate or enumeration failure.

Plan-angle grouping retains the source endpoint-to-origin XZ bearing convention, inclusive circular tolerance and input-order-dependent first fixed seed. Endpoint-origin coincidence has undefined bearing and is skipped rather than treated as zero. Qualifying groups return by ascending seed; their original beam occurrences sort by captured XZ midpoint radius with stable ties. Added editable `BeamGroup<T>` key/list metadata with independent list storage. All geometry is finite and fully captured before grouping, including ineligible entries; scaled differences/distances handle finite extremes without overflow or squared-distance underflow. Neither helper performs native or model changes.

Release build passed with zero warnings/errors. Passed 7,503 offline tests including 38 new regression cases. Exact installed-package verification checks signatures/defaults, group-model IntelliSense, owned results and expanded XML, executes fifteen geometry examples and 1,343 selected XML examples overall, compiles the geometry guide and verifies isolated archive restore/build/runtime. Native/engineering acceptance remains separate.

## 1.0.0-preview.20261120 - 20 November 2026

Added `PlateExtensions.GetEdges(this Plate plate)` and `PlateExtensions.IsConnectedToPlate(this Plate plate, Plate targetPlate, PlateConnectivityScope scope = PlateConnectivityScope.SharedEdge)` with comprehensive XML IntelliSense and [plate edge/connectivity examples](Geometry-Diagnostics.md).

`GetEdges` returns `IEnumerable<PlateEdge>` with named immutable `Start`/`End` slots retaining original Node references. Immediately materialized read-only membership preserves first-retained A-B-C-D winding and last-to-first closure. Empty, one-corner and two-corner extraction yield zero edges, one self-edge and two directed edges respectively. The existing `GetCornerLoop` contract is preserved through shared snapshot extraction.

`SharedEdge` now requires a consecutive endpoint pair in both loops, in either direction. Merely finding two corners somewhere on the target can mistake its diagonal for an edge; that false positive is rejected. Both loops need at least two retained corners, so one-corner self-edges never promote corner contact. `AnyCorner` permits a common retained corner. Both loops are fully qualified before matching, with finite coordinates, defined scopes, captured ID-plus-3D-distance equality and the established inclusive 0.001 model-length tolerance. Sparse/collapsed loops remain supplied-data observations, not analytical plate certification.

Release build passed with zero warnings/errors. Passed 7,465 offline tests including 39 new regression cases. Exact installed-package checks verify signatures/defaults, named edge ownership and expanded XML, execute thirteen geometry examples and 1,341 selected XML examples overall, compile the geometry guide and verify isolated archive restore/build/runtime. These helpers perform no native operations or model mutation; native/engineering acceptance remains separate.

## 1.0.0-preview.20261115 - 15 November 2026

Added `MemberExtensions.IsConnectedToNode(this Member member, Node node, MemberConnectivityScope scope = MemberConnectivityScope.EndpointsOnly)` and `PlateExtensions.GetCornerLoop(this Plate plate)` with complete XML IntelliSense and [detached geometry examples](Geometry-Diagnostics.md).

Member-to-node connectivity checks endpoints by default or exactly the supplied `Nodes` collection for `AnyNode`, recognizing supplied interior junctions. Undefined scopes and malformed participating geometry throw before matching. Captured values avoid mutable HashSet-key assumptions. Comparison nodes are qualified even for empty selected collections.

Plate corner loops retain the first distinct supplied corners in A-B-C-D order, skip missing slots and do not repeat the first corner to close the loop. Equality requires matching IDs and Euclidean separation at most the existing 0.001 model-length tolerance. Deduplication compares retained representatives, preserving nontransitive tolerance behavior. All present coordinates must be finite. Sparse or collapsed plates can return fewer than three corners; this extraction does not certify plate validity. Owned read-only list storage retains original node references: later slot edits do not change membership, while retained node edits remain visible. Neither helper performs native model changes.

Release build passed with zero warnings/errors. Passed 7,426 offline tests including 34 new regression cases. Exact installed-package verification checks signatures/defaults and expanded XML, executes eleven geometry examples and 1,339 selected XML examples overall, and compiles the geometry guide. Native/engineering acceptance remains separate from detached managed behavior.

## 1.0.0-preview.20261114 - 14 November 2026

Ported `BeamExtensions.IsConnectedToNode(this Beam beam, Node node)` and `MemberExtensions.IsConnectedToMember(this Member member, Member targetMember, MemberConnectivityScope scope = MemberConnectivityScope.EndpointsOnly)` with complete XML IntelliSense and [detached connectivity examples](Geometry-Diagnostics.md).

Beam-node connectivity compares either endpoint. Member connectivity defaults to both members' start/end nodes, with `AnyNode` selecting exactly their supplied `Nodes` collections, including interior junctions. Participating pairs require matching node IDs and Euclidean separation at most the existing 0.001 tolerance in model length units. Captured snapshots and an ID index preserve current values after mutable HashSet keys change. All selected nodes are qualified before a match, including malformed entries after an early candidate and invalid selections opposite empty collections. Undefined scopes, missing selected incidence and nonfinite coordinates throw. The helpers use supplied managed geometry without native model changes.

Release build passed with zero warnings/errors. Passed 7,392 offline tests including 33 new connectivity cases. Exact installed-package verification checks signatures/defaults and expanded XML, executes nine geometry examples and 1,337 selected XML examples overall, compiles the guide and verifies isolated restore/build/runtime. Native/engineering acceptance remains separate from detached managed behavior.

## 1.0.0-preview.20261113 - 13 November 2026

Ported `GetBeamsWithinRadius(this IEnumerable<Beam> beamsCollection, double minRadius, double maxRadius, Node centre = null)`, `GetBoundingBox<T>(this IEnumerable<T> source)` and `IsConnectedToBeam(this Beam beam, Beam targetBeam)` from the established managed geometry helpers, with complete XML IntelliSense and [consumer examples](Geometry-Diagnostics.md).

Radial filtering uses inclusive XZ midpoint bands, overflow-aware arithmetic, one enumeration and owned read-only result storage. Bounds use all node coordinates, beam endpoints or three/four plate corners and return an immutable `AxisAlignedBounds` class. Beam connectivity captures endpoint IDs and coordinates, preserving the existing inclusive Euclidean tolerance. All participating geometry is qualified before a result is returned; malformed incidence and source failures remain explicit errors. No native calls, selection changes, geometry edits or unit conversions occur.

Passed a zero-warning Release build and 7,359 offline tests, including 30 new geometry cases. Installed-package verification checks exact signatures/defaults, expanded XML and the immutable bounds model, executes 1,335 selected XML examples and compiles the geometry guide. These detached managed checks do not establish assembly-wide native or engineering qualification.



## 1.0.0-preview.20261112.2 - 12 November 2026

Provides the detached nearest-node and nearest-endpoint beam searches with expanded XML IntelliSense. See [geometry diagnostics](Geometry-Diagnostics.md) for equality, distance, enumeration and consumer examples.

## 1.0.0-preview.20261112.1 - 12 November 2026

Ported `GetClosestNode(this IEnumerable<Node> nodesCollection, Node referenceNode)` and `GetClosestBeam(this IEnumerable<Beam> beamsCollection, Node referenceNode)` with complete XML IntelliSense and [detached geometry examples](Geometry-Diagnostics.md).

Node searches exclude candidates with the reference ID and Euclidean distance at most the existing 0.001 equality threshold. Differently numbered coincident nodes remain eligible. Beam searches measure the nearer endpoint rather than the distance to the beam segment. Both return original entity references, retain the first equal-distance candidate, ignore null entries and return null when no candidate remains. Single-pass scans use constant auxiliary storage and scaled comparisons that distinguish huge and subnormal distances. Nonfinite coordinates, missing beam incidence and enumeration failures propagate; a zero-distance match does not bypass later validation. No native session or model mutation is involved.

Passed a zero-warning Release build and 7,329 offline tests, including 20 new nearest-geometry cases. The installed NuGet consumer checks exact method/parameter contracts and expanded XML, executes 1,332 selected XML examples and compiles the geometry guide. These managed checks do not provide assembly-wide native or engineering qualification.

## 1.0.0-preview.20261112 - 12 November 2026

Ported `GetDuplicateNodes(this IEnumerable<Node> nodesCollection, double tolerance = 0.0001)` and `GetZeroLengthBeams(this IEnumerable<Beam> beamsCollection, double tolerance = 0.0001)` with complete XML IntelliSense and [detached diagnostic examples](Geometry-Diagnostics.md).

Duplicate-node groups use inclusive per-axis comparisons with first-seen seeds, preserving nontransitive grouping. Repeated IDs with identical coordinates retain their first instance; conflicting snapshots are rejected explicitly. Zero-length beams use inclusive Euclidean distance with scaled arithmetic for extreme and subnormal deltas. Both helpers validate finite geometry/tolerances, enumerate once, preserve original references and return owned read-only collections without native changes. Null entries are ignored; missing incidence and enumerator failures remain explicit errors.

Passed a zero-warning Release build and 7,309 tests, including 17 new diagnostics cases. The exact installed NuGet consumer verifies both signatures/defaults and expanded XML, executes both XML examples, compiles the guide and checks result ownership/numeric boundaries. No native model operation or new runtime qualification is involved.

## 1.0.0-preview.20261109 - 9 November 2026

Ported `HidePlate(Plate plate)`, `HideSolid(int solidId)` and `HideSurface(int surfaceId)` with preserved function names, parameter names/types/order and complete matching XML IntelliSense on `IOSView` and `OSViewAdapter`. The package now exposes 24 typed View operations.

Validated positive analytical IDs before one matching native call. `HidePlate` captures only `Plate.Id` once; node fields and geometry are not required or read. Reused the captured View receiver, caller-thread dispatch, per-adapter gate and binding checks before/after native access. Each returns the existing `ViewOperationResult` with explicit unacknowledged void completion, without fabricating a success flag or certifying visible effects. Native errors and post-call lifetime failures propagate without retry or rollback. See [entity visibility contracts](View-Entity-Visibility.md).

Passed **7,292 offline tests**, including **356 View cases** and **52 new regression cases**. An isolated installed NuGet consumer compiled and executed **1,328 XML examples**, including all **48 View examples**, checked the new native-signature routes and validation, and verified expanded XML beside the DLL. No live STAAD graphical mutation or new cross-version COM/UI qualification was performed.

## 1.0.0-preview.20261107 - 7 November 2026

Ported `ShowMembers(IEnumerable<Beam> beams)`, `HideMember(Beam beam)` and `HideMembers(IEnumerable<Beam> beams)`. Preserved source names and parameters while reusing the captured View service and `ViewOperationResult`. Collection methods enumerate once, capture positive IDs in an owned array, preserve order and duplicates, and forward a matching count/array pair. Null inputs, null elements and nonpositive IDs fail before native dispatch. Native void completion remains explicitly unacknowledged.

Added comprehensive matching interface/adapter XML IntelliSense, guarded examples and regression coverage for input snapshots, enumeration failures, binding lifetime, dispatch and native errors. View reaches **21/70 source overloads** and **21/67 reviewed native names**; **142 active source overloads remain** across the reviewed domains. Live native COM/UI qualification remains separate. See [member visibility contracts](View-Member-Visibility.md).

Passed **7,240 offline tests**, including **299 View cases** and **48 additional regression cases** in this increment. A fresh installed NuGet consumer compiled and executed **1,322 XML examples**, including all **42 View examples**, and checked the new native-signature routes, input validation and owned snapshots.

## 1.0.0-preview.20261105 - 5 November 2026 (prepared preview)

Added complete matching XML IntelliSense with comparative zoom/visibility usage, identity requirements, lifetime and error behavior, plus guarded examples. View reaches **18/70 source overloads** and **18/67 native names**. **145 active source overloads remain** across the reviewed domains. Updated the website badge and navigation wording to reflect its live status.

## 1.0.0-preview.20261104 - 4 November 2026 (prepared preview)

All five accept finite signed degrees unchanged, including zero, negative zero and values beyond one revolution. Global X applies to RotateDown, global Y to RotateLeft/RotateRight and global Z to SpinLeft/SpinRight. STAAD defines the screen convention; no guessed clockwise sign or negative-angle equivalence is supplied. Every request uses the captured View receiver and existing adapter gate on the caller thread, preserves native exceptions and returns the established unacknowledged void-completion receipt.

## 1.0.0-preview.20261103 - 3 November 2026 (prepared preview)

RotateUp accepts finite signed degrees, including zero and negative values, without normalization or conversion. NaN and infinity are rejected before native dispatch. All five requests execute once on the caller's established COM apartment and preserve lifetime checks and native errors. Native void completion remains explicitly unacknowledged; a receipt does not certify the visible orientation.

Passed **7,021 offline tests**, including **85 View cases**. Installed-package verification selects **1,296 XML examples**, including sixteen View examples, and checks metadata, packaged documentation and a fresh PackageReference consumer. Native COM/UI and engineering qualification remain separate. Prepared for manual upload; public availability of this new version is not confirmed.

## 1.0.0-preview.20261102.1 - 2 November 2026 (prepared preview)

Updated the README and project documentation. This distribution uses Apache License 2.0, with NOTICE attribution and the retained MIT-origin notice included. Previously published packages retain their original license terms. The package identity, Windows/net481 target and runtime API behavior are unchanged.

The current implementation passed 6,964 offline tests. Installed-package verification covers 1,286 selected XML examples. Published on NuGet.org; the public package and archive metadata were verified on 2 November 2026.

## 1.0.0-preview.20261102 - 2 November 2026 (prepared preview)

Added ShowBack and ShowLeft to IOSView and OSViewAdapter. Both reuse the captured native View binding and the existing named completion receipt, invoke once on the caller's established COM thread, and preserve stale-binding and native-error behavior. Matching XML IntelliSense explains the difference from ShowFront and Root application-window controls, the native viewing convention and unacknowledged void completion.

Author: Srinivasa Rao Masanam. Publisher: StruXllence. Copyright (c) 2026 StruXllence. Licensed under MIT.

Passed **6,964 offline tests**, including **28 View orientation cases**, and verified **1,286 installed-package XML examples**, including six View examples. The package checks cover metadata, notices and a fresh consumer restore/build/runtime workflow; live native COM/UI qualification remains separate. Prepared for manual upload; public availability of this version is not confirmed.

## 1.0.0-preview.20261028.4 - 28 October 2026 (prepared preview)

Updated the README file.

## 1.0.0-preview.20261028.3 - 28 October 2026 (prepared preview)

Reused existing color types, Table result/status types and validation. Ported source alignment code maps as Table-prefixed enums, isolated pure color conversion and View dispatch internally, and added matching comprehensive XML documentation. Preserved ignored-alpha and finite HSL clamping semantics; restricted malformed-color black fallback to parsing so native exceptions never cause another write. Documented void completion, one-based coordinates, native context and qualification limits.

Retained the compact Markdown banner, both original logos, independence/trademark notices, Srinivasa Rao Masanam author and StruXllence publisher/copyright. The package targets .NET Framework 4.8.1 on Windows. No live COM, UI effect, storage or engineering certification is implied by managed tests.

Passed **6,944 offline tests**, including **496 Table/View cases** (164 additional cases in this increment), and **1,282 installed-package XML examples**, including all 58 Table examples and two View examples. Managed fixture workflows cover the current Table routes and ShowFront; live native COM/UI/storage qualification remains separate.

Prepared for manual upload; public NuGet.org availability is not confirmed.

## 1.0.0-preview.20261028.2 - 28 October 2026 (prepared preview)

Reused the existing Table result/status types and common internal service. Added matching comparative XML documentation, positive identity/dimension checks, one-based cell coordinates, finite positive native font sizes, exact rename text, scoped save receipts and explicit unacknowledged void completion. Kept native exception and captured-binding behavior, with no implicit save, rollback or success claim. The documented resize contract supports growth; shrink behavior and storage persistence are not inferred.

Retained the verified 400-pixel Markdown banner, original logos, independence/trademark notices, Srinivasa Rao Masanam author and StruXllence publisher/copyright. The package targets .NET Framework 4.8.1 on Windows. Live COM, native report UI/storage and engineering qualification remain separate acceptance work.

Passed **6,780 offline tests**, including **332 Table cases** (145 additional cases in this increment). Compiled and executed **1,262 installed-package XML examples**, including **forty Table examples**, and exercised the lifecycle/formatting workflow against a managed native-signature fixture.

Prepared for manual upload; public NuGet.org availability is not confirmed.

## 1.0.0-preview.20261028.1 - 28 October 2026 (prepared preview)

Corrected the NuGet README banner to use supported Markdown image syntax and a 400 × 133 PNG rendition. Preserved both original logo assets and the symbol-only package icon. Rebuilt this prepared preview under the same version at the package owner's request; API behavior is unchanged.

Added independence and trademark notices to the repository, NuGet README and packaged NOTICE.md. Preserved the StruXllence publisher identity, Srinivasa Rao Masanam author, original branding assets and compact README banner. The common Table service reuses strict native readers and retains caller-thread, captured-binding and original-exception behavior. Live native COM and report-storage qualification remain pending.

Passed **6,635 offline tests**, including **187 Table cases**. Compiled and executed **1,242 installed-package XML examples**, including all twenty Table examples, plus an isolated Table write/read/save workflow against the exact archive. These checks do not certify live STAAD.Pro behavior or report storage.

Prepared the package for manual upload; NuGet.org publication is not confirmed. Earlier archives are preserved.

## 1.0.0-preview.20261027.2 - 27 October 2026 (prepared preview)

Reduced the logo-with-text banner in the repository and NuGet READMEs to **400 pixels wide**, retaining its original aspect ratio and automatic height (approximately 133 pixels). Preserved both supplied PNG assets and the embedded symbol-only package icon. Updated branding guidance and package verification to retain the compact banner sizing.

Retained the managed APIs and runtime contracts from 1.0.0-preview.20261027.1. Verified the new archive metadata, assets and **1,222 selected XML examples** through an isolated installed-package consumer. Reran and passed all **6,448 offline tests** for this build; live COM and engineering qualification remain pending. Author: Srinivasa Rao Masanam. Company/publisher: StruXllence. Copyright (c) 2026 StruXllence.

Prepared the archive for manual NuGet.org upload; public availability has not been confirmed. Earlier archives are preserved.

## 1.0.0-preview.20261027.1 - 27 October 2026 (prepared preview)

Added complete comparative XML documentation, source-compatible analysis options/design-code vocabulary, immutable Design requests and explicit native acknowledgements. Preserved stable assignment ordering, identified partial completion, caller-thread dispatch, binding checks and original native exceptions. Copied Design parameter rows from privately owned native holders using explicit indexed-property reads.

Adopted the supplied symbol-only PNG as the embedded NuGet icon and the logo with text as the repository/NuGet README banner. Included both original assets and branding guidance. Author: Srinivasa Rao Masanam. Publisher/company: StruXllence. Copyright (c) 2026 StruXllence.

The Release build passed with zero warnings/errors and 6,448 offline tests, including 412 new Commands/Support/Design cases. Exact-archive verification compiled and executed 1,222 selected XML examples through an isolated PackageReference consumer, including all 34 Commands, 54 Support and twenty Design examples. These checks validate managed behavior and packaging; live native COM and engineering qualification remain pending.

Prepared this archive for manual NuGet.org upload; public availability has not been confirmed. Earlier distribution archives are preserved.

## 1.0.0-preview.20261026.4 - 26 October 2026 (prepared preview)

Added owned family-aware keys, request snapshots and indexed outcomes, with explicit failure data access and managed member-coordinate results. Ported the source Boolean/out-vector convenience as a named result. Kept global corner forces distinct from plate-center stresses and member-local projections.

## 1.0.0-preview.20261026.3 - 26 October 2026 (prepared preview)

Prepared the package for Windows/.NET Framework 4.8.1 with the managed Output workflows below, the preceding six steel-design-block queries and nineteen Support operations. The package exposes 71 managed Output overloads covering 46 documented native functions, alongside the existing Geometry, Load, Root, Property and wrapper APIs.

Added governing-case resolution, per-item batch outcomes, staged caller utilization caches, native global offset-transfer audit packets, geometry bases, plate-center composites, ordered static checks and opposite support actions. All new APIs have matching XML documentation and examples; no public ref/out, tuples, partial adapters or thread-pool COM calls were introduced.

Validation passed **5,788 offline tests** and an isolated package consumer compiling/executing **1,102 selected XML examples**, including all 142 Output examples. Live native COM and engineering qualification remain pending. Publisher metadata remains StruXllence, with Srinivasa Rao Masanam as author. The earlier prepared distribution archive remains unchanged.

## 1.0.0-preview.20261026.1 - 26 October 2026 (prepared preview)

Added four documented Property operations for model-wide element-node release cleanup, member fireproofing cleanup and country-qualified profile-name translation. Property now provides **249 common overloads and five optional catalog queries**, covering **195 of 204** active documented native routes. Nine documented contract gates and fifteen supplemental discovery candidates remain.

Added **25 typed Output queries**, bringing coverage to **40 of 60** documented native names. The new APIs cover member and physical-member results, solid stresses, mat influence areas and base pressures, modal and buckling observations, nonlinear load steps, steel-design observations and time-history results. Named immutable payloads preserve native status evidence, units and component meanings, with bounded collections and result-state checks.

All new APIs include matching interface/adapter XML documentation and usage examples explaining their differences from similar operations. Validation passed **5,353 offline tests** and **1,002 selected packaged XML examples** using managed native-signature fixtures. Live COM and engineering qualification remain pending. The target remains Windows/.NET Framework 4.8.1.

See the [Property completion guide](Property-Profile-Names-and-Final-Cleanup.md) and [extended Output guide](Output-Extended-Queries.md) for contracts, examples and limitations.

## 1.0.0-preview.20261024.12 - 24 October 2026 (prepared preview)

Includes the Property catalog and cleanup APIs from the preceding preview: 245 common overloads and five separately acquired catalog queries. See [the Property guide](Property-Catalog-Capabilities-and-Cleanup.md) for operation-specific results and native-version requirements.

Public UPT methods use PascalCase, including `AddUptPropertyChannel`. Consumers upgrading from earlier previews should use [the API rename table](Property-API-Naming.md).

## 1.0.0-preview.20261024.11 - 24 October 2026 (prepared preview)

Passed a Release build with zero warnings/errors and **5,156 offline tests**, including **197 new cases**. The isolated PackageReference-only consumer verifies **944 selected XML examples**: 490 common Property examples plus twelve optional catalog/acquisition examples, alongside the existing groups. Separate managed checks exercise all twenty new mutations and five catalog queries through both public surfaces. Live native mutation and engineering qualification remain pending.

Added a passive version/signature acquisition boundary for the newer catalog group on exact native profiles **25.00.01.424** and **26.00.00.340**. Retained operation-specific zero-success, Boolean-success and explicit no-specification removal outcomes, owned bounded bulk targets, and separate member-end, cable-definition and analytical-node selectors. No native model is modified by verification.

Renamed **17 public UPT methods** to PascalCase, including **AddUptPropertyChannel**, **AddUptPropertyWideFlange** and **CreateUptTable**. This preview requires callers to update those method names. Parameter names, types, ordering, defaults and return types are preserved. Bentley native dispatch names and recorded contract evidence retain their original spelling.

See [all 17 API renames](Property-API-Naming.md).

- Incorporated `RemovePropertyFromPlate`: Remove Thickness Property From the specific Plate.
- Incorporated `RemoveMaterialFromPlate`: Remove Material From the specific Plates.
- Incorporated `RemoveMaterialFromSolid`: Remove Material From the specific Solids.
- Incorporated `DeleteMemberReleaseSpec`: Delete MEMBER RELEASE specification.
- Incorporated `DeleteAllControlDependentRelations`: Delete all control/dependent joint specifications from model.
- Incorporated `RemoveAllElementOffsetSpec`: Remove all element node offset specification from the model.
- Incorporated `RemovePropertyFromBeam`: Remove property from beam.
- Incorporated `DeleteProperty`: Delete property based the on the property ID passed.
- Incorporated `DeleteMemberSpec`: Delete specification based on the specification number passed.
- Incorporated `RemoveMemberReleaseSpecFromBeam`: Removes the member specification from a particular member at the provided location (Start or End)..
- Incorporated `RemoveMemberOffsetSpecFromBeam`: Removes the member offset specification from a particular member at the provided location (Start or End).
- Incorporated `RemoveMemberTrussSpecFromBeam`: Remove member truss specification from beam.
- Incorporated `RemoveMemberInactiveSpecFromBeam`: Remove member inactive specification from beam.
- Incorporated `RemoveMemberTensionSpecFromBeam`: Remove member tension specification from beam.
- Incorporated `RemoveMemberCompressionSpecFromBeam`: Remove member compression specification from beam.
- Incorporated `RemoveMemberIgnoreStiffSpecFromBeam`: Remove member ignore stiff specification from beam.
- Incorporated `RemoveMemberCableSpecFromBeam`: Removes the member cable specification from a particular member at the provided location type (Tension or Length).
- Incorporated `RemoveElementPlaneStressSpecFromPlate`: Remove element plane stress specification from plate.
- Incorporated `RemoveElementIgnoreInplaneRotnSpecFromPlate`: Remove element ignore in plane rotation specification from plate.
- Incorporated `RemoveElementNodeReleaseSpecFromPlate`: Remove element node release specification from plate.
- Incorporated `GetDefaultStandardProfileDBFolder`: Gets standard profile default database folder path.
- Incorporated `IsStandardDatabaseSection`: Checks if the specified section property reference number is from standard section database source or not.
- Incorporated `GetStandardSectionDatabaseName`: Gets standard section database name for the specified section property reference number.
- Incorporated `GetStandardSectionTableName`: Get the table name from the standard section database for the specified standard section property reference number.
- Incorporated `GetStandardSectionName`: Get the section name from the standard section database and table for the specified standard section property reference number.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.11.nupkg` for manual upload.

## 1.0.0-preview.20261024.10 - 24 October 2026 (prepared preview)

Passed a Release build with zero warnings/errors and **4,959 offline tests**, including **213 new cases**. The isolated PackageReference-only consumer verifies **892 selected XML examples**, including all **450 Property interface/adapter examples**. All sixteen new mutation examples are guarded; separate managed checks execute all 25 routes through both public surfaces. Live native mutation and engineering qualification remain pending.

Added immutable explicit UPT profile inputs, owned table inventories and named section observations. Kept operation-specific creation, insertion and removal outcomes separate. Qualified ten UPT read-back layouts and the database-folder setter against exact acquired native profiles 24.00.02.354, 25.00.01.424 and 26.00.00.340, retaining their different folder return conventions. Unreviewed builds cannot select those policies. Table numbers, native indices and property references retain separate identities.

- Incorporated `AddUPTPropertyCHANNEL`: Adds explicit channel data to an existing native UPT table.
- Incorporated `AddUPTPropertyANGLE`: Adds explicit angle data to an existing native UPT table.
- Incorporated `AddUPTPropertyDOUBLEANGLE`: Adds explicit double angle data to an existing native UPT table.
- Incorporated `AddUPTPropertyTEE`: Adds explicit tee data to an existing native UPT table.
- Incorporated `AddUPTPropertyPIPE`: Adds explicit pipe data to an existing native UPT table.
- Incorporated `AddUPTPropertyTUBE`: Adds explicit tube data to an existing native UPT table.
- Incorporated `AddUPTPropertyGENERAL`: Adds explicit general profile data to an existing native UPT table.
- Incorporated `AddUPTPropertyISECTION`: Adds explicit I-section data to an existing native UPT table.
- Incorporated `AddUPTPropertyPRISMATIC`: Adds explicit prismatic profile data to an existing native UPT table.
- Incorporated `AddUPTPropertyWIDEFLANGECOMPOSITE`: Adds an explicit 12-, 16- or 19-slot composite wide-flange UPT section.
- Incorporated `CreatePropertyFromUPTTable`: Creates an assigned section-property reference from an existing named UPT entry.
- Incorporated `CreatePropertyFromUserTable`: Obtains a positive section-property reference through the native section-name-first user-table route.
- Incorporated `CreateUPTTableEx`: Creates a UPT table using an explicit requested table number and type.
- Incorporated `RemoveUPTTable`: Requests native removal of an explicitly identified UPT table.
- Incorporated `RemovePropertyFromUPTTable`: Requests deletion of an exact named section from a UPT table.
- Incorporated `GetUserProvidedTableCount`: Reads the native user-provided table count.
- Incorporated `GetUserProvidedTableList`: Reads a bounded owned snapshot of native UPT table IDs.
- Incorporated `GetUserProvidedTableSectionCount`: Reads a native table's section count with explicit table identity.
- Incorporated `GetUserProvidedTableSectionType`: Reads the written scalar native UPT section type with count consistency checks.
- Incorporated `GetUserProvidedTableSectionPropertyCount`: Retains the native named-section count with exact requested UPT identity.
- Incorporated `GetUserProvidedTableSectionProperties`: Reads an owned version-qualified native UPT section-value layout.
- Incorporated `GetUserProvidedTableNo`: Reads a table number for an explicitly supplied native UPT inventory index.
- Incorporated `GetShapeCode`: Reads a raw country-specific section shape code with exact catalog identity.
- Incorporated `SetStandardProfileDBFolder`: Requests a standard-profile database folder change under an exact native return-policy profile.
- Incorporated `GetStandardProfileDBFolder`: Reads the exact native standard-profile database folder path.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.10.nupkg` for manual upload.

## 1.0.0-preview.20261024.8 - 24 October 2026 (prepared preview)

Passed a Release build with zero warnings/errors and **4,746 offline tests**, including **195 new cases**. The fresh PackageReference-only consumer verifies **842 selected XML examples**, including all **400 Property interface/adapter examples**. All ten new mutation examples are guarded; dedicated managed checks execute every new route through both public surfaces. Verification does not change a live STAAD model.

Added immutable exact attribute pairs, pair/domain/ID snapshots, fireproofing correspondence and explicit UPT value packets. Bounded count/list/count reads validate written outputs and preserve order/duplicates. By-reference native attribute-value rewriting returns StateChanged rather than data for the wrong pair. UPT table IDs, insertion acknowledgements and duplicate outcomes remain separate; scalar and unequal wide-flange routes retain their different return conventions.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.8.nupkg` for manual upload; no NuGet.org upload or registry ownership change is performed.

## 1.0.0-preview.20261024.7 - 24 October 2026 (prepared preview)

Passed a Release build with zero warnings/errors and **4,551 offline tests**, including **205 new cases**. The isolated PackageReference-only consumer verifies **792 selected XML examples**, including all **350 Property interface/adapter examples**. All 24 new mutation examples are guarded; dedicated managed checks exercise every new route through both the interface and concrete adapter. Verification does not change a live STAAD model.

Added explicit immutable wide-flange, general-prismatic, six-DOF and partial-factor inputs. Retained separate created section IDs, created specification IDs, zero-based fireproofing indices and zero-success status-only results. The void unique-ID setter returns InvokedWithoutAcknowledgement with no fabricated native code and IsSuccessful false; its exact requested property/text identity is retained. Existing signatures, current-material context and native units remain explicit.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.7.nupkg` for manual upload; no NuGet.org upload or registry owner change is performed.

## 1.0.0-preview.20261024.6 - 24 October 2026 (prepared preview)

Passed a Release build with zero warnings/errors and **4,346 offline tests**, including **190 new cases**. The isolated PackageReference-only consumer verifies **742 selected XML examples**, including all **300 Property interface/adapter examples**. New mutation examples are guarded; separate installed-consumer checks invoke all eleven mutations against managed stand-ins. No live STAAD model is changed by verification.

Added immutable explicit material definitions/strengths, orthotropic constants, member-section snapshots and named mutation acknowledgements retaining actual native evidence and requested identity. Kept Steel Fu/Fy/Rt/Ry order distinct from extended Fy/Fu/Ry/Rt/Fcu order. Added bounded owned solid-ID snapshots, strict written-output checks, operation-specific absence/error handling and native-version section layouts. A successful mutation acknowledgement does not prove design-strength persistence, save the model or provide rollback.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.6.nupkg` for manual upload.

## 1.0.0-preview.20261024.5 - 24 October 2026 (prepared preview)

Incorporated the remaining **19 active, nonconflicting main-interface Property signatures** plus **six documented native observations**, bringing Property to **125 overloads**. Added section creation/assignment/read-back, explicit material conversion and captured-receiver uniform-thickness creation with complete matching XML IntelliSense. Native dispatch now covers **66 of 204 active candidates**, with **138 remaining**. See [all 25 section-completion contracts](Property-Sections.md).

Passed a Release build with zero warnings/errors and **4,156 offline tests**, including **225 new section cases**. Isolated installed-package verification compiles and runs **692 selected XML examples**, including all **250 Property interface/adapter examples**, through a fresh PackageReference-only consumer and cache. Managed stand-ins perform every example; live native mutation and engineering qualification remain pending.

Selected 47 reviewed section layouts per acquired STAAD 24/25/26 profile, reading native version metadata after wrapper initialization and rechecking it before returning packets. Corrected the source assignment query filtering an unfilled array. Preserved native identity/field labels, explicit missing-area results, operation-specific statuses and partial-write behavior. Added small section selection/data models without importing private catalog/UI services; reused the repository UnitsConverter for explicit modulus/weight-density conversion. Existing typed-return collisions (eight) and obsolete source overloads (five) remain documented exceptions.

- Incorporated five section assignment, two create-and-assign, two explicit material conversion, one captured-receiver thickness creation, two section creation and seven section read-back/area/assignment overloads.
- Added the six standalone native observations listed in the section guide; retained raw country/type codes and database record zero/-1 semantics.
- Added reviewed section layout profiles, small table-definition carriers, owned section packets, Beam.SectionProperty and dimensional converter aliases. Kept unsupported layouts/families and missing areas explicit.
- Strengthened inventory dispatch lifetime checks and preserved caller-apartment writes, prevalidated input snapshots and nontransactional failure behavior.
- Updated shipped guides, coverage, package metadata and all interface/adapter XML examples.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.5.nupkg` for manual upload; no NuGet.org upload or registry ownership change is performed.

## 1.0.0-preview.20261024.4 - 24 October 2026 (prepared preview)

Passed a Release build with zero warnings/errors and **3,931 offline tests**, including **168 new workflow cases**. Isolated installed-package verification compiles and runs **642 selected XML examples**, including all **200 Property interface/adapter examples**, through a fresh PackageReference-only consumer and package cache. Examples run against managed native stand-ins; live mutation and engineering qualification remain pending.

Material creation records native Created/Updated outcomes separately from list IDs; legacy creation retains its explicitly documented E/G x1000 scale. Indexed material collections retain native names and consistent name equality/hash behavior. Release read-back preserves mixed native modes and partial-mode provenance; basic creation refuses unsupported partial-moment packets. Populations stage native reads before changing caller packets, degree overloads retain caller-apartment dispatch, and multi-step writes recheck binding lifetime around each native write.

- Incorporated seven material read/population overloads, four material creation overloads and three material assignment overloads.
- Incorporated four uniform thickness overloads, four offset assignment/pipeline overloads and three member-release population/creation overloads.
- Added MaterialProperty, PlateThickness, MemberReleases, Releases, Springs, MpFactors, ReleaseType and MaterialCreationStatus with XML documentation. Preserved WPF change notifications and documented private catalog/unit-converter omissions.
- Updated package metadata/version, shipped workflow/installation/publishing guides, coverage and installed XML verification. Retained prior Boolean load enumeration fixes and existing qualified observation signatures.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.4.nupkg` for manual upload. No public upload, registry owner change or live model mutation is performed by this task.

## 1.0.0-preview.20261024.3 - 24 October 2026 (prepared preview)

Passed a Release solution build with zero warnings/errors and **3,763 offline tests**, including **189 new Property management cases**. The isolated installed-package verifier compiles and runs **592 selected XML examples**, including all **150 Property interface/adapter examples**, through a fresh PackageReference-only consumer and cache. Managed stand-ins exercise the examples without changing a native STAAD model. Live creation/assignment and engineering qualification for this increment remain pending.

Prepared `artifacts/release/StaadPro.Interop.1.0.0-preview.20261024.3.nupkg` for manual upload; this task does not publish it to NuGet.org or change registry owners.

## 1.0.0-preview.20261024 - 24 October 2026 (prepared preview)

Fixed primary and combination discovery rejecting the Boolean `true` returned by `GetPrimaryLoadCaseNumbers` and `GetLoadCombinationCaseNumbers` on the observed STAAD.Pro 25.00.00.539 build. The shared readers now handle Boolean success separately from integral case counts, validate the complete ID array, and recheck the separate count before reading metadata. Boolean false, malformed arrays and inconsistent counts still fail. Reference discovery retains its integer-count contract; matching documented integral primary/combination results remain supported.

- Corrected the readers used by `GetLoadCasesFromIds`, `GetAllPrimaryLoadCases`, family/range filters, primary population queries and combination discovery/lookups. Kept the general integer decoder strict and public signatures unchanged.
- Added Boolean-success/failure, 74-primary/230-combination, in-place buffer, malformed-array, changed-count, strict reference-return and integral compatibility regressions. Removed the test expectation that Boolean true is invalid for primary/combination number retrieval.
- Updated matching interface/adapter XML IntelliSense and usage guides. Retained all 50 Property overloads, 171 Load overloads, 143 reference Geometry overloads, 15 typed Output queries and reviewed Root/wrapper APIs.

The net481 archive is prepared for manual upload and has not been published to NuGet.org by this task. No model-opening, case-activation, geometry-editing or save operation is added by the correction.

Post-package validation on STAAD.Pro **25.00.00.539** passed using the DLL extracted from this exact archive: the reported ID filter returned cases 1, 2 and 3, and primary/reference/combination discovery matched the native inventories. The model path, active case, node count and case counts remained unchanged. This additional source documentation records the live result without replacing the prepared archive. See the validation record for scope and limits.

## 1.0.0-preview.20261023.1 - 23 October 2026 (prepared preview)

The net481 archive includes the earlier source-only Property foundation, Load inspection and Load expansion increments recorded below. Verification uses managed stand-ins and an isolated PackageReference consumer restoring the exact local archive; it performs no customer-model mutations. Native COM marshaling, section-layout interpretation and engineering qualification remain pending. This archive is prepared for manual upload and has not been published to NuGet.org.

## 1.0.0-preview.20261023 - 23 October 2026 (prepared preview)

Release verification covers a Release solution build, **2,259 offline tests**, and isolated PackageReference installation with compilation/execution of **340 selected XML examples** against managed stand-ins, including all 30 new Output examples. Package verification checks metadata, target assets, XML documentation and shipped guides. These checks do not invoke a native STAAD model or certify live marshaling, result units or engineering accuracy.

Targets Windows and .NET Framework 4.8.1 (net481). The archive contains no .NET Core/.NET 8 library asset. Live native compatibility and engineering qualification remain pending; 45 documented Output mappings and additional Load scopes remain separate work. This entry describes a locally prepared preview, not a new public NuGet.org publication.

## 1.0.0-preview.20261015 - 15 October 2026 (prepared preview)

Release validation covers 1,547 offline tests, a Release solution build, and isolated installation of the archive with compilation and execution of 217 selected XML examples against managed stand-ins. Mutating examples remain guarded; these checks do not run native STAAD operations. See the [Root completion guide](Root-Completion-and-Capabilities.md) for contracts and remaining validation gates.

Targets Windows and .NET Framework 4.8.1 (net481). This package does not contain a .NET Core library asset. New interface members require updates to custom interface implementations. Existing geometry and load APIs remain included. Live STAAD compatibility, native flag meanings, result-unit conventions and file side effects require validation before a stable release. This entry describes a prepared archive; public availability requires a separate NuGet.org upload and verification.

## 1.0.0-preview.20261014.7 - 14 October 2026 (preview)

This maintenance release improves the package metadata and documentation. The runtime API is unchanged from `1.0.0-preview.20261014.6`.

- Set the package description to **A strongly-typed .NET Framework wrapper for Bentley STAAD.Pro OpenSTAAD**.
- Reorganized the package README into a current product overview, installation instructions, API reference links and operating guidance. Removed internal implementation-history headings and corrected the documented preview version.
- Synchronized the package release notes, README and publishing instructions. Added version checks during packaging so distribution archives require a matching, reviewed documentation entry; automated CI previews receive their actual version in the packaged documents.

The package includes geometry and load operations, model identity and lifecycle functions, application-window controls, and typed native analysis requests. Expanded XML IntelliSense accompanies the library. The existing implementation passed **914 offline tests**; installed-package verification checks **149 XML example blocks**, including managed runtime checks and guarded window examples.

Targets Windows and .NET Framework 4.8.1 (`net481`). Native save/open/close, analysis-engine behavior and compatibility across STAAD releases require further validation before a stable release. This entry describes the prepared archive; public availability depends on NuGet.org acceptance and validation.

## 1.0.0-preview.20261014.6 - 14 October 2026 (prepared)

Added RestoreStaadMainWindow and AnalyzeEx with matching signatures and complete IntelliSense. Restore validates the reported window/PID before posting command 9. Analysis validates three native flags before one call, preserves documented error/in-progress/completion codes and unknown Int32 codes, and rejects unsupported status types or ranges. Added HiddenMode, WaitAnalysisMode and AnalysisResult; no pre-save, extra silent-mode mutation, result-file retrieval, retry, rollback or managed analysis timeout occurs.

Root coverage is **22 of 23 methods**, with **1 pending**. Custom `IOSRoot` implementations must implement the new members. Validated **914 offline tests** and **149 installed-package XML examples**. Live native mutation/version validation remains pending; no public upload is claimed.

## 1.0.0-preview.20261014.5 - 14 October 2026 (prepared)

Added MinimizeStaadMainWindow and MaximizeStaadMainWindow with matching void signatures and complete IntelliSense. Read supported integral native handle/process values, reject malformed or foreign windows and post the correct Windows state request. Accepted posting does not prove the final state or focus; identity checks are snapshots and handle-recycling races remain possible. No model mutation, process launch, retry or rollback occurs.

Root coverage is **20 of 23 methods**, with **3 pending**. Custom `IOSRoot` implementations must implement the new members. Validated **868 offline tests** and **145 installed-package XML examples**. Live native mutation/version validation remains pending; no public upload is claimed.

## 1.0.0-preview.20261014.4 - 14 October 2026 (prepared)

Added CloseCurrentStaadModel and CloseWriteReopenStaadFile with matching signatures and detailed IntelliSense. Conditional close skips explicit blank filenames and propagates errors. Rewrite validates/snapshots inputs, requires the current target, waits for blank identity and released locks, replaces complete UTF-8 contents atomically and avoids reopening over an intervening model. No save, backup, silent-state restoration, rollback or hard native deadline is supplied; false can follow native/file side effects.

Root coverage is **18 of 23 methods**, with **5 pending**. Custom `IOSRoot` implementations must implement the new members. Validated **841 offline tests** and **141 installed-package XML examples**. Live native mutation/version validation remains pending; no public upload is claimed.

## 1.0.0-preview.20261014.3 - 14 October 2026 (prepared)

Added AwaitModelHandle and OpenStaadModel with matching signatures, explicit duration validation and complete IntelliSense. Poll full normalized paths using a monotonic budget, distinguish matching models from similarly named files, check immediately and cap waits to remaining time. Open requests occur once and count toward the documented seconds limit. Native errors propagate; logical timeouts cannot interrupt synchronous COM calls, and a path match does not certify Geometry/Load readiness.

Root coverage is **16 of 23 methods**, with **7 pending**. Custom `IOSRoot` implementations must implement the new members. Validated **808 offline tests** and **137 installed-package XML examples**. Live native mutation/version validation remains pending; no public upload is claimed.

## 1.0.0-preview.20261014.2 - 14 October 2026 (prepared)

Root coverage is **14 of 23 methods**, with **9 pending**. Custom `IOSRoot` implementations must implement the new members. Validated **774 offline tests** and **133 installed-package XML examples**. Live native mutation/version validation remains pending; no public upload is claimed.

## 1.0.0-preview.20261014.1 - 14 October 2026 (root save/close batch, prepared)

## 1.0.0-preview.20261013.10 - 13 October 2026 (load batch 4, prepared)

Added PopulateMemberLinearVaryingLoads, PopulateMemberLoads and PopulateMemberTrapezoidalLoads with matching signatures and detailed IntelliSense. Individual-family calls append; full population replaces managed lists with all six supported families in reference order and returns an eager snapshot of original beam objects. Preserved raw fields and supplied case identity with input validation before updates and documented partial failure behavior.

## 1.0.0-preview.20261013.9 - 13 October 2026 (load batch 3, prepared)

Added GetRepeatLoadCases by scanning checked primary activation and native repeat-command counts, replacing the reference stub. Returned metadata classifies underlying primary IDs as RepeatLoad; native zero-count ambiguity is documented. Added append-only PopulateMemberConcentratedLoads and PopulateMemberConcentratedMoments with original case identity, single input snapshots and validated native readers.

## 1.0.0-preview.20261013.8 - 13 October 2026 (load batch 2, prepared)

Added GetLoadCombination, GetMemberLoadsGroupedByLoadCase and GetNodalLoadsGroupedByLoadCase with detailed matching IntelliSense. Validated combination Boolean status, source arrays and primary membership; rejected unrepresentable SRSS overall factors. Preserved managed refresh, reference case identity, exact definition comparison and duplicate-assignment buckets.

## 1.0.0-preview.20261013.7 - 13 October 2026 (load batch 1, prepared)

Added the thread-count AddSelfweightInXYZTo overload, CreateLoadCombinations and editor-definition CreateLoadEnvelopExt with matching signatures. Preserved the existing typed self-weight and integer-envelope implementations. Added invariant-culture editor combinations, eager filtering/validation and caller-thread entity-specific self-weight. Shared XML documentation is now an explicit compiler input for reliable incremental IntelliSense updates.

## 1.0.0-preview.20261013.4 - 13 October 2026 (prepared)

## 1.0.0-preview.20261013.3 - 13 October 2026 (prepared)

## 1.0.0-preview.20261013.2 - 13 October 2026 (prepared)

## 1.0.0-preview.20261013.1 - 13 October 2026 (prepared)

## 1.0.0-preview.20261013 - 13 October 2026 (prepared)

## 1.0.0-preview.20261012.3 - 12 October 2026 (prepared)

## 1.0.0-preview.20261012.2 - 12 October 2026 (prepared)

- Added `SegregateBeamsByConnectivity(IEnumerable<Beam> beams)` to group connected analytical beams and order simple chains.
- Added `SegregateMembersByConnectivity(IEnumerable<Member> members, MemberConnectivityScope scope = MemberConnectivityScope.EndpointsOnly)` for endpoint or all-node member grouping.
- Added `SegregatePlatesByConnectivity(IEnumerable<Plate> plates, PlateConnectivityScope scope = PlateConnectivityScope.SharedEdge)` for candidate-edge or any-corner plate grouping, preserving the reference predicate.
- Added the standalone `ConnectivityService` and matching connectivity-scope enums. The algorithms operate on managed entities without native STAAD calls. Beam input is explicitly deduplicated by ID to accommodate the target entity's endpoint-aware equality.
- Restored and expanded XML documentation for every geometry/load overload on both interfaces and concrete adapters, plus previously undocumented exported managed functions. Shared XML source comments expand into the NuGet XML file; documentation warnings now fail builds.
- Added a complete [geometry comparison](Geometry.md): nine methods were pending before this increment, three are now ported, and six remain.
- Extended package checks to validate complete adapter documentation and compile/run 51 XML examples, including the three new APIs. Added offline connectivity and compiled-XML regression coverage. This version has not been published to NuGet.org.

## 1.0.0-preview.20261012.1 - 12 October 2026

This corrected version supersedes `1.0.0-preview.20261012`. Already-published `1.0.0-preview.20261012` remains unchanged. Public availability is recorded in the release assessment; see [Publishing.md](Publishing.md) for public-feed verification.

## 1.0.0-preview.20261012 — 12 October 2026

### Latest additions

- `GetLoadCases(int fromId, int toId, LoadCaseType loadCaseType)` returns fresh metadata for an inclusive positive ID range. Invalid bounds are rejected before COM access; sparse ranges do not require generating every integer.
- `GetLoadCasesFromIds(IEnumerable<int> loadCasesIds, LoadCaseType loadCaseType)` snapshots input once, validates IDs before COM access, collapses duplicate requests and omits missing IDs. Empty input returns a fresh empty list without native reads after validating the selected family.
- `GetLoadCasesOfType(LoadCaseType loadCaseType)` returns a fresh concrete `List<ILoadCase>` for the selected primary, reference or combination family.

These methods read the complete selected family eagerly and preserve the active load case. Metadata failures propagate even for cases excluded by a filter. Output ordering is unspecified. Repeat and undefined families are unsupported. Results contain metadata; they do not load assignments, combination factors or analysis results.

### Other load queries included in this preview

Seven assignment readers return nodal forces/moments and member distributed forces, point forces, point moments, linear varying loads, trapezoidal loads and uniform moments:

- `GetNodalLoads`
- `GetMemberUniformlyDistributedLoads`
- `GetMemberConcentratedLoads`
- `GetMemberConcentratedMoments`
- `GetMemberLinearVaryingLoads`
- `GetMemberTrapezoidalLoads`
- `GetMemberUniformMoments`

Eleven other metadata queries provide family discovery, direct lookup, batch lookup and generic family selection:

- `GetAllPrimaryLoadCases`, `GetAllReferenceLoadCases`, `GetAllLoadCombinationCases`
- `GetPrimaryLoadCaseFromId`, `GetReferenceLoadCaseFromId`, `GetLoadCombinationCaseFromId`
- `GetPrimaryLoadCasesFromIds`, `GetReferenceLoadCasesFromIds`, `GetLoadCombinationCasesFromIds`
- `GetAllLoadCasesOfType`, `GetLoadCase`

Primary/reference batches preserve requested order and duplicates as separate objects; combination batches collapse duplicates and validate all memberships before reading titles. Generic lookup returns null for a missing positive ID after successfully reading the selected family. Assignment readers activate the supplied case and preserve native signs, order and raw units. Family metadata readers leave active-case state unchanged. See [Load-Queries.md](Load-Queries.md) and the [API reference](https://github.com/structuraldeveloper/StaadPro.Interop/blob/main/docs/API-Reference.md) for complete signatures, contracts and examples.

### Validation and documentation

- Inputs, native statuses, counts, arrays, directions and metadata are checked; malformed responses throw rather than returning partial results. SAFEARRAYs with nonzero lower bounds are supported by the assignment readers.
- Uniform moment model conversion uses moment divided by length for intensity and treats eccentricity as a length. This corrects the main model's dimensional conversion and omitted eccentricity conversion.
- All twenty-one ported functions have expanded XML IntelliSense on both `IOSLoad` and `OSLoadAdapter`, including parameters, return values, exceptions, side effects and executable examples. Adapter implementations remain in a single non-partial class.
- The package ships XML beside the DLL, a NuGet README, load-query documentation, release notes, and [installation](Installation.md)/[publishing](Publishing.md) guides.
- Release verification covers **342 passing offline tests**, **42 compiled and executed XML examples**, and a compiled installation example in an isolated PackageReference consumer using a fresh cache. The managed stand-in exercises mapping and error contracts; it does not certify native STAAD behavior.

### Installation

After this exact version becomes publicly available:

```powershell
dotnet add ./YourApp.csproj package StaadPro.Interop --version 1.0.0-preview.20261012 --source https://api.nuget.org/v3/index.json
```
Enable prerelease packages in Visual Studio's NuGet UI. The verified archive can also be installed through a local feed before publication; see [Installation.md](Installation.md).
