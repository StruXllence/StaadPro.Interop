# Support discovery, foundation observations and explicit mutations

**Current checkpoint:** Support exposes 48 managed operations covering 32/35 documented native routes. The typed assignment overloads share one native route. See [the current contracts](Commands-and-Support.md).

**Updated:** 26 October 2026

Implemented **19 of 35** documented Support native routes in IOSSupport and the single non-partial OSSupportAdapter. Sixteen documented routes remain. The selected contracts match across installed 2024–2026 references and use one internal common service. There is no artificial per-year adapter or wrapper/provider change.

## Public API and identity rules

Queries return SupportQueryResult<T>; inspect IsSuccessful before Data. Native -1, count zero, support-type zero and Boolean false have operation-specific meanings. SupportMutationResult records requested/created identity and actual native acknowledgement. Void completion has IsSuccessful=false, not fabricated success. No new public ref/out, tuple, raw VARIANT or native array is exposed.

Node IDs, support item/definition IDs and discovery indices are separate. The current creation/definition APIs support positive support references; a native zero is not assumed to be a created ID. Counts never enumerate an ID range. Only GetSupportedNodeIds discovers supported analytical nodes.

## Create a support definition

Construct a `SupportCreation` request for a fixed, pinned, fixed-but, elastic mat, elastic footing or plate mat definition. A new request has ID zero. After `CreateSupport` acknowledges success, the same request holds a positive native reference. Assign fixed, pinned and fixed-but definitions to analytical node IDs. Use the appropriate node or plate entity family for foundation definitions. For a plate mat, provide one modulus with an explicit direction or three moduli for all directions, in native units.

~~~csharp
var request = new StaadPro.Interop.Models.Support.SupportCreation(StaadPro.Interop.Enums.SupportType.Fixed);
wrapper.Support.CreateSupport(request).AssignSupportToNode(request, 11);
~~~

Creation can leave native changes after an exception. Check the active model before a retry if creation or binding validation failed. To create another definition, use a fresh request.

`SlotBaseRestraints.GuidedPin(17, GlobalAxis.X)` returns the six ordinary restraints in FX, FY, FZ, MX, MY and MZ order. It releases the supplied translation and all three rotations, with the other two translations fixed. This is a managed value that can be prepared without a STAAD session.

## Assign a support definition to one node

Use `AssignSupportToNode(ISupport supportInstance, int nId)` with a positive definition ID from the active model and the receiving analytical node ID. `SupportReference` holds the ID without making any native calls. This example creates a definition, checks its receipt, and then assigns it.

~~~csharp
using StaadPro.Interop.Models.Support;

var support = wrapper.Support;
var creation = support.CreateFixedSupport();
if (creation.IsSuccessful && creation.SupportId is int id)
{
    var current = support.AssignSupportToNode(new SupportReference(id), 11);
    // Continue on current if needed.
}
~~~

The `Node` overload reads the node's positive analytical ID. `AssignSupportToNodes(ISupport, IEnumerable<int>)` captures at most 100,000 IDs in the supplied order, including duplicates, and submits one native array. The complete sequence is validated before assignment. An empty sequence returns the adapter without a native assignment.

~~~csharp
var definition = new StaadPro.Interop.Models.Support.SupportReference(4);
var node = new StaadPro.Interop.Entities.Node { Id = 11 };
var current = wrapper.Support.AssignSupportToNode(definition, node);
current.AssignSupportToNodes(definition, new[] { 12, 13, 15 });
~~~

The `IEnumerable<Node>` overload captures each node's analytical ID once. It preserves sequence order and duplicates, validates the complete selection, and submits one native array. For a collection of IDs, call the `IEnumerable<int>` overload. Both return the current adapter when an empty selection requires no assignment.

~~~csharp
var existing = new StaadPro.Interop.Models.Support.SupportReference(4);
var selection = new[] { new StaadPro.Interop.Entities.Node { Id = 11 }, new StaadPro.Interop.Entities.Node { Id = 12 } };
wrapper.Support.AssignSupportToNodes(existing, selection);
~~~

`SlotDofRestraint.Spring(2500.0)` creates a managed elastic restraint value for one degree of freedom. Use finite positive stiffness in the units required for the selected degree. The factory keeps the input number as supplied. It can be called without a wrapper or live STAAD.Pro session.

Native status 0 returns the current adapter. Native -1 raises `InvalidOperationException` and can follow partial assignment. Use `AssignSupportToNodes(int, IEnumerable<int>, int)` when the caller needs a structured receipt. Saving and assignment read-back are separate operations.

## Read elastic mat definitions with assigned nodes

Call `GetAllElasticMatSupports(allNodes, emSupportIds)` with the node objects you already hold and explicit elastic mat definition IDs. Each returned `ElasticMatSupportSnapshot` holds a qualified native definition and its full assignment ID list. `AssignedNodes` contains matches from your collection. Missing nodes can be identified from the ID list.

~~~csharp
var nodes = new[] { new StaadPro.Interop.Entities.Node { Id = 11 }, new StaadPro.Interop.Entities.Node { Id = 12 } };
foreach (var item in wrapper.Support.GetAllElasticMatSupports(nodes, new[] { 4 }))
{
    var mat = (StaadPro.Interop.Models.Support.ElasticMatSupportSnapshot)item;
    System.Console.WriteLine(mat.Definition.SubgradeModulus);
}
~~~

The method checks each definition before and after reading its assignments. A rejected or changed definition raises an exception and the method returns no partial set. Moduli retain their native units. [Bentley elastic mat API overview](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20Help-v20/en/GUID-D8CD330B-DA6F-4063-9546-BC9A31D3410A.html).

Pass `wrapper.Geometry` in place of the supplied node collection when you need the active model coordinates. This overload reads each distinct node once, preserves native assignment order and reports an error if any assigned node has incomplete coordinates. Reacquire both adapters after refresh.

## Read ordinary nodal support assignments

Call `GetAllNodalSupports(allNodesInModel)` when you already have the analytical nodes. The method matches the native supported-node inventory against their positive IDs, keeping the first supplied object for each ID. It groups pinned, fixed, fixed-but, enforced and enforced-but supports by the reference from `GetSupportInformationEx`.

Each `NodalSupportSnapshot` has the native definition ID, caller-owned `AssignedNodes` and the corresponding `NodeInformation` records in native order. Those records preserve the six restraint states and spring constants in the native support axes and model units. An inconsistent native type or an unwritten definition reference raises an exception before the set of observations is returned.

Pass `wrapper.Geometry` to `GetAllNodalSupports` when you need the coordinates from the active model. The overload reads coordinates only for the ordinary nodal support assignments and returns detached nodes. The Support and Geometry adapters must belong to the same current wrapper. Reacquire both after a refresh.

## Read plate mat support assignments

Call `GetAllPlateMatSupports(allPlates)` with objects from the active model. Each `PlateMatSupportSnapshot` retains every assigned plate ID in native order and the first supplied object matching each ID. A definition can have assignments even when the supplied collection contains no matches. Use an empty plate collection to read the definition data and IDs alone.

The scan reads `GetCountOfPlateMat`, the zero-based `GetPlateMatSupportId` inventory, `GetPlateMatDetail`, and `GetPlateMatAssignmentList`. It preserves all three reported moduli, the direction, and the print and spring flags. Subgrade data depends on the installed STAAD.Pro build and model units. Bentley corrected the plate mat subgrade unit conversions in STAAD.Pro 2026.0.1. [Bentley plate mat API overview](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20Help-v21/en/GUID-D8CD330B-DA6F-4063-9546-BC9A31D3410A.html). [STAAD.Pro 2026.0.1 revision history](https://docs.bentley.com/LiveContent/web/STAAD.Pro-v2026.0.1/ReadMe/en/topics/ReadMe/c-stpst_Revision_History_260001.html).

Each definition supports up to 100,000 assignments, with a combined limit of 1,000,000 assignments across 100,000 definitions. Native failures, invalid IDs and detected changes to definition data or counts raise an exception before the set is returned.

Pass `wrapper.Geometry` to `GetAllPlateMatSupports` to hydrate each assigned plate from the active model. The call checks native incidence and finite coordinates in the model's input length units. A zero fourth node gives a triangle with a null `D`. A reported positive fourth node remains in the fourth slot. Plates and nodes shared across assignments are hydrated once and reused within a call. Reacquire both adapters after refreshing the wrapper.

## Implemented contracts

### GetSupportedNodeCount

~~~csharp
SupportQueryResult<int> GetSupportedNodeCount();
~~~
Native: `GetSupportCount`.

When to use: This is the supported-node count used by GetSupportedNodeIds, not the number of distinct support definitions or any contiguous ID range. Zero is valid data. Exact nonnegative integral returns are required; Boolean success is never treated as count one. No node geometry is hydrated.

~~~csharp
var result = support.GetSupportedNodeCount();
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
~~~
### GetSupportedNodeIds

~~~csharp
SupportQueryResult<IReadOnlyList<int>> GetSupportedNodeIds(int maximumResults = 100000);
~~~
Native: `GetSupportNodes`.

When to use: Use for node discovery instead of enumerating support-definition IDs from a count. The native return is a count, not a Boolean flag; -1 is failure. Count/list/count must agree; a changed count returns StateChanged with no payload and no retry. Zero is rechecked and returns an owned empty list without native list invocation. Initialized Int32 arrays must be completely written; native order and duplicates remain unchanged. Equal counts cannot prove an atomic model snapshot.

| Parameter | Meaning |
| --- | --- |
| `maximumResults` | Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation. |

~~~csharp
var result = support.GetSupportedNodeIds(1000);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);
~~~
### GetSupportType

~~~csharp
SupportQueryResult<SupportTypeObservation> GetSupportType(int nodeId);
~~~
Native: `GetSupportType`.

When to use: Prefer this inexpensive type-only observation when DOF states and stiffnesses are not needed. Native 0 is successful NoSupport data; -1 is NativeFailure. Unknown nonnegative codes retain NativeTypeCode and KnownType=null, without being cast to a fabricated known enum. GetSupportInformation instead requires a reviewed type and written six-DOF buffers. The metadata input is passed by value despite a mutable-reference help declaration.

| Parameter | Meaning |
| --- | --- |
| `nodeId` | Positive native analytical node ID. It is not a support-definition ID or list index. |

~~~csharp
var result = support.GetSupportType(11);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.NativeTypeCode);
~~~
### GetSupportInformation

~~~csharp
SupportQueryResult<SupportInformation> GetSupportInformation(int nodeId);
~~~
Native: `GetSupportInformation`.

When to use: Unlike GetSupportType, this retrieves all FX/FY/FZ/MX/MY/MZ restraint observations. The native return is a support-type code, never a Boolean success flag. Type 0 yields NoSupport without consuming untouched buffers; -1 yields NativeFailure; an unknown positive type yields UnsupportedNativeType without guessing its layout. Known positive types require six written Int32 states (-1 spring, 0 fixed, 1 released) and six finite nonnegative floating-point stiffnesses. Springs are not collapsed to released=true. Native local support axes, force/length translational stiffness and moment/angle rotational stiffness are retained without conversion.

| Parameter | Meaning |
| --- | --- |
| `nodeId` | Positive native analytical node ID. It is not a support-definition ID or list index. |

~~~csharp
var result = support.GetSupportInformation(11);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx.State);
~~~
### GetSupportUniqueId

~~~csharp
SupportQueryResult<SupportUniqueId> GetSupportUniqueId(int supportId);
~~~
Native: `GetSupportUniqueID`.

When to use: This takes a support item/definition ID, not a node number, support-list index or user-facing name. Null, DBNull or empty native text gives EmptyOrUnavailable; malformed GUID text throws. Exact native text and parsed Guid are both retained. Guid.Empty, if returned, remains an observed value, not a generated replacement. SetSupportUniqueId writes a new identity and has only void invocation evidence.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |

~~~csharp
var result = support.GetSupportUniqueId(4);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Value);
~~~
### GetElasticMatDefinitionCount

~~~csharp
SupportQueryResult<int> GetElasticMatDefinitionCount();
~~~
Native: `GetCountOfElasticMat`.

When to use: This is a definition count, not supported-node count, assignment count or maximum support ID. Use GetElasticMat with a known positive definition ID; there is no inferred 1..count discovery. Zero is valid integral data. Plate-mat and footing definition counts are separate queries.

~~~csharp
var result = support.GetElasticMatDefinitionCount();
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
~~~
### GetElasticMat

~~~csharp
SupportQueryResult<ElasticMatObservation> GetElasticMat(int supportId);
~~~
Native: `GetElasticMatDetail`.

When to use: Use a known support definition ID, not a node ID or zero-based index. Native true qualifies direction 0..5, scalar subgrade, print flag, spring-generation type and nonnegative assignment count; false exposes no default packet. This query does not read assigned nodes; GetElasticMatAssignedNodeIds performs a bounded detail/list/detail observation. Native subgrade is force/length cubed, not force/length nodal stiffness. Only direction variants and compression/multilinear generation remain distinct. No model or geometry objects are hydrated.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |

~~~csharp
var result = support.GetElasticMat(4);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.SubgradeModulus);
~~~
### GetElasticMatAssignedNodeIds

~~~csharp
SupportQueryResult<IReadOnlyList<int>> GetElasticMatAssignedNodeIds(int supportId, int maximumResults = 100000);
~~~
Native: `GetElasticMatAssignmentList`.

When to use: The returned IDs are analytical nodes, never plate IDs or support-definition IDs. Allocation uses qualified GetElasticMat detail, then Boolean list retrieval and a complete detail recheck. Exceeding maximumResults gives LimitExceeded before list allocation; zero assignments return an owned empty list after recheck. Changed count/direction/subgrade/flags gives StateChanged without payload or retry. Native order/duplicates are preserved; equal metadata does not detect every same-count edit.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |
| `maximumResults` | Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation. |

~~~csharp
var result = support.GetElasticMatAssignedNodeIds(4, 1000);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);
~~~
### GetPlateMatDefinitionCount

~~~csharp
SupportQueryResult<int> GetPlateMatDefinitionCount();
~~~
Native: `GetCountOfPlateMat`.

When to use: This count concerns plate-mat definitions, not plates, support nodes, assigned entities or maximum support reference. Zero is valid integral data. It does not resolve plate-mat ID/index or scalar/array contract gates; no plate assignments or subgrades are synthesized from this count.

~~~csharp
var result = support.GetPlateMatDefinitionCount();
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
~~~
### GetElasticFootingDefinitionCount

~~~csharp
SupportQueryResult<int> GetElasticFootingDefinitionCount();
~~~
Native: `GetCountOfElasticFooting`.

When to use: This is independent of the supported-node and elastic-mat counts. No documented footing index-to-ID enumeration is assumed; supply known support IDs to GetElasticFooting. Zero is valid, and a count is never decoded as a success flag.

~~~csharp
var result = support.GetElasticFootingDefinitionCount();
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
~~~
### GetElasticFooting

~~~csharp
SupportQueryResult<ElasticFootingObservation> GetElasticFooting(int supportId);
~~~
Native: `GetElasticFootingDetail`.

When to use: Unlike GetElasticMat, the native footing packet includes finite positive length and width as well as native direction 0..5, scalar subgrade and assigned-node count. Known support definition ID is required. Native 1/true succeeds, 0/false fails; integral -1 is not VARIANT_TRUE for this narrower contract. Lengths remain native length units and subgrade remains force/length cubed; no area, spring stiffness or reaction is derived.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |

~~~csharp
var result = support.GetElasticFooting(4);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Length);
~~~
### GetElasticFootingAssignedNodeIds

~~~csharp
SupportQueryResult<IReadOnlyList<int>> GetElasticFootingAssignedNodeIds(int supportId, int maximumResults = 100000);
~~~
Native: `GetElasticFootingAssignmentList`.

When to use: Uses qualified footing detail/list/detail, retaining node identity and every observed length/width/direction/modulus/count in its state check. Native 1/true is success; 0/false is failure and numeric -1 is rejected rather than treated as true. Empty assignment is a rechecked owned empty list. LimitExceeded occurs before list allocation. StateChanged has no payload; same-count edits can remain undetected, so coordinate session access. No node geometry is hydrated or reordered.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |
| `maximumResults` | Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation. |

~~~csharp
var result = support.GetElasticFootingAssignedNodeIds(4, 1000);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);
~~~
### CreateFixedSupport

~~~csharp
SupportMutationResult CreateFixedSupport();
~~~
Native: `CreateSupportFixed`.

When to use: This creates a support definition and returns its qualified positive reference; it does not attach it to nodes. AssignSupportToNodes is a separate mutation. Native -1 is failure; Boolean success or native zero is not accepted as a created reference. No mutable managed support ID is overwritten. Read back assignments separately before drawing restraint/engineering conclusions.

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var result = support.CreateFixedSupport();
    System.Console.WriteLine(result.Status);
}
~~~
### CreatePinnedSupport

~~~csharp
SupportMutationResult CreatePinnedSupport();
~~~
Native: `CreateSupportPinned`.

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var result = support.CreatePinnedSupport();
    System.Console.WriteLine(result.Status);
}
~~~
### CreateFixedButSupport

~~~csharp
SupportMutationResult CreateFixedButSupport(FixedButSupportDefinition definition);
~~~
Native: `CreateSupportFixedBut`.

When to use: Use when creation flags and springs must be specified explicitly rather than using the dedicated fixed/pinned calls. FixedButSupportDefinition snapshots the existing Releases/Springs packets. Native input flags are six Double 0/1 values, not the read-back Spring=-1 state or member partial-release modes. Native arrays are fresh copies; the caller’s packets are not changed. Stiffness units and release/spring interaction remain native semantics without scaling or inferred modes. Native -1 fails; a positive integral support ID is required.

| Parameter | Meaning |
| --- | --- |
| `definition` | Non-null immutable snapshot of the existing managed Releases and Springs packets, with explicit finite nonnegative stiffnesses. |

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var definition = new FixedButSupportDefinition(new StaadPro.Interop.Entities.Releases { My = true, Mz = true }, new StaadPro.Interop.Entities.Springs());
    var result = support.CreateFixedButSupport(definition);
    System.Console.WriteLine(result.Status);
}
~~~
### AssignSupportToNodes

~~~csharp
SupportMutationResult AssignSupportToNodes(int supportId, IEnumerable<int> nodeIds, int maximumResults = 100000);
~~~
Native: `AssignSupportToNode`.

When to use: Creation and assignment are separate; this function sends one Int32 node-ID array to native AssignSupportToNode in node-array-first/support-ID-second order. The support ID must be appropriate for node assignment; this is not the plate-mat entity-list route. Input is enumerated once and bounded; order and duplicates remain unchanged. Integral 0 is success and -1 is failure; actual Boolean false is not numeric zero-success. Empty input produces NoOperation after binding checks and no native invocation. No per-node acknowledgement is invented; partial native effects on failure are possible.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |
| `nodeIds` | Non-null one-pass selection of positive analytical node IDs. Order and duplicates are preserved; empty input causes no mutation. |
| `maximumResults` | Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation. |

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var result = support.AssignSupportToNodes(4, new[] { 11, 12 }, 1000);
    System.Console.WriteLine(result.Status);
}
~~~
### RemoveSupportFromNode

~~~csharp
SupportMutationResult RemoveSupportFromNode(int nodeId);
~~~
Native: `RemoveSupportFromNode`.

When to use: This unassigns one node; DeleteSupport removes a shared definition and its assignments. Native 1/true is success, 0/false is failure. Failure does not prove that no support existed. No shared definition deletion, family-specific fallback, retry, save or managed node update is performed.

| Parameter | Meaning |
| --- | --- |
| `nodeId` | Positive native analytical node ID. It is not a support-definition ID or list index. |

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var result = support.RemoveSupportFromNode(11);
    System.Console.WriteLine(result.Status);
}
~~~
### DeleteSupport

~~~csharp
SupportMutationResult DeleteSupport(int supportId);
~~~
Native: `DeleteSupport`.

When to use: This is broader than RemoveSupportFromNode, which targets only one assignment. The documented operation removes the support item and its assignments; the request retains the support ID without pretending to know every affected node. Integral 0 is success and -1 is failure; Boolean false is not decoded as numeric zero. Native partial changes may remain on failure and cannot be rolled back by this result.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var result = support.DeleteSupport(4);
    System.Console.WriteLine(result.Status);
}
~~~
### SetSupportUniqueId

~~~csharp
SupportMutationResult SetSupportUniqueId(int supportId, Guid uniqueId);
~~~
Native: `SetSupportUniqueID`.

When to use: This writes a nonempty explicitly supplied Guid to a support definition/item, not a node. GetSupportUniqueId reads its actual current value. The native setter returns void, so completed dispatch produces InvokedWithoutAcknowledgement and IsSuccessful=false, with the requested ID/GUID retained and no fabricated native flag. No automatic read-back or persistence claim occurs; callers may request a separate read-back if needed. The Guid is marshaled as canonical D-format text.

| Parameter | Meaning |
| --- | --- |
| `supportId` | Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it. |
| `uniqueId` | Explicit nonempty GUID to send as canonical D-format text. No GUID is generated implicitly. |

~~~csharp
bool allowNativeMutation = false;
if (allowNativeMutation)
{
    var result = support.SetSupportUniqueId(4, System.Guid.Parse("dfe2cb8e-1b42-487f-a02c-953ac006d64a"));
    System.Console.WriteLine(result.Status);
}
~~~
## Native conventions and ownership

| Operation | Qualified interpretation |
| --- | --- |
| Four count queries | Exact nonnegative integral data; zero is a valid empty count. |
| GetSupportNodes | Returned integral count, -1 failure; count/list/count must agree. |
| GetSupportType | -1 failure; 0 successful NoSupport type observation; unknown positive codes remain raw data. |
| GetSupportInformation | -1 failure; 0 NoSupport without data; unknown positive code UnsupportedNativeType; reviewed positive types require written DOF/stiffness arrays. |
| Elastic mat detail/list | Boolean true/false and integral 0/1/-1 VARIANT_BOOL representations, with strict written outputs. |
| Elastic footing detail/list | Narrow 1/0 success/failure, also actual Boolean; numeric -1 is not true. |
| Create fixed/pinned/fixed-but | Positive integral created support ID; -1 failure. Zero/Boolean is not treated as a reference. |
| AssignSupportToNodes / DeleteSupport | Integral 0 success, -1 failure; Boolean false is not zero-success. |
| RemoveSupportFromNode | 1/true success; 0/false failure without an absence inference. |
| SetSupportUniqueId | Void completion only; no acknowledgement or automatic read-back. |

List allocations are bounded by maximumResults (1..100000). Input IDs are enumerated once and owned; order and duplicates are preserved. Empty assignment is NoOperation with no native invocation. Empty readback is rechecked before returning an owned empty list. Arrays must have exact rank/type/length and written valid identifiers or finite values; nonzero native lower bounds are supported.

Foundation assignment lists use qualified detail/list/detail and compare the full known detail packet. Changed count, direction, subgrade, print/spring flags or footing dimensions returns StateChanged without data. This is not an atomic model transaction: equal metadata cannot detect all same-count edits. No retry, geometry hydration or automatic family fallback occurs.

DOF stiffnesses preserve native support-local axes; translational units are force/length and rotational units are moment/angle. Foundation subgrade modulus is force/length cubed, distinct from nodal spring stiffness. No conversion, positivity-based restraint synthesis, foundation area calculation or reaction derivation occurs.

## Binding and mutation boundary

Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.

Creating a definition does not assign it. Deleting a definition can remove shared assignments; removing a node assignment does not delete the definition. The void GUID setter returns the exact requested support/GUID as request evidence only. A post-call lifetime exception can occur after a mutation has taken effect. No rollback, persistence check or implicit save is promised.

## Sliding support definitions

Use `FixedButSupportDefinition.WithReleasedTranslation(GlobalAxis.X)` to prepare a definition that slides along global X in a plain, non-inclined support. It sets the X release flag, clears KFX and preserves transverse restraints and all rotational flags and springs. The original definition can be reused. Pass the new definition to `CreateFixedButSupport` and assign its returned ID to the intended nodes when ready. This models unrestricted translation along the selected axis. Verify model stability before analysis.

~~~csharp
var fixedBut = new FixedButSupportDefinition(
    new StaadPro.Interop.Entities.Releases { Mx = true, My = true, Mz = true },
    new StaadPro.Interop.Entities.Springs());
var slider = fixedBut.WithReleasedTranslation(StaadPro.Interop.Enums.GlobalAxis.X);
~~~

## Format an open sliding support from base restraints

Pass ordinary global restraints and the intended release direction to `StaadInput.BuildOpen(support, slidingAxis)`. It releases the chosen translation and removes any spring along that axis. It preserves the other five restraints and produces a `SUPPORTS` command fragment for the original node.

~~~csharp
var baseRestraints = new SlotBaseRestraints(17, default, SlotDofRestraint.Spring(2500), default, default, default, default);
var openCommands = StaadInput.BuildOpen(baseRestraints, slidingAxis: GlobalAxis.Y);
System.Console.WriteLine(openCommands.Sections[StaadInput.SupportLines]);
~~~

Use `BuildOpen(slot)` for the open state of a configured slot. Use `AssignOpenSlidingSupport(slot)` to create and assign that open state in the active model.

## Format a multilinear spring breakpoint

Call `StaadInput.FormatMultilinearSpringPoint(slot, state)` for the displacement and stiffness at an elastic sliding stop. It writes zero stiffness at the negative clearance to start the open travel interval, and the positive stop stiffness at the positive clearance. Two zero-clearance stops share one breakpoint with the positive stop stiffness. Use the scalar overload for arbitrary pairs and `BuildMultilinear(slot, initialStiffness)` for the complete curve and initial support.

~~~csharp
var springAxis = GlobalAxis.X;
var springOpen = SlotBaseRestraints.GuidedPin(17, springAxis);
var springSlot = new SlotSupport(springOpen, springAxis, null, new SlotEnd(0.125, 2500));
string springPoint = StaadInput.FormatMultilinearSpringPoint(springSlot, SlotContactState.Positive);
~~~

## Calculate an elastic stop's auxiliary member area

Use `StaadInput.CalculateAxialStopArea(stopStiffness: 2000, memberLength: 4, elasticModulus: 80000)` to inspect the required area before building the contact commands. The example yields `0.1` in squared length units. Use consistent force and length units and the length represented by the auxiliary member's coordinates. `BuildContact` calculates the same area from its placed member and prepares the whole contact branch.

## Format a rigid stop displacement

Call `StaadInput.FormatSupportDisplacement(slot, state)` when a rigid stop already defines the displacement. It uses the support node and sliding axis and takes the sign from the requested contact direction. Use `BuildContact` for the matching enforced restraint or to model an elastic stop with an auxiliary node.

~~~csharp
var axis = GlobalAxis.X;
var open = SlotBaseRestraints.GuidedPin(17, axis);
var slot = new SlotSupport(open, axis, new SlotEnd(0.125), null);
string entry = StaadInput.FormatSupportDisplacement(slot, SlotContactState.Negative);
~~~

## Format a typed fixed-but definition

Use `StaadInput.FormatLinearSupport(nodeId, definition)` to generate a `SUPPORTS` declaration from a `FixedButSupportDefinition`. The method preserves the definition’s release flags and stiffnesses at the requested node. Use `BuildOpen` when the sliding translation still needs to be released.

~~~csharp
var restraint = SlotBaseRestraints.GuidedPin(17, GlobalAxis.X);
var definition = SlotBaseRestraints.ToFixedBut(restraint);
System.Console.WriteLine(StaadInput.FormatLinearSupport(nodeId: 29, definition: definition));
~~~

## Read supported nodes and prepare a sliding definition

Call `GetAllSupportNodes(wrapper.Geometry, nThreads: 1)` to read and hydrate the unique node IDs reported by the native Support inventory. Use `GetSupportedNodeIds` when coordinates are unnecessary. The reader uses the current Geometry binding, reads only supported nodes, and returns no result if the inventory or coordinates cannot be verified.

Use `FixedButSupportDefinition.FromSlotRestraints` to translate ordinary global restraints into a creation definition. To create an open slider, first use `SlotBaseRestraints.GuidedPin` or release the desired translation with `WithReleasedAxis`. The conversion preserves all six positions and their input stiffness units. Create the definition and assign it explicitly through the Support adapter. Check model stability before analysis.

## Filter a supplied node set

Call `GetSupportedNodes(fromNodes, nThreads: 1)` when you already have the model's nodes. The method checks the support inventory before matching by positive IDs. It returns a new set with the supplied comparer and node references, preserving their coordinates. An empty input set requires no native reads. A changed or unreadable support inventory raises an exception.

## Read supports for node and plate selections

`GetAllSupports(forNodes, forPlates, allPlates)` returns ordinary nodal snapshots for the selected nodes followed by plate mat snapshots for definitions assigned to any selected plate ID. Supply all model plates in `allPlates` to resolve the assignments for each matching definition. An ID absent from the plate catalog remains available in the native assignment list.

The method completes both reads before returning an owned snapshot. The returned groups retain the caller's node and plate references. An empty selection skips the corresponding native inventory. Use `GetAllNodalSupports` and `GetAllPlateMatSupports` for the individual inventories.

## Read distinct support definitions

`GetDistinctSupports()` returns a dictionary from native support reference to `SupportType`. It checks the supported-node inventory, reads each distinct node's support type, and verifies the definition reference and type returned by `GetSupportInformationEx`. Multiple nodes assigned to the same definition contribute one entry. A reference with conflicting types raises an exception.

This dictionary covers definitions observed on supported nodes. Use `GetAllPlateMatSupports` to read plate mat definitions through the plate-mat inventory.

## Read an ordinary support at one node

Call `wrapper.Support.GetSupport(nodeId)` to read an ordinary nodal support's native definition ID and its six restraint observations. This is a direct by-node read. It returns null for a node with no support or a known non-ordinary support. Unknown types, invalid references and incomplete native data raise an exception. Use `GetSupportInformation` to inspect query status and restraint data when the definition ID is unnecessary, or `GetNodalSupports` to group assignments by definition ID.

Use `slot.GetContactStop(state)` to retrieve the configured negative or positive stop. An open state or a missing stop raises an exception. Read `slot.Negative` and `slot.Positive` directly when checking whether optional stops exist.


## Assign an open sliding support

Use `AssignOpenSlidingSupport(slot)` when assigning the open state of a configured `SlotSupport`. The analytical node must exist and be unsupported. The sliding translation remains free and the other five degrees keep the supplied restraints and stiffnesses. The returned positive support reference was verified on the node. Use `AssignNewLinearSupport` for an ordinary restraint value and prepare engaged stops separately.

```csharp
var axis = StaadPro.Interop.Enums.GlobalAxis.X;
var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(11, axis);
var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.1));
int reference = wrapper.Support.AssignOpenSlidingSupport(slot);
```

A failed assignment or verification can leave a support definition or assignment in the model. Inspect the node and support inventory before retrying.

## Match a support catalog and assign a new support

Call `GetSupport(nId, allSupports)` with a node ID and support objects whose definition IDs come from the active model. The lookup returns the same catalog object, so any attached metadata is preserved. If several objects have the reported reference, the first one wins. No ordinary support or no matching catalog object yields null.

```csharp
var found = wrapper.Support.GetSupport(nodeId, supportCatalog);
if (found != null)
    Console.WriteLine($"Support definition {found.Id}");
```

To create and attach a new definition, pass the target node and six global restraints to `AssignNewLinearSupport`. This example releases global X translation and all rotations at node 11. Use an existing node that has no assigned support.

```csharp
var definition = SlotBaseRestraints.GuidedPin(11, GlobalAxis.X);
int supportReference = wrapper.Support.AssignNewLinearSupport(definition);
Console.WriteLine(supportReference);
```

The method creates the definition, assigns it to the node and reads back the reference. If assignment or verification fails, check the model for a newly created definition before retrying. Save changes explicitly. Use `StaadPro.Interop.Enums` and `StaadPro.Interop.Models.Support` for the guided pin example.

## Match supplied nodes to support assignments

Call `wrapper.Support.GetSupportNodes(allNodes)` with a `HashSet<Node>` from the current model. It intersects the supplied objects with the native supported-node IDs and keeps the original objects and the set's comparer. Empty sets complete without a native inventory query. Supply the nodes you want to inspect to restrict the result.

## Read supported nodes through Geometry

Use `wrapper.Support.GetSupportNodes(wrapper.Geometry)` when you need node objects with current coordinates. The adapter reads the supported-node inventory and queries coordinates only for its distinct IDs. The supplied Geometry adapter must belong to the same wrapper and refer to its current binding. A verified empty inventory returns an empty set.

## Read support types for several nodes

Call `GetSupportTypesOfNodes` with positive analytical node IDs from the active model. It reads each distinct ID once in ascending order and returns a dictionary keyed by node ID. Native type code zero maps to `SupportType.NoSupport`.

```csharp
var supportTypes = wrapper.Support.GetSupportTypesOfNodes(new[] { 11, 12, 11 });
foreach (var pair in supportTypes)
    Console.WriteLine($"{pair.Key}: {pair.Value}");
```

The adapter validates up to 100,000 supplied IDs before making native calls. An empty sequence returns an empty dictionary. A failed or unrecognized type ends the query. Use `GetSupportType(nodeId)` to inspect the raw type code for one node.

## Read a sliding support reaction

Call `wrapper.Output.ReadSlidingReaction(slot, loadCaseId)` for the signed reaction in the global sliding direction. When an auxiliary anchor should report the reaction, pass the command set's `ReactionNode` as the third argument. Use consistent force units when checking the assumed state.

## Read the sliding-axis displacement

Use `wrapper.Output.ReadSlidingDisplacement(slot, loadCaseId)` to read the signed global translation at the slot's main node. The result keeps OpenSTAAD's reported units and sign. Use `ReadDisplacements` for all six components. The query requires existing results and performs one native read.

## Format a multilinear spring point

`StaadInput.FormatMultilinearSpringPoint(-0.125, 2500)` returns `-0.125 2500`. Include the pair in the `SPRINGS` entry of a `MULTILINEAR SPRINGS` block. Use the active model units and supply at least two pairs ordered from smallest to largest displacement. Import `StaadPro.Interop.Models.Support`. [Bentley multilinear spring syntax](https://docs.bentley.com/LiveContent/web/STAAD.Pro%20Help-v20/en/STD_MULTILINEAR_SPRINGS.html).

## Format a support displacement entry

`StaadInput.FormatSupportDisplacement(17, GlobalAxis.Y, -0.125)` returns `17 FY -0.125`. Place the fragment under the `SUPPORT DISPL` header in the intended primary load case. Use the active input length unit and a supported direction. Import `StaadPro.Interop.Enums` and `StaadPro.Interop.Models.Support`. [STAAD support joint displacement syntax](https://docs.bentley.com/LiveContent/web/STAAD.Pro-v2025.0.0/Help/en/topics/Commands_TechRef/r-stpst_Support_Joint_Displacement_Specification.html).

## Assign one-way spring behavior

Call `wrapper.Support.SetOneWaySpring2026(11, GlobalAxis.X, compressionOnly: true)` for compression-only behavior of the existing global X spring on node 11. Pass `false` for tension-only behavior. The API checks for a positive spring stiffness on an ordinary FIXED BUT support and sends one axis flag to a compatible OpenSTAAD binding. It uses the current stiffness at zero clearance.

When the behavior is already known as an enum value, use the typed overload. Import `StaadPro.Interop.Models.Support` for `OneWaySpringBehavior`.

```csharp
wrapper.Support.SetOneWaySpring2026(11, GlobalAxis.X, OneWaySpringBehavior.CompressionOnly);
```

This call requires STAAD.Pro 2026.0.1 or later with the native setter available. Save and analyze separately. Check that the active model is suitable for one-way springs, including its interaction with multilinear springs. [Bentley one-way spring guidance](https://docs.bentley.com/LiveContent/web/STAAD.Pro-v2026.0.0/Help/en/topics/Modeling_Mode/t-stpst_Assign_Tension-Only_Compression-Only_Spring_Supports.html).

## Read a single elastic mat and import fixed-but restraints

Use `GetElasticMatSupport(4, getNodeById)` when you have an elastic mat definition ID and a lookup for nodes from the same model. The method qualifies the definition and assignments before invoking the lookup. A lookup may return null to leave an assignment unresolved. The snapshot keeps the native assignment IDs and all matching objects in their reported order. Use [the shared-resolver overload](#read-elastic-mats-with-a-shared-node-resolver) for several definitions.

`SlotBaseRestraints.FromFixedBut(nodeId, definition)` imports all six ordinary global degrees, including their input spring stiffnesses. A release flag with a positive spring on the same degree is ambiguous and the converter rejects it. Use `WithReleasedAxis` on the result to prepare an open sliding axis.

## Refresh an existing elastic mat

Create an `ElasticMatSupport` from a native definition ID and call `PopulateElasticMatSupport` each time you need a fresh observation. Use the same instance with the same model. OpenSTAAD reads and verifies the definition and assignment list before the resolver runs. The refresh replaces the stored snapshot only after every requested lookup succeeds.

```csharp
var support = new ElasticMatSupport(4);
wrapper.Support.PopulateElasticMatSupport(support, getNodeById);
var snapshot = support.Snapshot;
Console.WriteLine(snapshot.Definition.SubgradeModulus);
foreach (int id in snapshot.AssignedNodeIds)
    Console.WriteLine(id);
```

Import `StaadPro.Interop.Entities` for the refresh target. The resolver can return null for an unavailable node. The snapshot keeps its ID and omits the unresolved object from `AssignedNodes`. Capture `Snapshot` once to read several values from the same refresh.

## Read elastic mats with a shared node resolver

Use `GetElasticMatSupports(emSupportIds, getNodeById)` when you already have definition IDs and a lookup for nodes from the same STAAD model.

```csharp
var snapshots = wrapper.Support.GetElasticMatSupports(
    new[] { 4, 7 },
    id => nodesById.TryGetValue(id, out var node) ? node : null);
foreach (var mat in snapshots.OfType<ElasticMatSupportSnapshot>())
{
    Console.WriteLine($"Definition {mat.Id}, {mat.AssignedNodeIds.Count} assignments");
}
```

The adapter qualifies the definitions and assignment lists before invoking the resolver and calls it once per distinct assigned ID. A missing node leaves its ID in the snapshot and omits the object from `AssignedNodes`. Duplicate definition IDs are read once. Use the calling model's established COM apartment. Keep resolved node IDs stable and use `System.Linq` and `StaadPro.Interop.Models.Support` for the example.

## Read nodal supports for a selection

Use `wrapper.Support.GetNodalSupports(forNodes)` to match supplied node objects to the active model's ordinary nodal support definitions. Each returned `NodalSupportSnapshot` retains the supplied objects and the observed degrees and stiffnesses. Repeated positive IDs use the first supplied node. Null and unnumbered entries are skipped. Use `GetAllNodalSupports(IOSGeometry)` to query the full model.

## Refresh an existing plate mat

Create a `PlateMatSupport` from the native definition ID. Then call `PopulatePlateMatSupport` with a plate lookup from the same model. The call verifies the native definition and assignment IDs before invoking the lookup. A successful refresh updates the stored snapshot while preserving the object you passed in.

```csharp
var plateMat = new PlateMatSupport(17);
wrapper.Support.PopulatePlateMatSupport(plateMat, getPlateById);
var snapshot = plateMat.Snapshot;
Console.WriteLine(snapshot.SubgradeModulus2);
```

Import `StaadPro.Interop.Entities` for the target class. Capture `Snapshot` to read the three moduli and their assignments from one observation. If the lookup returns null, the snapshot keeps the assigned ID. A native or resolver failure preserves the previous snapshot.

## Read a single plate mat and convert an observed support

Call `GetPlateMatSupport(supportId, getPlateById)` for one plate mat definition. It verifies the native assignment list before calling the lookup. The lookup can return null for an unavailable plate. The snapshot keeps all native assignment IDs and the matched caller-owned objects. Use `GetAllPlateMatSupports` for the definition inventory.

`SlotBaseRestraints.FromVerifiedPlainGlobalObservation` imports a fixed, pinned or fixed-but support after you verify that its axes are global, its units are consistent and no directional spring overlays apply. The conversion checks the observed state and stiffness of each degree. Release the desired translation with `WithReleasedAxis` when preparing an open sliding state.

## Read plate mat definitions with a resolver

`GetPlateMatSupports(getPlateById)` reads all plate mat definitions and assignment IDs before calling your lookup. The lookup runs once for each distinct assigned plate ID across the inventory. Return a plate from the same model with that ID, or null if you cannot supply its object. Unresolved IDs remain in `AssignedPlateIds`. These snapshots retain the native units and the supplied plate references.

## Read plate mats for a selection

`GetPlateMatSupports(forPlates, allPlates)` returns the plate mat definitions assigned to at least one selected ID from the plate catalog. Once a definition matches, its complete native assignment IDs remain available. Its resolved objects come from the catalog in assignment order. The selection can use different objects carrying the same IDs.

## Format a sliding contact state

`StaadInput.BuildContact(slot, state, anchor)` formats one assumed state. Open travel uses the released support. A rigid stop enforces the signed gap. An elastic stop uses an `AxialStopAnchor` to place an auxiliary truss member and returns its node as the reaction location. Supply consistent units and unused auxiliary IDs. Use `ApplyToTemplate` to place the fragments and check the solved contact state separately.

## Check a solved sliding support state

Call `wrapper.Output.CheckSlidingState(slot, state, loadCaseId, displacementTolerance, forceTolerance)` to obtain both signed components from existing results and evaluate the assumed contact state. If the stop model uses an auxiliary anchor, provide its reaction node as `reactionNodeId`. Supply tolerances in the reported length and force units. The result contains admissibility and a suggested state.

Call `SlotAnalysis.CheckState(slot, state, displacement, reaction, displacementTolerance, forceTolerance)` with results for the assumed state. Supply signed translation and reaction on the structure along the slot's global sliding axis. Use consistent units for the clearances, stiffnesses and tolerances.

For an open state, the check evaluates travel clearance and near-zero reaction. For an engaged state, it checks travel at a rigid stop or the force-displacement relationship at an elastic stop. Use the returned admissibility, suggested state and message to inspect the supplied solution.

## Export fixed-but restraints

Use `SlotBaseRestraints.ToFixedBut(restraints)` to prepare a `FixedButSupportDefinition` from a detached open-state restraint. The conversion preserves all six degrees in FX, FY, FZ, MX, MY and MZ order, including stiffnesses in the supplied model units. Read the values through `ToReleaseFlags()` and `ToSpringConstants()`. To reconstruct the restraint value, pass a node number and the definition to `SlotBaseRestraints.FromFixedBut`.
