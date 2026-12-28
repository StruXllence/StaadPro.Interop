# Output managed workflows

**Updated:** 28 December 2026

## Choosing a workflow

| Requirement | API | Distinction |
| --- | --- | --- |
| Raw single-block steel packet | Existing GetMemberSteelDesignResults(memberId) | No Beam or governing-case hydration. |
| Beam plus governing case | GetSteelDesignResultsForBeam / ForBeams | Resolves a captured case identity from supplied metadata or this wrapper's Load adapter. |
| Ratio observations | GetMemberSteelUtilizationRatios / GetMemberSteelUtilizationRatio(Beam) | Does not update caller Beam objects. |
| Update caller ratio caches | PopulateMemberSteelUtilizationRatios | Stages all reads; an ordinary failed read prevents every managed assignment. |
| Governing physical member | `GetGoverningMember` | Selects the member that contains the highest-ratio beam. |
| Native axes and actions | Numeric GetMemberEndForces with ResultCoordinateSystem | Asks STAAD for Local/Global; no reconstructed beta basis. |
| Actions with case labels | Title-based GetMemberEndForces | Preserves the exact supplied label and explicit axes with the observation. |
| Inspect an offset transfer | GetMemberEndForcesConsideringOffsets | Returns native global face actions, physical-joint transfer, offset and evidence. |
| Physical-joint action only | GetMemberEndForcesAtPhysicalJoint | Projects the audit packet; analytical member ID, not a native physical-member ID. |
| Geometry basis | GetMemberLocalCoordinateSystem | Pure managed geometry convention from supplied nodes/beta, not native orientation read-back. |
| One plate result family | Entity-based plate-center overloads | Existing numeric contracts, selected by case/plate IDs; no geometry hydration. |
| Four families together | GetPlateCenterResults | Four native observations per pair, not the combined eight-slot native query. |
| Ordered equilibrium checks | GetStaticCheckResults | Keeps duplicate requests and individual status; no equality-based result collapse. |
| Opposite support action | GetSupportForces | Negates all six native global reaction components, including moments. |

## Find the governing physical member

Supply the result of physical-member identification to `GetGoverningMember`. Each member is ranked by the highest utilization ratio among its analytical beams. The first member in input order wins a tie. The default reads and validates every beam ratio before storing any of them on the supplied beams. Pass `ratiosPopulated: true` when the beam caches already contain current design results.

~~~csharp
var identified = new PhysicalMemberIdentificationResult
{
    Members = { new Member { Beams = { new Beam { Id = 17 } } } }
};
var governing = wrapper.Output.GetGoverningMember(identified);
if (governing != null) System.Console.WriteLine(governing.Beams.Count);
~~~

## Task-shaped member observations

The task-returning overloads use the existing synchronous workflows and named results.

~~~csharp
Task<OutputQueryResult<IdentifiedMemberForces>> GetMemberEndForcesAsync(
    string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd);
Task<OutputQueryResult<double>> GetMemberSteelUtilizationRatioAsync(Beam beam);
Task<OutputQueryResult<double>> GetMemberSteelUtilizationRatioAsync(int beamId);
Task<OutputBatchResult<double>> GetMemberSteelUtilizationRatiosAsync(HashSet<Beam> beams);
~~~

~~~csharp
var forces = wrapper.Output.GetMemberEndForcesAsync("Dead", 17, 1, MemberEnd.Start)
    .GetAwaiter().GetResult();
if (forces.IsSuccessful) System.Console.WriteLine(forces.Data.Components.Fx);
else System.Console.WriteLine(forces.Status);

var ratio = wrapper.Output.GetMemberSteelUtilizationRatioAsync(17).GetAwaiter().GetResult();
if (ratio.IsSuccessful) System.Console.WriteLine(ratio.Data);
else System.Console.WriteLine(ratio.Status);

var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var batch = wrapper.Output.GetMemberSteelUtilizationRatiosAsync(new HashSet<Beam> { beam })
    .GetAwaiter().GetResult();
foreach (var item in batch.Items)
{
    if (item.IsSuccessful) System.Console.WriteLine($"{item.EntityId}: {item.Data}");
    else System.Console.WriteLine($"{item.EntityId}: {item.Status}");
}
~~~

Invoke these methods on the established STAAD COM apartment. Validation and native reads finish synchronously before the method returns an already completed or faulted task. Invocation can block. Awaiting observes the result or rethrows the original error. Coordinate access by other adapters, raw callers and external model edits. Reacquire the current Output adapter after refreshing bindings.

Inspect `IsSuccessful` before accessing an observation's `Data`. A completed task can contain `NativeFailure`, `MemberNotDesigned` (native ratio -999) or `AnalysisNotPerformed` (native ratio -1). The result exposes a dimensionless ratio only when the native call succeeds with qualified data. Validation, stale or disposed bindings, malformed successful outputs, detected identity changes and transport errors fault the task.

The analytical ID overload takes a positive member ID and makes one `GetMemberSteelDesignRatio` call. The Beam overload captures the member ID from the supplied Beam and checks it after the read. Both return the same status-bearing result type as their synchronous counterparts. The member-end task retains the supplied case label, member/case/end identities and six copied components in native local axes. `ToMemberForces` creates a separate editable copy of those components.

The batch accepts up to 100,000 beams and validates a populated reference and a positive, distinct member ID for each selection before native reads. It captures the set's enumeration order and reads one member at a time. A valid empty set returns a successful empty batch. The batch contains a read-only list with an `EntityId` and a status for each captured member. Ordinary unsuccessful observations allow subsequent reads. An exception faults the whole task without a partial returned batch.

All ratio overloads read the native result directly and leave `Beam.UtilizationRatio` intact. Use `PopulateMemberSteelUtilizationRatios` for a staged cache update. The task counterparts retain the source function names and parameters, and use `OutputQueryResult<double>` and `OutputBatchResult<double>` so callers can distinguish unavailable data from a written zero. Analysis and design run separately.

## Task-shaped plate-center observation

`GetPlateCenterForcesAsync(ILoadCase loadCase, Plate plate)` reuses the single plate-center force query and returns `Task<OutputQueryResult<PlateCenterForces>>`. Supply a positive analyzed case ID, valid case metadata and a positive plate ID. The plate needs no hydrated geometry. The result records the native plate and case IDs. Its five values are Sqx and Sqy (transverse shear), Sx and Sy (axial stress), and Sxy (in-plane shear) in native plate-local axes and stress units.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterForcesAsync(loadCase, plate).GetAwaiter().GetResult();
if (result.IsSuccessful)
    System.Console.WriteLine(result.Data.Sqx);
else
    System.Console.WriteLine(result.Status);
~~~

Call on the STAAD COM apartment. Validation and the native read finish before the task is returned. Native false or integral zero completes the task with `NativeFailure`. Check `IsSuccessful` before accessing `Data`. Invalid inputs, stale or disposed bindings, malformed results and transport errors fault the task. The query reads existing analysis results and performs no case activation or geometry update.

Use `GetPlateCenterMomentsAsync` when you need only the three plate-local moments per unit width. Use `GetPlateCenterResultsAsync` to read all four result families for a case-by-plate selection. The batch captures both selections before dispatch and returns observations in case-first, plate-second order. Duplicate selections remain in the result. Ordinary native rejection marks the affected row and subsequent pairs continue. Validation, binding, malformed-output and transport errors fault the task without exposing an incomplete batch.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var moments = wrapper.Output.GetPlateCenterMomentsAsync(loadCase, plate).GetAwaiter().GetResult();
if (moments.IsSuccessful) System.Console.WriteLine(moments.Data.Mxy);

var batch = wrapper.Output.GetPlateCenterResultsAsync(new[] { loadCase }, new[] { plate })
    .GetAwaiter().GetResult();
foreach (var item in batch.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Moments.Mx);
    else System.Console.WriteLine(item.Status);
~~~

Use `GetPlateCenterResultsAsync(ILoadCase loadCase, Plate plate)` for one case and plate. It reads forces, moments, von Mises stresses and normal principal stresses in that order and retains all four outcomes in `Observations`. If a native call reports ordinary failure, the remaining reads continue and the first failure determines the result status. The composite exposes `Data` only after four successful reads.

Use `GetPlateCenterVonMisesAsync` for the two surface stresses alone. It returns `Top` and `Bottom` in native stress units. Native false or integral zero returns `NativeFailure`. A written zero stress remains valid.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var composite = wrapper.Output.GetPlateCenterResultsAsync(loadCase, plate).GetAwaiter().GetResult();
if (composite.IsSuccessful) System.Console.WriteLine(composite.Data.Moments.Mxy);
else
    foreach (var observation in composite.Observations)
        System.Console.WriteLine($"{observation.NativeFunction} {observation.Status}");

var surface = wrapper.Output.GetPlateCenterVonMisesAsync(loadCase, plate).GetAwaiter().GetResult();
if (surface.IsSuccessful) System.Console.WriteLine($"{surface.Data.Top}, {surface.Data.Bottom}");
else System.Console.WriteLine(surface.Status);
~~~

## Principal stress and static check tasks

Use `GetPlatePrincipalStressesAsync` for the maximum and minimum normal principal stresses on the top and bottom plate faces. The native output order is maximum top, minimum top, maximum bottom, minimum bottom.

Use `GetStaticCheckResultAsync` for two independently checked sets of global FX, FY, FZ, MX, MY and MZ totals. Applied loads and reactions retain their native signs, units and reference conventions. Use these two sets for your own equilibrium comparison.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var stresses = wrapper.Output.GetPlatePrincipalStressesAsync(loadCase, plate).GetAwaiter().GetResult();
if (stresses.IsSuccessful) System.Console.WriteLine(stresses.Data.MaximumTop);
else System.Console.WriteLine(stresses.Status);

var totals = wrapper.Output.GetStaticCheckResultAsync(loadCase.Id).GetAwaiter().GetResult();
if (totals.IsSuccessful) System.Console.WriteLine(totals.Data.Reactions.Fz);
else System.Console.WriteLine(totals.Status);
~~~

Both methods finish on the caller's COM apartment before returning. Native false or integral zero completes the task with `NativeFailure`. Invalid inputs, incomplete successful reads and transport failures fault the task.

## Static check batch and support action tasks

`GetStaticCheckResultsAsync` snapshots case IDs in input order and keeps duplicate requests. Each item reports its own status and, on success, two six-component totals in native units and signs. Ordinary native rejection affects only its case. An empty selection returns a successful empty batch. Validation and transport failures fault the task without sharing partial results.

`GetSupportForcesAsync` reads one native support reaction by support-node ID and case ID. It reverses all six components, including moments, to return the applied support action in native global axes and units. An ordinary native rejection returns `NativeFailure`. Use `GetSupportReactions` for the native sign convention.

~~~csharp
var batch = wrapper.Output.GetStaticCheckResultsAsync(new[] { 1, 2, 1 }).GetAwaiter().GetResult();
foreach (var item in batch.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data.Forces.Fy);
    else System.Console.WriteLine(item.Status);

var action = wrapper.Output.GetSupportForcesAsync(supportId: 17, loadCaseId: 1).GetAwaiter().GetResult();
if (action.IsSuccessful) System.Console.WriteLine(action.Data.Mz);
else System.Console.WriteLine(action.Status);
~~~

Both methods read on the calling COM apartment and return already settled tasks.

## Support reaction task

`GetSupportReactionsAsync` reads one analyzed case and returns all six STAAD reaction components with native signs, axes and units. Use `GetSupportForcesAsync` for the opposite applied action. Both tasks perform the native read on the calling COM apartment before returning. Awaiting a task retrieves its result or propagates the original exception.

~~~csharp
var reaction = await wrapper.Output.GetSupportReactionsAsync(supportId: 17, loadCaseId: 1);
if (reaction.IsSuccessful) System.Console.WriteLine(reaction.Data.Fz);
else System.Console.WriteLine(reaction.Status);
~~~

## Status, ownership and consistency

The complete beam design workflow reuses MemberSteelDesignResults without fabricating FY/FZ/MX or coercing every unknown design decision to FAIL. BeamSteelDesignResults retains the original mutable caller Beam alongside a captured MemberId and an owned OutputLoadCaseIdentity. A successful native packet with an unresolved governing case returns **MetadataUnavailable**; its successful native observation remains visible in Observations. Conflicting metadata for a case number is rejected before dispatch. Load-based overloads accept only this wrapper's current Load adapter and discover primary/combination metadata once per nonempty selection.

Only PopulateMemberSteelUtilizationRatios updates caller objects. Beam.UtilizationRatio is a nullable, nonserialized cache: null means no cached observation. All native ratio reads are staged before assigning any cache. Native false or ratio sentinel status prevents every assignment. A property setter, PropertyChanged handler or binding-check exception can interrupt the subsequent apply phase after earlier managed changes; no rollback or atomicity is promised. The method never writes a STAAD model.

Composite OutputQueryResult.Observations records contributing native functions, classified status and available native acknowledgement evidence. ManagedOperation names the composition; NativeFunction and native return fields describe the decisive query. Void geometry calls have written-output evidence without fabricated return flags. Legacy simple readers may not expose a raw acknowledgement; a missing native-code/Boolean field is not a synthesized success code.

Selections are materialized once before COM dispatch, limited to **100000** entries and, for plate batches, **100000 Cartesian pairs**. Plate batches use case-major/plate-minor order and preserve duplicate selections. Static batches preserve requested order/duplicates. Beam selections reject duplicate member IDs, since two mutable objects for one identity are ambiguous.

## Axes, units and offsets

Native Output values keep their units and sign conventions. Wrapper input-unit caches do not certify Output units. Plate-center “forces” contain five stresses; plate moments are moments per unit width. Result families remain distinct.

~~~text
face point = incidence joint + global offset
Fjoint = Fface
Mjoint = Mface + global offset × Fface
~~~
GetMemberEndForcesConsideringOffsets returns both observations with their points, offset and Property status. Explicit NoSpecification means an absent offset with recorded provenance; invalid references, missing members and malformed successful buffers never become zero offsets. All coordinate and offset lengths must be consistent with the force-times-length moment units. The ID overload reads incidence and void node-coordinate outputs strictly; the Beam overload uses caller-supplied hydrated geometry, which can be stale. The face/joint engineering convention still requires live qualification for the acquired native build.

GetMemberLocalCoordinateSystem is independent pure geometry math under the adapter's lifetime guard. X follows incidence. Projected global Y defines the nonvertical reference; near vertical, projected global Z defines Z. A finite beta angle rotates Y/Z about positive X. It reuses WPF Point3D/Vector3D and exposes named immutable axes plus ToLocal/ToGlobal. It does not hydrate beta, detect the native up-axis convention or certify agreement with native member orientation. Prefer native Local/Global selection for actual Output extraction.

## Threading, versions and state

Internal OutputWorkflowService composes the existing Output readers and Property/Geometry/Load adapters without adding another adapter class or public service. Binding checks reject disposal/replacement of participating native objects. Shared per-Output locking does not lock out raw calls, other adapters or external model edits. Multiple native reads are sequential observations, not an atomic or fresh solver snapshot.

The reused native contracts are common across the installed 2024–2026 help. No unsupported per-year behavior is guessed. Native version policy must use wrapper.StaadVersion, not host ApplicationVersion. This increment does not enable the fourteen unresolved native Output routes or thirteen supplemental unit candidates.

## Exact public overloads

Namespaces: StaadPro.Interop.Adapters.Interfaces; StaadPro.Interop.Entities; StaadPro.Interop.Enums; StaadPro.Interop.Enums.Output; StaadPro.Interop.Models.Output. No public reference outputs or tuples are introduced.

### 1. GetSteelDesignResultsForBeam

~~~csharp
OutputQueryResult<BeamSteelDesignResults> GetSteelDesignResultsForBeam(Beam beam, IEnumerable<ILoadCase> loadCases)
~~~
Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous.

Adapted source contract: `MemberSteelDesignResults GetSteelDesignResultsForBeam(Beam beam, IEnumerable<ILoadCase> allLoadCases)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
var result = wrapper.Output.GetSteelDesignResultsForBeam(beam, loadCases);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 2. GetSteelDesignResultsForBeam

~~~csharp
OutputQueryResult<BeamSteelDesignResults> GetSteelDesignResultsForBeam(IOSLoad load, Beam beam)
~~~
Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Discovers primary and combination cases through the current Load adapter; reference cases are not governing design cases here. Pass this wrapper's Load adapter, not one acquired from a different model. Supplied-metadata overloads avoid discovery calls.

Adapted source contract: `MemberSteelDesignResults GetSteelDesignResultsForBeam(IOSLoad load, Beam beam)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
var result = wrapper.Output.GetSteelDesignResultsForBeam(wrapper.Load, beam);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 3. GetSteelDesignResultsForBeams

~~~csharp
OutputBatchResult<BeamSteelDesignResults> GetSteelDesignResultsForBeams(IEnumerable<Beam> beams, IEnumerable<ILoadCase> loadCases)
~~~
Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Selection is enumerated once before dispatch, retains order, and rejects duplicate member IDs. Ordinary native failures remain individual results; transport or malformed-data exceptions abort the operation.

Adapted source contract: `IEnumerable<MemberSteelDesignResults> GetSteelDesignResultsForBeams(IEnumerable<Beam> beams, IEnumerable<ILoadCase> allLoadCases)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
var result = wrapper.Output.GetSteelDesignResultsForBeams(new[] { beam }, loadCases);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 4. GetSteelDesignResultsForBeams

~~~csharp
OutputBatchResult<BeamSteelDesignResults> GetSteelDesignResultsForBeams(IOSLoad load, IEnumerable<Beam> beams)
~~~
Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Discovers primary/combination cases once per nonempty selection using this wrapper's current Load adapter. Empty selections perform no native discovery. Duplicate member IDs are rejected.

Adapted source contract: `IEnumerable<MemberSteelDesignResults> GetSteelDesignResultsForBeams(IOSLoad load, IEnumerable<Beam> beams)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
var result = wrapper.Output.GetSteelDesignResultsForBeams(wrapper.Load, new[] { beam });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 5. GetMemberSteelUtilizationRatios

~~~csharp
OutputBatchResult<double> GetMemberSteelUtilizationRatios(HashSet<Beam> beams)
~~~
Unlike PopulateMemberSteelUtilizationRatios, this only reads. Snapshots the set once in its enumeration order; distinct beam objects with the same member ID are rejected. Retains each query's status and member identity, including failures. Ratios are dimensionless.

Adapted source contract: `Dictionary<Beam, double> GetMemberSteelUtilizationRatios(HashSet<Beam> beams)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
var result = wrapper.Output.GetMemberSteelUtilizationRatios(new HashSet<Beam> { beam });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 6. PopulateMemberSteelUtilizationRatios

~~~csharp
OutputPopulationResult PopulateMemberSteelUtilizationRatios(HashSet<Beam> beams)
~~~
Unlike GetMemberSteelUtilizationRatios, this updates the caller-owned Beam.UtilizationRatio caches, never the STAAD model. Any ordinary failed query prevents all managed assignments. Empty selections apply nothing. Successful native reads are staged before assignment; an exception from a property setter, notification handler or lifetime check can interrupt assignment after earlier beams were updated. This is not an atomic rollback transaction. Prior cache values do not certify current design results. Ratios are dimensionless.

Adapted source contract: `void PopulateMemberSteelUtilizationRatios(HashSet<Beam> forBeams)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
var result = wrapper.Output.PopulateMemberSteelUtilizationRatios(new HashSet<Beam> { beam });
System.Console.WriteLine(result.IsSuccessful);
System.Console.WriteLine(result.WasApplied);
~~~
### 7. GetMemberEndForces

~~~csharp
OutputQueryResult<IdentifiedMemberForces> GetMemberEndForces(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd)
~~~
Unlike the three-argument numeric overload, this returns an identified packet containing the exact caller-supplied case title and coordinate system. The title is a label, not a native lookup or proof of case identity. Values keep native member-end signs; no support-reaction sign reversal is applied. Local X follows native member incidence; beta and native local conventions are handled by STAAD.

Adapted source contract: `MemberForces GetMemberEndForces(string lcTitle, int beamId, int loadCaseId, MemberEnd memberEnd)`.

~~~csharp
var result = wrapper.Output.GetMemberEndForces("Dead", 17, 1, MemberEnd.Start);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 8. GetMemberEndForces

~~~csharp
OutputQueryResult<IdentifiedMemberForces> GetMemberEndForces(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd, ResultCoordinateSystem coordinateSystem)
~~~
Unlike the three-argument numeric overload, this returns an identified packet containing the exact caller-supplied case title and coordinate system. The title is a label, not a native lookup or proof of case identity. Values keep native member-end signs; no support-reaction sign reversal is applied. Local or Global is sent directly to the native call. This performs no managed axis reconstruction.

Adapted source contract: `MemberForces GetMemberEndForces(string lcTitle, int beamId, int loadCaseId, MemberEnd memberEnd, LocalOrGlobal coordinateSystem)`.

~~~csharp
var result = wrapper.Output.GetMemberEndForces("Dead", 17, 1, MemberEnd.Start, ResultCoordinateSystem.Global);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 9. GetMemberEndForcesConsideringOffsets

~~~csharp
OutputQueryResult<OffsetAwareMemberEndForces> GetMemberEndForcesConsideringOffsets(string loadCaseTitle, Beam beam, int loadCaseId, MemberEnd memberEnd)
~~~
Adapted source contract: `OffsetAwareMemberEndForces GetMemberEndForcesConsideringOffsets(string loadCaseTitle, Beam beam, int loadCaseId, MemberEnd memberEnd)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var result = wrapper.Output.GetMemberEndForcesConsideringOffsets("Dead", beam, 1, MemberEnd.Start);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 10. GetMemberEndForcesAtPhysicalJoint

~~~csharp
OutputQueryResult<IdentifiedMemberForces> GetMemberEndForcesAtPhysicalJoint(string loadCaseTitle, Beam beam, int loadCaseId, MemberEnd memberEnd)
~~~
Adapted source contract: `MemberForces GetMemberEndForcesAtPhysicalJoint(string loadCaseTitle, Beam beam, int loadCaseId, MemberEnd memberEnd)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var result = wrapper.Output.GetMemberEndForcesAtPhysicalJoint("Dead", beam, 1, MemberEnd.Start);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 11. GetMemberEndForcesConsideringOffsets

~~~csharp
OutputQueryResult<OffsetAwareMemberEndForces> GetMemberEndForcesConsideringOffsets(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd)
~~~
Adapted source contract: `OffsetAwareMemberEndForces GetMemberEndForcesConsideringOffsets(string loadCaseTitle, int beamId, int loadCaseId, MemberEnd memberEnd)`.

~~~csharp
var result = wrapper.Output.GetMemberEndForcesConsideringOffsets("Dead", 17, 1, MemberEnd.Start);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 12. GetMemberEndForcesAtPhysicalJoint

~~~csharp
OutputQueryResult<IdentifiedMemberForces> GetMemberEndForcesAtPhysicalJoint(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd)
~~~
Adapted source contract: `MemberForces GetMemberEndForcesAtPhysicalJoint(string loadCaseTitle, int beamId, int loadCaseId, MemberEnd memberEnd)`.

~~~csharp
var result = wrapper.Output.GetMemberEndForcesAtPhysicalJoint("Dead", 17, 1, MemberEnd.Start);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 13. GetMemberLocalCoordinateSystem

~~~csharp
MemberCoordinateSystem GetMemberLocalCoordinateSystem(Beam member)
~~~
Uses no native result query. Unlike requesting native Local/Global axes, this is a geometry convention, not native orientation read-back. Supply hydrated distinct nodes and the intended finite beta angle. X follows start to end; projected global Y defines the reference except near vertical, where projected global Z defines Z. Beta rotates Y/Z about positive X. Native orientation rules or stale caller geometry can differ; prefer native axis selection for Output extraction. The returned pure transforms change axes without converting units.

Adapted source contract: `LocalCS GetMemberLocalCoordinateSystem(Beam member)`.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var result = wrapper.Output.GetMemberLocalCoordinateSystem(beam);
System.Console.WriteLine(result.XAxis);
~~~
### 14. GetPlateCenterForces

~~~csharp
OutputQueryResult<PlateCenterForces> GetPlateCenterForces(ILoadCase loadCase, Plate plate)
~~~
Returns the five native center force/stress components, not the three center moments or combined eight-value stress/moment packet. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation.

Adapted source contract: `PlateCenterForces GetPlateCenterForces(ILoadCase loadCase, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterForces(loadCase, plate);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 15. GetPlateCenterMoments

~~~csharp
OutputQueryResult<PlateCenterMoments> GetPlateCenterMoments(ILoadCase loadCase, Plate plate)
~~~
Returns the three native center bending/twisting moments per unit width, not the five center force/stress components. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation.

Adapted source contract: `PlateCenterMoments GetPlateCenterMoments(ILoadCase loadCase, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterMoments(loadCase, plate);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 16. GetPlateCenterVonMises

~~~csharp
OutputQueryResult<PlateCenterVonMises> GetPlateCenterVonMises(ILoadCase loadCase, Plate plate)
~~~
Returns top/bottom center von Mises stresses, not normal principal stresses or principal directions. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation.

Adapted source contract: `PlateCenterVonMises GetPlateCenterVonMises(ILoadCase loadCase, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterVonMises(loadCase, plate);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 17. GetPlatePrincipalStresses

~~~csharp
OutputQueryResult<PlatePrincipalStresses> GetPlatePrincipalStresses(ILoadCase loadCase, Plate plate)
~~~
Returns top/bottom center normal principal stresses, not von Mises stresses or principal directions. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation.

Adapted source contract: `PlatePrincipalStresses GetPlatePrincipalStresses(ILoadCase loadCase, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlatePrincipalStresses(loadCase, plate);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 18. GetPlateCenterResults

~~~csharp
OutputQueryResult<PlateCenterResults> GetPlateCenterResults(ILoadCase loadCase, Plate plate)
~~~
Unlike individual plate-center family queries, this composes forces, moments, von Mises and normal principal stresses from four existing native calls. It is not the eight-value combined stress/moment native query. All four are observed even when an ordinary native failure occurs; the first failure determines Status and Data remains unavailable. Observations retains each contributing status; exceptions abort immediately. The calls are sequential observations, not an atomic solver snapshot. Native plate-local axes, top/bottom conventions and family-specific units are preserved.

Adapted source contract: `PlateCenterResults GetPlateCenterResults(ILoadCase loadCase, Plate plate)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterResults(loadCase, plate);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 19. GetPlateCenterResults

~~~csharp
OutputBatchResult<PlateCenterResults> GetPlateCenterResults(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)
~~~
Unlike individual plate-center family queries, this composes forces, moments, von Mises and normal principal stresses from four existing native calls. It is not the eight-value combined stress/moment native query. All four are observed even when an ordinary native failure occurs; the first failure determines Status and Data remains unavailable. Observations retains each contributing status; exceptions abort immediately. The calls are sequential observations, not an atomic solver snapshot. Native plate-local axes, top/bottom conventions and family-specific units are preserved. Snapshots both sequences once, then queries case-major/plate-minor Cartesian order. Duplicate selections are retained; conflicting metadata for the same case number is rejected. Ordinary per-pair failures remain in Items. Empty products perform no native queries.

Adapted source contract: `IEnumerable<PlateCenterResults> GetPlateCenterResults(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterResults(new[] { loadCase }, new[] { plate });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 20. GetPlateCenterResults

~~~csharp
OutputBatchResult<PlateCenterResults> GetPlateCenterResults(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates, int degreeOfParallelism)
~~~
Adapted source contract: `IEnumerable<PlateCenterResults> GetPlateCenterResults(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates, int nThreads)`.

~~~csharp
ILoadCase loadCase = new LoadCase(1, "Dead");
var plate = new Plate { Id = 17 };
var result = wrapper.Output.GetPlateCenterResults(new[] { loadCase }, new[] { plate }, 2);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 21. GetStaticCheckResults

~~~csharp
OutputBatchResult<StaticCheckResult> GetStaticCheckResults(IEnumerable<int> loadCaseIds)
~~~
Unlike GetStaticCheckResult(int), this returns an ordered list of independent case results, including duplicate case requests and failed observations. It does not collapse equal force records in a HashSet. Preserves native global total loads/reactions and their original signs; does not negate reactions, compute an equilibrium tolerance or assert that analysis is current.

Adapted source contract: `HashSet<StaticCheckResult> GetStaticCheckResults(IEnumerable<int> loadCaseIds)`.

~~~csharp
var result = wrapper.Output.GetStaticCheckResults(new[] { 1, 2 });
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 22. GetStaticCheckResults

~~~csharp
OutputBatchResult<StaticCheckResult> GetStaticCheckResults(IEnumerable<int> loadCaseIds, int degreeOfParallelism)
~~~
Unlike GetStaticCheckResult(int), this returns an ordered list of independent case results, including duplicate case requests and failed observations. It does not collapse equal force records in a HashSet. Preserves native global total loads/reactions and their original signs; does not negate reactions, compute an equilibrium tolerance or assert that analysis is current. degreeOfParallelism (1-64) is a compatibility planning hint; COM dispatch stays serialized on the caller thread and creates no tasks.

Adapted source contract: `HashSet<StaticCheckResult> GetStaticCheckResults(IEnumerable<int> loadCaseIds, int nThreads)`.

~~~csharp
var result = wrapper.Output.GetStaticCheckResults(new[] { 1, 2 }, 2);
foreach (var item in result.Items)
    if (item.IsSuccessful) System.Console.WriteLine(item.Data);
    else System.Console.WriteLine(item.Status);
~~~
### 23. GetSupportForces

~~~csharp
OutputQueryResult<ForceComponents> GetSupportForces(int nodeId, int loadCaseId)
~~~
Adapted source contract: `LoadCaseForces GetSupportForces(int supportId, int loadCaseId)`.

~~~csharp
var result = wrapper.Output.GetSupportForces(17, 1);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 24. GetMemberEndForces

~~~csharp
OutputQueryResult<ForceComponents> GetMemberEndForces(int memberId, MemberEnd memberEnd, int loadCaseId, ResultCoordinateSystem coordinateSystem)
~~~
Unlike the existing three-argument overload, this sends the requested Local or Global selector to STAAD. Unlike the title overloads, it returns only the six components with envelope identities. It does not reconstruct beta/local axes or transfer offsets. Native member-end signs are unchanged.

New typed enabling overload.

~~~csharp
var result = wrapper.Output.GetMemberEndForces(17, MemberEnd.Start, 1, ResultCoordinateSystem.Global);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
### 25. GetMemberSteelUtilizationRatio

~~~csharp
OutputQueryResult<double> GetMemberSteelUtilizationRatio(Beam beam)
~~~
Equivalent to the numeric-ID query, capturing the positive beam ID and checking it after dispatch. It does not populate Beam.UtilizationRatio; choose PopulateMemberSteelUtilizationRatios for staged cache updates. The ratio is dimensionless and this does not run or certify current steel design.

New typed enabling overload.

~~~csharp
var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
var result = wrapper.Output.GetMemberSteelUtilizationRatio(beam);
if (result.IsSuccessful) System.Console.WriteLine(result.Data);
else System.Console.WriteLine(result.Status);
~~~
