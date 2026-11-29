# Output plate-corner extraction and transformations

**Updated:** 29 November 2026

## Contract evidence and coordinate decision

The installed 2024/2025/2026 VBA examples allocate **six Double values** for GetPlateCornerForces. The parameter table leaves the output description blank. The main adapter explicitly treats the packet as global Fx/Fy/Fz/Mx/My/Mz, while an older main-model comment calls it plate-local. The port follows the adapter and independently checked the interpretation against a running **STAAD.Pro 2026.0.0.340** model.

## Selecting the right API

| Need | API | Behavior |
| --- | --- | --- |
| One known case/plate/corner | GetPlateCornerForces(ILoadCase, Plate, Node) | Captures supplied case metadata and canonical incidence coordinates. |
| Numeric identifiers | Numeric GetPlateCornerForces overloads | Hydrates checked geometry and resolves metadata without activating a case. |
| One sparse request | GetPlateCornerForces(PlateCornerForcesRequest) | Returns one named status/data observation. |
| Many sparse requests | Enumerable request overload | Coalesces exact duplicates, preserves first-seen order and indexes failures too. |
| Every corner | Case/plate selection overloads | Requires supplied A/B/C incidence; deduplicates triangular/repeated closing corners. |
| Exact identity keys | Enumerable key overloads | Resolves keys; explicit families avoid ambiguous numeric metadata. |
| Explicit global wording | GetPlateCornerForcesInGlobalCoordinates / Global | Returns the original global packet; no extra plate rotation. |
| Real member-local components | Beam-based overloads | Uses supplied member incidence/beta and retains the matched real end. |
| Conceptual local direction | Other-node overloads | Uses corner-to-node X and zero beta, with no fabricated member ID. |
| Transform existing observations | TransformPlateCornerForcesToMemberLocal | Pure managed math; no result re-read or implicit moment transfer. |

These APIs return **nodal forces and moments**. Use the plate-center APIs for stresses and moments per unit width.

## Task-shaped corner observations

Use `GetPlateCornerForcesAsync` to read one corner from supplied entities or numeric IDs. These four global query overloads return `Task<OutputQueryResult<PlateCornerForces>>` and complete the synchronous query on the calling COM apartment before returning. Invoke on the STAAD automation thread.

| Input | Query behavior |
| --- | --- |
| `ILoadCase loadCase, Plate plate, Node cornerNode` | Captures the supplied case metadata and selects the canonical corner by ID. Hydrates incidence and coordinates through Geometry when the plate is only partially supplied. |
| `int loadCaseId, int plateId, int cornerNodeId` | Resolves primary, combination or reference metadata. Missing or ambiguous case IDs return `MetadataUnavailable` without reading forces. Invalid resolved incidence can return `NotFound`. |
| `loadCaseId, plateId, cornerNodeId, geometry, load` | Uses the supplied current adapters and searches all three supported case families. Missing or ambiguous metadata returns `MetadataUnavailable`. |
| `loadCaseId, plateId, cornerNodeId, loadCaseType, geometry, load` | Searches just the requested primary, combination or reference family. A missing case returns `MetadataUnavailable` and retains the requested family. |

Pass Geometry and Load from the same acquired wrapper. Reacquire the adapters after a binding refresh. Selecting a family constrains the metadata lookup. OpenSTAAD still uses only the numeric case ID for the force query.

All four overloads preserve the six qualified components and the reported units and signs. Native false or zero returns `NativeFailure` without exposing the buffer. Validation, stale/replaced bindings, malformed reported success and transport failures fault the returned task. The task variants read the existing model results.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var result = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate, cornerNode).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

~~~csharp
var result = wrapper.Output.GetPlateCornerForcesAsync(1, 17, 1).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

~~~csharp
var result = wrapper.Output.GetPlateCornerForcesAsync(1, 17, 1, wrapper.Geometry, wrapper.Load).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

~~~csharp
var result = wrapper.Output.GetPlateCornerForcesAsync(1, 17, 1, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

## Task-shaped corner selections

Both selection overloads return `Task<PlateCornerForcesResultSet>`. They capture and validate the selection before a force read and complete the native calls on the calling COM apartment. Use the STAAD automation thread.

- `GetPlateCornerForcesAsync(loadCases, plate, cornerNode)` enumerates up to 100,000 load cases once. It coalesces duplicate case, family, plate and corner keys in first-seen order and rejects conflicting metadata. It can hydrate incomplete plate incidence through the current Geometry adapter.
- `GetPlateCornerForcesAsync(loadCase, plate)` reads A, B, C and an optional D in incidence order. Supply the plate incidence and finite coordinates. A repeated D with matching coordinates is coalesced.

Successful observations own their force components and corner coordinates. Ordinary native failures stay indexed with their case family, plate and corner identity. Invalid selections, malformed native data and transport errors fault the task without yielding a partial result set. If a caller supplies a null literal as the first argument to the three-argument overload, use the named argument `loadCase:` or `loadCases:` to select the intended overload.

~~~csharp
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead"), new LoadCase(2, "Live") };
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var results = wrapper.Output.GetPlateCornerForcesAsync(loadCases, plate, cornerNode).GetAwaiter().GetResult();
foreach (var item in results.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var results = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate).GetAwaiter().GetResult();
foreach (var item in results.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

## Task-shaped all-corner batches

Use `GetPlateCornerForcesAsync(loadCases, plate)` to read every corner of one plate across a case selection. Results follow case order and then corner incidence order. Use `GetPlateCornerForcesAsync(loadCase, plates)` to read one case for several plates. Results follow plate order and then corner incidence order.

Supply distinct A/B/C incidence and finite coordinates for every plate. D is optional. A repeated fourth node is coalesced when its coordinates agree. The reader captures the selected sequence once and limits input and the expanded corner selection to 100,000 entries before deduplication. Duplicate keys retain first-seen order, and conflicting case or plate metadata faults the task before force reads.

Both overloads run on the calling COM apartment and return a completed or faulted `Task<PlateCornerForcesResultSet>`. Ordinary native failures remain indexed alongside successes. Transport failures and malformed output fault the task without returning a partial result set.

~~~csharp
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead"), new LoadCase(2, "Live") };
var plate = new Plate(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var results = wrapper.Output.GetPlateCornerForcesAsync(loadCases, plate).GetAwaiter().GetResult();
foreach (var item in results.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var a = new Node(1, 0, 0, 0);
var b = new Node(2, 2, 0, 0);
var c = new Node(3, 2, 2, 0);
var d = new Node(4, 0, 2, 0);
var plates = new[] { new Plate(17, a, b, c), new Plate(18, a, c, d) };
var results = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plates).GetAwaiter().GetResult();
foreach (var item in results.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

For a two-argument call with a bare `null`, use the named arguments `loadCase:` or `loadCases:` and `plate:` or `plates:` to select the intended overload. A cast to the expected type also resolves the call.

## Task-shaped Cartesian and sparse batches

Use `GetPlateCornerForcesAsync(loadCases, plates)` to read all unique corners for every case and plate. The index follows case order, then plate order, then A/B/C/D. Supply complete A/B/C incidence and finite coordinates. The reader validates both inputs and limits the expanded selection to 100,000 observations before coalescing duplicate keys.

Use `GetPlateCornerForcesAsync(requests)` for a sparse sequence of up to 100,000 explicit case, plate and corner combinations. It captures the selection before reading forces, keeps first-seen order and can resolve incomplete incidence. Successful incidence resolutions are reused within the batch. A plate or corner missing after native resolution retains `NotFound` with its original key. Repeating a key coalesces it. Conflicting case metadata or geometry for the same plate ID faults the task.

Both overloads complete the existing native reads on the calling COM apartment before returning. Ordinary failures stay in the indexed set. Invalid selections, malformed native output and transport failures fault the task without returning a partial set.

~~~csharp
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead"), new LoadCase(2, "Live") };
var a = new Node(1, 0, 0, 0);
var b = new Node(2, 2, 0, 0);
var c = new Node(3, 2, 2, 0);
var d = new Node(4, 0, 2, 0);
var plates = new[] { new Plate(17, a, b, c), new Plate(18, a, c, d) };
var results = wrapper.Output.GetPlateCornerForcesAsync(loadCases, plates).GetAwaiter().GetResult();
foreach (var item in results.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var a = new Node(1, 0, 0, 0);
var b = new Node(2, 2, 0, 0);
var plate = new Plate(17, a, b, new Node(3, 2, 2, 0));
var requests = new[] { new PlateCornerForcesRequest(loadCase, plate, b), new PlateCornerForcesRequest(loadCase, plate, a) };
var results = wrapper.Output.GetPlateCornerForcesAsync(requests).GetAwaiter().GetResult();
foreach (var item in results.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

## Task-shaped numeric and global queries

`GetPlateCornerForcesAsync(loadCaseIds, plateId, cornerNodeId, geometry, load)` reads one corner for up to 100,000 case IDs. Pass the current Geometry and Load adapters from the same wrapper. The task reader keeps first-seen ID order, resolves case families, and reuses successful incidence and coordinates for that plate. Missing or ambiguous case metadata produces `MetadataUnavailable`. If no case resolves, the task makes no Geometry or Output reads.

`GetPlateCornerForcesInGlobalCoordinatesAsync(loadCase, plate, cornerNode)` reads a single identified force observation. It preserves the original global components and uses the plate's captured or hydrated corner coordinates. The returned task contains `OutputQueryResult<PlateCornerForces>`. Check `IsSuccessful` before reading `Data`.

Both finish the native work on the calling COM apartment and retain ordinary failures as statuses. Invalid inputs, stale bindings, malformed output and transport failures fault the task.

~~~csharp
var result = wrapper.Output.GetPlateCornerForcesAsync(new[] { 1, 2 }, 17, 1, wrapper.Geometry, wrapper.Load).GetAwaiter().GetResult();
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var result = wrapper.Output.GetPlateCornerForcesInGlobalCoordinatesAsync(loadCase, plate, cornerNode).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

## Task-shaped member-local corner queries

Use `GetPlateCornerForcesAsync(loadCase, plate, cornerNode, otherMemberNode)` to define a conceptual local X axis from the canonical corner to a distinct node more than 1e-9 native length units away. Beta is zero. `MemberId` and `MemberEnd` are null.

Use `GetPlateCornerForcesAsync(loadCase, plate, cornerNode, member)` to project into a supplied beam's start-to-end basis. Supply distinct endpoints, a positive member ID and a finite beta angle in degrees. The canonical corner must match an end by ID and coordinates within 1e-9 native length units. X keeps its start-to-end direction at either end. The result records the supplied member ID and the matched end.

Both methods return `Task<OutputQueryResult<PlateCornerMemberForces>>`. They read the global plate-corner packet and project its force and moment vectors at the same point. The result retains the original global packet, the local components and the basis axes. The projection preserves the reported units and action signs. It performs no moment transfer or native member-force extraction. See [Transformations and signs](#transformations-and-signs) for the basis convention.

Call on the STAAD automation apartment. Each method completes its read and projection on that apartment before returning a completed or faulted task. Check `IsSuccessful` before reading `Data`. Ordinary native failure is represented in `Status`. Invalid inputs, malformed outputs, binding errors and transport exceptions fault the task.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var otherMemberNode = plate.B;
var result = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate, cornerNode, otherMemberNode).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var result = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate, cornerNode, member).GetAwaiter().GetResult();
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~

## Task-shaped member-local transformations

Use `TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces, otherMemberNode)` or `TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces, member)` when you already have a successful global plate-corner packet. Pass the original `PlateCornerForces` from a successful query. Both overloads perform a managed projection at the captured corner, preserving the original packet, its case/plate/corner key and reference point. Neither reads native results or transfers moments.

For the direction-node overload, supply a positive node ID distinct from the packet's corner ID and a finite position more than 1e-9 native length units from the corner. Local X points from the corner to that node. Beta is zero, and the returned `MemberId` and `MemberEnd` are null.

For the beam overload, supply a positive member ID, distinct endpoints with finite coordinates separated by more than 1e-9 native length units, and a finite beta angle in degrees. The packet's corner must match an endpoint by ID and position within 1e-9 native length units. Local X follows start-to-end at either end. The result records the matched end, supplied member ID and beta.

Both overloads honor the current Output binding and finish the projection before returning a completed or faulted `Task<OutputQueryResult<PlateCornerMemberForces>>`. Invalid inputs and binding errors fault the task. Check the source query's `IsSuccessful` before using `Data`. See [Transformations and signs](#transformations-and-signs) for the basis convention.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
if (source.IsSuccessful)
{
    var transformed = wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(source.Data, plate.B)
        .GetAwaiter().GetResult();
    System.Console.WriteLine(transformed.Data.Components.Fx);
}
~~~

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
if (source.IsSuccessful)
{
    var transformed = wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(source.Data, member)
        .GetAwaiter().GetResult();
    System.Console.WriteLine(transformed.Data.MemberEnd);
}
~~~

## Member-local coordinate queries and compatibility

Use `GetPlateCornerForcesInMemberLocalCoordinatesAsync(loadCase, plate, cornerNode, otherMemberNode)` for the explicitly named form of the member-local corner query. The selected node ID identifies the canonical plate corner. For an ID-only plate, the query qualifies incidence and coordinates through Geometry before reading one global force and moment packet. Local X points from the canonical corner to the supplied direction node with zero beta. Supply a distinct positive node ID and a finite point more than 1e-9 native length units from the corner.

Both the query and the transform below return `Task<OutputQueryResult<PlateCornerMemberForces>>`. They complete on the calling COM apartment before returning. Check `IsSuccessful` before using `Data`. The query preserves ordinary native failure in `Status`. Invalid inputs, malformed results, invalid bindings and native transport errors fault the task.

The compatibility name `TransformPlateCornerForcesToMemberLocalPlateResultAsync(plateCornerForces, otherMemberNode)` carries an obsolete warning. For new calls use `TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces, otherMemberNode)`. Both names use the same zero-beta projection on a previously captured global packet and perform no native result read.

A successful `PlateCornerMemberForces` holds local components and the original global packet in `Source`. When choosing another local direction, pass `Data.Source` to project the original global components once. Each projection preserves the reference point, units and action signs.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinatesAsync(
    loadCase, plate, cornerNode, plate.B).GetAwaiter().GetResult();
if (result.IsSuccessful)
{
    var newDirection = wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(
        result.Data.Source, plate.C).GetAwaiter().GetResult();
    System.Console.WriteLine(newDirection.Data.Components.Fx);
}
else System.Console.WriteLine(result.Status);
~~~

## Status and metadata identity

Inspect **IsSuccessful before Data**. Native false returns NativeFailure with no data, even if the server wrote buffer values. Success requires exactly one rank-one six-Double array with all values written and finite; nonzero SAFEARRAY lower bounds are supported. No initialized zeros escape as extracted forces. Original transport exceptions propagate without retries.

OutputQueryResult retains plate EntityId, CornerNodeId, LoadCaseId and nullable LoadCaseType, including failures. NativeFunction identifies the associated target, or the actual failed geometry query where applicable; native codes/Booleans are recorded only when observed. Pure transformations have ManagedOperation and source identity, with no fabricated native acknowledgement.

PlateCornerForcesKey is a small immutable value key with case/plate/corner IDs and nullable family. A three-ID key requests automatic family resolution; an explicit-family key avoids numeric collisions. Successful packets have resolved family metadata. Unresolved automatic observations keep a null family rather than silently becoming primary cases.

Automatic numeric discovery searches primary, combination and reference metadata. Missing or multiple family matches return MetadataUnavailable before native Output extraction. Explicit-family overloads restrict metadata discovery to that family. Repeat metadata is rejected. Crucially, **the native Output call takes only a numeric case number**: selecting a managed metadata family does not activate a case or create an additional native family selector. Consumers must select a valid analyzed result context.

The indexed set owns ordered outcomes, keys and ID lists. The key indexer and Find support exact-family lookup; a family-free lookup succeeds only when unambiguous. An explicitly requested unresolved observation can itself be found by its automatic key. Find returns null for a missing request; failed observations remain real indexed entries, not missing results. Family-free lookup across multiple matching families throws. Filters retain ordinary failure observations and source order.

## Geometry, ownership and bounds

Single/sparse queries can hydrate an ID-only plate. Incidence accepts documented integer 0 success, -1 general failure and -4001 not-found. Boolean or unknown status representations are rejected. A/B/C must be written positive distinct IDs; a zero or repeated fourth node represents a triangle/closing corner. Void node-coordinate calls must write finite outputs; no invented return flag is attached.

All-corner expansion requires caller-populated A/B/C coordinates. The supplied corner node's positive ID selects the canonical plate vertex; unrelated selector coordinates are not substituted. Snapshots own IDs, case metadata and points, so later caller edits cannot corrupt result indexes. Conflicting geometry for one plate ID, or conflicting metadata for one family/case ID, is rejected before extraction. Caller geometry can still be stale relative to the native model.

Selections are enumerated once and limited to **100000** entries and expanded requests. Native metadata discovery is bounded before the reused Load adapter materializes large case arrays. Exact duplicates are coalesced in first-seen order. Pure collection transforms preserve duplicate observations, because repeated measurements can be meaningful. Ordinary native failures do not stop later requests; transport, malformed successful data or binding exceptions abort the operation. Empty selections perform no native extraction/discovery while still checking adapter lifetime.

## Transformations and signs

PlateCornerForces always owns a **global** packet and reuses existing ForceComponents. ToForces creates an independent copy for the existing mutable force algebra.

Member-local workflows return a distinct PlateCornerMemberForces containing the original packet, basis axes, beta, reference point and optional real member/end identity. This prevents a transformed local packet from being mislabeled as an original global observation or passed into the transform again accidentally.

For a supplied Beam, positive member ID and distinct finite end nodes are required. The corner must match a member end ID and point within the documented managed **1e-9 native length-unit** tolerance. X follows the member's original start-to-end incidence even at its End; no end-action sign reversal occurs. A supplied other Node instead defines a conceptual direction from the corner and zero beta; MemberId and MemberEnd remain null.

The shared internal basis uses projected global Y, or projected global Z near vertical, then rotates Y/Z about positive X by supplied beta degrees. This reuses the existing managed coordinate convention; it does not hydrate beta or certify native orientation/up-axis rules. Both force and moment vectors are rotated at the same corner point. **No force aggregation, opposite-action conversion, offset/reference-point transfer or native member-result extraction occurs.** Use the separate offset-aware member-force APIs when moment transfer is required.

## Execution, versions and architecture

Calls remain synchronous on the caller's established **COM apartment**. No Task.Run, PLINQ, case activation, analysis or save is introduced. Shared per-Output locking and participating binding checks reject disposal/refresh/replacement, but cannot exclude raw calls, other adapters or external model edits. Sequential reads do not establish an atomic or current analysis snapshot.

## Exact public contracts

### 1. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode)
~~~
Adapted source signature: `PlateCornerForces GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 2. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId)
~~~
Adapted source signature: `PlateCornerForces GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId)`.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(1, 17, 1);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 3. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)
~~~
Adapted source signature: `PlateCornerForces GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)`.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(1, 17, 1, wrapper.Geometry, wrapper.Load);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 4. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load)
~~~
Adapted source signature: `PlateCornerForces GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load)`.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(1, 17, 1, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 5. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, Plate plate, Node cornerNode)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, Plate plate, Node cornerNode)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(new[] { loadCase }, plate, cornerNode);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 6. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(ILoadCase loadCase, Plate plate)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(ILoadCase loadCase, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(loadCase, plate);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 7. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, Plate plate)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(new[] { loadCase }, plate);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 8. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(ILoadCase loadCase, IEnumerable<Plate> plates)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(ILoadCase loadCase, IEnumerable<Plate> plates)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(loadCase, new[] { plate });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 9. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(new[] { loadCase }, new[] { plate });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 10. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesRequest> requests)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesRequest> requests)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(new[] { new PlateCornerForcesRequest(loadCase, plate, cornerNode) });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 11. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)
~~~
Adapted source signature: `PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)`.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(new[] { 1 }, 17, 1, wrapper.Geometry, wrapper.Load);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 12. GetPlateCornerForcesInGlobalCoordinates

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForcesInGlobalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode)
~~~
Adapted source signature: `PlateCornerForces GetPlateCornerForcesInGlobalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForcesInGlobalCoordinates(loadCase, plate, cornerNode);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 13. GetPlateCornerForcesGlobal

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForcesGlobal(Plate plate, Node cornerNode, int loadCaseId)
~~~
Adapted source signature: `bool GetPlateCornerForcesGlobal(Plate plate, Node cornerNode, int loadCaseId, out Vector3D globalForce, out Vector3D globalMoment)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForcesGlobal(plate, cornerNode, 1);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 14. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)
~~~
Adapted source signature: `MemberForces GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var otherMemberNode = plate.B;
var result = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode, otherMemberNode);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 15. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member)
~~~
Adapted source signature: `MemberForces GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var otherMemberNode = plate.B;
var result = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode, member);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 16. TransformPlateCornerForcesToMemberLocal

~~~csharp
OutputQueryResult<PlateCornerMemberForces> TransformPlateCornerForcesToMemberLocal(PlateCornerForces plateCornerForces, Node otherMemberNode)
~~~
Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. This overload is pure managed math over an existing packet and performs no native result query.

Adapted source signature: `MemberForces TransformPlateCornerForcesToMemberLocal(PlateCornerForces plateCornerForces, Node otherMemberNode)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var otherMemberNode = plate.B;
var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
if (!source.IsSuccessful) return;
var result = wrapper.Output.TransformPlateCornerForcesToMemberLocal(source.Data, otherMemberNode);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 17. TransformPlateCornerForcesToMemberLocal

~~~csharp
OutputQueryResult<PlateCornerMemberForces> TransformPlateCornerForcesToMemberLocal(PlateCornerForces plateCornerForces, Beam member)
~~~
Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. This overload is pure managed math over an existing packet and performs no native result query.

Adapted source signature: `MemberForces TransformPlateCornerForcesToMemberLocal(PlateCornerForces plateCornerForces, Beam member)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var otherMemberNode = plate.B;
var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
if (!source.IsSuccessful) return;
var result = wrapper.Output.TransformPlateCornerForcesToMemberLocal(source.Data, member);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 18. GetPlateCornerForcesInMemberLocalCoordinates

~~~csharp
OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForcesInMemberLocalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)
~~~
Adapted source signature: `PlateCornerForces GetPlateCornerForcesInMemberLocalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var otherMemberNode = plate.B;
var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, otherMemberNode);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 19. GetPlateCornerForces

~~~csharp
OutputQueryResult<PlateCornerForces> GetPlateCornerForces(PlateCornerForcesRequest request)
~~~
New typed enabling overload.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var result = wrapper.Output.GetPlateCornerForces(new PlateCornerForcesRequest(loadCase, plate, cornerNode));
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 20. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load)
~~~
New typed enabling overload.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(new[] { 1 }, 17, 1, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 21. GetPlateCornerForcesInMemberLocalCoordinates

~~~csharp
OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForcesInMemberLocalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member)
~~~
New typed enabling overload.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, member);
if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
else System.Console.WriteLine(result.Status);
~~~
### 22. GetPlateCornerForcesInMemberLocalCoordinates

~~~csharp
OutputBatchResult<PlateCornerMemberForces> GetPlateCornerForcesInMemberLocalCoordinates(IEnumerable<PlateCornerForcesRequest> requests, Beam member)
~~~
New typed enabling overload.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinates(new[] { new PlateCornerForcesRequest(loadCase, plate, cornerNode) }, member);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 23. TransformPlateCornerForcesToMemberLocal

~~~csharp
OutputBatchResult<PlateCornerMemberForces> TransformPlateCornerForcesToMemberLocal(IEnumerable<PlateCornerForces> plateCornerForces, Beam member)
~~~
Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. Unlike sparse extraction, this preserves duplicate source observations and performs no hydration or COM result query. Every source packet is validated before a result collection is returned.

New typed enabling overload.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var cornerNode = new Node(1, 0, 0, 0);
var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
if (!source.IsSuccessful) return;
var result = wrapper.Output.TransformPlateCornerForcesToMemberLocal(new[] { source.Data }, member);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 24. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesKey> keys, IOSGeometry geometry, IOSLoad load)
~~~
New typed enabling overload.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(new[] { new PlateCornerForcesKey(1, 17, 1) }, wrapper.Geometry, wrapper.Load);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
### 25. GetPlateCornerForces

~~~csharp
PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesKey> keys, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load)
~~~
New typed enabling overload.

~~~csharp
var result = wrapper.Output.GetPlateCornerForces(new[] { new PlateCornerForcesKey(1, 17, 1) }, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
    else System.Console.WriteLine(item.Status);
~~~
