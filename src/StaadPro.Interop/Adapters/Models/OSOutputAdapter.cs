using System.Threading.Tasks;
using System.Collections.Generic;
using StaadPro.Interop.Entities;
using System.Windows.Media.Media3D;
using StaadPro.Interop.Enums.Output;
using System;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models.Output;
using StaadPro.Interop.Models.Support;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Models;
using StaadPro.Interop.Services.Output;

namespace StaadPro.Interop.Adapters.Models
{
    /// <summary>Retrieves validated, owned Output observations using the wrapper's captured native binding.</summary>
    /// <remarks>Uses shared internal services for common 2024–2026 contracts. No thread-pool dispatch, analysis, case activation or model mutation is performed.</remarks>
    public sealed class OSOutputAdapter : OSBaseAdapter, IOSOutput
    {
        private readonly OutputQueryReader queries;
        private readonly OutputAdvancedReader advanced;
        private readonly OutputWorkflowService workflows;
        private readonly OutputPlateCornerService corners;
        private readonly PlateCutLineReader cutLines;
        /// <summary>Captures the acquired wrapper's Output binding without invoking native result functions.</summary>
        /// <param name="wrapper">The connected wrapper whose RawOutput is available.</param>
        /// <exception cref="ArgumentNullException">The wrapper or its RawOutput binding is null.</exception>
        public OSOutputAdapter(OpenStaadWrapper wrapper) : base(wrapper)
        {
            ComObject = wrapper.RawOutput ?? throw new ArgumentNullException(nameof(wrapper.RawOutput));
            queries = new OutputQueryReader(wrapper, (object)ComObject);
            advanced = new OutputAdvancedReader(queries);
            workflows = new OutputWorkflowService(wrapper, queries, advanced);
            corners = new OutputPlateCornerService(wrapper, queries);
            cutLines = new PlateCutLineReader(queries);
        }
        /// <summary>Gets the captured native Output automation binding.</summary>
        /// <value>The acquired raw object; direct use bypasses managed validation and lifetime checks.</value>
        public dynamic ComObject { get; }

        internal Beam ReadMemberGeometryForResults(int memberId) => workflows.ReadMemberGeometryForResults(memberId);

        /// <summary>Observes whether native analysis results are available.</summary>
        /// <returns>A successful observation containing the native availability Boolean. False is valid data, not query failure. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>No solver is started and no result freshness or completed-analysis guarantee is inferred. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetAnalysisResultAvailability();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<bool> GetAnalysisResultAvailability() =>
            queries.GetAnalysisResultAvailability();

        /// <summary>Retrieves all six translations and rotations for one node and load case.</summary>
        /// <param name="nodeId">Positive native node number, not a collection index.</param>
        /// <param name="loadCaseId">Positive native result load-case number; case suitability is decided by STAAD.</param>
        /// <returns>Status and an owned X/Y/Z/Rx/Ry/Rz snapshot; native false exposes no displacement data. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Forwards GetNodeDisplacements once with a six-Double sentinel buffer. Native result length/angular units are preserved without conversion. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetNodeDisplacements(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.X);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<NodeDisplacements> GetNodeDisplacements(int nodeId, int loadCaseId) =>
            queries.GetNodeDisplacements(nodeId, loadCaseId);

        /// <summary>Reads the global displacement and rotation components of a node for an existing load case result.</summary>
        /// <param name="node">Positive analytical node number.</param>
        /// <param name="loadCase">Positive load case number.</param>
        /// <returns>A new six-element array in DX, DY, DZ, RX, RY, RZ order. The values retain the units and signs reported by OpenSTAAD.</returns>
        /// <remarks>Use this method when downstream calculations need a six-component array. It calls OpenSTAAD synchronously on the caller's established COM apartment, uses the current Output binding and requires success with six written finite doubles. Native units and signs are preserved. It does not activate a case or run analysis. Reacquire Output after refreshing the wrapper. Use GetNodeDisplacements when you need an explicit native failure status or named components.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node or load case number is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale or disposed, OpenSTAAD rejects the request, or a return value or component is malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">OpenSTAAD raises a COM error.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native query is unavailable.</exception>
        /// <example><code>double[] components = wrapper.Output.ReadDisplacements(17, 1);
        /// System.Console.WriteLine(components[0]);</code></example>
        public double[] ReadDisplacements(int node, int loadCase) =>
            queries.ReadDisplacements(node, loadCase);

        /// <summary>Reads the signed global translation along a sliding support's configured axis.</summary>
        /// <param name="slot">The support definition providing the positive analytical node number and the global sliding axis.</param>
        /// <param name="loadCaseId">A positive load case number with existing results.</param>
        /// <returns>The native DX, DY or DZ value in its original units and sign convention.</returns>
        /// <remarks>Use this method when only the slot's translation is needed. Use <c>ReadDisplacements</c> for all six components or <c>GetNodeDisplacements</c> for a status-bearing observation. Performs one synchronous result query on the caller's established COM apartment and requires six written finite components. Native units and signs are preserved. It leaves existing analysis and model state unchanged. Reacquire Output after refreshing the wrapper.</remarks>
        /// <exception cref="ArgumentNullException">The support definition is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The load case number is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The captured binding is unusable, the query fails, or the native status or components are malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">OpenSTAAD raises a COM error.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native query is unavailable.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.Y;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.1));
        /// var translation = wrapper.Output.ReadSlidingDisplacement(slot, 1);
        /// System.Console.WriteLine(translation);
        /// </code></example>
        public double ReadSlidingDisplacement(SlotSupport slot, int loadCaseId)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            if (loadCaseId <= 0)
                throw new ArgumentOutOfRangeException(nameof(loadCaseId));
            return ReadDisplacements(slot.OpenSupport.Node, loadCaseId)[(int)slot.Axis];
        }

        /// <summary>Reads the global reaction forces and moments at a support node for an existing load case.</summary>
        /// <param name="node">Positive supported analytical node number.</param>
        /// <param name="loadCase">Positive load case number.</param>
        /// <returns>A new six-element array in FX, FY, FZ, MX, MY, MZ order, using the units and signs reported by OpenSTAAD.</returns>
        /// <remarks>Use this method when downstream calculations need raw reactions as a six-component array. The existing Output binding reads results synchronously on the caller's COM apartment. It requires native success and six written finite doubles in native units. Reacquire Output after refreshing the wrapper. Use GetSupportReactions for named values and explicit status.</remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node or load case number is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale or disposed, OpenSTAAD rejects the request, or a return value or component is malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">OpenSTAAD raises a COM error.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native query is unavailable.</exception>
        /// <example><code>double[] reactions = wrapper.Output.ReadReactions(17, 1);
        /// System.Console.WriteLine(reactions[1]);</code></example>
        public double[] ReadReactions(int node, int loadCase) =>
            queries.ReadReactions(node, loadCase);

        /// <summary>Reads the signed global support reaction along the configured sliding axis.</summary>
        /// <param name="slot">The sliding support definition that identifies the main analytical node and global axis.</param>
        /// <param name="loadCaseId">A positive load case number with existing results.</param>
        /// <param name="reactionNodeId">Optional positive analytical reaction node. Use the contact command set's ReactionNode when it reports an auxiliary anchor. Null uses the main node.</param>
        /// <returns>The reported FX, FY or FZ component in its original units and sign convention.</returns>
        /// <remarks>Use this method for a single reaction component or <c>ReadReactions</c> for all six. The result refers to the supplied reaction node without inferring the contact state. It performs one synchronous query on the caller's established COM apartment, validates all six components, and preserves the reported units and sign. Reacquire Output after refreshing the wrapper.</remarks>
        /// <exception cref="ArgumentNullException">The support definition is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The load case or supplied reaction node number is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The captured binding, native status or components cannot be qualified.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">OpenSTAAD raises a COM error.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native query is unavailable.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.Y;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.1));
        /// var reaction = wrapper.Output.ReadSlidingReaction(slot, 1);
        /// System.Console.WriteLine(reaction);
        /// </code></example>
        public double ReadSlidingReaction(SlotSupport slot, int loadCaseId, int? reactionNodeId = null)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            if (loadCaseId <= 0)
                throw new ArgumentOutOfRangeException(nameof(loadCaseId));
            if (reactionNodeId <= 0)
                throw new ArgumentOutOfRangeException(nameof(reactionNodeId));

            return ReadReactions(reactionNodeId ?? slot.OpenSupport.Node, loadCaseId)[(int)slot.Axis];
        }

        /// <summary>Checks an assumed sliding-support state against displacement and reaction from an already solved load case.</summary>
        /// <param name="slot">The sliding support definition with its main node, global axis and travel stops.</param>
        /// <param name="state">The open, negative-stop or positive-stop state used to solve the model.</param>
        /// <param name="loadCaseId">Positive load case number with solved results.</param>
        /// <param name="displacementTolerance">Finite nonnegative allowance in the displacement units reported by OpenSTAAD.</param>
        /// <param name="forceTolerance">Finite nonnegative allowance in the reported reaction force units.</param>
        /// <param name="reactionNodeId">Optional positive reaction node. Pass the auxiliary anchor node when the contact model uses one. Null reads the main node.</param>
        /// <returns>A <see cref="SlotStateCheck"/> with admissibility, suggested state and explanation.</returns>
        /// <remarks>
        /// Reads the signed translation at the main node and signed reaction at the chosen node along the same global axis.
        /// Call on the session's COM apartment. Both result reads use the captured Output binding and preserve native units and signs.
        /// Use the individual sliding-result queries for single values, or <see cref="SlotAnalysis.CheckState"/> for values already available.
        /// This operation evaluates results without changing the model or running analysis.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="slot"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A number is nonpositive, a tolerance is invalid, or the state is undefined.</exception>
        /// <exception cref="ArgumentException">The assumed engaged stop is absent.</exception>
        /// <exception cref="InvalidOperationException">The binding, response, result data or contact calculation is invalid.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A result query failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A native result query is unavailable.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.Y;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(17, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.1));
        /// var state = StaadPro.Interop.Models.Support.SlotContactState.Open;
        /// var check = wrapper.Output.CheckSlidingState(slot, state, 1, 1e-6, 1e-6);
        /// System.Console.WriteLine(check.IsAdmissible);
        /// </code></example>
        public SlotStateCheck CheckSlidingState(SlotSupport slot, SlotContactState state, int loadCaseId,
            double displacementTolerance, double forceTolerance, int? reactionNodeId = null)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            if (loadCaseId <= 0)
                throw new ArgumentOutOfRangeException(nameof(loadCaseId));
            if (reactionNodeId <= 0)
                throw new ArgumentOutOfRangeException(nameof(reactionNodeId));
            SlotAnalysis.ValidateTolerances(displacementTolerance, forceTolerance);
            if (state != SlotContactState.Open)
                slot.GetContactStop(state);

            int axis = (int)slot.Axis;
            int node = slot.OpenSupport.Node;
            return queries.WithBinding(_ =>
            {
                double displacement = queries.ReadDisplacements(node, loadCaseId)[axis];
                double reaction = queries.ReadReactions(reactionNodeId ?? node, loadCaseId)[axis];
                return SlotAnalysis.CheckState(slot, state, displacement, reaction, displacementTolerance, forceTolerance);
            });
        }

        /// <summary>Retrieves the six global support-reaction components at one node.</summary>
        /// <param name="nodeId">Positive supported-node number in the acquired model.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and an immutable FX/FY/FZ/MX/MY/MZ reaction snapshot. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Reactions retain native global axes, force/moment units and signs. They are not negated into actions applied by the support. A six-Double output is required on success. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetSupportReactions(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<ForceComponents> GetSupportReactions(int nodeId, int loadCaseId) =>
            queries.GetSupportReactions(nodeId, loadCaseId);

        /// <summary>Retrieves six local member-end actions for one member end and load case.</summary>
        /// <param name="memberId">Positive native analytical member number.</param>
        /// <param name="memberEnd">Start (native 0) or End (native 1).</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and an owned FX/FY/FZ/MX/MY/MZ local action snapshot, with requested member/case/end identity. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Calls GetMemberEndForces once with native end 0 or 1 and the final local-coordinate flag 0. No face/sign reversal, offset transfer or global conversion is performed. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForces(17, MemberEnd.Start, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<ForceComponents> GetMemberEndForces(int memberId, MemberEnd memberEnd, int loadCaseId) =>
            queries.GetMemberEndForces(memberId, memberEnd, loadCaseId);

        /// <summary>Retrieves applied-load and reaction totals for a static-check observation.</summary>
        /// <param name="loadCaseId">Positive native load-case number for the static-check totals.</param>
        /// <returns>Status and two independently validated six-component snapshots, Forces and Reactions. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Both buffers must be completely written and finite before data is published. Native signs and reference-point conventions are retained; no assumed residual or equilibrium check is computed. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetStaticCheckResult(1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Forces.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<StaticCheckResult> GetStaticCheckResult(int loadCaseId) =>
            queries.GetStaticCheckResult(loadCaseId);

        /// <summary>Retrieves eight plate-center stress and moment-per-width components.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and named stress/moment groups copied from SQX/SQY/MX/MY/MXY/SX/SY/SXY. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Uses one GetAllPlateCenterStressesAndMoments call, not several independent queries. Components remain in plate-local axes; stress and moment-per-width dimensions are kept separate. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterStressesAndMoments(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Forces.Sx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterStressesAndMoments> GetPlateCenterStressesAndMoments(int plateId, int loadCaseId) =>
            queries.GetPlateCenterStressesAndMoments(plateId, loadCaseId);

        /// <summary>Retrieves top and bottom maximum/minimum normal principal stresses.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and four named stresses in top-maximum, top-minimum, bottom-maximum, bottom-minimum order. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>All four native scalar outputs must be written and finite after native success. Surface identity and native stress units are retained. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterNormalPrincipalStresses(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.MaximumTop);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlatePrincipalStresses> GetPlateCenterNormalPrincipalStresses(int plateId, int loadCaseId) =>
            queries.GetPlateCenterNormalPrincipalStresses(plateId, loadCaseId);

        /// <summary>Retrieves the five plate-center stress components returned by GetAllPlateCenterForces.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and named SQX/SQY/SX/SY/SXY stresses. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Despite the native function and source model names, these are plate-local stresses, not concentrated force-vector components. The five-Double buffer is validated and copied. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterForces(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Sx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterForces> GetPlateCenterForces(int plateId, int loadCaseId) =>
            queries.GetPlateCenterForces(plateId, loadCaseId);

        /// <summary>Retrieves local plate-center moments per unit width.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and named MX/MY/MXY values in native moment-per-width units. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Forwards GetAllPlateCenterMoments once using a three-Double buffer. Does not convert these values to concentrated nodal moments. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterMoments(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Mx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterMoments> GetPlateCenterMoments(int plateId, int loadCaseId) =>
            queries.GetPlateCenterMoments(plateId, loadCaseId);

        /// <summary>Retrieves six principal/shear stresses and two principal directions using the combined-buffer API.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and top/bottom maximum, minimum, maximum-shear stresses followed by top/bottom principal angles. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Initializes eight Double values as shown by the installed VBA example; the parameter prose says float. Accepts a returned Single or Double SAFEARRAY. Native angular units are preserved. No automatic retry through the separate-buffer API occurs. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterPrincipalStressesAndAngles(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.AngleTop);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlatePrincipalStressesAndAngles> GetPlateCenterPrincipalStressesAndAngles(int plateId, int loadCaseId) =>
            queries.GetPlateCenterPrincipalStressesAndAngles(plateId, loadCaseId);

        /// <summary>Retrieves principal stresses and directions using the explicit separate-buffer native API.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and the same named eight-value payload as the combined-buffer method. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Calls GetAllPlateCenterPrincipalStressesAndAnglesEx once with six-stress and two-angle Double buffers as shown in the installed VBA example, accepting returned Single or Double arrays. Both outputs must validate. This is an explicit alternative, not a failure fallback. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterPrincipalStressesAndAnglesEx(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.AngleTop);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlatePrincipalStressesAndAngles> GetPlateCenterPrincipalStressesAndAnglesEx(int plateId, int loadCaseId) =>
            queries.GetPlateCenterPrincipalStressesAndAnglesEx(plateId, loadCaseId);

        /// <summary>Retrieves top and bottom Von Mises stresses at a plate center.</summary>
        /// <param name="plateId">Positive native plate element number.</param>
        /// <param name="loadCaseId">Positive native result load-case number.</param>
        /// <returns>Status and named Top/Bottom stress values, preserving native units and surface order. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Both scalar outputs must be written and finite on native success. No averaging, sign change or stress-unit conversion is applied. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCenterVonMisesStresses(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Top);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterVonMises> GetPlateCenterVonMisesStresses(int plateId, int loadCaseId) =>
            queries.GetPlateCenterVonMisesStresses(plateId, loadCaseId);

        /// <summary>Retrieves the steel-design section name reported for one member.</summary>
        /// <param name="memberId">Positive native member number whose design result is requested.</param>
        /// <returns>Success with exact nonempty native text, or NotFound when STAAD returns an empty string. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Does not substitute the assigned section, trim the reported name or infer that design passed. A null/non-string native response is malformed and throws. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberDesignSectionName(17);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<string> GetMemberDesignSectionName(int memberId) =>
            queries.GetMemberDesignSectionName(memberId);

        /// <summary>Retrieves the critical steel-design utilization ratio for one member.</summary>
        /// <param name="memberId">Positive native analytical member number.</param>
        /// <returns>Success with a finite nonnegative ratio; MemberNotDesigned for -999, AnalysisNotPerformed for -1, or NativeFailure for native false. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Only a successful native call interprets sentinel outputs. Sentinels are never exposed as engineering ratios. A ratio above one is valid data, not a query failure. No beam entity is mutated and no design pass/fail is inferred. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">An identifier is nonpositive or memberEnd is undefined.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberSteelUtilizationRatio(17);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<double> GetMemberSteelUtilizationRatio(int memberId) =>
            queries.GetMemberSteelUtilizationRatio(memberId);

        /// <summary>Observes whether native buckling-analysis results are available.</summary>
        /// <returns>A successful Boolean observation; false means buckling results are unavailable. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>Uses IsBucklingAnalysisResultsAvailable. Accepts Boolean values or exact integer 0/1; unsupported numeric/status shapes throw. No buckling analysis is started. Calls are synchronous on the caller's COM apartment. Serialize model access; do not move the call to Task.Run.
        /// Common installed 2024–2026 contract; live marshaling, units and engineering behavior still require qualification for the acquired build.
        /// Wrapper input-unit caches do not certify Output units. This query does not activate a case, run analysis, save or mutate the model.</remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, the status is unsupported, or a successful response is malformed/unwritten/nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates.</exception>
        /// <example><code>var result = wrapper.Output.GetBucklingResultAvailability();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<bool> GetBucklingResultAvailability() =>
            queries.GetBucklingResultAvailability();

        #region Member, solid, modal and time-history observations

        /// <summary>Reads the complete single-block steel-design result packet for one analytical member.</summary>
        /// <param name="memberId">Positive analytical member ID; not a physical-member ID or a collection index.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Prefer this query when code, decision, governing case/station/clause/section, allowable ratio, FX/MY/MZ and slenderness are needed. GetMemberSteelUtilizationRatio returns only a ratio. PASS/FAIL text is classified explicitly; numeric, Boolean or other status variants are preserved as Unknown rather than guessed. The three unreturned FY/FZ/MX actions are unavailable and are never set to zero. Governing case IDs are not hydrated or activated. Native false takes precedence over any written outputs.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetMemberSteelDesignResults(17);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.DesignStatus);</code></example>
        public OutputQueryResult<MemberSteelDesignResults> GetMemberSteelDesignResults(int memberId) =>
            advanced.GetMemberSteelDesignResults(memberId);

        /// <summary>Counts the native eigen-buckling factors already extracted.</summary>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: This returns an actual integral count, not a success flag or a factor value. Zero is a valid count and does not prove that another result family is unavailable. GetBucklingResultAvailability observes availability; GetBucklingModeDisplacements retrieves one shape. No eigenanalysis is started.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetBucklingFactorCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<int> GetBucklingFactorCount() =>
            advanced.GetBucklingFactorCount();

        /// <summary>Reads all six native eigen-buckling mode-shape components at one node.</summary>
        /// <param name="nativeBucklingModeNumber">Nonnegative native eigen-buckling mode number/index, passed unchanged and not mapped to a dynamic mode.</param>
        /// <param name="nodeId">Positive native analytical node ID, not an array index.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for a buckling mode shape, not static displacement or a scalar buckling factor. The native mode number/index is passed unchanged; no zero/one-based conversion or count-derived remapping occurs. Six initialized Double slots are passed by reference and must be written on native 1/true success. Mode-shape normalization is not converted into physical static length/rotation units. Native numeric -1 is not accepted as this operation’s documented 1/0 flag.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetBucklingModeDisplacements(1, 11);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Translation);</code></example>
        public OutputQueryResult<ModeDisplacements> GetBucklingModeDisplacements(int nativeBucklingModeNumber, int nodeId) =>
            advanced.GetBucklingModeDisplacements(nativeBucklingModeNumber, nodeId);

        /// <summary>Reads the relative native X/Y/Z member translation at a specified station.</summary>
        /// <param name="memberId">Positive analytical member ID; not a physical-member ID or a collection index.</param>
        /// <param name="distanceFromStart">Finite nonnegative native station measured from the relevant member start. No fraction/length conversion occurs; member existence and upper station validity remain native decisions.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for the native relative translations described in local X/Y/Z order. GetAbsoluteMemberDisplacement invokes a different native operation whose prose is ambiguous; neither query applies a managed frame or offset transformation. This returns three translations, not six nodal translation/rotation values.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetRelativeMemberDisplacement(17, 0.5, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<Vector3D> GetRelativeMemberDisplacement(int memberId, double distanceFromStart, int loadCaseId) =>
            advanced.GetRelativeMemberDisplacement(memberId, distanceFromStart, loadCaseId);

        /// <summary>Reads the absolute-labelled native X/Y/Z member translation at a specified station.</summary>
        /// <param name="memberId">Positive analytical member ID; not a physical-member ID or a collection index.</param>
        /// <param name="distanceFromStart">Finite nonnegative native station measured from the relevant member start. No fraction/length conversion occurs; member existence and upper station validity remain native decisions.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Calls the native AbsTrans operation, separately from GetRelativeMemberDisplacement. The installed name says absolute while its prose repeats relative; the result preserves native X/Y/Z slots and does not certify an absolute/relative transformation. No offset transfer, basis reconstruction, rotation, length-fraction conversion or zero substitution is applied.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetAbsoluteMemberDisplacement(17, 0.5, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<Vector3D> GetAbsoluteMemberDisplacement(int memberId, double distanceFromStart, int loadCaseId) =>
            advanced.GetAbsoluteMemberDisplacement(memberId, distanceFromStart, loadCaseId);

        /// <summary>Reads six physical-member end actions in explicitly selected native local/global axes.</summary>
        /// <param name="physicalMemberId">Positive native physical-member ID. Analytical member IDs are not interchangeable with this identity.</param>
        /// <param name="memberEnd">Existing MemberEnd.Start (native 0) or MemberEnd.End (native 1), interpreted for the physical-member incidence.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <param name="coordinateSystem">Local=0 or Global=1 for this native physical-member force query. No managed rotation is applied.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for physical-member IDs and native physical start/end incidence. GetMemberEndForces takes analytical member IDs. MemberEnd.Start/End map to native 0/1; ResultCoordinateSystem.Local/Global map independently to 0/1 and do not reuse the oppositely numbered offset enum. Physical incidence reordering may change signs; no managed reordering, rotation or sign correction is applied. FX/FY/FZ retain force units and MX/MY/MZ force-times-length units.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetPhysicalMemberEndForces(7, MemberEnd.Start, 1, ResultCoordinateSystem.Local);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx);</code></example>
        public OutputQueryResult<ForceComponents> GetPhysicalMemberEndForces(int physicalMemberId, MemberEnd memberEnd, int loadCaseId, ResultCoordinateSystem coordinateSystem = ResultCoordinateSystem.Local) =>
            advanced.GetPhysicalMemberEndForces(physicalMemberId, memberEnd, loadCaseId, coordinateSystem);

        /// <summary>Reads signed axial-force minimum/maximum values and both native stations.</summary>
        /// <param name="memberId">Positive analytical member ID; not a physical-member ID or a collection index.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Unlike GetMemberForcesAtDistance, this requests native extrema over the member. Values are not absolute extrema, sorted envelopes across load cases or recalculated forces. Minimum must not exceed maximum; both written stations must be nonnegative. Positions retain native length units from the analytical start.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetMemberAxialForceExtrema(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.MinimumValue);</code></example>
        public OutputQueryResult<MemberForceExtrema> GetMemberAxialForceExtrema(int memberId, int loadCaseId) =>
            advanced.GetMemberAxialForceExtrema(memberId, loadCaseId);

        /// <summary>Reads six local section actions at a specified analytical member station.</summary>
        /// <param name="memberId">Positive analytical member ID; not a physical-member ID or a collection index.</param>
        /// <param name="distanceFromStart">Finite nonnegative native station measured from the relevant member start. No fraction/length conversion occurs; member existence and upper station validity remain native decisions.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: This returns FX/FY/FZ/MX/MY/MZ at a native distance from the analytical start. GetPhysicalMemberForcesAtDistance uses physical-member identity and total physical length. It is not an end-action sign conversion, result envelope or normalized eigenmode. Station zero is allowed; member membership and upper station validity remain native decisions. No implicit length-fraction conversion, unit scaling or geometry hydration occurs.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetMemberForcesAtDistance(17, 0.5, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx);</code></example>
        public OutputQueryResult<ForceComponents> GetMemberForcesAtDistance(int memberId, double distanceFromStart, int loadCaseId) =>
            advanced.GetMemberForcesAtDistance(memberId, distanceFromStart, loadCaseId);

        /// <summary>Reads six local section actions at a specified physical member station.</summary>
        /// <param name="physicalMemberId">Positive native physical-member ID. Analytical member IDs are not interchangeable with this identity.</param>
        /// <param name="distanceFromStart">Finite nonnegative native station measured from the relevant member start. No fraction/length conversion occurs; member existence and upper station validity remain native decisions.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: This returns FX/FY/FZ/MX/MY/MZ at a native distance from the physical start. GetMemberForcesAtDistance uses analytical member identity; IDs are not interchangeable. It is not an end-action sign conversion, result envelope or normalized eigenmode. Station zero is allowed; member membership and upper station validity remain native decisions. No implicit length-fraction conversion, unit scaling or geometry hydration occurs.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetPhysicalMemberForcesAtDistance(17, 0.5, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx);</code></example>
        public OutputQueryResult<ForceComponents> GetPhysicalMemberForcesAtDistance(int physicalMemberId, double distanceFromStart, int loadCaseId) =>
            advanced.GetPhysicalMemberForcesAtDistance(physicalMemberId, distanceFromStart, loadCaseId);

        /// <summary>Reads the two native Y/Z deflection outputs at one analytical member station.</summary>
        /// <param name="memberId">Positive analytical member ID; not a physical-member ID or a collection index.</param>
        /// <param name="distanceFromStart">Finite nonnegative native station measured from the relevant member start. No fraction/length conversion occurs; member existence and upper station validity remain native decisions.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Choose this for the two-output native deflection operation; GetRelativeMemberDisplacement and GetAbsoluteMemberDisplacement return three translation slots through different functions. The help does not fully establish the Y/Z frame or absolute/relative convention, so NativeY/NativeZ preserve slot identity without asserting a transformation. No missing X value or rotations are invented.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetMemberDeflectionAtDistance(17, 0.5, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.NativeY);</code></example>
        public OutputQueryResult<MemberDeflection> GetMemberDeflectionAtDistance(int memberId, double distanceFromStart, int loadCaseId) =>
            advanced.GetMemberDeflectionAtDistance(memberId, distanceFromStart, loadCaseId);

        /// <summary>Reads native ELASTIC MAT influence areas corresponding to an explicit support-node selection.</summary>
        /// <param name="supportNodeIds">Non-null one-pass selection of positive support-node IDs. Order and duplicates are preserved. Empty input is valid; native ELASTIC MAT/BASE PRESSURE prerequisites remain the caller’s responsibility.</param>
        /// <param name="maximumResults">Maximum support-node selection size, from 1 through 100000. Input beyond this bound is rejected before native access.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for YZ/ZX/XY influence areas, not base pressures or Load floor influence areas. Input is snapshotted once with a bounded selection; order and duplicates are retained. Empty input returns an owned empty result without native result calls. Exported metadata passes initialized arrays by value, so every applicable Double slot must be written in place. Native integer 0 means success; -107/-108 mean buffer failure. Actual Boolean acknowledgements are interpreted separately, never converted to an integer zero. Changed node correspondence rejects mixed data. Areas retain native length-squared units.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetMatInfluenceAreas(new[] { 11, 12, 11 });
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);</code></example>
        public OutputQueryResult<IReadOnlyList<MatInfluenceArea>> GetMatInfluenceAreas(IEnumerable<int> supportNodeIds, int maximumResults = 100000) =>
            advanced.GetMatInfluenceAreas(supportNodeIds, maximumResults);

        /// <summary>Reads signed base pressures for explicitly ordered support nodes and one result case.</summary>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <param name="supportNodeIds">Non-null one-pass selection of positive support-node IDs. Order and duplicates are preserved. Empty input is valid; native ELASTIC MAT/BASE PRESSURE prerequisites remain the caller’s responsibility.</param>
        /// <param name="maximumResults">Maximum support-node selection size, from 1 through 100000. Input beyond this bound is rejected before native access.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Requires native BASE PRESSURE results; it does not calculate contact pressure from support reactions or ELASTIC MAT influence areas. Native YZ/ZX/XY arrays correspond to global X/Y/Z pressure components in force-per-area units. The Boolean-success contract differs from GetMatInfluenceAreas integer-zero success. Bounded one-pass input snapshots preserve duplicates/order, validate written fixed-size arrays and reject changed node correspondence. Empty input returns an owned empty result without native retrieval.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetBasePressures(1, new[] { 11, 12 });
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);</code></example>
        public OutputQueryResult<IReadOnlyList<NodeBasePressure>> GetBasePressures(int loadCaseId, IEnumerable<int> supportNodeIds, int maximumResults = 100000) =>
            advanced.GetBasePressures(loadCaseId, supportNodeIds, maximumResults);

        /// <summary>Reads SXX/SYY/SZZ normal stresses at an explicitly identified native solid corner.</summary>
        /// <param name="solidId">Positive native solid-element ID; not a plate or analytical member ID.</param>
        /// <param name="nativeCornerIndex">Nonnegative native solid-corner selector, passed unchanged. No analytical node-ID mapping, zero/one rebasing or center sentinel is supplied.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for solid elements, not plate-center stresses. The nonnegative native corner selector is passed unchanged; it is not an analytical node ID and no zero/one-based corner mapping or center sentinel is invented. Named component ordering follows the native output slots; no principal transformation is performed. All three native stress values must be written and finite on success. Native result stress units and signs are preserved.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetSolidNormalStresses(101, 1, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<SolidNormalStresses> GetSolidNormalStresses(int solidId, int nativeCornerIndex, int loadCaseId) =>
            advanced.GetSolidNormalStresses(solidId, nativeCornerIndex, loadCaseId);

        /// <summary>Reads SXY/SYZ/SZX shear stresses at an explicitly identified native solid corner.</summary>
        /// <param name="solidId">Positive native solid-element ID; not a plate or analytical member ID.</param>
        /// <param name="nativeCornerIndex">Nonnegative native solid-corner selector, passed unchanged. No analytical node-ID mapping, zero/one rebasing or center sentinel is supplied.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for solid elements, not plate-center stresses. The nonnegative native corner selector is passed unchanged; it is not an analytical node ID and no zero/one-based corner mapping or center sentinel is invented. Named component ordering follows the native output slots; no principal transformation is performed. All three native stress values must be written and finite on success. Native result stress units and signs are preserved.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetSolidShearStresses(101, 1, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<SolidShearStresses> GetSolidShearStresses(int solidId, int nativeCornerIndex, int loadCaseId) =>
            advanced.GetSolidShearStresses(solidId, nativeCornerIndex, loadCaseId);

        /// <summary>Reads three native principal-stress slots at an explicitly identified native solid corner.</summary>
        /// <param name="solidId">Positive native solid-element ID; not a plate or analytical member ID.</param>
        /// <param name="nativeCornerIndex">Nonnegative native solid-corner selector, passed unchanged. No analytical node-ID mapping, zero/one rebasing or center sentinel is supplied.</param>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for solid elements, not plate-center stresses. The nonnegative native corner selector is passed unchanged; it is not an analytical node ID and no zero/one-based corner mapping or center sentinel is invented. The help repeats S1 labels, so FirstNativeValue/SecondNativeValue/ThirdNativeValue retain native slot order without sorting or claiming descending S1/S2/S3. All three native stress values must be written and finite on success. Native result stress units and signs are preserved.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetSolidPrincipalStresses(101, 1, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<SolidPrincipalStresses> GetSolidPrincipalStresses(int solidId, int nativeCornerIndex, int loadCaseId) =>
            advanced.GetSolidPrincipalStresses(solidId, nativeCornerIndex, loadCaseId);

        /// <summary>Reads the native nonlinear load-step value for one result load case.</summary>
        /// <param name="loadCaseId">Positive native result load-case number. No activation is performed; suitability is determined by STAAD.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: The return is numeric data, not a Boolean flag or a certified step count/index range. Nonnegative finite values are preserved without rounding. Native -1 is NativeFailure, -8002 NotFound and -9911 ResultsUnavailable. No arbitrary nonzero success rule is used. This does not retrieve nonlinear node displacements or activate a load step.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetNonlinearLoadStep(1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<double> GetNonlinearLoadStep(int loadCaseId) =>
            advanced.GetNonlinearLoadStep(loadCaseId);

        /// <summary>Counts the native steel-design parameter blocks in the applicable result context.</summary>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: The reviewed help limits multiple-block extraction to AISC 360-16. GetMultipleSteelDesignResultAvailability observes that capability separately. Zero is a valid count; it is not a fabricated successful design result or a Boolean false. No block names, governing blocks, design changes or results freshness are inferred.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetSteelDesignParameterBlockCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<int> GetSteelDesignParameterBlockCount() =>
            advanced.GetSteelDesignParameterBlockCount();

        /// <summary>Counts modes already extracted by native dynamic analysis.</summary>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: This is an integral mode count, not buckling-factor count or a success flag. Zero remains valid data. It does not establish mode numbering, result normalization or whether the modal set is current. No dynamic analysis is started.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetExtractedModeCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<int> GetExtractedModeCount() =>
            advanced.GetExtractedModeCount();

        /// <summary>Reads the native frequency in Hz for an explicitly identified dynamic mode.</summary>
        /// <param name="nativeModeNumber">Nonnegative native dynamic-mode number/index, passed unchanged. The native result context decides validity; no zero/one-based conversion is inferred.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for modal frequency, not a buckling eigenvalue or time-history interval. The nonnegative native mode number/index is passed unchanged and is not rebased from a managed index. Zero frequency is retained when native success reports it; negative or unwritten/nonfinite frequency is rejected. No cycles/radians conversion occurs.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetModeFrequency(1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<double> GetModeFrequency(int nativeModeNumber) =>
            advanced.GetModeFrequency(nativeModeNumber);

        /// <summary>Reads six dynamic eigenmode shape components at an analytical node.</summary>
        /// <param name="nativeModeNumber">Nonnegative native dynamic-mode number/index, passed unchanged. The native result context decides validity; no zero/one-based conversion is inferred.</param>
        /// <param name="nodeId">Positive native analytical node ID, not an array index.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for a dynamic modal shape; GetBucklingModeDisplacements queries a different mode family and GetNodeDisplacements retrieves load-case responses. The native mode number/index is passed unchanged. Exported metadata takes the six-element initialized array by value, so all applicable slots must be written in place. Native normalization is not rescaled into physical static displacement and no rotations are invented.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetModalNodeDisplacements(1, 11);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Translation);</code></example>
        public OutputQueryResult<ModeDisplacements> GetModalNodeDisplacements(int nativeModeNumber, int nodeId) =>
            advanced.GetModalNodeDisplacements(nativeModeNumber, nodeId);

        /// <summary>Reads native X/Y/Z mass participation factors for an explicit dynamic mode.</summary>
        /// <param name="nativeModeNumber">Nonnegative native dynamic-mode number/index, passed unchanged. The native result context decides validity; no zero/one-based conversion is inferred.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for one mode, not missing-mass factors, cumulative participation or a load-case force result. The native mode number/index is passed unchanged. All three scalar slots must be written and finite. Fraction-versus-percentage and eigenvector normalization are not inferred; no factors are rescaled or summed.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetModalMassParticipationFactors(1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Factors);</code></example>
        public OutputQueryResult<ModalMassParticipation> GetModalMassParticipationFactors(int nativeModeNumber) =>
            advanced.GetModalMassParticipationFactors(nativeModeNumber);

        /// <summary>Reads native time-history response-sample count and integration interval.</summary>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Unlike a Boolean availability query, this returns a sample count plus an interval in seconds. Native 0 means ResultsUnavailable and -1 NativeFailure; a positive count requires a positive finite interval. The first response is at time zero and the last at (count-1)*interval; no extra endpoint is invented. It does not run integration or certify result freshness.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetTimeHistoryIntegrationInfo();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.SampleCount);</code></example>
        public OutputQueryResult<TimeHistoryIntegrationInfo> GetTimeHistoryIntegrationInfo() =>
            advanced.GetTimeHistoryIntegrationInfo();

        /// <summary>Reads a native time-history response at one bounded time.</summary>
        /// <param name="nodeId">Positive native analytical node ID, not an array index.</param>
        /// <param name="degreeOfFreedom">A defined translational or rotational response DOF, mapping exactly to native selectors 1 through 6.</param>
        /// <param name="responseKind">Displacement=0, Velocity=1 or Acceleration=2. Units depend on the requested translational/rotational DOF.</param>
        /// <param name="timeSeconds">Finite nonnegative time in seconds within the observed native integration-sample bounds.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: GetTimeHistoryResponse retrieves the full integration series. The reserved native load-case argument is always internal zero; no caller case is activated. The native response DOF/kind selects translational or rotational displacement/velocity/acceleration units. Integration metadata is read before/after; requested time must lie in 0..(count-1)*interval. Native 1/true succeeds, 0/false means ResultsUnavailable and integer -1 means NativeFailure, never VARIANT_TRUE. Native interpolation, if any, is not reproduced in managed code. Changed integration metadata returns StateChanged with no sample.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetTimeHistoryResponseAtTime(11, ResponseDegreeOfFreedom.TranslationX, TimeHistoryResponseKind.Displacement, 0.0);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Value);</code></example>
        public OutputQueryResult<TimeHistorySample> GetTimeHistoryResponseAtTime(int nodeId, ResponseDegreeOfFreedom degreeOfFreedom, TimeHistoryResponseKind responseKind, double timeSeconds) =>
            advanced.GetTimeHistoryResponseAtTime(nodeId, degreeOfFreedom, responseKind, timeSeconds);

        /// <summary>Reads a bounded, owned native time-history response series.</summary>
        /// <param name="nodeId">Positive native analytical node ID, not an array index.</param>
        /// <param name="degreeOfFreedom">A defined translational or rotational response DOF, mapping exactly to native selectors 1 through 6.</param>
        /// <param name="responseKind">Displacement=0, Velocity=1 or Acceleration=2. Units depend on the requested translational/rotational DOF.</param>
        /// <param name="maximumSamples">Maximum allocated response samples, from 1 through 100000. A larger native count returns LimitExceeded without allocating or fetching the series.</param>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: Use for all integration samples rather than one requested time. The reserved native load-case argument stays internal zero. A checked integration count sizes the Double buffer; counts exceeding maximumSamples produce LimitExceeded before allocation or retrieval. Sample zero is at time zero; no extra final sample is added. Native 1/true succeeds, 0/false means ResultsUnavailable and integer -1 NativeFailure. Count/interval are rechecked after retrieval; StateChanged discards mixed data. Samples preserve signs and response-dependent native units; no smoothing, interpolation, differentiation or unit conversion occurs.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, native selector, enum, station, time or bounded selection is invalid; invalid input is rejected before result retrieval.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetTimeHistoryResponse(11, ResponseDegreeOfFreedom.TranslationX, TimeHistoryResponseKind.Displacement);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Samples.Count);</code></example>
        public OutputQueryResult<TimeHistorySeries> GetTimeHistoryResponse(int nodeId, ResponseDegreeOfFreedom degreeOfFreedom, TimeHistoryResponseKind responseKind, int maximumSamples = 100000) =>
            advanced.GetTimeHistoryResponse(nodeId, degreeOfFreedom, responseKind, maximumSamples);

        /// <summary>Observes native availability for multiple steel-design parameter-block extraction.</summary>
        /// <returns>A named status/data result. Inspect IsSuccessful before Data; native failure, unavailable results, changed state or managed limits expose no payload. Actual Boolean and integral return evidence remain distinct.</returns>
        /// <remarks><para>When to use: This is distinct from general analysis or buckling availability. The reviewed contract identifies AISC 360-16 as the applicable design context. A successful observation with Data=false is valid data, not a query failure. Native Boolean or integral 0/1 is accepted; an integral -1 is not borrowed as success. No design code is changed and no multiple-block result packet is inferred.</para><para>Common reviewed 2024–2026 contract; no changed direction-code or displacement-layout policy is guessed. Calls execute synchronously on the caller’s established COM apartment under the shared expanded-query gate. Coordinate other query paths, adapters, raw access and external model edits. Reacquire wrapper.Output after refresh; captured binding identity is checked before and after the observation. Success requires applicable initialized outputs to be written, finite and correctly shaped. No case activation, analysis, save, retry, implicit unit conversion or engineering certification occurs. Wrapper input-unit caches do not prove Output units; live native qualification remains required.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed, or native output has an undocumented type/code, inconsistent shape/correspondence or unwritten/nonfinite applicable data.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native member.</exception>
        /// <example><code>var result = output.GetMultipleSteelDesignResultAvailability();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<bool> GetMultipleSteelDesignResultAvailability() =>
            advanced.GetMultipleSteelDesignResultAvailability();

        #endregion
        #region Steel-design parameter blocks and failure ratios

        /// <summary>Reads the native name of one zero-based steel-design parameter block.</summary>
        /// <param name="parameterBlockIndex">Nonnegative zero-based native design-parameter-block index. Count and block availability remain native result-context decisions.</param>
        /// <returns>A qualified status/data observation retaining actual native flag evidence and applicable member/block identity. Inspect IsSuccessful before Data; native failure has no payload.</returns>
        /// <remarks><para>When to use: Use this name with the parameter-block overloads of GetMemberSteelUtilizationRatio and GetMemberSteelDesignResults. GetSteelDesignParameterBlockCount is a count, not a last index. This query passes the nonnegative index unchanged; it does not enumerate blocks, select a design code, run design or verify that all blocks are supported. Native false is failure; unwritten or empty successful names are rejected rather than used as a default block.</para><para>Common reviewed 2024–2026 contract, implemented by the shared internal Output reader. Calls run synchronously on the caller’s established COM apartment under the existing expanded-query gate. Reacquire wrapper.Output after refresh; disposed or replaced captured receivers are rejected before and after work. Coordinate raw access and external edits separately. Native units, code/result context and text are retained without conversion. No analysis, design, save, mutation, automatic retry or live engineering certification occurs.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID/index/name is invalid; rejected before native invocation.</exception>
        /// <exception cref="System.InvalidOperationException">The receiver is stale/disposed, or successful native output has an unknown flag, invalid text/type, unwritten scalar or nonfinite/negative ratio.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = output.GetSteelDesignParameterBlockName(0);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<string> GetSteelDesignParameterBlockName(int parameterBlockIndex) =>
            advanced.GetSteelDesignParameterBlockName(parameterBlockIndex);

        /// <summary>Reads a member utilization ratio for one explicitly named steel-design parameter block.</summary>
        /// <param name="memberId">Positive native analytical member ID; not a physical member, design-block index or load-case number.</param>
        /// <param name="parameterBlockName">Exact nonblank native parameter-block name, without NUL characters. Case and surrounding whitespace are preserved; obtain it with GetSteelDesignParameterBlockName when discovering names.</param>
        /// <returns>A qualified status/data observation retaining actual native flag evidence and applicable member/block identity. Inspect IsSuccessful before Data; native failure has no payload.</returns>
        /// <remarks><para>When to use: Unlike the member-only overload, this calls the multiple-block native API and retains the exact requested ParameterBlockName in the result. The reviewed help describes AISC 360-16 multiple-design results; native availability and applicable code/context remain STAAD decisions. It does not select a block or take a maximum across blocks. Only finite nonnegative ratios are data; the single-block -999/-1 sentinels are not reused here. Native false takes precedence over any ratio buffer.</para><para>Common reviewed 2024–2026 contract, implemented by the shared internal Output reader. Calls run synchronously on the caller’s established COM apartment under the existing expanded-query gate. Reacquire wrapper.Output after refresh; disposed or replaced captured receivers are rejected before and after work. Coordinate raw access and external edits separately. Native units, code/result context and text are retained without conversion. No analysis, design, save, mutation, automatic retry or live engineering certification occurs.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID/index/name is invalid; rejected before native invocation.</exception>
        /// <exception cref="System.InvalidOperationException">The receiver is stale/disposed, or successful native output has an unknown flag, invalid text/type, unwritten scalar or nonfinite/negative ratio.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = output.GetMemberSteelUtilizationRatio(17, "PARAMETER 1");
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<double> GetMemberSteelUtilizationRatio(int memberId, string parameterBlockName) =>
            advanced.GetMemberSteelUtilizationRatio(memberId, parameterBlockName);

        /// <summary>Reads the native maximum utilization ratio for one member across available design parameter blocks.</summary>
        /// <param name="memberId">Positive native analytical member ID; not a physical member, design-block index or load-case number.</param>
        /// <returns>A qualified status/data observation retaining actual native flag evidence and applicable member/block identity. Inspect IsSuccessful before Data; native failure has no payload.</returns>
        /// <remarks><para>When to use: Choose this to ask STAAD for its maximum across parameter blocks, rather than the member-only or explicitly named-block ratio query. The native output does not identify a governing block, so ParameterBlockName is null and no identity is guessed. A finite nonnegative ratio is required on native true; it is not converted to PASS/FAIL and no managed envelope, single-block sentinel interpretation or design execution occurs.</para><para>Common reviewed 2024–2026 contract, implemented by the shared internal Output reader. Calls run synchronously on the caller’s established COM apartment under the existing expanded-query gate. Reacquire wrapper.Output after refresh; disposed or replaced captured receivers are rejected before and after work. Coordinate raw access and external edits separately. Native units, code/result context and text are retained without conversion. No analysis, design, save, mutation, automatic retry or live engineering certification occurs.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID/index/name is invalid; rejected before native invocation.</exception>
        /// <exception cref="System.InvalidOperationException">The receiver is stale/disposed, or successful native output has an unknown flag, invalid text/type, unwritten scalar or nonfinite/negative ratio.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = output.GetMaximumMemberSteelUtilizationRatio(17);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<double> GetMaximumMemberSteelUtilizationRatio(int memberId) =>
            advanced.GetMaximumMemberSteelUtilizationRatio(memberId);

        /// <summary>Reads the named parameter-block steel-design packet for one analytical member.</summary>
        /// <param name="memberId">Positive native analytical member ID; not a physical member, design-block index or load-case number.</param>
        /// <param name="parameterBlockName">Exact nonblank native parameter-block name, without NUL characters. Case and surrounding whitespace are preserved; obtain it with GetSteelDesignParameterBlockName when discovering names.</param>
        /// <returns>A qualified status/data observation retaining actual native flag evidence and applicable member/block identity. Inspect IsSuccessful before Data; native failure has no payload.</returns>
        /// <remarks><para>When to use: Unlike GetMemberSteelDesignResults(memberId), this native packet supplies code, PASS/FAIL text, critical/allowable ratios, critical load case, clause and section for an explicit block. It supplies no critical station, FX/MY/MZ or slenderness; those fields are absent from ParameterBlockSteelDesignResults, never synthesized as zero. PASS/FAIL text is classified explicitly; other written text remains Unknown. Exact requested block and native status text are preserved. Native false prevents publication of any packet; no block selection, case activation or design is performed.</para><para>Common reviewed 2024–2026 contract, implemented by the shared internal Output reader. Calls run synchronously on the caller’s established COM apartment under the existing expanded-query gate. Reacquire wrapper.Output after refresh; disposed or replaced captured receivers are rejected before and after work. Coordinate raw access and external edits separately. Native units, code/result context and text are retained without conversion. No analysis, design, save, mutation, automatic retry or live engineering certification occurs.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID/index/name is invalid; rejected before native invocation.</exception>
        /// <exception cref="System.InvalidOperationException">The receiver is stale/disposed, or successful native output has an unknown flag, invalid text/type, unwritten scalar or nonfinite/negative ratio.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = output.GetMemberSteelDesignResults(17, "PARAMETER 1");
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.DesignStatus);</code></example>
        public OutputQueryResult<ParameterBlockSteelDesignResults> GetMemberSteelDesignResults(int memberId, string parameterBlockName) =>
            advanced.GetMemberSteelDesignResults(memberId, parameterBlockName);

        /// <summary>Reads the native model-wide minimum steel-design failure ratio.</summary>
        /// <returns>A qualified status/data observation retaining actual native flag evidence and applicable member/block identity. Inspect IsSuccessful before Data; native failure has no payload.</returns>
        /// <remarks><para>When to use: This function has no member ID or parameter-block input. It is a model-wide native failure-ratio observation, not the minimum utilization of a requested member or a managed envelope. GetMaximumSteelDesignFailureRatio is a separate observation with its own success flag; the two are not combined into an allegedly atomic range. Native false means failure or unavailable data without proving the absence of failing members. A finite nonnegative ratio is required on native success.</para><para>Common reviewed 2024–2026 contract, implemented by the shared internal Output reader. Calls run synchronously on the caller’s established COM apartment under the existing expanded-query gate. Reacquire wrapper.Output after refresh; disposed or replaced captured receivers are rejected before and after work. Coordinate raw access and external edits separately. Native units, code/result context and text are retained without conversion. No analysis, design, save, mutation, automatic retry or live engineering certification occurs.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The receiver is stale/disposed, or successful native output has an unknown flag, invalid text/type, unwritten scalar or nonfinite/negative ratio.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = output.GetMinimumSteelDesignFailureRatio();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<double> GetMinimumSteelDesignFailureRatio() =>
            advanced.GetMinimumSteelDesignFailureRatio();

        /// <summary>Reads the native model-wide maximum steel-design failure ratio.</summary>
        /// <returns>A qualified status/data observation retaining actual native flag evidence and applicable member/block identity. Inspect IsSuccessful before Data; native failure has no payload.</returns>
        /// <remarks><para>When to use: This function has no member ID or parameter-block input. It is independent from GetMinimumSteelDesignFailureRatio and from GetMaximumMemberSteelUtilizationRatio, which targets a member across blocks. No governing member/block is returned or invented. Native false prevents consumption of its output; the method does not infer failure thresholds, result freshness or an engineering PASS/FAIL decision.</para><para>Common reviewed 2024–2026 contract, implemented by the shared internal Output reader. Calls run synchronously on the caller’s established COM apartment under the existing expanded-query gate. Reacquire wrapper.Output after refresh; disposed or replaced captured receivers are rejected before and after work. Coordinate raw access and external edits separately. Native units, code/result context and text are retained without conversion. No analysis, design, save, mutation, automatic retry or live engineering certification occurs.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The receiver is stale/disposed, or successful native output has an unknown flag, invalid text/type, unwritten scalar or nonfinite/negative ratio.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retry.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = output.GetMaximumSteelDesignFailureRatio();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public OutputQueryResult<double> GetMaximumSteelDesignFailureRatio() =>
            advanced.GetMaximumSteelDesignFailureRatio();

        #endregion

        #region Managed result workflows

        /// <summary>Retrieves a beam design packet and resolves its governing case from supplied metadata.</summary>
        /// <param name="beam">Caller-owned beam with a positive ID; geometry is required only for offset workflows.</param>
        /// <param name="loadCases">Non-null case metadata selection of at most 100000 items with positive IDs, valid families/types and no conflicting metadata for a shared number.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
        /// var result = wrapper.Output.GetSteelDesignResultsForBeam(beam, loadCases);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<BeamSteelDesignResults> GetSteelDesignResultsForBeam(Beam beam, IEnumerable<ILoadCase> loadCases) =>
            workflows.GetSteelDesignResultsForBeam(beam, loadCases);

        /// <summary>Retrieves a beam design packet using case metadata discovered from this wrapper.</summary>
        /// <param name="load">This acquired wrapper's current Load adapter, used to discover primary and combination case metadata.</param>
        /// <param name="beam">Caller-owned beam with a positive ID; geometry is required only for offset workflows.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Discovers primary and combination cases through the current Load adapter; reference cases are not governing design cases here. Pass this wrapper's Load adapter, not one acquired from a different model. Supplied-metadata overloads avoid discovery calls. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
        /// var result = wrapper.Output.GetSteelDesignResultsForBeam(wrapper.Load, beam);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<BeamSteelDesignResults> GetSteelDesignResultsForBeam(IOSLoad load, Beam beam) =>
            workflows.GetSteelDesignResultsForBeam(load, beam);

        /// <summary>Retrieves independently qualified design packets for a beam selection.</summary>
        /// <param name="beams">Non-null selection, at most 100000 beams, one positive unique member ID per beam; enumerated once before dispatch.</param>
        /// <param name="loadCases">Non-null case metadata selection of at most 100000 items with positive IDs, valid families/types and no conflicting metadata for a shared number.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Selection is enumerated once before dispatch, retains order, and rejects duplicate member IDs. Ordinary native failures remain individual results; transport or malformed-data exceptions abort the operation. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
        /// var result = wrapper.Output.GetSteelDesignResultsForBeams(new[] { beam }, loadCases);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<BeamSteelDesignResults> GetSteelDesignResultsForBeams(IEnumerable<Beam> beams, IEnumerable<ILoadCase> loadCases) =>
            workflows.GetSteelDesignResultsForBeams(beams, loadCases);

        /// <summary>Retrieves beam design packets after discovering governing-case metadata once.</summary>
        /// <param name="load">This acquired wrapper's current Load adapter, used to discover primary and combination case metadata.</param>
        /// <param name="beams">Non-null selection, at most 100000 beams, one positive unique member ID per beam; enumerated once before dispatch.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Uses the existing complete native steel-design packet, preserving the raw design decision and unavailable action components. Unlike GetMemberSteelDesignResults(int), this resolves governing case metadata and retains the caller Beam. A native success whose governing case is absent returns MetadataUnavailable without Data. Conflicting metadata for the same case number is rejected; duplicate identical metadata is accepted. Cases must belong to this model and the numeric case identities must be unambiguous. Discovers primary/combination cases once per nonempty selection using this wrapper's current Load adapter. Empty selections perform no native discovery. Duplicate member IDs are rejected. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
        /// var result = wrapper.Output.GetSteelDesignResultsForBeams(wrapper.Load, new[] { beam });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<BeamSteelDesignResults> GetSteelDesignResultsForBeams(IOSLoad load, IEnumerable<Beam> beams) =>
            workflows.GetSteelDesignResultsForBeams(load, beams);

        /// <summary>Retrieves per-member utilization observations without changing the supplied beams.</summary>
        /// <param name="beams">Non-null selection, at most 100000 beams, one positive unique member ID per beam; enumerated once before dispatch.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Unlike PopulateMemberSteelUtilizationRatios, this only reads. Snapshots the set once in its enumeration order; distinct beam objects with the same member ID are rejected. Retains each query's status and member identity, including failures. Ratios are dimensionless. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
        /// var result = wrapper.Output.GetMemberSteelUtilizationRatios(new HashSet&lt;Beam&gt; { beam });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<double> GetMemberSteelUtilizationRatios(HashSet<Beam> beams) =>
            workflows.GetMemberSteelUtilizationRatios(beams);

        /// <summary>Stages utilization observations and applies them to caller beams only after all reads succeed.</summary>
        /// <param name="beams">Non-null selection, at most 100000 beams, one positive unique member ID per beam; enumerated once before dispatch.</param>
        /// <returns>Staged per-beam query statuses and whether the managed cache assignment phase completed. Inspect IsSuccessful and WasApplied.</returns>
        /// <remarks>Unlike GetMemberSteelUtilizationRatios, this updates the caller-owned Beam.UtilizationRatio caches, never the STAAD model. Any ordinary failed query prevents all managed assignments. Empty selections apply nothing. Successful native reads are staged before assignment; an exception from a property setter, notification handler or lifetime check can interrupt assignment after earlier beams were updated. This is not an atomic rollback transaction. Prior cache values do not certify current design results. Ratios are dimensionless. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead") };
        /// var result = wrapper.Output.PopulateMemberSteelUtilizationRatios(new HashSet&lt;Beam&gt; { beam });
        /// System.Console.WriteLine(result.IsSuccessful);
        /// System.Console.WriteLine(result.WasApplied);</code></example>
        public OutputPopulationResult PopulateMemberSteelUtilizationRatios(HashSet<Beam> beams) =>
            workflows.PopulateMemberSteelUtilizationRatios(beams);

        /// <include file="../../Documentation/ApiMembers.xml" path="doc/members/member[@name='IOSOutput.GetGoverningMember']/*" />
        public Member GetGoverningMember(PhysicalMemberIdentificationResult pmiResult, bool ratiosPopulated = false) =>
            workflows.GetGoverningMember(pmiResult, ratiosPopulated);

        /// <summary>Retrieves identified analytical member-end actions in native local axes.</summary>
        /// <param name="loadCaseTitle">Caller-supplied case label retained exactly; cannot be null or contain NUL. Empty is allowed; it is not a native title lookup.</param>
        /// <param name="memberId">Positive analytical member ID, not a physical-member ID.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike the three-argument numeric overload, this returns an identified packet containing the exact caller-supplied case title and coordinate system. The title is a label, not a native lookup or proof of case identity. Values keep native member-end signs; no support-reaction sign reversal is applied. Local X follows native member incidence; beta and native local conventions are handled by STAAD. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForces("Dead", 17, 1, MemberEnd.Start);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<IdentifiedMemberForces> GetMemberEndForces(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd) =>
            workflows.GetMemberEndForces(loadCaseTitle, memberId, loadCaseId, memberEnd);

        /// <summary>Retrieves identified analytical member-end actions in the requested native axes.</summary>
        /// <param name="loadCaseTitle">Caller-supplied case label retained exactly; cannot be null or contain NUL. Empty is allowed; it is not a native title lookup.</param>
        /// <param name="memberId">Positive analytical member ID, not a physical-member ID.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <param name="coordinateSystem">Local or Global as interpreted directly by STAAD; no other selector is accepted.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike the three-argument numeric overload, this returns an identified packet containing the exact caller-supplied case title and coordinate system. The title is a label, not a native lookup or proof of case identity. Values keep native member-end signs; no support-reaction sign reversal is applied. Local or Global is sent directly to the native call. This performs no managed axis reconstruction. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForces("Dead", 17, 1, MemberEnd.Start, ResultCoordinateSystem.Global);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<IdentifiedMemberForces> GetMemberEndForces(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd, ResultCoordinateSystem coordinateSystem) =>
            workflows.GetMemberEndForces(loadCaseTitle, memberId, loadCaseId, memberEnd, coordinateSystem);

        /// <summary>Retrieves native global member-end forces and an offset-transfer audit packet.</summary>
        /// <param name="loadCaseTitle">Caller-supplied case label retained exactly; cannot be null or contain NUL. Empty is allowed; it is not a native title lookup.</param>
        /// <param name="beam">Caller-owned beam with a positive ID; geometry is required only for offset workflows.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike GetMemberEndForces, this includes native global member-end forces at the analytical face and a managed transfer to the physical joint, with an audit of the global joint-to-face offset. Uses Mjoint = Mface + offset cross F; forces are unchanged. Offset lengths and force/moment units must be mutually consistent; no unit conversion or independent engineering validation is performed. Explicit native NoSpecification is recorded as an absent offset; other offset failures do not become zero. Joint/face naming and transfer follow the main-project convention and require live model qualification before engineering use. Uses supplied hydrated incidence/coordinates; stale caller geometry cannot be certified against STAAD. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var result = wrapper.Output.GetMemberEndForcesConsideringOffsets("Dead", beam, 1, MemberEnd.Start);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<OffsetAwareMemberEndForces> GetMemberEndForcesConsideringOffsets(string loadCaseTitle, Beam beam, int loadCaseId, MemberEnd memberEnd) =>
            workflows.GetMemberEndForcesConsideringOffsets(loadCaseTitle, beam, loadCaseId, memberEnd);

        /// <summary>Retrieves the managed global member-end action transferred to the physical joint.</summary>
        /// <param name="loadCaseTitle">Caller-supplied case label retained exactly; cannot be null or contain NUL. Empty is allowed; it is not a native title lookup.</param>
        /// <param name="beam">Caller-owned beam with a positive ID; geometry is required only for offset workflows.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike GetMemberEndForces, this includes native global member-end forces at the analytical face and a managed transfer to the physical joint, with an audit of the global joint-to-face offset. Uses Mjoint = Mface + offset cross F; forces are unchanged. Offset lengths and force/moment units must be mutually consistent; no unit conversion or independent engineering validation is performed. Explicit native NoSpecification is recorded as an absent offset; other offset failures do not become zero. Joint/face naming and transfer follow the main-project convention and require live model qualification before engineering use. Returns only the physical-joint projection; choose GetMemberEndForcesConsideringOffsets to inspect both face and joint results with the offset. This uses analytical members; it is not GetPhysicalMemberEndForces for a native physical-member ID. Supply hydrated incidence/coordinates. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var result = wrapper.Output.GetMemberEndForcesAtPhysicalJoint("Dead", beam, 1, MemberEnd.Start);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<IdentifiedMemberForces> GetMemberEndForcesAtPhysicalJoint(string loadCaseTitle, Beam beam, int loadCaseId, MemberEnd memberEnd) =>
            workflows.GetMemberEndForcesAtPhysicalJoint(loadCaseTitle, beam, loadCaseId, memberEnd);

        /// <summary>Retrieves native global member-end forces and an offset-transfer audit packet.</summary>
        /// <param name="loadCaseTitle">Caller-supplied case label retained exactly; cannot be null or contain NUL. Empty is allowed; it is not a native title lookup.</param>
        /// <param name="memberId">Positive analytical member ID, not a physical-member ID.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike GetMemberEndForces, this includes native global member-end forces at the analytical face and a managed transfer to the physical joint, with an audit of the global joint-to-face offset. Uses Mjoint = Mface + offset cross F; forces are unchanged. Offset lengths and force/moment units must be mutually consistent; no unit conversion or independent engineering validation is performed. Explicit native NoSpecification is recorded as an absent offset; other offset failures do not become zero. Joint/face naming and transfer follow the main-project convention and require live model qualification before engineering use. Reads incidence and node coordinates from the current Geometry binding with strict status/written-output validation. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForcesConsideringOffsets("Dead", 17, 1, MemberEnd.Start);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<OffsetAwareMemberEndForces> GetMemberEndForcesConsideringOffsets(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd) =>
            workflows.GetMemberEndForcesConsideringOffsets(loadCaseTitle, memberId, loadCaseId, memberEnd);

        /// <summary>Retrieves the managed global member-end action transferred to the physical joint.</summary>
        /// <param name="loadCaseTitle">Caller-supplied case label retained exactly; cannot be null or contain NUL. Empty is allowed; it is not a native title lookup.</param>
        /// <param name="memberId">Positive analytical member ID, not a physical-member ID.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike GetMemberEndForces, this includes native global member-end forces at the analytical face and a managed transfer to the physical joint, with an audit of the global joint-to-face offset. Uses Mjoint = Mface + offset cross F; forces are unchanged. Offset lengths and force/moment units must be mutually consistent; no unit conversion or independent engineering validation is performed. Explicit native NoSpecification is recorded as an absent offset; other offset failures do not become zero. Joint/face naming and transfer follow the main-project convention and require live model qualification before engineering use. Returns only the physical-joint projection; choose GetMemberEndForcesConsideringOffsets to inspect both face and joint results with the offset. This uses analytical members; it is not GetPhysicalMemberEndForces for a native physical-member ID. Resolves native incidence/coordinates. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForcesAtPhysicalJoint("Dead", 17, 1, MemberEnd.Start);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<IdentifiedMemberForces> GetMemberEndForcesAtPhysicalJoint(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd) =>
            workflows.GetMemberEndForcesAtPhysicalJoint(loadCaseTitle, memberId, loadCaseId, memberEnd);

        /// <summary>Computes a right-handed managed member basis from supplied geometry and beta degrees.</summary>
        /// <param name="member">Caller-owned beam with a positive ID, hydrated distinct start/end nodes, finite coordinates and beta degrees.</param>
        /// <returns>An owned orthonormal basis from supplied geometry; no native status is fabricated.</returns>
        /// <remarks>Uses no native result query. Unlike requesting native Local/Global axes, this is a geometry convention, not native orientation read-back. Supply hydrated distinct nodes and the intended finite beta angle. X follows start to end; projected global Y defines the reference except near vertical, where projected global Z defines Z. Beta rotates Y/Z about positive X. Native orientation rules or stale caller geometry can differ; prefer native axis selection for Output extraction. The returned pure transforms change axes without converting units. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var result = wrapper.Output.GetMemberLocalCoordinateSystem(beam);
        /// System.Console.WriteLine(result.XAxis);</code></example>
        public MemberCoordinateSystem GetMemberLocalCoordinateSystem(Beam member) =>
            workflows.GetMemberLocalCoordinateSystem(member);

        /// <summary>Retrieves the selected result family at a plate center using entity identities.</summary>
        /// <param name="loadCase">Caller case metadata with a positive native result case ID; no native case discovery or activation is performed.</param>
        /// <param name="plate">Caller plate with a positive ID; geometry is not required for center extraction.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Returns the five native center force/stress components, not the three center moments or combined eight-value stress/moment packet. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterForces(loadCase, plate);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterForces> GetPlateCenterForces(ILoadCase loadCase, Plate plate) =>
            workflows.GetPlateCenterForces(loadCase, plate);

        /// <summary>Retrieves moments at a plate center using entity identities.</summary>
        /// <param name="loadCase">Caller case metadata with a positive native result case ID; no native case discovery or activation is performed.</param>
        /// <param name="plate">Caller plate with a positive ID; geometry is not required for center extraction.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Returns the three native center bending/twisting moments per unit width, not the five center force/stress components. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterMoments(loadCase, plate);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterMoments> GetPlateCenterMoments(ILoadCase loadCase, Plate plate) =>
            workflows.GetPlateCenterMoments(loadCase, plate);

        /// <summary>Retrieves the selected result family at a plate center using entity identities.</summary>
        /// <param name="loadCase">Caller case metadata with a positive native result case ID; no native case discovery or activation is performed.</param>
        /// <param name="plate">Caller plate with a positive ID; geometry is not required for center extraction.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Returns top/bottom center von Mises stresses, not normal principal stresses or principal directions. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterVonMises(loadCase, plate);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterVonMises> GetPlateCenterVonMises(ILoadCase loadCase, Plate plate) =>
            workflows.GetPlateCenterVonMises(loadCase, plate);

        /// <summary>Retrieves the selected result family at a plate center using entity identities.</summary>
        /// <param name="loadCase">Caller case metadata with a positive native result case ID; no native case discovery or activation is performed.</param>
        /// <param name="plate">Caller plate with a positive ID; geometry is not required for center extraction.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Returns top/bottom center normal principal stresses, not von Mises stresses or principal directions. Equivalent to the corresponding numeric-ID query; only case and plate IDs select native results. Captures identities before dispatch and does not hydrate geometry, validate case membership or read native case titles. Uses native plate-local axes and face conventions; no corner or arbitrary-point interpolation. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlatePrincipalStresses(loadCase, plate);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlatePrincipalStresses> GetPlatePrincipalStresses(ILoadCase loadCase, Plate plate) =>
            workflows.GetPlatePrincipalStresses(loadCase, plate);

        /// <summary>Retrieves four qualified result families for one plate center.</summary>
        /// <param name="loadCase">Caller case metadata with a positive native result case ID; no native case discovery or activation is performed.</param>
        /// <param name="plate">Caller plate with a positive ID; geometry is not required for center extraction.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike individual plate-center family queries, this composes forces, moments, von Mises and normal principal stresses from four existing native calls. It is not the eight-value combined stress/moment native query. All four are observed even when an ordinary native failure occurs; the first failure determines Status and Data remains unavailable. Observations retains each contributing status; exceptions abort immediately. The calls are sequential observations, not an atomic solver snapshot. Native plate-local axes, top/bottom conventions and family-specific units are preserved. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterResults(loadCase, plate);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCenterResults> GetPlateCenterResults(ILoadCase loadCase, Plate plate) =>
            workflows.GetPlateCenterResults(loadCase, plate);

        /// <summary>Retrieves four plate-center result families for a Cartesian selection.</summary>
        /// <param name="loadCases">Non-null case metadata selection of at most 100000 items with positive IDs, valid families/types and no conflicting metadata for a shared number.</param>
        /// <param name="plates">Non-null plate selection with positive IDs, at most 100000 entries; Cartesian output is limited to 100000 pairs.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Unlike individual plate-center family queries, this composes forces, moments, von Mises and normal principal stresses from four existing native calls. It is not the eight-value combined stress/moment native query. All four are observed even when an ordinary native failure occurs; the first failure determines Status and Data remains unavailable. Observations retains each contributing status; exceptions abort immediately. The calls are sequential observations, not an atomic solver snapshot. Native plate-local axes, top/bottom conventions and family-specific units are preserved. Snapshots both sequences once, then queries case-major/plate-minor Cartesian order. Duplicate selections are retained; conflicting metadata for the same case number is rejected. Ordinary per-pair failures remain in Items. Empty products perform no native queries. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterResults(new[] { loadCase }, new[] { plate });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<PlateCenterResults> GetPlateCenterResults(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates) =>
            workflows.GetPlateCenterResults(loadCases, plates);

        /// <summary>Retrieves plate-center result sets with an explicit compatibility scheduling hint.</summary>
        /// <param name="loadCases">Non-null case metadata selection of at most 100000 items with positive IDs, valid families/types and no conflicting metadata for a shared number.</param>
        /// <param name="plates">Non-null plate selection with positive IDs, at most 100000 entries; Cartesian output is limited to 100000 pairs.</param>
        /// <param name="degreeOfParallelism">Compatibility planning hint from 1 through 64; native calls remain serialized on the caller thread.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Unlike individual plate-center family queries, this composes forces, moments, von Mises and normal principal stresses from four existing native calls. It is not the eight-value combined stress/moment native query. All four are observed even when an ordinary native failure occurs; the first failure determines Status and Data remains unavailable. Observations retains each contributing status; exceptions abort immediately. The calls are sequential observations, not an atomic solver snapshot. Native plate-local axes, top/bottom conventions and family-specific units are preserved. Snapshots both sequences once, then queries case-major/plate-minor Cartesian order. Duplicate selections are retained; conflicting metadata for the same case number is rejected. Ordinary per-pair failures remain in Items. Empty products perform no native queries. Unlike the main-source parallel implementation, degreeOfParallelism (1-64) is retained as a compatibility planning hint; every COM call remains serialized on the caller thread. It does not request native worker threads or promise parallel speedup. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterResults(new[] { loadCase }, new[] { plate }, 2);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<PlateCenterResults> GetPlateCenterResults(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates, int degreeOfParallelism) =>
            workflows.GetPlateCenterResults(loadCases, plates, degreeOfParallelism);

        /// <summary>Retrieves static equilibrium observations for an ordered case selection.</summary>
        /// <param name="loadCaseIds">Non-null sequence of positive result case IDs, at most 100000 entries; order and duplicates are retained.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Unlike GetStaticCheckResult(int), this returns an ordered list of independent case results, including duplicate case requests and failed observations. It does not collapse equal force records in a HashSet. Preserves native global total loads/reactions and their original signs; does not negate reactions, compute an equilibrium tolerance or assert that analysis is current. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetStaticCheckResults(new[] { 1, 2 });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<StaticCheckResult> GetStaticCheckResults(IEnumerable<int> loadCaseIds) =>
            workflows.GetStaticCheckResults(loadCaseIds);

        /// <summary>Retrieves ordered static checks with an explicit compatibility scheduling hint.</summary>
        /// <param name="loadCaseIds">Non-null sequence of positive result case IDs, at most 100000 entries; order and duplicates are retained.</param>
        /// <param name="degreeOfParallelism">Compatibility planning hint from 1 through 64; native calls remain serialized on the caller thread.</param>
        /// <returns>An immutable ordered batch with per-item status and data; empty batches are successful. Inspect each item's IsSuccessful before Data; ordinary failure retains the item.</returns>
        /// <remarks>Unlike GetStaticCheckResult(int), this returns an ordered list of independent case results, including duplicate case requests and failed observations. It does not collapse equal force records in a HashSet. Preserves native global total loads/reactions and their original signs; does not negate reactions, compute an equilibrium tolerance or assert that analysis is current. degreeOfParallelism (1-64) is a compatibility planning hint; COM dispatch stays serialized on the caller thread and creates no tasks. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetStaticCheckResults(new[] { 1, 2 }, 2);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<StaticCheckResult> GetStaticCheckResults(IEnumerable<int> loadCaseIds, int degreeOfParallelism) =>
            workflows.GetStaticCheckResults(loadCaseIds, degreeOfParallelism);

        /// <summary>Retrieves the opposite of the native support reaction for use as an applied support action.</summary>
        /// <param name="nodeId">Positive native support-node ID in the analyzed model.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike GetSupportReactions, this negates all six global components, including moments, to preserve the main-project support-action convention. Native failure remains a failure without Data. No force or moment unit conversion, support assignment or model update is performed. Choose GetSupportReactions when the original STAAD reaction sign is required. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetSupportForces(17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<ForceComponents> GetSupportForces(int nodeId, int loadCaseId) =>
            workflows.GetSupportForces(nodeId, loadCaseId);

        /// <summary>Retrieves analytical member-end actions in explicitly selected native axes.</summary>
        /// <param name="memberId">Positive analytical member ID, not a physical-member ID.</param>
        /// <param name="memberEnd">Start or End of the native member incidence.</param>
        /// <param name="loadCaseId">Positive native result case number present in the analyzed model.</param>
        /// <param name="coordinateSystem">Local or Global as interpreted directly by STAAD; no other selector is accepted.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Unlike the existing three-argument overload, this sends the requested Local or Global selector to STAAD. Unlike the title overloads, it returns only the six components with envelope identities. It does not reconstruct beta/local axes or transfer offsets. Native member-end signs are unchanged. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForces(17, MemberEnd.Start, 1, ResultCoordinateSystem.Global);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<ForceComponents> GetMemberEndForces(int memberId, MemberEnd memberEnd, int loadCaseId, ResultCoordinateSystem coordinateSystem) =>
            workflows.GetMemberEndForces(memberId, memberEnd, loadCaseId, coordinateSystem);

        /// <summary>Retrieves the current native utilization observation for a caller beam identity.</summary>
        /// <param name="beam">Caller-owned beam with a positive ID; geometry is required only for offset workflows.</param>
        /// <returns>A status/data observation with requested identities. Inspect IsSuccessful before Data; unavailable data throws. Composite Observations retains participating native query evidence.</returns>
        /// <remarks>Equivalent to the numeric-ID query, capturing the positive beam ID and checking it after dispatch. It does not populate Beam.UtilizationRatio; choose PopulateMemberSteelUtilizationRatios for staged cache updates. The ratio is dimensionless and this does not run or certify current steel design. Runs synchronously on the caller's COM apartment. Serialize model access; do not dispatch these calls through Task.Run. Selections are bounded to 100000 items/results and materialized before COM dispatch. Values preserve native units; wrapper input-unit caches do not certify Output units. These methods do not run analysis, activate cases, save or write native model data. Lifecycle/rebinding checks reject replaced participating bindings; external model edits can still invalidate observations.</remarks>
        /// <exception cref="System.ArgumentNullException">A required object or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An ID, enum, selection, metadata identity, finite geometry or scheduling hint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding was disposed/replaced, caller beam identity changed, or native successful data/status is malformed or unwritten.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; the original exception propagates without retries.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var result = wrapper.Output.GetMemberSteelUtilizationRatio(beam);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<double> GetMemberSteelUtilizationRatio(Beam beam) =>
            workflows.GetMemberSteelUtilizationRatio(beam);

        #endregion

        #region Plate corner result workflows

        /// <summary>Retrieves one qualified global plate-corner force/moment observation.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself.   Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode) =>
            corners.GetPlateCornerForces(loadCase, plate, cornerNode);

        /// <summary>Retrieves one qualified global plate-corner force/moment observation.</summary>
        /// <param name="loadCaseId">Positive result case number; metadata resolution performs no case activation.</param>
        /// <param name="plateId">Positive native plate ID.</param>
        /// <param name="cornerNodeId">Positive plate-incidence node ID, not a corner array index.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself.  Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(1, 17, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId) =>
            corners.GetPlateCornerForces(loadCaseId, plateId, cornerNodeId);

        /// <summary>Retrieves one qualified global plate-corner force/moment observation.</summary>
        /// <param name="loadCaseId">Positive result case number; metadata resolution performs no case activation.</param>
        /// <param name="plateId">Positive native plate ID.</param>
        /// <param name="cornerNodeId">Positive plate-incidence node ID, not a corner array index.</param>
        /// <param name="geometry">This acquired wrapper's current Geometry adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <param name="load">This acquired wrapper's current Load adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself.  Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(1, 17, 1, wrapper.Geometry, wrapper.Load);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load) =>
            corners.GetPlateCornerForces(loadCaseId, plateId, cornerNodeId, geometry, load);

        /// <summary>Retrieves one qualified global plate-corner force/moment observation.</summary>
        /// <param name="loadCaseId">Positive result case number; metadata resolution performs no case activation.</param>
        /// <param name="plateId">Positive native plate ID.</param>
        /// <param name="cornerNodeId">Positive plate-incidence node ID, not a corner array index.</param>
        /// <param name="loadCaseType">Primary, combination or reference metadata family. Repeat metadata is rejected; family does not add a native Output selector.</param>
        /// <param name="geometry">This acquired wrapper's current Geometry adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <param name="load">This acquired wrapper's current Load adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself.  Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(1, 17, 1, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForces(int loadCaseId, int plateId, int cornerNodeId, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load) =>
            corners.GetPlateCornerForces(loadCaseId, plateId, cornerNodeId, loadCaseType, geometry, load);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="loadCases">Non-null bounded case metadata selection; conflicting metadata for one family/number is rejected.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(new[] { loadCase }, plate, cornerNode);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, Plate plate, Node cornerNode) =>
            corners.GetPlateCornerForces(loadCases, plate, cornerNode);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(loadCase, plate);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(ILoadCase loadCase, Plate plate) =>
            corners.GetPlateCornerForces(loadCase, plate);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="loadCases">Non-null bounded case metadata selection; conflicting metadata for one family/number is rejected.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(new[] { loadCase }, plate);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, Plate plate) =>
            corners.GetPlateCornerForces(loadCases, plate);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plates">Non-null bounded selection of hydrated plates; conflicting geometry for one plate ID is rejected.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(loadCase, new[] { plate });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(ILoadCase loadCase, IEnumerable<Plate> plates) =>
            corners.GetPlateCornerForces(loadCase, plates);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="loadCases">Non-null bounded case metadata selection; conflicting metadata for one family/number is rejected.</param>
        /// <param name="plates">Non-null bounded selection of hydrated plates; conflicting geometry for one plate ID is rejected.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(new[] { loadCase }, new[] { plate });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates) =>
            corners.GetPlateCornerForces(loadCases, plates);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="requests">Non-null sparse selection of at most 100000 requests; identities and supplied geometry are captured once.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(new[] { new PlateCornerForcesRequest(loadCase, plate, cornerNode) });
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesRequest> requests) =>
            corners.GetPlateCornerForces(requests);

        /// <summary>Retrieves and indexes the requested plate-corner outcomes.</summary>
        /// <param name="loadCaseIds">Non-null selection of positive case numbers, at most 100000 entries; repeated IDs are coalesced.</param>
        /// <param name="plateId">Positive native plate ID.</param>
        /// <param name="cornerNodeId">Positive plate-incidence node ID, not a corner array index.</param>
        /// <param name="geometry">This acquired wrapper's current Geometry adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <param name="load">This acquired wrapper's current Load adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch. Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(new[] { 1 }, 17, 1, wrapper.Geometry, wrapper.Load);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load) =>
            corners.GetPlateCornerForces(loadCaseIds, plateId, cornerNodeId, geometry, load);

        /// <summary>Retrieves one qualified global plate-corner force/moment observation.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself.   Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForcesInGlobalCoordinates(loadCase, plate, cornerNode);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForcesInGlobalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode) =>
            corners.GetPlateCornerForcesInGlobalCoordinates(loadCase, plate, cornerNode);

        /// <summary>Retrieves one qualified global plate-corner force/moment observation.</summary>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <param name="loadCaseId">Positive result case number; metadata resolution performs no case activation.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself.   Replaces the source Boolean/out-vector convenience with a named status/data result; failures do not become zero vectors. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForcesGlobal(plate, cornerNode, 1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForcesGlobal(Plate plate, Node cornerNode, int loadCaseId) =>
            corners.GetPlateCornerForcesGlobal(plate, cornerNode, loadCaseId);

        /// <summary>Retrieves a plate-corner packet and projects it into a described managed member basis.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <param name="otherMemberNode">Distinct positive direction-node ID with finite coordinates; defines a conceptual zero-beta local X from the corner.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var otherMemberNode = plate.B;
        /// var result = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode, otherMemberNode);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode) =>
            corners.GetPlateCornerForces(loadCase, plate, cornerNode, otherMemberNode);

        /// <summary>Retrieves a plate-corner packet and projects it into a described managed member basis.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <param name="member">Positive real member with distinct hydrated end nodes and finite beta degrees; selected corners must match an end ID and point.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back.  Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var otherMemberNode = plate.B;
        /// var result = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode, member);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForces(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member) =>
            corners.GetPlateCornerForces(loadCase, plate, cornerNode, member);

        /// <summary>Transforms an owned global plate-corner packet into a described managed member basis.</summary>
        /// <param name="plateCornerForces">Owned global source packet, or a bounded non-null sequence of such packets for the collection overload; no native result is re-read.</param>
        /// <param name="otherMemberNode">Distinct positive direction-node ID with finite coordinates; defines a conceptual zero-beta local X from the corner.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. This overload is pure managed math over an existing packet and performs no native result query. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var otherMemberNode = plate.B;
        /// var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (!source.IsSuccessful) return;
        /// var result = wrapper.Output.TransformPlateCornerForcesToMemberLocal(source.Data, otherMemberNode);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerMemberForces> TransformPlateCornerForcesToMemberLocal(PlateCornerForces plateCornerForces, Node otherMemberNode) =>
            corners.TransformPlateCornerForcesToMemberLocal(plateCornerForces, otherMemberNode);

        /// <summary>Transforms an owned global plate-corner packet into a described managed member basis.</summary>
        /// <param name="plateCornerForces">Owned global source packet, or a bounded non-null sequence of such packets for the collection overload; no native result is re-read.</param>
        /// <param name="member">Positive real member with distinct hydrated end nodes and finite beta degrees; selected corners must match an end ID and point.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. This overload is pure managed math over an existing packet and performs no native result query. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var otherMemberNode = plate.B;
        /// var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (!source.IsSuccessful) return;
        /// var result = wrapper.Output.TransformPlateCornerForcesToMemberLocal(source.Data, member);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerMemberForces> TransformPlateCornerForcesToMemberLocal(PlateCornerForces plateCornerForces, Beam member) =>
            corners.TransformPlateCornerForcesToMemberLocal(plateCornerForces, member);

        /// <summary>Retrieves a plate-corner packet and projects it into a described managed member basis.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <param name="otherMemberNode">Distinct positive direction-node ID with finite coordinates; defines a conceptual zero-beta local X from the corner.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back.  Returns PlateCornerMemberForces rather than relabeling a global PlateCornerForces packet. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var otherMemberNode = plate.B;
        /// var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, otherMemberNode);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForcesInMemberLocalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode) =>
            corners.GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, otherMemberNode);

        /// <summary>Retrieves one sparse typed plate-corner request.</summary>
        /// <param name="request">Non-null typed sparse request; referenced entities are captured before dispatch.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Unlike the enumerable request overload, this returns one status/data observation without allocating an indexed set. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForces(new PlateCornerForcesRequest(loadCase, plate, cornerNode));
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerForces> GetPlateCornerForces(PlateCornerForcesRequest request) =>
            corners.GetPlateCornerForces(request);

        /// <summary>Retrieves selected numeric cases using an explicit metadata family.</summary>
        /// <param name="loadCaseIds">Non-null selection of positive case numbers, at most 100000 entries; repeated IDs are coalesced.</param>
        /// <param name="plateId">Positive native plate ID.</param>
        /// <param name="cornerNodeId">Positive plate-incidence node ID, not a corner array index.</param>
        /// <param name="loadCaseType">Primary, combination or reference metadata family. Repeat metadata is rejected; family does not add a native Output selector.</param>
        /// <param name="geometry">This acquired wrapper's current Geometry adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <param name="load">This acquired wrapper's current Load adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(new[] { 1 }, 17, 1, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load) =>
            corners.GetPlateCornerForces(loadCaseIds, plateId, cornerNodeId, loadCaseType, geometry, load);

        /// <summary>Retrieves a corner packet in the beta-aware managed basis of a supplied member.</summary>
        /// <param name="loadCase">Caller case metadata with positive ID and primary/reference/combination family; captured before dispatch.</param>
        /// <param name="plate">Caller plate with a positive ID. Supplied A/B/C incidence is required for all-corner expansion; single/sparse queries can hydrate ID-only plates.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The plate's captured canonical corner coordinates are used; unrelated supplied coordinates are not substituted.</param>
        /// <param name="member">Positive real member with distinct hydrated end nodes and finite beta degrees; selected corners must match an end ID and point.</param>
        /// <returns>An identified status/data observation. Inspect IsSuccessful before Data; failed Data access throws. MetadataUnavailable means no qualified Output payload was obtained.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. Unlike the other-node overload, this retains a real member ID and Start/End identity. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, member);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<PlateCornerMemberForces> GetPlateCornerForcesInMemberLocalCoordinates(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member) =>
            corners.GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, member);

        /// <summary>Retrieves sparse corner requests in one supplied member basis.</summary>
        /// <param name="requests">Non-null sparse selection of at most 100000 requests; identities and supplied geometry are captured once.</param>
        /// <param name="member">Positive real member with distinct hydrated end nodes and finite beta degrees; selected corners must match an end ID and point.</param>
        /// <returns>An owned ordered result collection. Inspect each item's IsSuccessful before Data.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch. Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. Every requested corner must be a member end; an ordinary failed extraction remains an identified failed item. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinates(new[] { new PlateCornerForcesRequest(loadCase, plate, cornerNode) }, member);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<PlateCornerMemberForces> GetPlateCornerForcesInMemberLocalCoordinates(IEnumerable<PlateCornerForcesRequest> requests, Beam member) =>
            corners.GetPlateCornerForcesInMemberLocalCoordinates(requests, member);

        /// <summary>Projects an ordered collection of owned corner packets without native result calls.</summary>
        /// <param name="plateCornerForces">Owned global source packet, or a bounded non-null sequence of such packets for the collection overload; no native result is re-read.</param>
        /// <param name="member">Positive real member with distinct hydrated end nodes and finite beta degrees; selected corners must match an end ID and point.</param>
        /// <returns>An owned ordered result collection. Inspect each item's IsSuccessful before Data.</returns>
        /// <remarks>Projects global corner forces and moments into a managed member basis at the same corner point. It does not reverse member-end signs, transfer moments, sum adjacent plates or return native analytical-member result forces. Beam overloads use supplied beta degrees and require the corner to match a supplied member end ID and point; node-direction overloads use zero beta and no fabricated native member ID. Projected global Y defines the reference except near vertical, where projected global Z is used. This convention is not native orientation read-back. Unlike sparse extraction, this preserves duplicate source observations and performs no hydration or COM result query. Every source packet is validated before a result collection is returned. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0), new Node(4, 0, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (!source.IsSuccessful) return;
        /// var result = wrapper.Output.TransformPlateCornerForcesToMemberLocal(new[] { source.Data }, member);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public OutputBatchResult<PlateCornerMemberForces> TransformPlateCornerForcesToMemberLocal(IEnumerable<PlateCornerForces> plateCornerForces, Beam member) =>
            corners.TransformPlateCornerForcesToMemberLocal(plateCornerForces, member);

        /// <summary>Resolves typed keys into indexed global corner observations.</summary>
        /// <param name="keys">Non-null bounded key selection; default/invalid IDs are rejected. Null-family keys require automatic unambiguous metadata resolution.</param>
        /// <param name="geometry">This acquired wrapper's current Geometry adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <param name="load">This acquired wrapper's current Load adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch. Family-aware keys select their metadata family; keys without a family require unambiguous discovery. Equivalent resolved keys are coalesced before native extraction. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(new[] { new PlateCornerForcesKey(1, 17, 1) }, wrapper.Geometry, wrapper.Load);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesKey> keys, IOSGeometry geometry, IOSLoad load) =>
            corners.GetPlateCornerForces(keys, geometry, load);

        /// <summary>Resolves typed keys using one explicitly selected metadata family.</summary>
        /// <param name="keys">Non-null bounded key selection; default/invalid IDs are rejected. Null-family keys require automatic unambiguous metadata resolution.</param>
        /// <param name="loadCaseType">Primary, combination or reference metadata family. Repeat metadata is rejected; family does not add a native Output selector.</param>
        /// <param name="geometry">This acquired wrapper's current Geometry adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <param name="load">This acquired wrapper's current Load adapter; cross-wrapper/stale adapters are rejected.</param>
        /// <returns>An eager indexed set with family-aware keys, ordered per-request outcomes and failure-safe data access. Empty validated selections succeed.</returns>
        /// <remarks>Returns nodal Fx/Fy/Fz/Mx/My/Mz in global axes, not plate-center stresses or moments per unit width. The six-slot Double buffer follows installed 2024-2026 VBA examples; global axes follow the main adapter and read-only 2026 equilibrium checks. No extra plate-basis rotation is applied. Native false discards every buffer value. Case family describes metadata only: this native API accepts the numeric case selector and does not activate or disambiguate analysis families itself. Resolves case metadata and plate incidence through this wrapper's current bindings before extraction. Automatic case resolution searches primary, combination and reference metadata and returns MetadataUnavailable for a missing or ambiguous number. Explicit-family overloads avoid this ambiguity; they do not add a native family selector. No case activation or model loading occurs. Returns an indexed, owned outcome set, including ordinary native failures. Exact duplicates are coalesced in first-seen order by family/case/plate/corner. Conflicting supplied geometry or metadata is rejected. All-corner expansions deduplicate repeated closing/triangular incidence and use case-major, plate-major, incidence order; they require supplied A/B/C nodes. Sparse/single ID-only plates are hydrated with checked incidence and written coordinate outputs. At most 100000 input entries and expanded requests are allowed before extraction; no thread-pool dispatch. Keys without a family inherit the explicit family; a key that declares a different family is rejected. Runs synchronously on the caller's COM apartment; serialize model access and do not use Task.Run for COM dispatch. Native units and action signs are preserved; wrapper input-unit caches do not certify Output units. No analysis, case activation, save or native model mutation is performed. Captured binding replacements are rejected. Multiple reads are observations, not an atomic or fresh analysis snapshot. Live axis evidence is limited to the sampled 2026 build; 2024/2025 and other models remain qualification work.</remarks>
        /// <exception cref="System.ArgumentNullException">A required entity, adapter, packet or selection is null.</exception>
        /// <exception cref="System.ArgumentException">An identity, family, geometry, selection, conflicting snapshot or member association is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale/disposed, discovery exceeds its bound, or a native successful response is malformed, unwritten or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure propagates without an alternate-API retry.</exception>
        /// <example><code>var result = wrapper.Output.GetPlateCornerForces(new[] { new PlateCornerForcesKey(1, 17, 1) }, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load);
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public PlateCornerForcesResultSet GetPlateCornerForces(IEnumerable<PlateCornerForcesKey> keys, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load) =>
            corners.GetPlateCornerForces(keys, loadCaseType, geometry, load);

        #endregion

        /// <summary>Reads the native buckling factor for one requested eigen-buckling mode.</summary>
        /// <param name="bucklingMode">Positive native buckling mode number, forwarded unchanged. The documented example uses 1 for the first mode; no rebasing or count-derived remapping occurs.</param>
        /// <returns>A status/data result containing the written finite Double factor on success. Native false/zero produces NativeFailure with no accessible Data. Actual Boolean and integral response evidence remain distinct.</returns>
        /// <remarks>
        /// <para>When to use: GetBucklingFactorCount reports how many factors were computed; this query retrieves one factor. GetBucklingResultAvailability observes availability, while GetBucklingModeDisplacements returns a six-component mode shape. None starts analysis. The factor is the native load multiplier, not a utilization ratio, safety certification or a physical displacement. Its finite zero, sign and magnitude are preserved without scaling or positivity assumptions.</para>
        /// <para>Calls GetBucklingFactor once with an internal by-reference Double-NaN sentinel. A native Boolean true or integral one response and a completely written finite Double are required. Strings, integers, Single values, null, NaN and infinities are not coerced into factors. Native false takes precedence over output contents; an unwritten successful output fails explicitly instead of appearing as zero. No alternate signature, initialized-zero fallback, retry or replay occurs.</para>
        /// <para>Uses the common installed 2024-2026 contract synchronously on the caller's established COM apartment under the shared expanded-query gate. Captured binding identity is checked before and after the call; reacquire wrapper.Output after refresh and serialize external access. No Task.Run, case activation, model edit, save, eigenanalysis, unit conversion or result-freshness guarantee is introduced. Wrapper input units do not define modal normalization. Live native marshaling and engineering qualification remain necessary for the acquired build.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">bucklingMode is not positive.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed/replaced, status is unsupported or a successful factor is unwritten, non-Double or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native exception propagates with its HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The required native signature is unavailable.</exception>
        /// <example><code>var result = output.GetBucklingFactor(1);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<double> GetBucklingFactor(int bucklingMode) =>
            advanced.GetBucklingFactor(bucklingMode);

        /// <summary>Reads all six eigen-buckling mode-shape components using an existing node's identifier.</summary>
        /// <param name="nativeBucklingModeNumber">Nonnegative native buckling mode number/index, passed unchanged with the same rules as the integer-node overload. Negative values are rejected; STAAD decides availability for the requested number.</param>
        /// <param name="node">Non-null existing node metadata with a positive Id, captured once before the query. Coordinates and other metadata are unused; native membership is decided by STAAD.</param>
        /// <returns>Status and the existing owned ModeDisplacements snapshot containing captured NativeModeNumber/NodeId, X/Y/Z translations and Rx/Ry/Rz rotations. Native false/zero exposes NativeFailure with no Data; requested EntityId is retained.</returns>
        /// <remarks>
        /// <para>When to use: Prefer this overload when node metadata is already available. The integer-node overload retrieves exactly the same payload from a node ID without requiring entity construction. This overload does not hydrate geometry, attach the node to a model, alter it, read coordinates or recompute a scalar magnitude. GetBucklingFactor returns a load multiplier; GetNodeDisplacements returns load-case response; GetModalNodeDisplacements addresses the separate dynamic modal family.</para>
        /// <para>Captures node.Id once and reuses the existing qualified buckling reader. Calls GetBucklingModeDisplacementAtNode once using a six-Double NaN-sentinel buffer passed by reference internally. Boolean true/integral one success requires an exact rank-one six-Double fully written finite array, including replaced and nonzero-bound arrays. Components are copied into independent translation and rotation value snapshots; malformed successful data throws. Native false takes precedence over any output contents. Later edits to node metadata cannot rewrite the captured identifiers or returned component values.</para>
        /// <para>Mode shapes retain native axes, signs, normalization and reported units; they are not physical static displacements and no normalization, angular conversion, resultant or frame rotation is inferred. Uses the common 2024-2026 reader synchronously on the caller's COM apartment under the shared expanded-query gate, checking binding identity before and after dispatch. Reacquire wrapper.Output after refresh and coordinate raw/other-adapter/external access. No worker COM, fallback, retry, case activation, analysis, save, native mutation or freshness/engineering guarantee occurs.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">node is null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">nativeBucklingModeNumber is negative or the captured node ID is not positive.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale/disposed/replaced, status is unsupported or successful data is unwritten, malformed or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native exception propagates with its HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The required native signature is unavailable.</exception>
        /// <example><code>var node = new StaadPro.Interop.Entities.Node { Id = 11 };
        /// var result = output.GetBucklingModeDisplacements(1, node);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Translation);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public OutputQueryResult<ModeDisplacements> GetBucklingModeDisplacements(int nativeBucklingModeNumber, Node node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            int nodeId = node.Id;
            return advanced.GetBucklingModeDisplacements(nativeBucklingModeNumber, nodeId);
        }

        /// <summary>Retrieves identified native-local member-end actions and returns an already settled task.</summary>
        /// <param name="loadCaseTitle">Exact caller-supplied label, not a native title lookup. Empty/whitespace/Unicode labels are retained; null or embedded NUL is invalid.</param>
        /// <param name="memberId">Positive analytical member number, not a physical-member ID.</param>
        /// <param name="loadCaseId">Positive native result load-case number, passed unchanged.</param>
        /// <param name="memberEnd">Native analytical incidence Start (0) or End (1); no other value is accepted.</param>
        /// <returns>A completed task containing the same OutputQueryResult of IdentifiedMemberForces as the title-based synchronous overload, including case/member/end identity and native Local frame. Native false produces a completed task containing NativeFailure, with no accessible Data. Validation, binding, malformed-output and transport exceptions instead fault the task and are rethrown when awaited. Task completion alone does not imply IsSuccessful.</returns>
        /// <remarks>
        /// <para>When to use: Choose this task-shaped counterpart when composing with task-based application code. GetMemberEndForces(loadCaseTitle, memberId, loadCaseId, memberEnd) returns the same observation synchronously. The three-argument numeric-ID query returns component data without this title/frame packet; the coordinate-selector overload can explicitly request Global. This overload always requests native Local flag zero, preserving STAAD member incidence, beta conventions and end-action signs without offset transfer, support sign reversal or managed rotation.</para>
        /// <para>All validation and the single native GetMemberEndForces call finish synchronously on the caller's established COM apartment before the method returns. Invocation can block. No Task.Run, worker COM, dispatcher, apartment switch, cancellation or background execution is introduced. Marshal invocation to the appropriate STAAD automation thread yourself; awaiting a returned task does not marshal COM or establish thread ownership. Coordinate other/raw/external callers.</para>
        /// <para>Reuses the existing workflow reader and captured-binding checks before/after dispatch. Reacquire wrapper.Output after refresh; disposal or replaced native binding faults the task. Successful native data requires all six finite Double values from an initialized NaN-sentinel buffer; replacements and nonzero SAFEARRAY lower bounds are copied. Native false takes precedence over malformed outputs. Status/evidence are preserved, original transport exceptions/HRESULTs remain available and no retry/default-zero fallback occurs.</para>
        /// <para>Data owns immutable force/moment components and exact supplied title metadata. ToMemberForces creates an independent editable copy; retain the packet's frame separately. Native force and moment units are unchanged, and cached input units do not certify Output units. No analysis, case activation, save, native mutation, result-freshness or engineering-acceptance guarantee is added.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">Invalid null title faults the returned task.</exception>
        /// <exception cref="System.ArgumentException">An invalid title, identifier or member-end value faults the task.</exception>
        /// <exception cref="System.InvalidOperationException">Invalid binding or successful native output faults the task.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure faults the task with its HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A missing native signature faults the task without alternate dispatch.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberEndForcesAsync("Dead", 17, 1, MemberEnd.Start).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public Task<OutputQueryResult<IdentifiedMemberForces>> GetMemberEndForcesAsync(string loadCaseTitle, int memberId, int loadCaseId, MemberEnd memberEnd)
        {
            try { return Task.FromResult(workflows.GetMemberEndForces(loadCaseTitle, memberId, loadCaseId, memberEnd)); }
            catch (Exception error) { return Task.FromException<OutputQueryResult<IdentifiedMemberForces>>(error); }
        }

        /// <summary>Retrieves the native steel-utilization observation for one supplied beam and returns an already settled task.</summary>
        /// <param name="beam">Non-null caller-owned Beam with a positive ID captured before dispatch and checked afterward. Coordinates, incidence and cached UtilizationRatio are not used as native query inputs.</param>
        /// <returns>A completed task containing the same OutputQueryResult of double as GetMemberSteelUtilizationRatio(beam). Success exposes a finite nonnegative dimensionless ratio. Native false, -999 (MemberNotDesigned) and -1 (AnalysisNotPerformed) produce completed tasks with the corresponding unsuccessful query status and no Data. Validation, identity-change, binding, malformed-output and transport errors fault the task; awaiting preserves original exceptions. Task completion alone does not imply IsSuccessful.</returns>
        /// <remarks>
        /// <para>When to use: Choose this task-shaped single-beam counterpart for task-based composition. The synchronous Beam overload supplies the same status/data observation, and the synchronous GetMemberSteelUtilizationRatio(int) overload avoids entity construction. GetMemberSteelUtilizationRatios returns a selection of observations; PopulateMemberSteelUtilizationRatios explicitly updates managed beam caches. This method never populates or clears beam.UtilizationRatio and does not treat an existing cached zero/value as a current design result.</para>
        /// <para>All validation and one native GetMemberSteelDesignRatio call finish synchronously on the caller's established COM apartment before task return. Invocation can block; awaiting performs no COM dispatch. No Task.Run, worker COM, dispatcher, apartment switch, cancellation or asynchronous native I/O is introduced. Invoke on the appropriate automation thread and serialize raw/other-adapter/external model access yourself.</para>
        /// <para>Reuses the existing Beam workflow, captured-binding checks and qualified ratio reader. Beam ID changes during extraction fault the task instead of returning a result for a different mutable identity. Successful output must be written and finite; false native status is failure before interpreting any ratio. Only -999/-1 receive documented absence classifications; other negative values are malformed and fault the task. Written zero and positive finite extremes remain valid observations. No integer/string coercion, initialized-zero fallback, retry or invented acknowledgement evidence occurs.</para>
        /// <para>The result retains captured EntityId and the shared reader's original status/evidence conventions. This ratio is dimensionless, not a design pass/fail or freshness certificate. Other Output values retain native units; wrapper input-unit caches do not certify them. Reacquire Output after refresh. No analysis, design, activation, save, unit conversion, property notification or native/caller-cache mutation is performed.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A null beam faults the returned task.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A nonpositive captured beam ID faults the task.</exception>
        /// <exception cref="System.InvalidOperationException">Binding/beam identity changed or successful native output is unwritten, nonfinite or invalid; the task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Original native transport failure faults the task with its HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A missing native signature faults the task without alternate dispatch.</exception>
        /// <example><code>var beam = new Beam(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0));
        /// var result = wrapper.Output.GetMemberSteelUtilizationRatioAsync(beam).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public Task<OutputQueryResult<double>> GetMemberSteelUtilizationRatioAsync(Beam beam)
        {
            try { return Task.FromResult(workflows.GetMemberSteelUtilizationRatio(beam)); }
            catch (Exception error) { return Task.FromException<OutputQueryResult<double>>(error); }
        }

        /// <summary>Reads one analytical member's steel utilization and returns a settled task.</summary>
        /// <param name="beamId">Positive analytical member number passed to the native ratio query.</param>
        /// <returns>A completed task containing the member ID and an OutputQueryResult of double. Inspect IsSuccessful before Data. On success, Data is a finite nonnegative dimensionless ratio, including a written zero.</returns>
        /// <remarks>
        /// <para>Use this overload when you already have the analytical member number. It calls GetMemberSteelDesignRatio once, on the calling COM apartment, before returning the task. Awaiting the task reads the completed observation or rethrows the captured error. Invocation can block, so call from the application's STAAD automation thread and coordinate access to the model.</para>
        /// <para>Native false produces NativeFailure before inspecting output. After native success, -999 maps to MemberNotDesigned and -1 to AnalysisNotPerformed. These are completed tasks with an unsuccessful query result. Malformed status or a successful response with missing, nonfinite or undocumented negative data faults the task. The ratio is dimensionless in any model force and length units. A ratio observation alone cannot establish design acceptance or freshness.</para>
        /// <para>The captured Output binding is checked before and after dispatch. Use the current adapter after wrapper refresh. The query observes the existing design result and leaves managed beam caches untouched.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">A nonpositive beamId faults the task.</exception>
        /// <exception cref="System.InvalidOperationException">An unavailable or replaced binding, malformed status or invalid successful ratio faults the task.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native transport error faults the task with its original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">An unavailable native signature faults the task.</exception>
        /// <example><code>var result = wrapper.Output.GetMemberSteelUtilizationRatioAsync(17).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);
        /// else System.Console.WriteLine(result.Status);</code></example>
        public Task<OutputQueryResult<double>> GetMemberSteelUtilizationRatioAsync(int beamId)
        {
            try
            {
                OutputQueryReader.Positive(beamId, nameof(beamId));
                var result = queries.WithBinding(_ => queries.GetMemberSteelUtilizationRatio(beamId));
                return Task.FromResult(result);
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<double>>(error);
            }
        }

        /// <summary>Reads steel-utilization observations for supplied beams and returns a settled task.</summary>
        /// <param name="beams">Non-null set of at most 100,000 beams, each with a positive unique analytical member ID. Beam incidence, coordinates and cached ratios are not inputs.</param>
        /// <returns>A completed task containing an owned OutputBatchResult of double. Items follow captured set enumeration order and retain each member ID and status. Inspect each item's IsSuccessful before Data. An empty validated set returns an empty successful batch.</returns>
        /// <remarks>
        /// <para>The set is captured and validated before the first native call. Duplicate member IDs are rejected even if the set's equality comparer admits distinct beams with the same ID. The reader queries each captured ID sequentially on the calling COM apartment and checks the observed beam's ID after its read. Coordinate edits with other callers. The set's own enumeration order determines result order.</para>
        /// <para>Native false yields a NativeFailure row and the batch continues. A successful native response with -999 or -1 yields MemberNotDesigned or AnalysisNotPerformed, respectively. Successful ratios are finite and nonnegative, independent of model force and length units. A malformed response, binding change, observed member ID change or transport exception faults the task and leaves the batch without a result.</para>
        /// <para>All work finishes before the task is returned. Invocation can block, so call on the appropriate STAAD automation thread. The batch reads existing results and leaves the supplied beams' UtilizationRatio values untouched.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A null set or beam entry faults the task.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A nonpositive member ID faults the task.</exception>
        /// <exception cref="System.ArgumentException">Duplicate member IDs or a selection above the bound fault the task.</exception>
        /// <exception cref="System.InvalidOperationException">An invalid binding, observed identity change or malformed native status or ratio faults the task.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native transport error faults the task with its original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">An unavailable native signature faults the task.</exception>
        /// <example><code>var selected = new HashSet&lt;Beam&gt; { new Beam { Id = 17 }, new Beam { Id = 18 } };
        /// var result = wrapper.Output.GetMemberSteelUtilizationRatiosAsync(selected).GetAwaiter().GetResult();
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data);
        ///     else System.Console.WriteLine(item.Status);</code></example>
        public Task<OutputBatchResult<double>> GetMemberSteelUtilizationRatiosAsync(HashSet<Beam> beams)
        {
            try
            {
                return Task.FromResult(workflows.GetMemberSteelUtilizationRatios(beams));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputBatchResult<double>>(error);
            }
        }

        /// <summary>Reads one global plate-corner force and moment observation from supplied entities and returns a settled task.</summary>
        /// <param name="loadCase">Caller case metadata with a positive ID and a primary, combination or reference family. The query captures these values before dispatch.</param>
        /// <param name="plate">Positive-ID plate. Uses supplied A/B/C incidence when available; otherwise resolves incidence and coordinates through the current Geometry binding.</param>
        /// <param name="cornerNode">Positive incidence-node ID. The result uses the canonical corner coordinates from the plate or its hydrated geometry.</param>
        /// <returns>A completed task containing the identified status and optional six-component result, or a faulted task. Inspect IsSuccessful before accessing Data. An ordinary unsuccessful query completes with its status and no Data.</returns>
        /// <remarks>
        /// <para>Uses the synchronous single-corner query on the calling COM apartment. Validation, any required metadata and geometry reads, and the force query finish before the task is returned. Invocation can block. Call on the STAAD automation thread and coordinate access to the model.</para>
        /// <para>The native query takes only a numeric case selector. The supplied family describes the result metadata. The query does not discover or activate another case.</para>
        /// <para>Successful results copy six finite Double components in global axes at the corner and preserve the reported units and signs. The global interpretation follows the previously sampled STAAD.Pro 2026 build. Validate axes and signs for other builds and contexts. The operation observes existing results without analysis, save, case activation or a freshness guarantee.</para>
        /// <para>Native false or zero discards the entire buffer and returns NativeFailure. Use the current Output adapter after refresh. Binding replacement, validation, malformed reported success and transport failures fault the task with the original exception.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required entity argument is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A supplied identifier is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">A supplied family, entity or binding belongs to an invalid query context. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">An unavailable, stale or disposed binding, an exceeded discovery bound, or invalid native status or data faults the task.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native transport failure faults the task with its original HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">An unavailable native signature faults the task.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate, cornerNode).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerForces>> GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate, Node cornerNode)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCase, plate, cornerNode));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerForces>>(error);
            }
        }

        /// <summary>Resolves case metadata and plate incidence from numeric IDs and returns a settled plate-corner force task.</summary>
        /// <param name="loadCaseId">Positive analyzed case number. Searches primary, combination and reference metadata through the wrapper's current Load binding.</param>
        /// <param name="plateId">Positive plate number. Incidence and corner coordinates are read through the wrapper's current Geometry binding.</param>
        /// <param name="cornerNodeId">Positive incidence-node number within the resolved plate. Pass the node ID rather than a corner ordinal.</param>
        /// <returns>A completed task containing the identified status and optional six-component result, or a faulted task. Inspect IsSuccessful before accessing Data. An ordinary unsuccessful query completes with its status and no Data.</returns>
        /// <remarks>
        /// <para>Uses the synchronous single-corner query on the calling COM apartment. Validation, any required metadata and geometry reads, and the force query finish before the task is returned. Invocation can block. Call on the STAAD automation thread and coordinate access to the model.</para>
        /// <para>Missing or ambiguous case metadata returns MetadataUnavailable before force extraction. Missing plate or corner incidence returns NotFound where the synchronous query identifies absence. The native call uses the numeric case selector and does not activate a case.</para>
        /// <para>Successful results copy six finite Double components in global axes at the corner and preserve the reported units and signs. The global interpretation follows the previously sampled STAAD.Pro 2026 build. Validate axes and signs for other builds and contexts. The operation observes existing results without analysis, save, case activation or a freshness guarantee.</para>
        /// <para>Native false or zero discards the entire buffer and returns NativeFailure. Use the current Output adapter after refresh. Binding replacement, validation, malformed reported success and transport failures fault the task with the original exception.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The required Load or Geometry adapter is unavailable. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A supplied identifier is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">A supplied family, entity or binding belongs to an invalid query context. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">An unavailable, stale or disposed binding, an exceeded discovery bound, or invalid native status or data faults the task.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native transport failure faults the task with its original HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">An unavailable native signature faults the task.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(1, 17, 1).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerForces>> GetPlateCornerForcesAsync(int loadCaseId, int plateId, int cornerNodeId)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCaseId, plateId, cornerNodeId));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerForces>>(error);
            }
        }

        /// <summary>Reads one plate-corner observation through the supplied adapters, resolves the case family and returns a settled task.</summary>
        /// <param name="loadCaseId">Positive load-case or combination number passed to the native query once metadata is resolved.</param>
        /// <param name="plateId">Positive analytical plate ID. The Geometry binding resolves its incidence and coordinates.</param>
        /// <param name="cornerNodeId">Positive incidence-node ID within the resolved plate, rather than a corner ordinal.</param>
        /// <param name="geometry">The same wrapper's current Geometry adapter.</param>
        /// <param name="load">The same wrapper's current Load adapter.</param>
        /// <returns>A settled task. A successful observation retains the resolved case, plate and corner identity and six copied force and moment components. Check IsSuccessful before Data. An ordinary unsuccessful observation completes the task with its status and no Data.</returns>
        /// <remarks>
        /// <para>Reuses the matching synchronous query. All validation, metadata, incidence and native force reads run on the calling COM apartment before the task is returned. Invoke on the STAAD automation thread and coordinate model access. Awaiting observes the completed result or original error.</para>
        /// <para>Searches primary, combination and reference metadata. If the number is missing or occurs in more than one family, returns MetadataUnavailable before reading geometry or forces. Supply the family explicitly when you know which metadata record to use.</para>
        /// <para>Family selection affects metadata. The native call accepts the numeric case selector and receives no family flag. Missing plate or corner incidence can return NotFound. Native false or zero yields NativeFailure and discards the entire buffer.</para>
        /// <para>The copied values represent forces and moments at the corner with the reported units and signs. The global interpretation follows the sampled STAAD.Pro 2026 build. Verify it for other models and builds. The query reads existing results without activating a case, running analysis or certifying freshness.</para>
        /// <para>Pass both adapters from the current acquired wrapper. Reacquire them together with Output after refresh. Null, foreign, stale or replaced bindings, invalid input, malformed native data and dispatch failures fault the task.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The task faults because a required adapter is null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The task faults because an ID is nonpositive.</exception>
        /// <exception cref="System.ArgumentException">The task faults because an adapter does not match the wrapper's current binding or the resolved geometry is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">The task faults because a binding is unavailable, stale or disposed, lookup exceeds its bound, or native status or successful data is malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The task faults with the original transport exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The task faults because a required native signature is unavailable.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(1, 17, 1, wrapper.Geometry, wrapper.Load).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerForces>> GetPlateCornerForcesAsync(int loadCaseId, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCaseId, plateId, cornerNodeId, geometry, load));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerForces>>(error);
            }
        }

        /// <summary>Reads one plate-corner observation using the specified load-case metadata family and returns a settled task.</summary>
        /// <param name="loadCaseId">Positive load-case or combination number passed to the native query once metadata is resolved.</param>
        /// <param name="plateId">Positive analytical plate ID. The Geometry binding resolves its incidence and coordinates.</param>
        /// <param name="cornerNodeId">Positive incidence-node ID within the resolved plate, rather than a corner ordinal.</param>
        /// <param name="loadCaseType">Metadata family to search. Use primary, combination or reference. Repeat load has no independent metadata route.</param>
        /// <param name="geometry">The same wrapper's current Geometry adapter.</param>
        /// <param name="load">The same wrapper's current Load adapter.</param>
        /// <returns>A settled task. A successful observation retains the resolved case, plate and corner identity and six copied force and moment components. Check IsSuccessful before Data. An ordinary unsuccessful observation completes the task with its status and no Data.</returns>
        /// <remarks>
        /// <para>Reuses the matching synchronous query. All validation, metadata, incidence and native force reads run on the calling COM apartment before the task is returned. Invoke on the STAAD automation thread and coordinate model access. Awaiting observes the completed result or original error.</para>
        /// <para>Searches only the supplied metadata family. Use this overload when a case number could occur in more than one family or the intended family is known. If the number is missing in that family, returns MetadataUnavailable and keeps the supplied family in the observation.</para>
        /// <para>Family selection affects metadata. The native call accepts the numeric case selector and receives no family flag. Missing plate or corner incidence can return NotFound. Native false or zero yields NativeFailure and discards the entire buffer.</para>
        /// <para>The copied values represent forces and moments at the corner with the reported units and signs. The global interpretation follows the sampled STAAD.Pro 2026 build. Verify it for other models and builds. The query reads existing results without activating a case, running analysis or certifying freshness.</para>
        /// <para>Pass both adapters from the current acquired wrapper. Reacquire them together with Output after refresh. Null, foreign, stale or replaced bindings, invalid input, malformed native data and dispatch failures fault the task.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The task faults because a required adapter is null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The task faults because an ID is nonpositive or the metadata family is unsupported.</exception>
        /// <exception cref="System.ArgumentException">The task faults because an adapter does not match the wrapper's current binding or the resolved geometry is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">The task faults because a binding is unavailable, stale or disposed, lookup exceeds its bound, or native status or successful data is malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The task faults with the original transport exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The task faults because a required native signature is unavailable.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(1, 17, 1, LoadCaseType.PrimaryLoad, wrapper.Geometry, wrapper.Load).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerForces>> GetPlateCornerForcesAsync(int loadCaseId, int plateId, int cornerNodeId, LoadCaseType loadCaseType, IOSGeometry geometry, IOSLoad load)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCaseId, plateId, cornerNodeId, loadCaseType, geometry, load));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerForces>>(error);
            }
        }

        /// <summary>Reads one plate corner for each distinct requested case and returns a settled task.</summary>
        /// <param name="loadCases">Case metadata selection, enumerated once with a limit of 100,000 entries. Each entry supplies a positive ID and a supported primary, combination or reference family.</param>
        /// <param name="plate">Plate with a positive number. Uses supplied canonical incidence when available or hydrates incomplete incidence through the current Geometry binding.</param>
        /// <param name="cornerNode">Positive incidence-node selector. The result uses coordinates from the plate or hydrated geometry.</param>
        /// <returns>A completed task with an owned, family-aware indexed result set in request order, or a faulted task. Inspect each observation's IsSuccessful before accessing its Data. Ordinary native failures stay indexed alongside successful observations.</returns>
        /// <remarks>
        /// <para>Captures and validates the request selection before native force reads. Identical case, family, plate and corner keys are coalesced in first-seen order. Conflicting metadata for one case identity faults the task. An empty selection returns an empty successful set without a force read.</para>
        /// <para>The synchronous corner reader finishes validation, any required hydration, and sequential native calls on the calling COM apartment before the task is returned. Invocation can block. Use the current Output adapter on the STAAD automation thread and coordinate access to the model.</para>
        /// <para>Each successful observation copies six qualified components in global axes at the corner, with reported units and signs. The family identifies managed metadata. Native Output receives only the numeric case ID. Native false or zero discards the force buffer for that observation and permits the next request. This query does not activate cases or modify the model. Multiple reads do not establish analysis freshness.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required entity or case selection is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The selection exceeds its bound or contains invalid entities, incidence or conflicting metadata. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is missing, disposed or replaced, or native status or data is malformed. The task faults without returning a partial set.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead"), new LoadCase(2, "Live") };
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var results = wrapper.Output.GetPlateCornerForcesAsync(loadCases, plate, cornerNode).GetAwaiter().GetResult();
        /// foreach (var item in results.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(IEnumerable<ILoadCase> loadCases, Plate plate, Node cornerNode)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCases, plate, cornerNode));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads every unique corner of one plate for a single supplied case and returns a settled task.</summary>
        /// <param name="loadCase">Supplied case metadata with a positive ID and a supported primary, combination or reference family.</param>
        /// <param name="plate">Plate with a positive number and populated distinct A, B and C incidence. Supply D for a quadrilateral or omit it for a triangle.</param>
        /// <returns>A completed task with an owned, family-aware indexed result set in request order, or a faulted task. Inspect each observation's IsSuccessful before accessing its Data. Ordinary native failures stay indexed alongside successful observations.</returns>
        /// <remarks>
        /// <para>Captures the supplied case and finite corner coordinates before dispatch. Reads each unique corner once in A, B, C, D order. A repeated fourth corner is coalesced when its coordinates agree. This all-corner overload requires supplied incidence.</para>
        /// <para>The synchronous corner reader finishes validation, any required hydration, and sequential native calls on the calling COM apartment before the task is returned. Invocation can block. Use the current Output adapter on the STAAD automation thread and coordinate access to the model.</para>
        /// <para>Each successful observation copies six qualified components in global axes at the corner, with reported units and signs. The family identifies managed metadata. Native Output receives only the numeric case ID. Native false or zero discards the force buffer for that observation and permits the next request. This query does not activate cases or modify the model. Multiple reads do not establish analysis freshness.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required entity or case selection is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The selection exceeds its bound or contains invalid entities, incidence or conflicting metadata. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is missing, disposed or replaced, or native status or data is malformed. The task faults without returning a partial set.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var results = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate).GetAwaiter().GetResult();
        /// foreach (var item in results.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCase, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads every unique corner of one plate for each supplied load case and returns a completed or faulted task.</summary>
        /// <param name="loadCases">Case metadata sequence with at most 100,000 entries. Each case supplies a positive ID and primary, combination or reference metadata.</param>
        /// <param name="plate">Plate with a positive ID, complete distinct A/B/C incidence, and an optional D node. All supplied coordinates must be finite.</param>
        /// <returns>A completed task with an owned indexed result set or a faulted task. Keys retain the case family, plate and corner identity. Inspect each observation's IsSuccessful before accessing its Data.</returns>
        /// <remarks>
        /// <para>Captures the case sequence once and snapshots the supplied case and plate metadata before force reads. Results follow case sequence order, then A/B/C/D incidence order. The all-corner reader uses supplied incidence. A repeated fourth node is coalesced when its coordinates agree. An empty validated selection produces an empty set.</para>
        /// <para>The expansion allows up to 100,000 corner observations before duplicate request keys are coalesced. First-seen keys keep their order. Conflicting metadata for one case identity or conflicting incidence for one selected plate ID faults the task.</para>
        /// <para>Validation and sequential reads finish on the calling COM apartment before the task is returned. The call can block. Use the current Output adapter on the STAAD automation thread. The query reads model results without activating cases or changing the model.</para>
        /// <para>Successful observations copy six global force and moment components at the corner, in native units and signs. The case family labels the captured metadata. OpenSTAAD receives the numeric case ID only. Native false or zero keeps a failed observation in the set and permits subsequent reads.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required selection, case or plate is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or a case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">A selection exceeds its bound, or supplied metadata, incidence or coordinates are invalid or conflicting. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The Output binding is unavailable, stale or disposed, or native status or data is malformed. The task faults without returning a partial set.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead"), new LoadCase(2, "Live") };
        /// var plate = new Plate(17, new Node(1, 0, 0, 0), new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var results = wrapper.Output.GetPlateCornerForcesAsync(loadCases, plate).GetAwaiter().GetResult();
        /// foreach (var item in results.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(IEnumerable<ILoadCase> loadCases, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCases, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads every unique corner of the selected plates for one supplied load case and returns a completed or faulted task.</summary>
        /// <param name="loadCase">Case metadata with a positive ID and a supported primary, combination or reference family.</param>
        /// <param name="plates">Plate sequence with at most 100,000 entries. Each plate has a positive ID, complete distinct A/B/C incidence, and an optional D node. All supplied coordinates must be finite.</param>
        /// <returns>A completed task with an owned indexed result set or a faulted task. Keys retain the case family, plate and corner identity. Inspect each observation's IsSuccessful before accessing its Data.</returns>
        /// <remarks>
        /// <para>Captures the plate sequence once and snapshots the supplied case and plate metadata before force reads. Results follow plate sequence order, then A/B/C/D incidence order. The all-corner reader uses supplied incidence. A repeated fourth node is coalesced when its coordinates agree. An empty validated selection produces an empty set.</para>
        /// <para>The expansion allows up to 100,000 corner observations before duplicate request keys are coalesced. First-seen keys keep their order. Conflicting metadata for one case identity or conflicting incidence for one selected plate ID faults the task.</para>
        /// <para>Validation and sequential reads finish on the calling COM apartment before the task is returned. The call can block. Use the current Output adapter on the STAAD automation thread. The query reads model results without activating cases or changing the model.</para>
        /// <para>Successful observations copy six global force and moment components at the corner, in native units and signs. The case family labels the captured metadata. OpenSTAAD receives the numeric case ID only. Native false or zero keeps a failed observation in the set and permits subsequent reads.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required selection, case or plate is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or a case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">A selection exceeds its bound, or supplied metadata, incidence or coordinates are invalid or conflicting. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The Output binding is unavailable, stale or disposed, or native status or data is malformed. The task faults without returning a partial set.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var a = new Node(1, 0, 0, 0);
        /// var b = new Node(2, 2, 0, 0);
        /// var c = new Node(3, 2, 2, 0);
        /// var d = new Node(4, 0, 2, 0);
        /// var plates = new[] { new Plate(17, a, b, c), new Plate(18, a, c, d) };
        /// var results = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plates).GetAwaiter().GetResult();
        /// foreach (var item in results.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(ILoadCase loadCase, IEnumerable<Plate> plates)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCase, plates));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads every unique plate corner for each selected case and plate and returns a settled task.</summary>
        /// <param name="loadCases">Case sequence with at most 100,000 entries. Each supplies a positive ID and primary, combination or reference metadata.</param>
        /// <param name="plates">Plate sequence with at most 100,000 entries. Each plate supplies a positive ID, distinct A/B/C incidence, optional D and finite coordinates.</param>
        /// <returns>A completed task with an owned indexed result set or a faulted task. The set retains case family, plate and corner keys, in order, including unsuccessful observations. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>
        /// <para>Captures both sequences and their metadata before reading forces. Visits cases in input order, then plates in input order, then corners in A/B/C/D order. A repeated D node with matching coordinates is coalesced. Uses supplied incidence for all-corner expansion.</para>
        /// <para>The expanded selection is limited to 100,000 corner observations before duplicate request keys are removed. First-seen keys keep their positions. An empty validated selection returns an empty set. Conflicting metadata for one case identity or conflicting incidence for one plate ID faults the task before native dispatch.</para>
        /// <para>Validation and native calls finish on the calling COM apartment before the task is returned. Invocation can block. Use the current Output adapter on the STAAD automation thread. The query reads the existing analysis results without activating a case or changing the model.</para>
        /// <para>Each successful observation captures six global force and moment components at the corner in native units and signs. The family labels managed metadata. The native force call receives the numeric case ID only. A false or zero native force status keeps a failed observation and allows subsequent requests to run.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required selection or entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The selection exceeds its bound, or its requests, metadata, incidence or coordinates are invalid or conflicting. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is stale, missing or disposed, or a native status or output is invalid. The task faults without a partial result.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// var loadCases = new ILoadCase[] { new LoadCase(1, "Dead"), new LoadCase(2, "Live") };
        /// var a = new Node(1, 0, 0, 0);
        /// var b = new Node(2, 2, 0, 0);
        /// var c = new Node(3, 2, 2, 0);
        /// var d = new Node(4, 0, 2, 0);
        /// var plates = new[] { new Plate(17, a, b, c), new Plate(18, a, c, d) };
        /// var results = wrapper.Output.GetPlateCornerForcesAsync(loadCases, plates).GetAwaiter().GetResult();
        /// foreach (var item in results.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCases, plates));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads only the specified case, plate and corner combinations and returns a settled task.</summary>
        /// <param name="requests">Sequence of up to 100,000 non-null requests. Each supplies positive case, plate and corner IDs and a supported primary, combination or reference family.</param>
        /// <returns>A completed task with an owned indexed result set or a faulted task. The set retains case family, plate and corner keys, in order, including unsuccessful observations. Inspect IsSuccessful before accessing Data.</returns>
        /// <remarks>
        /// <para>Captures the requests and supplied metadata before native calls. Exact keys are coalesced in first-seen order. Conflicting case metadata or inconsistent supplied geometry for one plate ID faults the task. An empty sequence returns an empty set.</para>
        /// <para>With supplied A/B/C incidence, the selected ID must belong to the plate and the result uses its canonical coordinates. Otherwise, the current Geometry binding resolves incidence and finite coordinates, reusing each successful plate resolution within the call. A missing resolved plate or a corner absent from resolved incidence produces NotFound. An ordinary incidence failure produces NativeFailure.</para>
        /// <para>Validation and native calls finish on the calling COM apartment before the task is returned. Invocation can block. Use the current Output adapter on the STAAD automation thread. The query reads the existing analysis results without activating a case or changing the model.</para>
        /// <para>Each successful observation captures six global force and moment components at the corner in native units and signs. The family labels managed metadata. The native force call receives the numeric case ID only. A false or zero native force status keeps a failed observation and allows subsequent requests to run.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required selection or entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The selection exceeds its bound, or its requests, metadata, incidence or coordinates are invalid or conflicting. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is stale, missing or disposed, or a native status or output is invalid. The task faults without a partial result.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var a = new Node(1, 0, 0, 0);
        /// var b = new Node(2, 2, 0, 0);
        /// var plate = new Plate(17, a, b, new Node(3, 2, 2, 0));
        /// var requests = new[] { new PlateCornerForcesRequest(loadCase, plate, b), new PlateCornerForcesRequest(loadCase, plate, a) };
        /// var results = wrapper.Output.GetPlateCornerForcesAsync(requests).GetAwaiter().GetResult();
        /// foreach (var item in results.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(IEnumerable<PlateCornerForcesRequest> requests)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(requests));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads one plate corner across numeric load cases using the specified adapters and returns a settled task.</summary>
        /// <param name="loadCaseIds">Sequence of at most 100,000 positive load-case IDs. The reader captures the sequence once and coalesces repeated IDs in first-seen order.</param>
        /// <param name="plateId">Positive native plate ID to resolve through Geometry.</param>
        /// <param name="cornerNodeId">Positive incidence node ID. Coordinates are read from the resolved plate.</param>
        /// <param name="geometry">The current Geometry adapter from this acquired wrapper.</param>
        /// <param name="load">The current Load adapter from this acquired wrapper.</param>
        /// <returns>A completed task with an owned, indexed result set in first-seen ID order, or a faulted task. Check each observation's IsSuccessful before accessing Data. An empty validated selection yields an empty set.</returns>
        /// <remarks>
        /// <para>Discovers metadata across primary, combination and reference cases. A missing or ambiguous number retains MetadataUnavailable without reading forces for that case. Successful metadata is identified by its resolved case family. OpenSTAAD receives the numeric case selector.</para>
        /// <para>Resolves the plate and canonical corner through the current Geometry binding. Successful incidence and coordinates are reused within the batch. A missing plate or unrelated node retains NotFound. An ordinary native failure retains NativeFailure and lets later queries run.</para>
        /// <para>Requires the supplied adapters to belong to this wrapper and rejects stale or replaced bindings. The operation does not change case activation or the model.</para>
        /// <para>Validation and native reads complete on the calling COM apartment before returning the task. The call may block. Preserve the STAAD automation thread and coordinate access to the connected model. Successful results contain six qualified global force and moment components in native units and signs.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required selection, entity or adapter is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or a case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">Metadata, incidence, adapters or the selection are invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is stale, missing or disposed, or a native status or result is malformed. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The connected interface lacks a required native signature. The task faults.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(new[] { 1, 2 }, 17, 1, wrapper.Geometry, wrapper.Load).GetAwaiter().GetResult();
        /// foreach (var item in result.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Components.Fx);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<PlateCornerForcesResultSet> GetPlateCornerForcesAsync(IEnumerable<int> loadCaseIds, int plateId, int cornerNodeId, IOSGeometry geometry, IOSLoad load)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCaseIds, plateId, cornerNodeId, geometry, load));
            }
            catch (Exception error)
            {
                return Task.FromException<PlateCornerForcesResultSet>(error);
            }
        }

        /// <summary>Reads one plate corner in global STAAD XYZ and returns a settled task.</summary>
        /// <param name="loadCase">Supplied metadata with a positive case number and primary, combination or reference family.</param>
        /// <param name="plate">Plate with a positive ID. Complete A/B/C incidence is captured. Otherwise the current Geometry binding resolves incidence and finite coordinates.</param>
        /// <param name="cornerNode">Positive corner-node ID. The selected corner uses the plate's captured or resolved coordinates.</param>
        /// <returns>A completed task with an identified force observation or a faulted task. Check IsSuccessful before reading Data. An ordinary native failure remains available through Status.</returns>
        /// <remarks>
        /// <para>Uses the same global observation as the synchronous alias. Copies the native components directly in global axes without plate-basis rotation or moment transfer. It uses supplied case metadata and passes only the numeric case ID to OpenSTAAD.</para>
        /// <para>The operation uses the canonical corner from supplied or hydrated incidence. A corner outside supplied incidence faults the task. An unresolved plate or a corner absent after native incidence resolution retains NotFound.</para>
        /// <para>Validation and native reads complete on the calling COM apartment before returning the task. The call may block. Preserve the STAAD automation thread and coordinate access to the connected model. Successful results contain six qualified global force and moment components in native units and signs.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required selection, entity or adapter is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or a case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">Metadata, incidence, adapters or the selection are invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is stale, missing or disposed, or a native status or result is malformed. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The connected interface lacks a required native signature. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var result = wrapper.Output.GetPlateCornerForcesInGlobalCoordinatesAsync(loadCase, plate, cornerNode).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerForces>> GetPlateCornerForcesInGlobalCoordinatesAsync(ILoadCase loadCase, Plate plate, Node cornerNode)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForcesInGlobalCoordinates(loadCase, plate, cornerNode));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerForces>>(error);
            }
        }

        /// <summary>Reads one plate-corner observation and projects it into conceptual zero-beta member-local axes.</summary>
        /// <param name="loadCase">Case metadata with a positive case ID and a primary, combination or reference family.</param>
        /// <param name="plate">Plate with a positive ID. Uses supplied A/B/C incidence when complete. Otherwise, the current Geometry binding resolves incidence and coordinates.</param>
        /// <param name="cornerNode">Positive incidence-node ID. Projection uses the plate's canonical corner coordinates.</param>
        /// <param name="otherMemberNode">Distinct positive node ID with finite coordinates. Its position defines the direction from the canonical plate corner.</param>
        /// <returns>A completed task containing the identified observation, or a faulted task. Check IsSuccessful before reading Data. A successful payload keeps the original global packet and the six projected components. An ordinary native failure preserves its status and IDs without a projected payload.</returns>
        /// <remarks>
        /// <para>Local X points from the canonical corner to the supplied direction point. The direction must have finite length greater than 1e-9 native length units. The conceptual basis uses zero beta and leaves MemberId and MemberEnd unset.</para>
        /// <para>Builds a managed local basis using projected global Y, with global Z as the reference near vertical. Rotation preserves the native units, signs and corner reference point. The calculation neither shifts moments nor reads native member-end forces.</para>
        /// <para>Queries OpenSTAAD by numeric case ID. The supplied case family is retained as metadata. Model results are read without changing the model or case activation. Missing resolved incidence can return NotFound.</para>
        /// <para>Validation, any incidence reads, force retrieval and projection run on the calling COM apartment before the task is returned. Invocation can block. Use the STAAD automation thread.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The supplied case data, corner, coordinates or target direction are invalid, or the projection produces a nonfinite value. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is unavailable, stale or disposed, or OpenSTAAD reports malformed status or values.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var otherMemberNode = plate.B;
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate, cornerNode, otherMemberNode).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerMemberForces>> GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCase, plate, cornerNode, otherMemberNode));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerMemberForces>>(error);
            }
        }

        /// <summary>Reads one plate-corner observation and projects it into the managed local axes of a supplied member.</summary>
        /// <param name="loadCase">Case metadata with a positive case ID and a primary, combination or reference family.</param>
        /// <param name="plate">Plate with a positive ID. Uses supplied A/B/C incidence when complete. Otherwise, the current Geometry binding resolves incidence and coordinates.</param>
        /// <param name="cornerNode">Positive incidence-node ID. Projection uses the plate's canonical corner coordinates.</param>
        /// <param name="member">Member with a positive ID, two distinct positive end-node IDs, finite end coordinates more than 1e-9 native length units apart and a finite beta angle in degrees.</param>
        /// <returns>A completed task containing the identified observation, or a faulted task. Check IsSuccessful before reading Data. A successful payload keeps the original global packet and the six projected components. An ordinary native failure preserves its status and IDs without a projected payload.</returns>
        /// <remarks>
        /// <para>Local X follows the supplied start-to-end direction at either end. The corner must match one endpoint ID and its coordinates within 1e-9 native length units. The result retains that member ID, matched end and supplied beta angle.</para>
        /// <para>Builds a managed local basis using projected global Y, with global Z as the reference near vertical. Rotation preserves the native units, signs and corner reference point. The calculation neither shifts moments nor reads native member-end forces.</para>
        /// <para>Queries OpenSTAAD by numeric case ID. The supplied case family is retained as metadata. Model results are read without changing the model or case activation. Missing resolved incidence can return NotFound.</para>
        /// <para>Validation, any incidence reads, force retrieval and projection run on the calling COM apartment before the task is returned. Invocation can block. Use the STAAD automation thread.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The supplied case data, corner, coordinates or target direction are invalid, or the projection produces a nonfinite value. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A required binding is unavailable, stale or disposed, or OpenSTAAD reports malformed status or values.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var result = wrapper.Output.GetPlateCornerForcesAsync(loadCase, plate, cornerNode, member).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerMemberForces>> GetPlateCornerForcesAsync(ILoadCase loadCase, Plate plate, Node cornerNode, Beam member)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForces(loadCase, plate, cornerNode, member));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerMemberForces>>(error);
            }
        }

        /// <summary>Projects an existing global plate-corner packet into a conceptual zero-beta member basis.</summary>
        /// <param name="plateCornerForces">An existing successful global force and moment packet for a single identified plate corner.</param>
        /// <param name="otherMemberNode">A different positive node ID with finite coordinates that define the direction from the original corner.</param>
        /// <returns>A completed task containing a successful managed observation, or a faulted task. The payload retains the original global packet, stable corner identity, local axes and six projected components.</returns>
        /// <remarks>
        /// <para>Local X follows the direction from the global packet's corner to the supplied node. The direction must exceed 1e-9 native length units. The result has zero beta with no member ID or end.</para>
        /// <para>Builds the managed basis using projected global Y, with projected global Z near vertical. Rotates forces and moments at the original corner. Native units and action signs are preserved. No moment transfer or additional result read occurs.</para>
        /// <para>Uses the current Output adapter and checks its captured binding. Validation and projection complete on the calling thread before returning the task, without dispatching work to another COM apartment. The result records a managed operation with no native acknowledgement.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The source packet or a required target entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A target identifier is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The direction, target geometry or corner association is invalid, or projection produces a nonfinite value. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The captured Output binding is disposed or replaced. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var otherMemberNode = plate.B;
        /// var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (source.IsSuccessful)
        /// {
        ///     var result = wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(source.Data, otherMemberNode).GetAwaiter().GetResult();
        ///     System.Console.WriteLine(result.Data.Components.Fx);
        /// }
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerMemberForces>> TransformPlateCornerForcesToMemberLocalAsync(PlateCornerForces plateCornerForces, Node otherMemberNode)
        {
            try
            {
                return Task.FromResult(TransformPlateCornerForcesToMemberLocal(plateCornerForces, otherMemberNode));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerMemberForces>>(error);
            }
        }

        /// <summary>Projects an existing global plate-corner packet into the managed local basis of a supplied beam.</summary>
        /// <param name="plateCornerForces">An existing successful global force and moment packet for a single identified plate corner.</param>
        /// <param name="member">A beam with a positive ID, distinct positive end-node IDs, finite endpoints and a finite beta angle in degrees.</param>
        /// <returns>A completed task containing a successful managed observation, or a faulted task. The payload retains the original global packet, stable corner identity, local axes and six projected components.</returns>
        /// <remarks>
        /// <para>The corner must match a supplied beam end by ID and point within 1e-9 native length units. Local X follows the supplied start-to-end direction at either end. The result records the beam's ID, matched end and supplied beta.</para>
        /// <para>Builds the managed basis using projected global Y, with projected global Z near vertical. Rotates forces and moments at the original corner. Native units and action signs are preserved. No moment transfer or additional result read occurs.</para>
        /// <para>Uses the current Output adapter and checks its captured binding. Validation and projection complete on the calling thread before returning the task, without dispatching work to another COM apartment. The result records a managed operation with no native acknowledgement.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The source packet or a required target entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A target identifier is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The direction, target geometry or corner association is invalid, or projection produces a nonfinite value. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The captured Output binding is disposed or replaced. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var member = new Beam(18, cornerNode, plate.B) { BetaAngle = 30 };
        /// var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (source.IsSuccessful)
        /// {
        ///     var result = wrapper.Output.TransformPlateCornerForcesToMemberLocalAsync(source.Data, member).GetAwaiter().GetResult();
        ///     System.Console.WriteLine(result.Data.Components.Fx);
        /// }
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerMemberForces>> TransformPlateCornerForcesToMemberLocalAsync(PlateCornerForces plateCornerForces, Beam member)
        {
            try
            {
                return Task.FromResult(TransformPlateCornerForcesToMemberLocal(plateCornerForces, member));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerMemberForces>>(error);
            }
        }

        /// <summary>Reads one plate-corner force packet and projects it into zero-beta member-local coordinates.</summary>
        /// <param name="loadCase">Analyzed case with a positive ID and a primary, combination or reference family. Its identity is retained as managed metadata.</param>
        /// <param name="plate">Plate with a positive ID. Complete supplied incidence supplies the coordinates; otherwise the current Geometry binding resolves them.</param>
        /// <param name="cornerNode">Positive node ID identifying the plate corner. The query uses the canonical coordinates from the plate incidence.</param>
        /// <param name="otherMemberNode">A distinct positive node ID with finite coordinates defining the positive local X direction from the canonical corner.</param>
        /// <returns>A completed task containing a status-bearing observation, or a faulted task. Check IsSuccessful before reading Data. A successful observation retains the global source packet and separate local force and moment components. Native rejection or missing resolved incidence preserves status without projected data.</returns>
        /// <remarks>
        /// <para>Reads at most one OpenSTAAD plate-corner force packet for the numeric case ID. The call preserves the captured case family, plate and corner and does not change the model or activate a load case.</para>
        /// <para>The zero-beta basis uses projected global Y, with projected global Z near vertical. The direction must have finite length greater than 1e-9 native length units. Forces and moments keep their original units, action signs and reference point. MemberId and MemberEnd are null.</para>
        /// <para>Validation, any Geometry queries, result retrieval and projection run on the calling COM apartment before the task is returned. Invoke from the STAAD automation thread. Use the successful payload's Source for any later projection from global axes.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required entity is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">An ID is nonpositive or the case family is unsupported. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The case metadata, incidence, corner or target direction is invalid, or projection produces a nonfinite value. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale, unavailable or disposed, or native status or values are malformed. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native signature is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var otherMemberNode = plate.B;
        /// var result = wrapper.Output.GetPlateCornerForcesInMemberLocalCoordinatesAsync(loadCase, plate, cornerNode, otherMemberNode).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCornerMemberForces>> GetPlateCornerForcesInMemberLocalCoordinatesAsync(ILoadCase loadCase, Plate plate, Node cornerNode, Node otherMemberNode)
        {
            try
            {
                return Task.FromResult(GetPlateCornerForcesInMemberLocalCoordinates(loadCase, plate, cornerNode, otherMemberNode));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCornerMemberForces>>(error);
            }
        }

        /// <summary>Projects a detached global plate-corner packet through the legacy plate-result method name.</summary>
        /// <param name="plateCornerForces">The original global corner result from a successful query. For an existing member-local result, supply its Source packet.</param>
        /// <param name="otherMemberNode">A different positive node ID with finite coordinates defining the positive local X direction from the captured corner.</param>
        /// <returns>A completed task containing the managed projected observation, or a faulted task. Its payload retains the unmodified global packet, corner key, axes and projected components.</returns>
        /// <remarks>
        /// <para>Preserves the compatibility entry point. New code can use <see cref="IOSOutput.TransformPlateCornerForcesToMemberLocalAsync(PlateCornerForces, Node)"/>.</para>
        /// <para>The direction from the captured corner must have finite length greater than 1e-9 native length units. Uses zero beta and projected global Y, with projected global Z near vertical. Preserves original units, action signs and the corner reference point. The result has no real member ID or end.</para>
        /// <para>Checks the current Output binding. Validation and projection finish on the calling thread before the task returns, without dispatching work to another COM apartment or making a native result, incidence or load read.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The source packet or direction node is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The direction-node ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The direction is invalid or projection produces a nonfinite value. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The captured Output binding is stale or disposed. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var cornerNode = new Node(1, 0, 0, 0);
        /// var plate = new Plate(17, cornerNode, new Node(2, 2, 0, 0), new Node(3, 2, 2, 0));
        /// var otherMemberNode = plate.B;
        /// var source = wrapper.Output.GetPlateCornerForces(loadCase, plate, cornerNode);
        /// if (source.IsSuccessful)
        /// {
        /// #pragma warning disable CS0618 // Demonstrate the compatibility name.
        ///     var result = wrapper.Output.TransformPlateCornerForcesToMemberLocalPlateResultAsync(source.Data, otherMemberNode).GetAwaiter().GetResult();
        /// #pragma warning restore CS0618
        ///     System.Console.WriteLine(result.Data.Components.Fx);
        /// }
        /// </code></example>
        [Obsolete("Use TransformPlateCornerForcesToMemberLocalAsync(PlateCornerForces, Node).")]
        public Task<OutputQueryResult<PlateCornerMemberForces>> TransformPlateCornerForcesToMemberLocalPlateResultAsync(PlateCornerForces plateCornerForces, Node otherMemberNode) =>
            TransformPlateCornerForcesToMemberLocalAsync(plateCornerForces, otherMemberNode);

        /// <summary>Queries the integrated force and moment resultant along a cut through the supplied plates.</summary>
        /// <param name="plateList">Non-null sequence of up to 100,000 plate occurrences. Null entries are ignored. Supply at least one plate and use positive IDs for all non-null entries.</param>
        /// <param name="loadCaseId">Positive identifier of one analyzed load case or combination.</param>
        /// <param name="startPoint">Finite start point in global XYZ and active OpenSTAAD base length units.</param>
        /// <param name="endPoint">Finite end point in the same coordinates, more than 1e-9 base length units from the start.</param>
        /// <param name="transformForceToGlobal"><see langword="true"/> requests global STAAD XYZ components. <see langword="false"/> requests native cut-line local axes.</param>
        /// <returns>A <see cref="PlateCutLineResult"/> with the captured IDs, endpoints, requested axes and native acknowledgement. Check <see cref="PlateCutLineResult.IsSuccessful"/> before reading <see cref="PlateCutLineResult.Components"/>. Native false or integral zero returns <see cref="OutputQueryStatus.NativeFailure"/> with null components.</returns>
        /// <remarks>
        /// <para>Enumerates the sequence once before dispatch. Distinct IDs retain first-occurrence order. Plate incidence is optional because the native call uses the IDs and the two supplied endpoint arrays.</para>
        /// <para>Runs on the caller's COM apartment and checks the captured Output binding around the native call. The three surface-axis arguments use the native defaults. A successful response must contain one row of six Double components or an equivalent flat six-Double array, including arrays with nonzero lower bounds.</para>
        /// <para>Copies components in native units, order and signs. The operation performs no additional rotation, unit conversion, moment transfer, analysis or model mutation.</para>
        /// <para>Use <see cref="IOSOutput.GetResultantForceAlongLineForPlateList"/> when a successful resultant is required.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="plateList"/> is null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="loadCaseId"/> is nonpositive.</exception>
        /// <exception cref="System.ArgumentException">The list is empty, contains a nonpositive plate ID or exceeds the limit, or an endpoint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">The captured Output binding is stale or disposed, the native acknowledgement is unsupported or a successful response is malformed or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native binding lacks the required signature.</exception>
        /// <example><code>
        /// var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 18 } };
        /// var start = new Point3D(0, 0, 0);
        /// var end = new Point3D(2, 0, 1);
        /// var result = wrapper.Output.QueryPlateCutLineResultant(plates, 1, start, end, transformForceToGlobal: true);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Components.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public PlateCutLineResult QueryPlateCutLineResultant(IEnumerable<Plate> plateList, int loadCaseId,
            Point3D startPoint, Point3D endPoint, bool transformForceToGlobal) =>
            cutLines.Read(plateList, loadCaseId, startPoint, endPoint, transformForceToGlobal);

        /// <summary>Returns the six force and moment components integrated along a cut through the supplied plates.</summary>
        /// <param name="plateList">Non-null sequence of up to 100,000 plate occurrences. Null entries are ignored. Supply at least one plate and use positive IDs for all non-null entries.</param>
        /// <param name="loadCaseId">Positive identifier of one analyzed load case or combination.</param>
        /// <param name="startPoint">Finite start point in global XYZ and active OpenSTAAD base length units.</param>
        /// <param name="endPoint">Finite end point in the same coordinates, more than 1e-9 base length units from the start.</param>
        /// <param name="transformForceToGlobal"><see langword="true"/> requests global STAAD XYZ components. <see langword="false"/> requests native cut-line local axes.</param>
        /// <returns>A new editable <see cref="Forces"/> containing Fx, Fy, Fz, Mx, My and Mz in the requested axes. Changes to this record affect managed values only.</returns>
        /// <remarks>
        /// <para>Enumerates the sequence once before dispatch. Distinct IDs retain first-occurrence order. Plate incidence is optional because the native call uses the IDs and the two supplied endpoint arrays.</para>
        /// <para>Runs on the caller's COM apartment and checks the captured Output binding around the native call. The three surface-axis arguments use the native defaults. A successful response must contain one row of six Double components or an equivalent flat six-Double array, including arrays with nonzero lower bounds.</para>
        /// <para>Copies components in native units, order and signs. The operation performs no additional rotation, unit conversion, moment transfer, analysis or model mutation.</para>
        /// <para>Native false or integral zero raises <see cref="System.InvalidOperationException"/>. Use <see cref="IOSOutput.QueryPlateCutLineResultant"/> to inspect an ordinary native rejection.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="plateList"/> is null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="loadCaseId"/> is nonpositive.</exception>
        /// <exception cref="System.ArgumentException">The list is empty, contains a nonpositive plate ID or exceeds the limit, or an endpoint is invalid.</exception>
        /// <exception cref="System.InvalidOperationException">OpenSTAAD rejects the cut, the captured Output binding is stale or disposed, the native acknowledgement is unsupported or a successful response is malformed or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport fails. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native binding lacks the required signature.</exception>
        /// <example><code>
        /// var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 18 } };
        /// var start = new Point3D(0, 0, 0);
        /// var end = new Point3D(2, 0, 1);
        /// var forces = wrapper.Output.GetResultantForceAlongLineForPlateList(plates, 1, start, end, transformForceToGlobal: false);
        /// System.Console.WriteLine(forces.Fx);
        /// </code></example>
        public Forces GetResultantForceAlongLineForPlateList(IEnumerable<Plate> plateList, int loadCaseId,
            Point3D startPoint, Point3D endPoint, bool transformForceToGlobal) =>
            QueryPlateCutLineResultant(plateList, loadCaseId, startPoint, endPoint, transformForceToGlobal).Components?.ToForces()
                ?? throw new InvalidOperationException("OpenSTAAD failed to calculate the resultant force along the plate cut line.");

        /// <summary>Retrieves the integrated six-component plate cut-line resultant as a task for an already analyzed case.</summary>
        /// <param name="plateList">Non-null sequence of up to 100,000 plate occurrences. Null entries are skipped. At least one plate with a positive ID is required, and every supplied plate ID must be positive.</param>
        /// <param name="loadCaseId">Positive native ID of one analyzed load case or combination.</param>
        /// <param name="startPoint">Finite cut start point in global XYZ in the active OpenSTAAD base length units.</param>
        /// <param name="endPoint">Finite cut end point in the same coordinates, more than 1e-9 base length units from <paramref name="startPoint"/>.</param>
        /// <param name="transformForceToGlobal"><see langword="true"/> requests global STAAD XYZ. <see langword="false"/> requests the native cut-line local axes.</param>
        /// <returns>A completed task containing a fresh, editable <see cref="Forces"/> with Fx, Fy, Fz, Mx, My and Mz. Native rejection, invalid inputs and failed result reads fault the task.</returns>
        /// <remarks>
        /// <para>Validation and the native read finish on the caller's COM apartment before the method returns. Invocation can block. Awaiting the task observes the result or rethrows the original error. Call from the apartment that owns the binding and coordinate access to the same model.</para>
        /// <para>The plate sequence is enumerated once and duplicate IDs keep their first-occurrence order. The native call uses the IDs and global endpoints and applies the default surface axes. Valid data contains six finite Double components in a single row or a flat array. Nonzero array lower bounds are supported.</para>
        /// <para>The result uses native units, signs and component order. Editing it changes the managed copy only. The read performs no unit conversion, extra rotation, moment transfer, model mutation, case activation or analysis. Reacquire Output after refreshing bindings.</para>
        /// <para>Native false or integral zero faults the task. To read that rejection as data, use <see cref="IOSOutput.QueryPlateCutLineResultant"/>.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="plateList"/> is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="loadCaseId"/> is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The plate sequence is empty, has a nonpositive ID or exceeds its limit, or an endpoint is invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The task faults if OpenSTAAD rejects the cut, the Output binding is stale or disposed, the status is undocumented, or a successful response is incomplete, malformed or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The required signature is unavailable on the native binding. The task faults.</exception>
        /// <example><code>
        /// var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 18 } };
        /// var start = new Point3D(0, 0, 0);
        /// var end = new Point3D(2, 0, 1);
        /// var forces = wrapper.Output.GetResultantForceAlongLineForPlateListAsync(plates, 1, start, end, transformForceToGlobal: false)
        ///     .GetAwaiter().GetResult();
        /// System.Console.WriteLine(forces.Fx);
        /// </code></example>
        public Task<Forces> GetResultantForceAlongLineForPlateListAsync(IEnumerable<Plate> plateList, int loadCaseId,
            Point3D startPoint, Point3D endPoint, bool transformForceToGlobal)
        {
            try
            {
                return Task.FromResult(GetResultantForceAlongLineForPlateList(plateList, loadCaseId,
                    startPoint, endPoint, transformForceToGlobal));
            }
            catch (Exception error)
            {
                return Task.FromException<Forces>(error);
            }
        }

        /// <summary>Retrieves the five native plate-center stress components for one supplied load case and plate as a task.</summary>
        /// <param name="loadCase">Non-null case metadata with a positive native result case ID, defined case and load type values, and no embedded NUL in its title. The ID selects the analyzed case or combination.</param>
        /// <param name="plate">Non-null plate with a positive ID. Only the ID selects the plate. Incidence and coordinates are optional.</param>
        /// <returns>A completed task with a typed observation and the captured plate and case IDs. Check <see cref="OutputQueryResult{T}.IsSuccessful"/> before reading <see cref="OutputQueryResult{T}.Data"/>. Native false or integral zero completes the task with <see cref="OutputQueryStatus.NativeFailure"/> and no data. Validation, binding, malformed response and transport errors fault the task.</returns>
        /// <remarks>
        /// <para>Validation and the native read finish on the caller's COM apartment before the method returns. Invocation can block. Awaiting observes the result or rethrows the original error. Call from the apartment that owns the binding and coordinate access to the same model.</para>
        /// <para>Uses the same single <c>GetAllPlateCenterForces</c> read as <see cref="IOSOutput.GetPlateCenterForces(ILoadCase, Plate)"/>. Copies five finite components in order: Sqx and Sqy are transverse shear, Sx and Sy are axial stresses, and Sxy is in-plane shear. The stresses use native plate-local axes, face signs and units.</para>
        /// <para>This read uses established analysis results without running analysis, activating cases, resolving case titles, hydrating geometry, interpolating other locations or changing the native model. Reacquire Output after refreshing bindings.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="loadCase"/> or <paramref name="plate"/> is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The plate or case ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The supplied case metadata is invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The task faults if the Output binding is stale or disposed, the status is undocumented, or a successful response is incomplete, malformed or nonfinite.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The required signature is unavailable on the native binding. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterForcesAsync(loadCase, plate).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Sqx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCenterForces>> GetPlateCenterForcesAsync(ILoadCase loadCase, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlateCenterForces(loadCase, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCenterForces>>(error);
            }
        }

        /// <summary>Reads the plate-local center moments per unit width for one plate and analyzed case as a task.</summary>
        /// <param name="loadCase">Non-null case metadata with a positive result case ID and valid family, type and title values.</param>
        /// <param name="plate">Non-null plate with a positive ID. Only the ID is used. Incidence and coordinates are optional.</param>
        /// <returns>A settled task with an identified <see cref="PlateCenterMoments"/> observation. Check <see cref="OutputQueryResult{T}.IsSuccessful"/> before reading <see cref="OutputQueryResult{T}.Data"/>. Native rejection completes the task with <see cref="OutputQueryStatus.NativeFailure"/>.</returns>
        /// <remarks>
        /// <para>Uses the same <c>GetAllPlateCenterMoments</c> read as <see cref="IOSOutput.GetPlateCenterMoments(ILoadCase, Plate)"/>. Copies finite Mx, My and Mxy in the reported plate-local axes and units. Each component is a moment per unit width. Use the plate-center composite query when you also need the stress families.</para>
        /// <para>Validation and the native read finish on the calling COM apartment before the task is returned. Invoke on the STAAD automation thread. The read uses existing results and does not activate a load case or run analysis. Reacquire Output after a binding refresh.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The case or plate is null. The task faults.</exception>
        /// <exception cref="System.ArgumentException">An ID or case metadata value is invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale or disposed, or the native status or successful payload is malformed. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Dispatch failed. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterMomentsAsync(loadCase, plate).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Mxy);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCenterMoments>> GetPlateCenterMomentsAsync(ILoadCase loadCase, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlateCenterMoments(loadCase, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCenterMoments>>(error);
            }
        }

        /// <summary>Reads the complete plate-center result families for the requested case and plate pairs as a task.</summary>
        /// <param name="loadCases">Non-null sequence of cases or combinations with positive IDs and valid metadata. Duplicate requests are preserved. Conflicting metadata for one case ID fails validation.</param>
        /// <param name="plates">Non-null sequence of plates with positive IDs. Incidence is optional and duplicate plate occurrences are preserved.</param>
        /// <returns>A settled task with an owned batch containing one identified observation per requested pair, including ordinary native failures. An empty validated selection gives an empty batch.</returns>
        /// <remarks>
        /// <para>Captures both sequences before dispatch and limits each selection and the number of Cartesian pairs to 100,000. The order is case first, then plate. The composite reads five stresses, three moments per unit width, top and bottom von Mises stress and top and bottom normal principal stresses. Values retain their native axes, signs and units.</para>
        /// <para>A native rejection yields an unsuccessful row whose observations retain the contributing native query evidence. Other pairs continue. A successful row contains all four result families. Validation, native transport, binding and malformed-success errors fault the task without exposing a partial batch.</para>
        /// <para>Work finishes sequentially on the calling COM apartment before the task is returned. Invoke on the STAAD automation thread. The method reads existing model results without activating cases or running analysis and does not establish snapshot freshness.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">A required sequence or entry is null. The task faults.</exception>
        /// <exception cref="System.ArgumentException">An ID, case metadata, selection limit or conflicting case identity is invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale or disposed, or the native status or successful payload is malformed. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Dispatch failed. The task preserves the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plates = new[] { new Plate { Id = 17 }, new Plate { Id = 18 } };
        /// var batch = wrapper.Output.GetPlateCenterResultsAsync(new[] { loadCase }, plates).GetAwaiter().GetResult();
        /// foreach (var result in batch.Items)
        ///     if (result.IsSuccessful) System.Console.WriteLine(result.Data.Moments.Mxy);
        ///     else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputBatchResult<PlateCenterResults>> GetPlateCenterResultsAsync(IEnumerable<ILoadCase> loadCases, IEnumerable<Plate> plates)
        {
            try
            {
                return Task.FromResult(GetPlateCenterResults(loadCases, plates));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputBatchResult<PlateCenterResults>>(error);
            }
        }

        /// <summary>Retrieves four result families for one plate center as a task.</summary>
        /// <param name="loadCase">Non-null case metadata with a positive ID for an analyzed case or combination, defined case and load types, and no embedded NUL in its title.</param>
        /// <param name="plate">Non-null plate with a positive ID. Only the ID selects the plate.</param>
        /// <returns>A completed task containing the captured plate and case IDs and the four contributing <see cref="OutputObservation"/> records. Check <see cref="OutputQueryResult{T}.IsSuccessful"/> before reading <see cref="OutputQueryResult{T}.Data"/>. If a native read reports ordinary failure, the first failure determines the status and no composite data is available. Invalid inputs, stale bindings, malformed native output and transport failures fault the task.</returns>
        /// <remarks>
        /// <para>Validation and native reads finish on the caller's COM apartment before the method returns. Invocation can block. Awaiting the task returns the observation or rethrows the original error. Reacquire Output after refreshing bindings.</para>
        /// <para>Reads forces, moments, von Mises stresses and normal principal stresses in that order through the existing single-plate query. Ordinary native failure still permits the remaining reads and all four statuses are retained in <see cref="OutputQueryResult{T}.Observations"/>. The four calls are sequential observations. Successful data holds copied values and captured case metadata. It preserves native plate-local axes, top/bottom face conventions and each family's units.</para>
        /// <para>The query reads existing analysis results. It performs no geometry hydration, case activation, model change or unit conversion.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="loadCase"/> or <paramref name="plate"/> is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The case or plate ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The case metadata is invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale or disposed, the native status is undocumented or successful data is unwritten, malformed or nonfinite. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterResultsAsync(loadCase, plate).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.VonMises.Top);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCenterResults>> GetPlateCenterResultsAsync(ILoadCase loadCase, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlateCenterResults(loadCase, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCenterResults>>(error);
            }
        }

        /// <summary>Retrieves top and bottom von Mises stresses at one plate center as a task.</summary>
        /// <param name="loadCase">Non-null case metadata with a positive ID for an analyzed case or combination, defined case and load types, and no embedded NUL in its title.</param>
        /// <param name="plate">Non-null plate with a positive ID. Only the ID selects the plate.</param>
        /// <returns>A completed task containing the requested plate and case IDs and a typed observation. Read <see cref="PlateCenterVonMises.Top"/> and <see cref="PlateCenterVonMises.Bottom"/> from <see cref="OutputQueryResult{T}.Data"/> after checking <see cref="OutputQueryResult{T}.IsSuccessful"/>. Native false or integral zero completes the task with <see cref="OutputQueryStatus.NativeFailure"/> and no data. Invalid inputs, stale bindings, malformed native output and transport failures fault the task.</returns>
        /// <remarks>
        /// <para>Validation and native reads finish on the caller's COM apartment before the method returns. Invocation can block. Awaiting the task returns the observation or rethrows the original error. Reacquire Output after refreshing bindings.</para>
        /// <para>Calls <c>GetPlateCenterVonMisesStresses</c> once and requires two written finite stresses on success. Values use the native top/bottom face conventions and stress units. A written zero is a valid stress value. Plate incidence and coordinates are unused.</para>
        /// <para>The query reads existing analysis results. It performs no geometry hydration, case activation, model change or unit conversion.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="loadCase"/> or <paramref name="plate"/> is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The case or plate ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The case metadata is invalid. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale or disposed, the native status is undocumented or successful data is unwritten, malformed or nonfinite. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlateCenterVonMisesAsync(loadCase, plate).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Top);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlateCenterVonMises>> GetPlateCenterVonMisesAsync(ILoadCase loadCase, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlateCenterVonMises(loadCase, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlateCenterVonMises>>(error);
            }
        }

        /// <summary>Reads top and bottom normal principal stresses at one plate center as a task.</summary>
        /// <param name="loadCase">Non-null metadata with a positive analyzed load case or combination ID, defined case and load types, and no embedded NUL in the title.</param>
        /// <param name="plate">Non-null plate with a positive ID. Only the ID selects the plate.</param>
        /// <returns>A completed task with the captured plate and case IDs and a status-bearing observation. Check <see cref="OutputQueryResult{T}.IsSuccessful"/> before reading <see cref="OutputQueryResult{T}.Data"/>. Native false or integral zero returns <see cref="OutputQueryStatus.NativeFailure"/> with no data.</returns>
        /// <remarks>
        /// <para>Validation and native reads finish on the caller's COM apartment before this method returns an already completed or faulted task. Invocation can block. Awaiting a faulted task rethrows the original exception. Reacquire Output after refreshing the binding.</para>
        /// <para>Calls <c>GetPlateCenterNormalPrincipalStresses</c> once. Success requires four finite written stresses in maximum-top, minimum-top, maximum-bottom, minimum-bottom order. Native top and bottom face conventions and stress units are preserved. The read uses no plate geometry or interpolation.</para>
        /// <para>Reads existing results without running analysis, activating a case, converting units or changing the model.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="loadCase"/> or <paramref name="plate"/> is null. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The case metadata is invalid. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The plate or case ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale or disposed, the native status is undocumented or successful output is incomplete, malformed or nonfinite. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// ILoadCase loadCase = new LoadCase(1, "Dead");
        /// var plate = new Plate { Id = 17 };
        /// var result = wrapper.Output.GetPlatePrincipalStressesAsync(loadCase, plate).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.MaximumTop);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<PlatePrincipalStresses>> GetPlatePrincipalStressesAsync(ILoadCase loadCase, Plate plate)
        {
            try
            {
                return Task.FromResult(GetPlatePrincipalStresses(loadCase, plate));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<PlatePrincipalStresses>>(error);
            }
        }

        /// <summary>Reads the total applied loads and reactions for one analyzed load case as a task.</summary>
        /// <param name="loadCaseId">Positive native load-case ID for which to read the static check.</param>
        /// <returns>A completed task with the captured case ID and a status-bearing observation of the applied-load and reaction totals. Check <see cref="OutputQueryResult{T}.IsSuccessful"/> before reading <see cref="OutputQueryResult{T}.Data"/>. Native false or integral zero returns <see cref="OutputQueryStatus.NativeFailure"/> with no data.</returns>
        /// <remarks>
        /// <para>Validation and native reads finish on the caller's COM apartment before this method returns an already completed or faulted task. Invocation can block. Awaiting a faulted task rethrows the original exception. Reacquire Output after refreshing the binding.</para>
        /// <para>Calls <c>GetStaticCheckResult</c> once. Success requires two complete buffers of six finite values each in FX, FY, FZ, MX, MY, MZ order. Forces and Reactions retain global axes, native signs, units and moment reference conventions. Use the copied components to perform any caller-defined equilibrium comparison.</para>
        /// <para>Reads existing results without running analysis, activating a case, converting units or changing the model.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">The case ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is stale or disposed, the native status is undocumented or successful output is incomplete, malformed or nonfinite. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetStaticCheckResultAsync(1).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Forces.Fx);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<StaticCheckResult>> GetStaticCheckResultAsync(int loadCaseId)
        {
            try
            {
                return Task.FromResult(GetStaticCheckResult(loadCaseId));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<StaticCheckResult>>(error);
            }
        }

        /// <summary>Reads applied-load and reaction totals for an ordered selection of analyzed cases as a task.</summary>
        /// <param name="loadCaseIds">Non-null sequence of up to 100,000 positive native case IDs. Input order and duplicate IDs are preserved.</param>
        /// <returns>A completed task containing an ordered batch of per-case observations, or a faulted task if validation or a read throws. Empty input produces an empty successful batch. Inspect each item's IsSuccessful before consuming Data.</returns>
        /// <remarks>
        /// <para>Enumerates and validates the selection once, then reads on the caller's COM apartment. Invocation may block until the task is settled. Each successful response contains two completely written six-component totals in FX, FY, FZ, MX, MY, MZ order.</para>
        /// <para>Totals preserve native global axes, units, signs and reference-point conventions. Ordinary native rejection preserves that case in the batch with NativeFailure and allows the next case to be read. A fault returns no partial batch. The operation reads existing results without activating cases, running analysis or changing the model.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException"><paramref name="loadCaseIds"/> is null. The task faults.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">A case ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.ArgumentException">The selection exceeds the supported size. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The Output binding is stale or disposed, native status is unsupported or a successful response is incomplete, malformed or nonfinite. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// var batch = wrapper.Output.GetStaticCheckResultsAsync(new[] { 1, 2, 1 }).GetAwaiter().GetResult();
        /// foreach (var item in batch.Items)
        ///     if (item.IsSuccessful) System.Console.WriteLine(item.Data.Reactions.Fz);
        ///     else System.Console.WriteLine(item.Status);
        /// </code></example>
        public Task<OutputBatchResult<StaticCheckResult>> GetStaticCheckResultsAsync(IEnumerable<int> loadCaseIds)
        {
            try
            {
                return Task.FromResult(GetStaticCheckResults(loadCaseIds));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputBatchResult<StaticCheckResult>>(error);
            }
        }

        /// <summary>Reads the applied support action opposite to the STAAD support reaction for one analyzed case as a task.</summary>
        /// <param name="supportId">Positive native node ID of the support in the analyzed model.</param>
        /// <param name="loadCaseId">Positive native case ID whose reaction to read.</param>
        /// <returns>A completed task with the support and case IDs and a status-bearing observation, or a faulted task if validation or a read throws. Native false or integral zero returns NativeFailure with no data.</returns>
        /// <remarks>
        /// <para>Reads the native support reaction once on the caller's COM apartment before returning a settled task. Invocation can block. Requires six written finite values before publishing the applied action and negates FX, FY, FZ, MX, MY and MZ. Global axes and native units are preserved.</para>
        /// <para>Use GetSupportReactions to obtain the original native sign convention. This method reads existing results without activating a case, performing analysis or changing the model. Reacquire Output after refreshing the binding.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">The support or case ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The Output binding is stale or disposed, native status is unsupported or a successful response is incomplete, malformed or nonfinite. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failure faults the task with the original exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetSupportForcesAsync(supportId: 17, loadCaseId: 1).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Mz);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<ForceComponents>> GetSupportForcesAsync(int supportId, int loadCaseId)
        {
            try
            {
                if (supportId <= 0) throw new ArgumentOutOfRangeException(nameof(supportId));
                return Task.FromResult(GetSupportForces(supportId, loadCaseId));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<ForceComponents>>(error);
            }
        }

        /// <summary>Reads the six STAAD support reaction components for one analyzed case as a task.</summary>
        /// <param name="supportId">Positive native node ID of the support in the analyzed model.</param>
        /// <param name="loadCaseId">Positive native ID of the analyzed load case.</param>
        /// <returns>A settled task containing the support and case IDs. Native failure produces a NativeFailure result without force data. A thrown validation or interop error faults the task.</returns>
        /// <remarks>
        /// <para>Preserves native global axes, units and signs for FX, FY, FZ, MX, MY and MZ. Use GetSupportForcesAsync for the opposite applied support action, or GetSupportReactions for the synchronous form.</para>
        /// <para>Reads once on the calling COM apartment before returning. Invocation can block. A successful response must contain all six finite values. No case activation, analysis or model update occurs. Reacquire Output after refreshing the binding.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentOutOfRangeException">The support or load case ID is nonpositive. The task faults.</exception>
        /// <exception cref="System.InvalidOperationException">The binding is disposed or changed, the native status is invalid, or a successful response has invalid or unwritten components. The task faults.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The task faults with the original native exception and HRESULT.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native method is unavailable. The task faults.</exception>
        /// <example><code>
        /// var result = wrapper.Output.GetSupportReactionsAsync(supportId: 17, loadCaseId: 1).GetAwaiter().GetResult();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fz);
        /// else System.Console.WriteLine(result.Status);
        /// </code></example>
        public Task<OutputQueryResult<ForceComponents>> GetSupportReactionsAsync(int supportId, int loadCaseId)
        {
            try
            {
                if (supportId <= 0) throw new ArgumentOutOfRangeException(nameof(supportId));
                if (loadCaseId <= 0) throw new ArgumentOutOfRangeException(nameof(loadCaseId));

                return Task.FromResult(queries.WithBinding(_ => GetSupportReactions(supportId, loadCaseId)));
            }
            catch (Exception error)
            {
                return Task.FromException<OutputQueryResult<ForceComponents>>(error);
            }
        }

        /// <summary>Reads the native stress and resultant components at a point on a plate for one analyzed case.</summary>
        /// <param name="pId">Positive analytical plate identifier.</param>
        /// <param name="lcId">Positive result case or combination number.</param>
        /// <param name="stressPoint">Finite global X, Y and Z coordinates of the evaluation point in native length units. The node ID is unused.</param>
        /// <param name="facingPoint">Finite global X, Y and Z coordinates used by OpenSTAAD to orient the request. Use the same length units as <paramref name="stressPoint"/>. The node ID is unused.</param>
        /// <returns>An owned <see cref="PlateStressResult"/> containing the 32 finite Double values in native order. Its named properties retain native dimensions, index categories and sign conventions.</returns>
        /// <remarks><para>STAAD.Pro interprets the evaluation and facing geometry. The wrapper submits two three-Double coordinate arrays and checks that native success supplied a complete one-dimensional 32-Double result. Reference outputs remain internal. The result retains the native component units and signs. The wrapper performs no interpolation, rotation, case activation, analysis or save.</para><para>Call on the established COM apartment using the current Output adapter and already available results. The captured native binding is checked before and after the request. Reacquire Output after refreshing the wrapper. Result freshness and engineering suitability depend on the model and native analysis.</para></remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="pId"/> or <paramref name="lcId"/> is nonpositive.</exception>
        /// <exception cref="ArgumentNullException">Either point is null.</exception>
        /// <exception cref="ArgumentException">Either point contains a nonfinite coordinate.</exception>
        /// <exception cref="InvalidOperationException">The native binding is stale or disposed, or OpenSTAAD rejected the query or supplied an invalid status or result array.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Output receiver does not expose the native operation.</exception>
        /// <example><code>
        /// var point = new StaadPro.Interop.Entities.Node(1.0, 0.0, 1.0);
        /// var facing = new StaadPro.Interop.Entities.Node(2.0, 0.0, 1.0);
        /// var stress = wrapper.Output.GetPlateStressAtPoint(17, 1, point, facing);
        /// System.Console.WriteLine(stress.TopMax);
        /// </code></example>
        public PlateStressResult GetPlateStressAtPoint(int pId, int lcId, Node stressPoint, Node facingPoint) =>
            queries.WithBinding<PlateStressResult>(native => PlatePointStressReader.Read((object)native, pId, lcId, stressPoint, facingPoint));
    }
}
