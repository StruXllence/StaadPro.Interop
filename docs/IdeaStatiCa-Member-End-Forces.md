# IDEA StatiCa member-end force queries

Use `wrapper.IdeaStatiCa.GetMemberEndForces` after analyzing an analytical model. Supply a member and one of its incidence joints, plus the solved load cases you need. The query reads the first occurrence of each case number and returns the rows in that order. Read reference loads through the Load domain. Read force results for the primary or combination cases that use those definitions. [OpenSTAAD member-end force reference](https://bentleysystems.service-now.com/community?id=kb_article&sysparm_article=KB0112317)

```csharp
var rows = wrapper.IdeaStatiCa.GetMemberEndForces(
    memberNumber: 17, targetJointNumber: 1, loadCaseIds: new[] { 2, 1 });
foreach (var row in rows)
    Console.WriteLine(row.LoadCaseName + ": " + row.StaadMemberEndActionsAtJointGlobal.Mz);
```

The second overload takes an existing `Beam`, `Node` and sequence of `ILoadCase` records. The supplied endpoint IDs must match the live incidence in order. The query resolves actual coordinates, offsets and beta from the current model. For supplied cases, the first title for an ID is retained. Blank titles use the fallback label `LC` followed by the number. The result list is read-only and its row objects are detached and editable.

## Include connected plate corner forces

Call `GetMemberEndForcesWithConnectedPlateForces` to add the global corner action of each selected plate to the member's joint action. The selection includes plates with both member endpoint IDs among their corners. It includes diagonal matches and counts each plate ID once. The query uses the corner at the requested member end and records its full action with allocation factor +1.

```csharp
var rows = wrapper.IdeaStatiCa.GetMemberEndForcesWithConnectedPlateForces(
    memberNumber: 17, targetJointNumber: 1, loadCaseIds: new[] { 2, 1 });
foreach (var row in rows)
    Console.WriteLine(row.LoadCaseName + ": " + row.PlateContributions.Count);
```

`PlateContributions` contains the raw and allocated global action and its projection into the member basis at the joint. The combined result sums the member and plate actions at the joint, then transfers them back to the offset member face for conversion to IDEA forces. Check ownership of plate corners before summing rows across several members, since the same corner can occur in more than one member's query. If a plate corner read fails, the call raises an exception for the batch. With an empty plate selection, the result contains the member action and empty plate contribution lists.

## Read the native and transferred actions

- `StaadMemberEndActions` and `StaadMemberEndActionsGlobal` contain the two direct readings at the member face. They use the STAAD base system, kN and metres for metric or kip and inches for imperial.
- `StaadMemberEndActionsAtJointGlobal` uses the same global force with its moment shifted to the incidence joint. Add the cross product of the joint-to-face offset and the force to the face moment.
- `MemberLocalToGlobalResidual` is the difference between the global action reconstructed from local actions and the direct global action. Use it to investigate differences in the member basis, including orientation and beta.
- `InternalForces` and `ConnectionLoadEffects` use the default STAAD-to-IDEA component mapping and end signs. These components use kN and kN-m. Confirm the intended IDEA member orientation, end position and units before transferring these values.

The member basis accounts for the observed Y-up or Z-up convention and uses both offset endpoints. The methods read member actions only, with empty plate contribution lists. Each query requires the current Geometry, Load, Output and Property bindings. Reacquire `wrapper.IdeaStatiCa` after refreshing it. Native retrieval failure and malformed data raise an exception for the batch. Serialize model edits with these reads and check the engineering results against the source analysis. [STAAD base units](https://bentleysystems.service-now.com/community?id=kb_article_view&sysparm_article=KB0111068) · [IDEA StatiCa coordinate and force conventions](https://developer.ideastatica.com/docs/iom/iom_coordinate_systems.html)
