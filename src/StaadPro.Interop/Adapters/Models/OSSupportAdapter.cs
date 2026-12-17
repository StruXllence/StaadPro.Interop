using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Enums.Support;
using System.Collections.Generic;
using System.Linq;
using StaadPro.Interop.Models.Support;
using StaadPro.Interop.Interfaces;
using StaadPro.Interop.Services.Support;
using System;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Models;

namespace StaadPro.Interop.Adapters.Models
{
    /// <summary>Provides typed Support operations through the captured native binding.</summary>
    /// <remarks>Common reviewed 2024–2026 operations use an internal shared service; no partial adapter or artificial per-year duplicate is used.</remarks>
    public sealed class OSSupportAdapter : OSBaseAdapter, IOSSupport
    {
        private readonly SupportService service;
        /// <summary>Captures the supplied wrapper’s Support interface without calling its native functions.</summary>
        /// <param name="wrapper">The connected wrapper whose RawSupport must be non-null.</param>
        /// <exception cref="ArgumentNullException">The wrapper or its RawSupport binding is null.</exception>
        public OSSupportAdapter(OpenStaadWrapper wrapper) : base(wrapper)
        {
            ComObject = wrapper.RawSupport ?? throw new ArgumentNullException(nameof(wrapper.RawSupport));
            service = new SupportService(wrapper, (object)ComObject);
        }

        /// <summary>Gets the captured native Support automation object.</summary>
        /// <value>The same object that RawSupport exposed at construction; refresh the wrapper after reopening a model.</value>
        public dynamic ComObject { get; }
        #region Support discovery, foundation observations and explicit mutations

        /// <summary>Assigns an existing support definition to one analytical node by ID.</summary>
        /// <param name="supportInstance">Reference to the support definition in the current model. Its <see cref="ISupport.Id"/> must be positive.</param>
        /// <param name="nId">Positive analytical node ID receiving the definition.</param>
        /// <returns>The current <see cref="IOSSupport"/> adapter after OpenSTAAD acknowledges success, so operations may be chained.</returns>
        /// <remarks><para>When to use: Attach a definition already present in this model. A new definition can be created with <see cref="CreateFixedSupport"/> or another creation operation. After checking its result, wrap the returned positive support ID in a <see cref="SupportReference"/>. This call submits a one-element Int32 node array. An integral zero acknowledges native success and -1 raises an exception.</para><para>Runs synchronously on the caller's established COM apartment using the guarded Support binding. Reacquire Support after refreshing the wrapper. The caller supplies valid IDs from the current model. No save, retry, rollback or read-back occurs. A native change may precede an exception.</para></remarks>
        /// <exception cref="ArgumentNullException"><paramref name="supportInstance"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The support definition ID or <paramref name="nId"/> is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The captured binding is stale or disposed, or native assignment failed or returned an undocumented status.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support receiver does not expose the native operation.</exception>
        /// <example><code>
        /// var definition = new StaadPro.Interop.Models.Support.SupportReference(4);
        /// StaadPro.Interop.Adapters.Interfaces.IOSSupport current = support.AssignSupportToNode(definition, 11);
        /// </code></example>
        public IOSSupport AssignSupportToNode(ISupport supportInstance, int nId)
        {
            int supportId = ReadAssignmentSupportId(supportInstance);
            if (nId <= 0)
                throw new ArgumentOutOfRangeException(nameof(nId));

            var result = AssignSupportToNodes(supportId, new[] { nId }, 1);
            if (!result.IsSuccessful)
                throw new InvalidOperationException($"OpenSTAAD rejected support {supportId} assignment to node {nId} (status {result.NativeReturnCode}).");
            return this;
        }

        /// <summary>Assigns an existing support definition to one supplied analytical node.</summary>
        /// <param name="supportInstance">A reference to an existing definition in the current model. Its <see cref="ISupport.Id"/> must be positive.</param>
        /// <param name="node">The receiving node. Its analytical ID must be positive. Coordinates are unused.</param>
        /// <returns>The current <see cref="IOSSupport"/> adapter after native acknowledgement.</returns>
        /// <remarks><para>When to use: Attach a definition already present in the active model. Only the node ID is passed to the native routine, in a one-element Int32 array. Native zero acknowledges success. Native -1 raises an exception.</para><para>Runs synchronously on the caller's established COM apartment using the guarded Support binding. Reacquire Support after refreshing the wrapper. Assignment is separate from saving and read-back.</para></remarks>
        /// <exception cref="ArgumentNullException">The definition reference or node is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The definition ID or node ID is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The captured binding is stale or disposed, or native assignment failed or returned an undocumented status.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support receiver does not expose the native operation.</exception>
        /// <example><code>
        /// var definition = new StaadPro.Interop.Models.Support.SupportReference(4);
        /// var node = new StaadPro.Interop.Entities.Node { Id = 11 };
        /// StaadPro.Interop.Adapters.Interfaces.IOSSupport current = support.AssignSupportToNode(definition, node);
        /// </code></example>
        public IOSSupport AssignSupportToNode(ISupport supportInstance, Node node)
        {
            if (node == null)
                throw new ArgumentNullException(nameof(node));
            int nodeId = node.Id;
            if (nodeId <= 0)
                throw new ArgumentOutOfRangeException(nameof(node), "The analytical node ID must be positive.");

            return AssignSupportToNode(supportInstance, nodeId);
        }

        /// <summary>Assigns an existing support definition to a sequence of analytical node IDs.</summary>
        /// <param name="supportInstance">A reference to an existing definition in the current model. Its <see cref="ISupport.Id"/> must be positive.</param>
        /// <param name="nodeIds">Up to 100,000 positive analytical node IDs in the current model. The sequence is captured once, preserving order and duplicates.</param>
        /// <returns>The current <see cref="IOSSupport"/> adapter after native acknowledgement or when the selection is empty.</returns>
        /// <remarks><para>When to use: Attach a definition already present in the active model. A single native call receives the complete Int32 array. An empty sequence performs no native assignment. Native zero acknowledges success. Native -1 raises an exception and may follow partial changes.</para><para>Runs synchronously on the caller's established COM apartment using the guarded Support binding. Reacquire Support after refreshing the wrapper. Assignment is separate from saving and read-back. Use the integer-definition overload for a structured acknowledgement.</para></remarks>
        /// <exception cref="ArgumentNullException">The definition reference or node sequence is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The definition ID or at least one node ID is nonpositive.</exception>
        /// <exception cref="ArgumentException">The node sequence exceeds 100,000 entries.</exception>
        /// <exception cref="InvalidOperationException">The captured binding is stale or disposed, or native assignment failed or returned an undocumented status.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support receiver does not expose the native operation.</exception>
        /// <example><code>
        /// var definition = new StaadPro.Interop.Models.Support.SupportReference(4);
        /// StaadPro.Interop.Adapters.Interfaces.IOSSupport current = support.AssignSupportToNodes(definition, new[] { 11, 12 });
        /// </code></example>
        public IOSSupport AssignSupportToNodes(ISupport supportInstance, IEnumerable<int> nodeIds) =>
            AssignSupportToNodeSelection(supportInstance, nodeIds, nameof(nodeIds));

        /// <summary>Assigns an existing support definition to a sequence of analytical nodes.</summary>
        /// <param name="supportInstance">A reference to an existing definition in the current model. Its <see cref="ISupport.Id"/> must be positive.</param>
        /// <param name="nodes">Up to 100,000 non-null nodes with positive analytical IDs. IDs are captured once in sequence order, including duplicates. Coordinates are unused.</param>
        /// <returns>The current <see cref="IOSSupport"/> adapter after native acknowledgement or when the sequence is empty.</returns>
        /// <remarks><para>When to use: Attach the same existing definition to several nodes in the active model. The complete selection is validated before one native assignment receives the analytical IDs. An empty selection performs no native assignment. Native zero acknowledges success. Native -1 raises an exception and may follow partial assignment.</para><para>Call on the established COM apartment using the current Support binding. Reacquire Support after refreshing the wrapper. Saving and assignment read-back are separate operations.</para></remarks>
        /// <exception cref="ArgumentNullException">The definition reference or the node sequence is null.</exception>
        /// <exception cref="ArgumentException">The sequence contains a null node or exceeds 100,000 entries.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The definition ID or a node ID is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The captured binding is stale or disposed, or native assignment failed or returned an undocumented status.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support receiver does not expose the native operation.</exception>
        /// <example><code>
        /// var definition = new StaadPro.Interop.Models.Support.SupportReference(4);
        /// var nodes = new[] { new StaadPro.Interop.Entities.Node { Id = 11 }, new StaadPro.Interop.Entities.Node { Id = 12 } };
        /// StaadPro.Interop.Adapters.Interfaces.IOSSupport current = support.AssignSupportToNodes(definition, nodes);
        /// </code></example>
        public IOSSupport AssignSupportToNodes(ISupport supportInstance, IEnumerable<Node> nodes)
        {
            if (nodes == null)
                throw new ArgumentNullException(nameof(nodes));

            return AssignSupportToNodeSelection(supportInstance,
                nodes.Select(node => node?.Id ?? throw new ArgumentException("The selection contains a null node.", nameof(nodes))),
                nameof(nodes));
        }

        private IOSSupport AssignSupportToNodeSelection(ISupport supportInstance, IEnumerable<int> nodeIds, string parameterName)
        {
            int supportId = ReadAssignmentSupportId(supportInstance);
            var result = service.AssignSupportToNodes(supportId, nodeIds, 100000, parameterName);
            if (!result.IsSuccessful && result.Status != SupportMutationStatus.NoOperation)
                throw new InvalidOperationException($"OpenSTAAD rejected support {supportId} assignment to {result.NodeIds.Count} nodes (status {result.NativeReturnCode}).");
            return this;
        }

        private static int ReadAssignmentSupportId(ISupport supportInstance)
        {
            if (supportInstance == null)
                throw new ArgumentNullException(nameof(supportInstance));
            int supportId = supportInstance.Id;
            if (supportId <= 0)
                throw new ArgumentOutOfRangeException(nameof(supportInstance), "The support definition ID must be positive.");
            return supportId;
        }

        /// <summary>Creates one support definition and records its native reference on the supplied request.</summary>
        /// <param name="supportInstance">An unused <see cref="SupportCreation"/> request for fixed, pinned, fixed-but, elastic mat, elastic footing or plate mat.</param>
        /// <returns>The current <see cref="IOSSupport"/> adapter after qualified success. The request then exposes the created positive ID.</returns>
        /// <remarks><para>When to use: Create a definition before assigning it to nodes or plates. Foundation properties use native model units. Plate mat creation passes a scalar modulus for one direction or three native values for all directions. Save and assignment are separate.</para><para>Runs synchronously on the calling COM apartment with captured binding checks. The adapter records the new ID after OpenSTAAD acknowledges it. Reacquire after refresh. A native change may remain after an exception, so inspect model state before retrying.</para></remarks>
        /// <exception cref="ArgumentNullException">The request is null.</exception>
        /// <exception cref="ArgumentException">The supplied reference does not describe a creation operation or its definition data is invalid.</exception>
        /// <exception cref="InvalidOperationException">The request was used or is in progress, the binding is invalid, or native creation rejected the definition or supplied a malformed result.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native Support binding lacks the required operation.</exception>
        /// <example><code>
        /// var request = new StaadPro.Interop.Models.Support.SupportCreation(StaadPro.Interop.Enums.SupportType.Fixed);
        /// support.CreateSupport(request);
        /// System.Console.WriteLine(request.Id);
        /// </code></example>
        public IOSSupport CreateSupport(ISupport supportInstance)
        {
            if (supportInstance == null)
                throw new ArgumentNullException(nameof(supportInstance));
            if (!(supportInstance is SupportCreation request))
                throw new ArgumentException("Use a SupportCreation request to supply the definition parameters.", nameof(supportInstance));

            request.BeginCreation();
            int id = 0;
            try
            {
                SupportMutationResult result = request.SupportType switch
                {
                    SupportType.Fixed => CreateFixedSupport(),
                    SupportType.Pinned => CreatePinnedSupport(),
                    SupportType.FixedBut => CreateFixedButSupport(request.FixedBut),
                    SupportType.ElasticMat => CreateElasticMat(request.Direction.Value, request.SubgradeModulus,
                        request.PrintInfluenceAreas, request.SpringType),
                    SupportType.ElasticFooting => CreateElasticFooting(request.Length, request.Width,
                        request.Direction.Value, request.SubgradeModulus),
                    SupportType.PlateMat => service.CreatePlateMat(request),
                    _ => throw new ArgumentOutOfRangeException(nameof(supportInstance))
                };

                if (!result.IsSuccessful || !result.SupportId.HasValue)
                    throw new InvalidOperationException($"OpenSTAAD rejected support creation via {result.NativeFunction} (code {result.NativeReturnCode}).");
                id = result.SupportId.Value;
                return this;
            }
            finally
            {
                request.CompleteCreation(id);
            }
        }

        /// <summary>Reads the requested elastic mat definitions and resolves their assignments from supplied node objects.</summary>
        /// <param name="allNodes">Supplied model nodes. The first node with a matching positive ID is used. Null or unnumbered entries are ignored.</param>
        /// <param name="emSupportIds">Positive elastic mat definition IDs, up to 100,000 input entries. Repeated IDs are queried once.</param>
        /// <returns>A set containing one <see cref="ElasticMatSupportSnapshot"/> per requested distinct definition. An empty ID sequence returns an empty set.</returns>
        /// <remarks><para>When to use: Supply explicit definition IDs and reuse nodes you already have. Each snapshot retains the full native assignment ID list, including IDs that do not resolve to a supplied node. A failed or inconsistent definition read throws before the method returns any snapshots.</para><para>Runs synchronously on the caller's established COM apartment using the captured Support binding. Native moduli retain model units. Detail and assigned-node count are checked again after each list read. Other model changes may occur between observations. This operation performs no Geometry lookup or model edit.</para></remarks>
        /// <exception cref="ArgumentNullException">Either input sequence is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A support definition ID is nonpositive.</exception>
        /// <exception cref="ArgumentException">The support ID sequence exceeds the managed selection limit.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale or disposed, a native read is rejected or malformed, the assignment limit is exceeded, or the observed definition changes during its read.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support receiver does not expose the native operation.</exception>
        /// <example><code>
        /// var nodes = new[] { new StaadPro.Interop.Entities.Node { Id = 11 }, new StaadPro.Interop.Entities.Node { Id = 12 } };
        /// foreach (var item in support.GetAllElasticMatSupports(nodes, new[] { 4 }))
        ///     System.Console.WriteLine(item.Id);
        /// </code></example>
        public HashSet<ISupport> GetAllElasticMatSupports(IEnumerable<Node> allNodes, IEnumerable<int> emSupportIds) =>
            service.GetAllElasticMatSupports(allNodes, emSupportIds);

        /// <summary>Reads the requested elastic mat definitions and hydrates their assigned nodes from the current model.</summary>
        /// <param name="geometry">Current Geometry adapter from this Support adapter's wrapper. Both bindings must belong to the same active model.</param>
        /// <param name="emSupportIds">Positive elastic mat definition IDs, up to 100,000 input entries. Repeated IDs are queried once.</param>
        /// <returns>One <see cref="ElasticMatSupportSnapshot"/> per distinct requested definition. Each snapshot includes the full native assignment ID list and detached nodes in the same order. An empty ID sequence returns an empty set without native calls.</returns>
        /// <remarks><para>Use this overload when you have the definition IDs and need the current global node coordinates. Each distinct assigned node is read once per call and shared across matching results. Coordinates and moduli retain native model units.</para><para>Runs synchronously on the caller's established COM apartment. Verifies both bindings and qualifies detail, assignment count and each written coordinate. A failed or inconsistent observation throws before any set is returned. External edits may occur between observations. Reacquire Geometry and Support after refresh.</para></remarks>
        /// <exception cref="ArgumentNullException">Either input is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A support definition ID is nonpositive.</exception>
        /// <exception cref="ArgumentException">Geometry belongs to another wrapper, or the ID sequence exceeds the managed selection limit.</exception>
        /// <exception cref="InvalidOperationException">A binding is stale or disposed, a native read is rejected or malformed, a coordinate is unwritten or nonfinite, or a definition changes during its read.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">An acquired binding does not expose the required native operation.</exception>
        /// <example><code>
        /// var mats = support.GetAllElasticMatSupports(wrapper.Geometry, new[] { 4 });
        /// foreach (var mat in mats)
        ///     System.Console.WriteLine(mat.Id);
        /// </code></example>
        public HashSet<ISupport> GetAllElasticMatSupports(IOSGeometry geometry, IEnumerable<int> emSupportIds) =>
            service.GetAllElasticMatSupports(geometry, emSupportIds);

        /// <summary>Reads one elastic mat support definition and resolves its assigned nodes using a caller-supplied lookup.</summary>
        /// <param name="supportId">Positive native elastic mat definition ID.</param>
        /// <param name="getNodeById">Resolves a positive assigned node ID to the matching node from the same model. Return null when the node is unavailable.</param>
        /// <returns>A snapshot with qualified definition data, all native assignment IDs, and resolved node references in native order.</returns>
        /// <remarks>
        /// <para>Use this method when you need one definition and already have a node lookup. For multiple definitions or hydration from the current Geometry binding, use GetAllElasticMatSupports.</para>
        /// <para>Finishes the native detail and assignment checks on the calling COM apartment before calling the resolver, at most once per distinct ID. The lookup runs outside the native read scope. It must return the requested ID and keep the returned IDs stable. Resolver exceptions propagate. Native values retain their model units.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The node lookup is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The support ID is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The native binding changed, the definition or assignment list could not be qualified, or the resolver returned a different node ID.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native request failed. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable.</exception>
        /// <example><code>
        /// var nodes = new System.Collections.Generic.Dictionary&lt;int, StaadPro.Interop.Entities.Node&gt;
        /// {
        ///     [11] = new StaadPro.Interop.Entities.Node { Id = 11 }
        /// };
        /// var mat = support.GetElasticMatSupport(4, id => nodes.TryGetValue(id, out var node) ? node : null);
        /// System.Console.WriteLine(mat.AssignedNodeIds.Count);
        /// </code></example>
        public ElasticMatSupportSnapshot GetElasticMatSupport(int supportId, Func<int, Node> getNodeById) =>
            service.GetElasticMatSupport(supportId, getNodeById);

        /// <summary>Refreshes one existing elastic mat support object with verified native data and its assigned nodes.</summary>
        /// <param name="emSupport">The object to refresh. Its positive definition ID must belong to the active model.</param>
        /// <param name="getNodeById">Looks up each distinct assigned node from the same model. Return null to leave that ID unresolved.</param>
        /// <returns>The same <paramref name="emSupport"/> instance with the new definition and assignments.</returns>
        /// <remarks>
        /// <para>Use this method when an application keeps a support object and needs to refresh it while preserving object identity. Capture <see cref="ElasticMatSupport.Snapshot"/> for one consistent view of the reported properties and assignments.</para>
        /// <para>The adapter reads and verifies the definition and list on the calling COM apartment before invoking the resolver. It keeps all native assignment IDs and the resolved node references in native order. Keep those node IDs stable and use one model per support object. The previous snapshot is preserved if any native read or resolver call fails. Native values retain their model units.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The support object or resolver is null.</exception>
        /// <exception cref="InvalidOperationException">The binding changed, the native definition or list failed verification, or a resolver result has a different ID.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native call failed. Its original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The Support binding lacks a required native query.</exception>
        /// <example><code>
        /// var target = new StaadPro.Interop.Entities.ElasticMatSupport(4);
        /// var node = new StaadPro.Interop.Entities.Node { Id = 11 };
        /// var updated = support.PopulateElasticMatSupport(target, id => id == node.Id ? node : null);
        /// Console.WriteLine(updated.SubgradeModulus);
        /// </code></example>
        public ElasticMatSupport PopulateElasticMatSupport(ElasticMatSupport emSupport, Func<int, Node> getNodeById) =>
            service.PopulateElasticMatSupport(emSupport, getNodeById);

        /// <summary>Reads selected elastic mat definitions and resolves their assigned nodes using one caller-supplied lookup.</summary>
        /// <param name="emSupportIds">Up to 100,000 positive native elastic mat definition IDs. Duplicate IDs are read once in first occurrence order.</param>
        /// <param name="getNodeById">Resolves a positive assigned node ID to the matching node from the same model. Return null when the node is unavailable.</param>
        /// <returns>A set containing one <see cref="ElasticMatSupportSnapshot"/> per requested definition, or an empty set for an empty selection. Each snapshot preserves all assignment IDs and the native order of matching node references.</returns>
        /// <remarks>
        /// <para>Use this method when you have the elastic mat definition IDs and a shared node lookup. It qualifies every definition and assignment list on the calling COM apartment, then invokes the lookup outside the native read scope at most once per distinct assigned ID across the whole batch.</para>
        /// <para>Native values retain their model units. The batch supports up to 100,000 assignments per definition and 1,000,000 assignments overall. The lookup must keep the returned node IDs stable. Resolver exceptions propagate. Model changes between native reads can affect the snapshots.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The definition ID sequence or node lookup is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A supplied definition ID is nonpositive.</exception>
        /// <exception cref="ArgumentException">The supplied sequence exceeds 100,000 IDs.</exception>
        /// <exception cref="InvalidOperationException">The binding changed, native data could not be qualified, an assignment limit was exceeded, or the resolver returned a different node ID.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native request failed. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable.</exception>
        /// <example><code>
        /// var node = new StaadPro.Interop.Entities.Node { Id = 11 };
        /// var mats = support.GetElasticMatSupports(new[] { 4, 7 }, id => id == node.Id ? node : null);
        /// System.Console.WriteLine(mats.Count);
        /// </code></example>
        public HashSet<ISupport> GetElasticMatSupports(IEnumerable<int> emSupportIds, Func<int, Node> getNodeById) =>
            service.GetElasticMatSupports(emSupportIds, getNodeById);

        /// <summary>Groups supplied nodes by their current ordinary nodal support definition.</summary>
        /// <param name="allNodesInModel">Available analytical nodes. The first node for each positive ID is used. Null and unnumbered entries are skipped.</param>
        /// <returns>A detached read-only sequence of <see cref="NodalSupportSnapshot"/> results, in the order each native definition was first observed. Assigned nodes keep the caller's references in native supported-node order.</returns>
        /// <remarks><para>Use this overload when you already hold node objects. It matches against the current supported-node inventory and reads the native definition reference and six degrees for pinned, fixed, fixed-but, enforced and enforced-but supports. Other support types are omitted. Each matched node is classified once, and each distinct ordinary definition produces one snapshot.</para><para>Runs synchronously on the caller's established COM apartment. The native inventory is bounded to 100,000 supported nodes. Coordinates are unused. The six degree observations preserve native support axes and stiffness units. External edits between observations may affect the result.</para></remarks>
        /// <exception cref="ArgumentNullException">The supplied node sequence is null.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale or disposed, native retrieval fails, the supported-node limit is exceeded, or IDs, types or degree outputs are inconsistent or malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support binding lacks a required native operation.</exception>
        /// <example><code>
        /// var available = new[] { new StaadPro.Interop.Entities.Node { Id = 11 }, new StaadPro.Interop.Entities.Node { Id = 12 } };
        /// foreach (var item in support.GetAllNodalSupports(available))
        ///     System.Console.WriteLine(item.Id);
        /// </code></example>
        public IEnumerable<ISupport> GetAllNodalSupports(IEnumerable<Node> allNodesInModel) =>
            service.GetAllNodalSupports(allNodesInModel);

        /// <summary>Groups supplied nodes by their current ordinary nodal support definition.</summary>
        /// <param name="forNodes">Available analytical nodes. The first node for each positive ID is used. Null and unnumbered entries are skipped.</param>
        /// <returns>A detached read-only sequence of <see cref="NodalSupportSnapshot"/> results, in the order each native definition was first observed. Assigned nodes keep the caller's references in native supported-node order.</returns>
        /// <remarks><para>Use this overload when you already hold node objects. It matches against the current supported-node inventory and reads the native definition reference and six degrees for pinned, fixed, fixed-but, enforced and enforced-but supports. Other support types are omitted. Each matched node is classified once, and each distinct ordinary definition produces one snapshot.</para><para>Runs synchronously on the caller's established COM apartment. The native inventory is bounded to 100,000 supported nodes. Coordinates are unused. The six degree observations preserve native support axes and stiffness units. External edits between observations may affect the result.</para></remarks>
        /// <exception cref="ArgumentNullException">The supplied node sequence is null.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale or disposed, native retrieval fails, the supported-node limit is exceeded, or IDs, types or degree outputs are inconsistent or malformed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired Support binding lacks a required native operation.</exception>
        /// <example><code>
        /// var available = new[] { new StaadPro.Interop.Entities.Node { Id = 11 }, new StaadPro.Interop.Entities.Node { Id = 12 } };
        /// foreach (var item in support.GetNodalSupports(available))
        ///     System.Console.WriteLine(item.Id);
        /// </code></example>
        public IEnumerable<ISupport> GetNodalSupports(IEnumerable<Node> forNodes)
        {
            if (forNodes == null)
                throw new ArgumentNullException(nameof(forNodes));
            return service.GetAllNodalSupports(forNodes);
        }

        /// <summary>Reads ordinary nodal support assignments and their node coordinates from the current model.</summary>
        /// <param name="geometry">The current Geometry adapter from this Support adapter's wrapper.</param>
        /// <returns>An owned read-only sequence of <see cref="NodalSupportSnapshot"/> results in first-observed native definition order. Each result holds detached nodes in native supported-node order and their corresponding support observations.</returns>
        /// <remarks><para>When to use: Pass the current Geometry adapter when you need active-model coordinates. The method reads the native supported-node inventory, then qualifies pinned, fixed, fixed-but, enforced and enforced-but definitions and their six degree observations. It reads global coordinates once per matched node. Coordinates and spring stiffnesses retain their native units. The restraint observations retain native support axes.</para><para>Runs synchronously on the caller's established COM apartment. The supported-node inventory is bounded to 100,000 entries. Malformed coordinates, native reads or replacement of an acquired binding stop the read before any results are returned. External model edits can occur between observations. Reacquire both adapters after refreshing the wrapper.</para></remarks>
        /// <exception cref="ArgumentNullException">Geometry is null.</exception>
        /// <exception cref="ArgumentException">Geometry belongs to another wrapper.</exception>
        /// <exception cref="InvalidOperationException">A binding is stale or disposed, the supported-node inventory is too large, or native definition, assignment or coordinate observations are missing, malformed or inconsistent.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">An acquired binding lacks a required native operation.</exception>
        /// <example><code>
        /// foreach (var item in support.GetAllNodalSupports(wrapper.Geometry))
        /// {
        ///     var snapshot = (StaadPro.Interop.Models.Support.NodalSupportSnapshot)item;
        ///     foreach (var node in snapshot.AssignedNodes)
        ///         System.Console.WriteLine(node.X);
        /// }
        /// </code></example>
        public IEnumerable<ISupport> GetAllNodalSupports(IOSGeometry geometry) =>
            service.GetAllNodalSupports(geometry);

        /// <summary>Reads every plate mat support definition and matches its assigned plate IDs against supplied plates.</summary>
        /// <param name="allPlates">Plate objects from the active model. The first object with each positive ID is kept. Null entries and nonpositive IDs are ignored.</param>
        /// <returns>A new set of <see cref="PlateMatSupportSnapshot"/> instances, or an empty set when the model reports no plate mat definitions. Each instance includes every native assignment ID in order and its resolved plate references.</returns>
        /// <remarks>
        /// <para>Use this overload when the active model's plate objects are already available. An empty collection still reads definitions and assignment IDs. AssignedPlates omits IDs absent from the collection.</para>
        /// <para>Reads zero-based definition indices, positive definition IDs, native direction and spring flags, and all three subgrade outputs. Subgrade values are returned as reported by the installed OpenSTAAD build in its model units. Bentley corrected subgrade unit conversions in STAAD.Pro 2026.0.1.</para>
        /// <para>Enumerates the supplied plates once and reads synchronously on the caller's COM apartment. Compares definition data around assignment reads and checks the final definition count. External edits can occur between reads. Reacquire Support after a wrapper refresh.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="allPlates"/> is null.</exception>
        /// <exception cref="ArgumentException">The supplied sequence exceeds 1,000,000 entries.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale, the native result is missing, inconsistent or malformed, or the scan exceeds its definition or assignment bounds.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">OpenSTAAD rejects a call. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The native binding lacks a required plate mat function.</exception>
        /// <example><code>
        /// var plates = new[] { new StaadPro.Interop.Entities.Plate { Id = 11 } };
        /// foreach (var item in support.GetAllPlateMatSupports(plates))
        /// {
        ///     var mat = (StaadPro.Interop.Models.Support.PlateMatSupportSnapshot)item;
        ///     System.Console.WriteLine($"Plate mat {mat.Id} has {mat.AssignedPlateIds.Count} assignments");
        /// }
        /// </code></example>
        public HashSet<ISupport> GetAllPlateMatSupports(IEnumerable<Plate> allPlates) =>
            service.GetAllPlateMatSupports(allPlates);

        /// <summary>Reads plate mat support definitions and hydrates assigned plates through the active Geometry binding.</summary>
        /// <param name="geometry">The current Geometry adapter from the same open wrapper as this Support adapter.</param>
        /// <returns>A new set of <see cref="PlateMatSupportSnapshot"/> instances with their native assignment IDs and detached plate objects. An empty model returns an empty set.</returns>
        /// <remarks>
        /// <para>Use this overload when you need current plate incidence and global node coordinates. Within one query, a plate assigned to more than one definition shares the same detached object. Shared corner IDs also reuse their node objects.</para>
        /// <para>Reads ordered plate incidence and finite coordinates in native units. A zero fourth ID produces a null fourth corner. A positive fourth ID keeps the corresponding node, including a repeated closing corner. Plate properties other than its ID and incidence retain their defaults.</para>
        /// <para>Uses the same plate mat definition and assignment checks as the supplied-plate overload. The synchronous read checks both captured bindings on the caller's COM apartment. Reacquire both adapters after refreshing the wrapper. External edits can occur between native reads.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="geometry"/> is null.</exception>
        /// <exception cref="ArgumentException">The Geometry adapter belongs to another wrapper.</exception>
        /// <exception cref="InvalidOperationException">A binding is stale or native definitions, incidence or coordinates fail validation.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native call fails. Its exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native function is unavailable.</exception>
        /// <example><code>
        /// foreach (var item in support.GetAllPlateMatSupports(wrapper.Geometry))
        /// {
        ///     var mat = (StaadPro.Interop.Models.Support.PlateMatSupportSnapshot)item;
        ///     foreach (var plate in mat.AssignedPlates)
        ///         System.Console.WriteLine($"Plate {plate.Id} starts at node {plate.A.Id}");
        /// }
        /// </code></example>
        public HashSet<ISupport> GetAllPlateMatSupports(IOSGeometry geometry) =>
            service.GetAllPlateMatSupports(geometry);

        /// <summary>Reads one plate mat definition and resolves its assigned plates with a caller-supplied lookup.</summary>
        /// <param name="supportId">Positive native plate mat definition ID.</param>
        /// <param name="getPlateById">Lookup for a plate with the requested ID from the same model. Return null when a plate is unavailable.</param>
        /// <returns>A snapshot with the verified definition, every assigned plate ID and the resolved caller-owned plates in native assignment order.</returns>
        /// <remarks>
        /// <para>Use this method when you know the definition ID and already have a plate lookup. Use GetAllPlateMatSupports to read the definition inventory or hydrate plate geometry through the current wrapper.</para>
        /// <para>The native read finishes on the calling COM apartment before the resolver is invoked. Missing plates are omitted from AssignedPlates and retained in AssignedPlateIds. A resolver may run other managed work. Keep returned IDs stable and use the same model. The original resolver exception propagates. Native moduli retain model units.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The lookup is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The definition ID is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale or changes during the call, native data cannot be qualified, or the resolver returns a different plate ID.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native request fails. The original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable.</exception>
        /// <example><code>
        /// var available = new System.Collections.Generic.Dictionary&lt;int, StaadPro.Interop.Entities.Plate&gt;
        /// {
        ///     [11] = new StaadPro.Interop.Entities.Plate { Id = 11 }
        /// };
        /// var mat = support.GetPlateMatSupport(17, id => available.TryGetValue(id, out var plate) ? plate : null);
        /// System.Console.WriteLine(mat.AssignedPlateIds.Count);
        /// </code></example>
        public PlateMatSupportSnapshot GetPlateMatSupport(int supportId, Func<int, Plate> getPlateById) =>
            service.GetPlateMatSupport(supportId, getPlateById);

        /// <summary>Refreshes an existing plate mat object with the verified native definition and plate assignments.</summary>
        /// <param name="pmSupport">The object to refresh. Use a positive plate mat definition ID from the same model.</param>
        /// <param name="getPlateById">Maps each assigned ID to a plate from the same model. Return null for an unavailable plate.</param>
        /// <returns>The same <paramref name="pmSupport"/> instance with the new snapshot.</returns>
        /// <remarks>
        /// <para>Use this method when an application keeps a plate mat object and needs to refresh its three moduli,
        /// foundation direction, print flag, spring behavior and assignments. Use <see cref="PlateMatSupport.Snapshot"/> for
        /// a consistent observation of all values. Moduli retain native units.</para>
        /// <para>Verifies the native data on the calling COM apartment before invoking the resolver once
        /// for each assigned ID. Unresolved plate IDs remain in the snapshot. Keep returned plate IDs stable.
        /// Native and resolver failures preserve the prior snapshot and the resolver's exception propagates.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The plate mat object or resolver is null.</exception>
        /// <exception cref="InvalidOperationException">The Support binding changed, the native definition or assignment data failed verification, or the resolver returned a different ID.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native request fails. Its original exception propagates.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native query is unavailable.</exception>
        /// <example><code>
        /// var target = new StaadPro.Interop.Entities.PlateMatSupport(17);
        /// var loadedPlate = new StaadPro.Interop.Entities.Plate { Id = 11 };
        /// var result = support.PopulatePlateMatSupport(target, id => id == loadedPlate.Id ? loadedPlate : null);
        /// Console.WriteLine(result.SubgradeModulus2);
        /// </code></example>
        public PlateMatSupport PopulatePlateMatSupport(PlateMatSupport pmSupport, Func<int, Plate> getPlateById) =>
            service.PopulatePlateMatSupport(pmSupport, getPlateById);

        /// <summary>Reads all plate mat support definitions and resolves their assigned plates with a caller-supplied lookup.</summary>
        /// <param name="getPlateById">Resolves a positive plate ID from the same model. Return null when the object is unavailable.</param>
        /// <returns>A new set with one <see cref="PlateMatSupportSnapshot"/> per native definition. Each snapshot preserves all native assignment IDs and the order of the resolved plate references. An empty inventory yields an empty set.</returns>
        /// <remarks>
        /// <para>Use this method when you have a resolver and need the complete plate mat inventory. It qualifies the native definitions, assignment lists and final definition count on the caller's COM apartment before invoking the resolver. The resolver runs outside the native read scope once per distinct assigned plate ID across the scan.</para>
        /// <para>Unresolved IDs remain in AssignedPlateIds. Keep each returned plate's ID stable. The resolver must use the same model and exceptions from the resolver propagate. Native values retain their model units. The scan permits 100,000 definitions, 100,000 assignments per definition and 1,000,000 assignments in total. External edits can affect observations between calls.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">The plate resolver is null.</exception>
        /// <exception cref="InvalidOperationException">The Support binding changed, a native result could not be qualified, the scan exceeded a bound, or the resolver returned a mismatched plate ID.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native request fails. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable.</exception>
        /// <example><code>
        /// var plate = new StaadPro.Interop.Entities.Plate { Id = 11 };
        /// var mats = support.GetPlateMatSupports(id => id == plate.Id ? plate : null);
        /// System.Console.WriteLine(mats.Count);
        /// </code></example>
        public HashSet<ISupport> GetPlateMatSupports(Func<int, Plate> getPlateById) =>
            service.GetPlateMatSupports(getPlateById);

        /// <summary>Reads the plate mat definitions assigned to a supplied plate selection.</summary>
        /// <param name="forPlates">Selected plate objects from the active model. Selection uses the positive IDs also present in the catalog.</param>
        /// <param name="allPlates">The plate catalog from the same model. The first object for each positive ID is used.</param>
        /// <returns>A set of <see cref="PlateMatSupportSnapshot"/> instances for the matching definitions. Each snapshot preserves all native assignment IDs and every resolved plate in native order.</returns>
        /// <remarks>
        /// <para>Use this method when inspecting plate mat definitions that affect a plate selection. Each supplied sequence is enumerated once, including when the same sequence is passed twice. Null objects, nonpositive IDs and duplicate IDs do not add selection entries. A selection with no catalog IDs returns an empty set without a native scan.</para>
        /// <para>Qualifies the native definition inventory and assignment reads on the caller's COM apartment before resolving matches. Each supplied sequence and the total native assignments are limited to 1,000,000 entries. Native definition fields retain their model units. Reacquire Support after refreshing the wrapper.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">A supplied sequence is null.</exception>
        /// <exception cref="ArgumentException">A supplied sequence exceeds its supported bound.</exception>
        /// <exception cref="InvalidOperationException">The binding is stale, the inventory or assignment data could not be qualified, or a native read exceeded its supported bound.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native request fails. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable.</exception>
        /// <example><code>
        /// var plates = new[] { new StaadPro.Interop.Entities.Plate { Id = 11 } };
        /// var mats = support.GetPlateMatSupports(plates, plates);
        /// System.Console.WriteLine(mats.Count);
        /// </code></example>
        public HashSet<ISupport> GetPlateMatSupports(IEnumerable<Plate> forPlates, IEnumerable<Plate> allPlates) =>
            service.GetPlateMatSupports(forPlates, allPlates);

        /// <summary>Reads the model nodes that OpenSTAAD reports as supported, with their global coordinates.</summary>
        /// <param name="geometry">The current Geometry adapter from this Support adapter's wrapper.</param>
        /// <param name="nThreads">A compatibility value from 1 through 512. Calls run sequentially on the caller's established COM apartment.</param>
        /// <returns>A new set of detached nodes with positive native IDs and finite coordinates in the model's input length units. An empty inventory gives an empty set.</returns>
        /// <remarks>
        /// <para>Use this overload when you need the supported nodes and their coordinates. Use GetSupportedNodeIds for IDs only or GetAllNodalSupports for ordinary nodal restraint definitions and assignments.</para>
        /// <para>Reads the qualified Support inventory and hydrates each distinct reported node once without scanning all model nodes. Reacquire both adapters after refreshing the wrapper. External model edits can occur between reads.</para>
        /// </remarks>
        /// <exception cref="System.ArgumentNullException">The Geometry adapter is null.</exception>
        /// <exception cref="System.ArgumentException">The Geometry adapter belongs to another wrapper.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">The thread count is outside the supported range.</exception>
        /// <exception cref="System.InvalidOperationException">A binding is stale, a native result is invalid, or the support inventory cannot be qualified.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native call fails. The original exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native method is unavailable.</exception>
        /// <example><code>
        /// foreach (var node in support.GetAllSupportNodes(wrapper.Geometry, nThreads: 1))
        ///     System.Console.WriteLine($"{node.Id}: {node.X}, {node.Y}, {node.Z}");
        /// </code></example>
        public HashSet<Node> GetAllSupportNodes(IOSGeometry geometry, int nThreads) =>
            service.GetAllSupportNodes(geometry, nThreads);

        /// <summary>Returns the supplied nodes whose IDs occur in the current native support inventory.</summary>
        /// <param name="fromNodes">Nodes from the active model. Null entries and nonpositive IDs are ignored. Keep IDs stable during the call.</param>
        /// <param name="nThreads">Compatibility value from 1 through 512. OpenSTAAD calls execute sequentially.</param>
        /// <returns>A new set retaining the caller's comparer and each matching node object. Empty input returns an empty set.</returns>
        /// <remarks>
        /// <para>Use this method when node objects are already available. The query checks the reported supported-node count around the native array read. An empty supplied set requires no native reads.</para>
        /// <para>Matches by analytical ID and preserves supplied coordinates and other data. Access the current Support adapter on the caller's established COM apartment. Reacquire the adapter after refreshing the wrapper. External model edits can occur between reads.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="fromNodes"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The thread count is outside the supported range.</exception>
        /// <exception cref="InvalidOperationException">The binding or native inventory is invalid, the support count changes, or more than 100,000 supported nodes are reported.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native call fails. Its exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native route is unavailable.</exception>
        /// <example><code>
        /// var nodes = new System.Collections.Generic.HashSet&lt;StaadPro.Interop.Entities.Node&gt;
        /// {
        ///     new StaadPro.Interop.Entities.Node { Id = 11 },
        ///     new StaadPro.Interop.Entities.Node { Id = 21 }
        /// };
        /// foreach (var node in support.GetSupportedNodes(nodes, nThreads: 1))
        ///     System.Console.WriteLine(node.Id);
        /// </code></example>
        public HashSet<Node> GetSupportedNodes(HashSet<Node> fromNodes, int nThreads) =>
            service.GetSupportedNodes(fromNodes, nThreads);

        /// <summary>Finds the supplied nodes that have support assignments in the active model.</summary>
        /// <param name="allNodes">Set of node objects from the active model, keyed by positive analytical node number.</param>
        /// <returns>A new set containing the supplied objects whose IDs occur in the native supported-node inventory. The input comparer is retained.</returns>
        /// <remarks>
        /// Use this overload when you already have the node objects and want to retain their identity and metadata.
        /// OpenSTAAD supplies the supported-node numbers. Coordinates and support types are not requested. Null or
        /// unmatched entries are skipped. An empty set returns without native calls. The inventory limit is 100,000 nodes.
        /// Call on the wrapper's COM apartment and reacquire Support after refresh.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="allNodes"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The binding is invalid or the native support inventory cannot be qualified.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native dispatch failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native operation is unavailable.</exception>
        /// <example><code>
        /// var nodes = new HashSet&lt;StaadPro.Interop.Entities.Node&gt; { new StaadPro.Interop.Entities.Node(11, 0, 0, 0) };
        /// foreach (var node in support.GetSupportNodes(nodes))
        ///     Console.WriteLine(node.Id);
        /// </code></example>
        public HashSet<Node> GetSupportNodes(HashSet<Node> allNodes)
        {
            if (allNodes == null)
                throw new ArgumentNullException(nameof(allNodes));
            return service.GetSupportedNodes(allNodes, 1);
        }

        /// <summary>Reads the analytical nodes with support assignments using the supplied Geometry adapter.</summary>
        /// <param name="geometry">The current Geometry adapter from the wrapper that owns this Support adapter.</param>
        /// <returns>A new set of supported nodes, with current global coordinates in model length units. A verified empty inventory yields an empty set.</returns>
        /// <remarks>
        /// Use this overload when you need node objects and do not already have a node catalog.
        /// Reads the supported-node IDs through OpenSTAAD and resolves each distinct ID through the
        /// supplied Geometry binding. A missing node or unwritten coordinate fails explicitly.
        /// The supported-node inventory is bounded to 100,000 entries. Call on the wrapper's COM apartment
        /// and reacquire both adapters after refresh.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="geometry"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="geometry"/> belongs to a different wrapper.</exception>
        /// <exception cref="InvalidOperationException">A binding is unavailable or stale, the inventory is inconsistent, or a node's coordinates cannot be qualified.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native operation failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native operation is unavailable.</exception>
        /// <example><code>
        /// foreach (var node in support.GetSupportNodes(wrapper.Geometry))
        ///     Console.WriteLine(node.Id);
        /// </code></example>
        public HashSet<Node> GetSupportNodes(IOSGeometry geometry) =>
            service.GetAllSupportNodes(geometry, 1);

        /// <summary>Reads ordinary nodal and plate mat support definitions matched to the selected entities.</summary>
        /// <param name="forNodes">Nodes from the current model to match against the native supported-node inventory.</param>
        /// <param name="forPlates">Plates from the current model whose positive IDs select plate mat definitions.</param>
        /// <param name="allPlates">A plate catalog from the same model used to resolve each selected definition's native assignment IDs.</param>
        /// <returns>A materialized, read-only sequence with nodal support snapshots followed by plate mat support snapshots. Nodal definition references and plate mat references remain separate.</returns>
        /// <remarks>
        /// <para>Use this method when both node and plate selections are already available. It retains the first supplied object for each positive ID and ignores null entries and nonpositive IDs. Nodal snapshots include the matched nodes. Plate mat snapshots retain the full native assignment IDs and the plate objects available in the catalog.</para>
        /// <para>A selection with no positive IDs skips its native inventory. The method reads synchronously on the caller's established COM apartment and checks the captured Support binding. The result represents consecutive reads, and external STAAD edits can occur between them.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">A required sequence is null.</exception>
        /// <exception cref="ArgumentException">A plate sequence exceeds the supported input limit.</exception>
        /// <exception cref="InvalidOperationException">The binding or native inventory is invalid, a checked inventory changes, or a native read exceeds its supported limit.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The native call failed. Its exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native route is unavailable.</exception>
        /// <example><code>
        /// var selectedNodes = new[] { new StaadPro.Interop.Entities.Node { Id = 11 } };
        /// var selectedPlates = new[] { new StaadPro.Interop.Entities.Plate { Id = 12 } };
        /// foreach (var item in support.GetAllSupports(selectedNodes, selectedPlates, selectedPlates))
        ///     System.Console.WriteLine(item.Id);
        /// </code></example>
        public IEnumerable<ISupport> GetAllSupports(IEnumerable<Node> forNodes, IEnumerable<Plate> forPlates, IEnumerable<Plate> allPlates) =>
            service.GetAllSupports(forNodes, forPlates, allPlates);

        /// <summary>Reads distinct support definition references reported for nodes in the active model.</summary>
        /// <returns>A new dictionary keyed by positive native definition reference, with the corresponding <see cref="SupportType"/>. An empty inventory produces an empty dictionary.</returns>
        /// <remarks>
        /// <para>Use this method when you need definition IDs and types for supported nodes. It reads the native supported-node inventory, then compares the returned and reported support types for each distinct node. A repeated reference with the same type contributes one entry. No-support observations are omitted.</para>
        /// <para>Unassigned and plate-only definitions are outside the supported-node inventory. The query completes synchronously on the caller's established COM apartment. External edits can occur between native reads. Reacquire the adapter after a wrapper refresh.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">The binding, inventory, type or definition reference is invalid, the count exceeds 100,000, or a checked native result changes or disagrees.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native operation fails. Its exception and HRESULT propagate.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native route is unavailable.</exception>
        /// <example><code>
        /// foreach (var definition in support.GetDistinctSupports())
        ///     System.Console.WriteLine($"{definition.Key}: {definition.Value}");
        /// </code></example>
        public Dictionary<int, SupportType> GetDistinctSupports() => service.GetDistinctSupports();

        /// <summary>Counts analytical nodes with assigned supports.</summary>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: This is the supported-node count used by GetSupportedNodeIds, not the number of distinct support definitions or any contiguous ID range. Zero is valid data. Exact nonnegative integral returns are required; Boolean success is never treated as count one. No node geometry is hydrated.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetSupportedNodeCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public SupportQueryResult<int> GetSupportedNodeCount() =>
            service.GetSupportedNodeCount();

        /// <summary>Reads an owned bounded snapshot of supported analytical node IDs.</summary>
        /// <param name="maximumResults">Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: Use for node discovery instead of enumerating support-definition IDs from a count. The native return is a count, not a Boolean flag; -1 is failure. Count/list/count must agree; a changed count returns StateChanged with no payload and no retry. Zero is rechecked and returns an owned empty list without native list invocation. Initialized Int32 arrays must be completely written; native order and duplicates remain unchanged. Equal counts cannot prove an atomic model snapshot.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetSupportedNodeIds(1000);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);</code></example>
        public SupportQueryResult<IReadOnlyList<int>> GetSupportedNodeIds(int maximumResults = 100000) =>
            service.GetSupportedNodeIds(maximumResults);

        /// <summary>Reads the native support type assigned to one analytical node.</summary>
        /// <param name="nodeId">Positive native analytical node ID. It is not a support-definition ID or list index.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: Prefer this inexpensive type-only observation when DOF states and stiffnesses are not needed. Native 0 is successful NoSupport data; -1 is NativeFailure. Unknown nonnegative codes retain NativeTypeCode and KnownType=null, without being cast to a fabricated known enum. GetSupportInformation instead requires a reviewed type and written six-DOF buffers. The metadata input is passed by value despite a mutable-reference help declaration.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetSupportType(11);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.NativeTypeCode);</code></example>
        public SupportQueryResult<SupportTypeObservation> GetSupportType(int nodeId) =>
            service.GetSupportType(nodeId);

        /// <summary>Reads the native support type for each distinct analytical node ID in a supplied sequence.</summary>
        /// <param name="nodeIds">A sequence of up to 100,000 positive analytical node IDs. Repeated IDs are queried once.</param>
        /// <returns>A new dictionary keyed by node ID. A node with native type code zero maps to <see cref="SupportType.NoSupport"/>. An empty sequence returns an empty dictionary.</returns>
        /// <remarks>
        /// Use this method when you need support types for several known nodes without reading their coordinates
        /// or restraint values. The adapter captures the input once and requests types in ascending node-ID order
        /// on the wrapper's COM apartment. Use <see cref="IOSSupport.GetSupportType(int)"/> to inspect a raw type code
        /// for an individual node. Reacquire Support after refresh. The result consists of consecutive native observations.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="nodeIds"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A supplied ID is nonpositive.</exception>
        /// <exception cref="ArgumentException">The sequence exceeds the supported size.</exception>
        /// <exception cref="InvalidOperationException">The Support binding is invalid, or a native call failed or returned an unrecognized support type.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A required native operation failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required native query is unavailable.</exception>
        /// <example><code>
        /// foreach (var pair in support.GetSupportTypesOfNodes(new[] { 11, 12, 11 }))
        ///     Console.WriteLine($"{pair.Key}: {pair.Value}");
        /// </code></example>
        public Dictionary<int, SupportType> GetSupportTypesOfNodes(IEnumerable<int> nodeIds) =>
            service.GetSupportTypesOfNodes(nodeIds);

        /// <summary>Reads six native support DOF states and spring constants at one node.</summary>
        /// <param name="nodeId">Positive native analytical node ID. It is not a support-definition ID or list index.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: Unlike GetSupportType, this retrieves all FX/FY/FZ/MX/MY/MZ restraint observations. The native return is a support-type code, never a Boolean success flag. Type 0 yields NoSupport without consuming untouched buffers; -1 yields NativeFailure; an unknown positive type yields UnsupportedNativeType without guessing its layout. Known positive types require six written Int32 states (-1 spring, 0 fixed, 1 released) and six finite nonnegative floating-point stiffnesses. Springs are not collapsed to released=true. Native local support axes, force/length translational stiffness and moment/angle rotational stiffness are retained without conversion.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetSupportInformation(11);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Fx.State);</code></example>
        public SupportQueryResult<SupportInformation> GetSupportInformation(int nodeId) =>
            service.GetSupportInformation(nodeId);

        /// <summary>Reads the ordinary nodal support definition assigned to a single analytical node.</summary>
        /// <param name="nodeId">Positive analytical node number whose support assignment should be read.</param>
        /// <returns>The definition ID and six restraint observations for the node, or null when it has no ordinary nodal support.</returns>
        /// <remarks>
        /// <para>Use this method when you need the definition ID as well as the reported restraints for one node. Use <see cref="IOSSupport.GetSupportType"/> for a type-only query,
        /// <see cref="IOSSupport.GetSupportInformation"/> for a status-bearing restraint observation without the definition ID, or <see cref="IOSSupport.GetNodalSupports"/> for grouped assignments.</para>
        /// <para>Reads the node's native support type first. Pinned, fixed, fixed-but, enforced and enforced-but supports receive a second, extended observation.
        /// Known foundation and other non-ordinary types return null. An unrecognized type, inconsistent type, missing reference or malformed DOF data fails explicitly.
        /// The result keeps native support axes and units. Call on the wrapper's COM apartment and reacquire Support after refresh. The method leaves the model unchanged.</para>
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node number is nonpositive.</exception>
        /// <exception cref="InvalidOperationException">The captured binding is unavailable or native results cannot be qualified.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native dispatch failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The binding lacks a required native operation.</exception>
        /// <example><code>
        /// var definition = support.GetSupport(11);
        /// if (definition != null)
        ///     Console.WriteLine(definition.Id + ": " + definition.Information.Type);
        /// </code></example>
        public NodalSupportDefinition GetSupport(int nodeId) => service.GetSupport(nodeId);

        /// <summary>Finds the supplied support object for an ordinary definition assigned to one analytical node.</summary>
        /// <param name="nId">Positive analytical node number to query in the active model.</param>
        /// <param name="allSupports">Catalog of support objects whose positive definition IDs refer to the active model. The sequence is read in order.</param>
        /// <returns>The first supplied non-null object whose <see cref="ISupport.Id"/> matches the observed definition, or null when there is no ordinary support or no match.</returns>
        /// <remarks>
        /// <para>Use this overload when you already have a support catalog and need to retain the object and metadata from
        /// that catalog. It reads the node's ordinary support and compares definition references. An unsupported node or a
        /// known non-ordinary support does not enumerate the catalog. Duplicate matches use the first object.</para>
        /// <para>Call on the wrapper's COM apartment. The result uses the supplied instance and does not modify the active model.
        /// Reacquire Support after refreshing the wrapper.</para>
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="nId"/> is nonpositive.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="allSupports"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The binding is invalid or the native support information cannot be qualified.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native dispatch failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The binding lacks a required native operation.</exception>
        /// <example><code>
        /// var catalog = new StaadPro.Interop.Interfaces.ISupport[] { new StaadPro.Interop.Models.Support.SupportReference(4) };
        /// var definition = support.GetSupport(11, catalog);
        /// if (definition != null)
        ///     Console.WriteLine(definition.Id);
        /// </code></example>
        public ISupport GetSupport(int nId, IEnumerable<ISupport> allSupports) =>
            service.GetSupport(nId, allSupports);

        /// <summary>Sets the one-way behavior of an existing translational support spring.</summary>
        /// <param name="node">Positive analytical node number with an ordinary FIXED BUT support.</param>
        /// <param name="axis">Global X, Y or Z translation with a positive existing spring stiffness.</param>
        /// <param name="compressionOnly">Use true for compression-only behavior or false for tension-only behavior.</param>
        /// <remarks>
        /// Use this method when an existing spring should resist movement in one direction at zero clearance.
        /// Requires a STAAD.Pro server reporting version 2026.0.1 or later and exposing the native spring behavior setter.
        /// Validates the selected spring and sends the node and one global-axis flag. The command uses the existing
        /// stiffness. Native acknowledgement confirms command acceptance. Use a model compatible with one-way springs.
        /// Call on the wrapper's COM apartment and reacquire Support after refresh. Save and analyze explicitly,
        /// and inspect the model before retrying after a failed dispatch.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node is nonpositive or the axis is undefined.</exception>
        /// <exception cref="NotSupportedException">The STAAD.Pro version is older or unknown, or its binding lacks the setter.</exception>
        /// <exception cref="InvalidOperationException">The binding or selected spring is invalid, or the native response did not confirm acceptance.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A native operation failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required support query is unavailable.</exception>
        /// <example><code>
        /// support.SetOneWaySpring2026(node: 11, axis: StaadPro.Interop.Enums.GlobalAxis.X, compressionOnly: true);
        /// </code></example>
        public void SetOneWaySpring2026(int node, GlobalAxis axis, bool compressionOnly) =>
            SetOneWaySpring2026(node, axis, compressionOnly ? OneWaySpringBehavior.CompressionOnly : OneWaySpringBehavior.TensionOnly);

        /// <summary>Sets the specified one-way behavior of an existing translational support spring.</summary>
        /// <param name="node">Positive analytical node number with an ordinary FIXED BUT support.</param>
        /// <param name="axis">Global X, Y or Z translation with an existing positive spring stiffness.</param>
        /// <param name="behavior">The <see cref="OneWaySpringBehavior.CompressionOnly"/> or <see cref="OneWaySpringBehavior.TensionOnly"/> behavior to apply.</param>
        /// <remarks>
        /// Use this overload when the requested one-way action is already represented by the behavior enum.
        /// Requires STAAD.Pro 2026.0.1 or later with the native spring behavior setter available. Validates the
        /// selected spring and sends the node and one global-axis flag. Uses the current stiffness at zero clearance.
        /// Native acknowledgement confirms command acceptance. Call on the wrapper's COM apartment, reacquire
        /// Support after refresh, and inspect the model before retrying a failed dispatch. Save and analyze separately.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The node is nonpositive, or the axis or behavior is undefined.</exception>
        /// <exception cref="NotSupportedException">The STAAD.Pro version is older or unknown, or the Support binding lacks the setter.</exception>
        /// <exception cref="InvalidOperationException">The binding or selected spring is invalid, or the native response did not confirm acceptance.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">A required native operation failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">A required support query is unavailable.</exception>
        /// <example><code>
        /// support.SetOneWaySpring2026(node: 11, axis: StaadPro.Interop.Enums.GlobalAxis.X,
        ///     behavior: StaadPro.Interop.Models.Support.OneWaySpringBehavior.CompressionOnly);
        /// </code></example>
        public void SetOneWaySpring2026(int node, GlobalAxis axis, OneWaySpringBehavior behavior) =>
            service.SetOneWaySpring2026(node, axis, behavior);

        /// <summary>Creates an ordinary linear support and assigns it to one unsupported analytical node.</summary>
        /// <param name="definition">The existing target node and six global restraints in FX, FY, FZ, MX, MY and MZ order. Supply stiffnesses in the units expected by the model, using force per length for translations and moment per rotation for rotations.</param>
        /// <returns>The positive reference number of the definition verified on the target node.</returns>
        /// <remarks>
        /// <para>Use this method when the target node has no assigned support and you want to create and attach a new
        /// definition in one operation. The adapter qualifies the node, submits the release flags and spring constants for a
        /// FIXED BUT definition, and confirms the assigned definition reference through OpenSTAAD.</para>
        /// <para>Call on the wrapper's COM apartment and reacquire Support after refresh. A failure after definition creation
        /// can leave a definition in the model. Inspect the active model before retrying and save changes explicitly.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="definition"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The binding is invalid, the node is missing or already supported, or creation, assignment or read-back failed.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native dispatch failed.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The binding lacks a required native operation.</exception>
        /// <example><code>
        /// var definition = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(11, StaadPro.Interop.Enums.GlobalAxis.X);
        /// int reference = support.AssignNewLinearSupport(definition);
        /// Console.WriteLine(reference);
        /// </code></example>
        public int AssignNewLinearSupport(SlotBaseRestraints definition) =>
            service.AssignNewLinearSupport(definition);

        /// <summary>Creates and assigns the ordinary open-state restraints of a sliding support to its node.</summary>
        /// <param name="slot">The sliding support whose open-state definition and target node will be used.</param>
        /// <returns>The positive OpenSTAAD support reference, confirmed on the target node.</returns>
        /// <remarks>
        /// <para>Use this method when applying the released translation and five other global restraints recorded in <see cref="SlotSupport.OpenSupport"/>.
        /// Use <see cref="AssignNewLinearSupport(SlotBaseRestraints)"/> to assign a standalone six-degree definition.
        /// This method applies the open state. Stops, clearances and contact behavior are available for use in a separate analysis workflow.</para>
        /// <para>The node must exist and have no assigned support. Supply stiffnesses in the model's expected units.
        /// Creation and assignment are separate native steps. Inspect the model before retrying after an error because a definition or assignment may already exist.</para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="slot"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The node already has an assigned support, the binding is unavailable, or OpenSTAAD failed to confirm creation or assignment.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The native support operation failed.</exception>
        /// <example><code>
        /// var axis = StaadPro.Interop.Enums.GlobalAxis.X;
        /// var open = StaadPro.Interop.Models.Support.SlotBaseRestraints.GuidedPin(11, axis);
        /// var slot = new StaadPro.Interop.Models.Support.SlotSupport(open, axis, null, new StaadPro.Interop.Models.Support.SlotEnd(0.1));
        /// int reference = support.AssignOpenSlidingSupport(slot);
        /// System.Console.WriteLine(reference);
        /// </code></example>
        public int AssignOpenSlidingSupport(SlotSupport slot)
        {
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));

            return AssignNewLinearSupport(slot.OpenSupport);
        }

        /// <summary>Reads a support item’s GUID as parsed and exact native text.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: This takes a support item/definition ID, not a node number, support-list index or user-facing name. Null, DBNull or empty native text gives EmptyOrUnavailable; malformed GUID text throws. Exact native text and parsed Guid are both retained. Guid.Empty, if returned, remains an observed value, not a generated replacement. SetSupportUniqueId writes a new identity and has only void invocation evidence.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetSupportUniqueId(4);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Value);</code></example>
        public SupportQueryResult<SupportUniqueId> GetSupportUniqueId(int supportId) =>
            service.GetSupportUniqueId(supportId);

        /// <summary>Counts existing elastic-mat definitions.</summary>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: This is a definition count, not supported-node count, assignment count or maximum support ID. Use GetElasticMat with a known positive definition ID; there is no inferred 1..count discovery. Zero is valid integral data. Plate-mat and footing definition counts are separate queries.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetElasticMatDefinitionCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public SupportQueryResult<int> GetElasticMatDefinitionCount() =>
            service.GetElasticMatDefinitionCount();

        /// <summary>Reads one elastic-mat definition’s native parameters and assigned-node count.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: Use a known support definition ID, not a node ID or zero-based index. Native true qualifies direction 0..5, scalar subgrade, print flag, spring-generation type and nonnegative assignment count; false exposes no default packet. This query does not read assigned nodes; GetElasticMatAssignedNodeIds performs a bounded detail/list/detail observation. Native subgrade is force/length cubed, not force/length nodal stiffness. Only direction variants and compression/multilinear generation remain distinct. No model or geometry objects are hydrated.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetElasticMat(4);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.SubgradeModulus);</code></example>
        public SupportQueryResult<ElasticMatObservation> GetElasticMat(int supportId) =>
            service.GetElasticMat(supportId);

        /// <summary>Reads owned node assignments for one explicit elastic-mat definition.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <param name="maximumResults">Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: The returned IDs are analytical nodes, never plate IDs or support-definition IDs. Allocation uses qualified GetElasticMat detail, then Boolean list retrieval and a complete detail recheck. Exceeding maximumResults gives LimitExceeded before list allocation; zero assignments return an owned empty list after recheck. Changed count/direction/subgrade/flags gives StateChanged without payload or retry. Native order/duplicates are preserved; equal metadata does not detect every same-count edit.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetElasticMatAssignedNodeIds(4, 1000);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);</code></example>
        public SupportQueryResult<IReadOnlyList<int>> GetElasticMatAssignedNodeIds(int supportId, int maximumResults = 100000) =>
            service.GetElasticMatAssignedNodeIds(supportId, maximumResults);

        /// <summary>Counts existing plate-mat support definitions.</summary>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: This count concerns plate-mat definitions, not plates, support nodes, assigned entities or maximum support reference. Zero is valid integral data. It does not resolve plate-mat ID/index or scalar/array contract gates; no plate assignments or subgrades are synthesized from this count.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetPlateMatDefinitionCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public SupportQueryResult<int> GetPlateMatDefinitionCount() =>
            service.GetPlateMatDefinitionCount();

        /// <summary>Counts existing elastic-footing support definitions.</summary>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: This is independent of the supported-node and elastic-mat counts. No documented footing index-to-ID enumeration is assumed; supply known support IDs to GetElasticFooting. Zero is valid, and a count is never decoded as a success flag.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetElasticFootingDefinitionCount();
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data);</code></example>
        public SupportQueryResult<int> GetElasticFootingDefinitionCount() =>
            service.GetElasticFootingDefinitionCount();

        /// <summary>Reads an existing elastic-footing definition’s geometry, direction, soil modulus and assignment count.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: Unlike GetElasticMat, the native footing packet includes finite positive length and width as well as native direction 0..5, scalar subgrade and assigned-node count. Known support definition ID is required. Native 1/true succeeds, 0/false fails; integral -1 is not VARIANT_TRUE for this narrower contract. Lengths remain native length units and subgrade remains force/length cubed; no area, spring stiffness or reaction is derived.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetElasticFooting(4);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Length);</code></example>
        public SupportQueryResult<ElasticFootingObservation> GetElasticFooting(int supportId) =>
            service.GetElasticFooting(supportId);

        /// <summary>Reads owned node assignments of one explicit elastic-footing definition.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <param name="maximumResults">Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation.</param>
        /// <returns>A qualified status/data result with owned payload and requested identity. Inspect IsSuccessful before Data; unsuccessful access throws. Counts, native type codes and Boolean flags are decoded independently.</returns>
        /// <remarks><para>When to use: Uses qualified footing detail/list/detail, retaining node identity and every observed length/width/direction/modulus/count in its state check. Native 1/true is success; 0/false is failure and numeric -1 is rejected rather than treated as true. Empty assignment is a rechecked owned empty list. LimitExceeded occurs before list allocation. StateChanged has no payload; same-count edits can remain undetected, so coordinate session access. No node geometry is hydrated or reordered.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>var result = support.GetElasticFootingAssignedNodeIds(4, 1000);
        /// if (result.IsSuccessful) System.Console.WriteLine(result.Data.Count);</code></example>
        public SupportQueryResult<IReadOnlyList<int>> GetElasticFootingAssignedNodeIds(int supportId, int maximumResults = 100000) =>
            service.GetElasticFootingAssignedNodeIds(supportId, maximumResults);

        /// <summary>Creates a native fixed-support definition without assigning it.</summary>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: This creates a support definition and returns its qualified positive reference; it does not attach it to nodes. AssignSupportToNodes is a separate mutation. Native -1 is failure; Boolean success or native zero is not accepted as a created reference. No mutable managed support ID is overwritten. Read back assignments separately before drawing restraint/engineering conclusions.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var result = support.CreateFixedSupport();
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult CreateFixedSupport() =>
            service.CreateFixedSupport();

        /// <summary>Creates the native pinned-support definition without inventing its restraint packet.</summary>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: The native pinned operation is separate from synthesizing fixed-but release flags. Help describes local Y/Z rotations while the private source convenience releases all rotations; this method deliberately returns only the created ID and does not claim torsional restraint. Assign it separately, then use GetSupportInformation at a node to observe actual states. Native -1 is failure; success requires a positive integral reference.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var result = support.CreatePinnedSupport();
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult CreatePinnedSupport() =>
            service.CreatePinnedSupport();

        /// <summary>Creates a native fixed-but support from an owned explicit release/stiffness definition.</summary>
        /// <param name="definition">Non-null immutable snapshot of the existing managed Releases and Springs packets, with explicit finite nonnegative stiffnesses.</param>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: Use when creation flags and springs must be specified explicitly rather than using the dedicated fixed/pinned calls. FixedButSupportDefinition snapshots the existing Releases/Springs packets. Native input flags are six Double 0/1 values, not the read-back Spring=-1 state or member partial-release modes. Native arrays are fresh copies; the caller’s packets are not changed. Stiffness units and release/spring interaction remain native semantics without scaling or inferred modes. Native -1 fails; a positive integral support ID is required.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var definition = new FixedButSupportDefinition(new StaadPro.Interop.Entities.Releases { My = true, Mz = true }, new StaadPro.Interop.Entities.Springs());
        ///     var result = support.CreateFixedButSupport(definition);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult CreateFixedButSupport(FixedButSupportDefinition definition) =>
            service.CreateFixedButSupport(definition);

        /// <summary>Assigns an existing support definition to an owned explicit analytical-node selection.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <param name="nodeIds">Non-null one-pass selection of positive analytical node IDs. Order and duplicates are preserved; empty input causes no mutation.</param>
        /// <param name="maximumResults">Managed selection/allocation limit from 1 through 100000. Counts beyond the read limit produce LimitExceeded before allocation; oversized input selections are rejected before native invocation.</param>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: Creation and assignment are separate; this function sends one Int32 node-ID array to native AssignSupportToNode in node-array-first/support-ID-second order. The support ID must be appropriate for node assignment; this is not the plate-mat entity-list route. Input is enumerated once and bounded; order and duplicates remain unchanged. Integral 0 is success and -1 is failure; actual Boolean false is not numeric zero-success. Empty input produces NoOperation after binding checks and no native invocation. No per-node acknowledgement is invented; partial native effects on failure are possible.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var result = support.AssignSupportToNodes(4, new[] { 11, 12 }, 1000);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult AssignSupportToNodes(int supportId, IEnumerable<int> nodeIds, int maximumResults = 100000) =>
            service.AssignSupportToNodes(supportId, nodeIds, maximumResults);

        /// <summary>Removes a support assignment from one analytical node.</summary>
        /// <param name="nodeId">Positive native analytical node ID. It is not a support-definition ID or list index.</param>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: This unassigns one node; DeleteSupport removes a shared definition and its assignments. Native 1/true is success, 0/false is failure. Failure does not prove that no support existed. No shared definition deletion, family-specific fallback, retry, save or managed node update is performed.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var result = support.RemoveSupportFromNode(11);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult RemoveSupportFromNode(int nodeId) =>
            service.RemoveSupportFromNode(nodeId);

        /// <summary>Deletes a support definition and its native assignments.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: This is broader than RemoveSupportFromNode, which targets only one assignment. The documented operation removes the support item and its assignments; the request retains the support ID without pretending to know every affected node. Integral 0 is success and -1 is failure; Boolean false is not decoded as numeric zero. Native partial changes may remain on failure and cannot be rolled back by this result.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var result = support.DeleteSupport(4);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult DeleteSupport(int supportId) =>
            service.DeleteSupport(supportId);

        /// <summary>Invokes the native void setter for one support item’s GUID.</summary>
        /// <param name="supportId">Known positive native support item/definition reference, not a node number or zero-based index. Creation returns a reference but does not assign it.</param>
        /// <param name="uniqueId">Explicit nonempty GUID to send as canonical D-format text. No GUID is generated implicitly.</param>
        /// <returns>An operation-specific acknowledgement retaining requested/created identity and actual native evidence. Only Succeeded makes IsSuccessful true; void completion and no-op do not.</returns>
        /// <remarks><para>When to use: This writes a nonempty explicitly supplied Guid to a support definition/item, not a node. GetSupportUniqueId reads its actual current value. The native setter returns void, so completed dispatch produces InvokedWithoutAcknowledgement and IsSuccessful=false, with the requested ID/GUID retained and no fabricated native flag. No automatic read-back or persistence claim occurs; callers may request a separate read-back if needed. The Guid is marshaled as canonical D-format text.</para><para>Reviewed declarations and non-example contracts match across STAAD.Pro 2024–2026; a shared internal service supplies these common routes. Calls run synchronously on the caller’s established COM apartment under the Support gate. Captured binding identity is checked before and after work; reacquire wrapper.Support after refresh. Other adapters, raw access and external edits are not excluded by this gate. Native units and signs are retained without conversion. No automatic analysis, save, rollback or retry occurs; partial native effects can precede a mutation failure or post-call lifetime exception. Managed tests do not certify live marshaling, result freshness or engineering behavior.</para></remarks>
        /// <exception cref="System.ArgumentException">An ID, limit, request, GUID or selection is invalid; no native mutation/retrieval is attempted for invalid input.</exception>
        /// <exception cref="System.InvalidOperationException">The captured binding is stale/disposed, or a native response has an undocumented code/type, malformed text, invalid shape, unwritten/nonfinite fields or invalid identifiers.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">Native transport failed; original exception identity is preserved and no retry occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver lacks a compatible native operation.</exception>
        /// <example><code>bool allowNativeMutation = false;
        /// if (allowNativeMutation)
        /// {
        ///     var result = support.SetSupportUniqueId(4, System.Guid.Parse("dfe2cb8e-1b42-487f-a02c-953ac006d64a"));
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult SetSupportUniqueId(int supportId, Guid uniqueId) =>
            service.SetSupportUniqueId(supportId, uniqueId);

        #endregion

        /// <summary>Creates an elastic-mat support definition without assigning it.</summary>
        /// <param name="direction">FoundationSupportDirection 0..5. X/Y/Z and XOnly/YOnly/ZOnly retain distinct native meanings; plate-mat All is not accepted.</param>
        /// <param name="subgradeModulus">Finite nonnegative scalar subgrade modulus in current native force/length cubed units. Zero is passed explicitly and native acceptance is reported.</param>
        /// <param name="printInfluenceAreas">Whether to include the influence print option, marshaled as native Long 0/1.</param>
        /// <param name="springType">None (0), CompressionOnly (1) or MultiLinear (2), without generating or inferring a stiffness curve.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: Uses one scalar Double subgrade in force/length cubed, direction 0..5 and separate Long print/spring flags. This differs from plate-mat scalar/array creation, which remains gated. A positive return is a support definition ID; zero is native failure, unlike fixed-support creation whose failure is -1.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.CreateElasticMat(FoundationSupportDirection.Y, 25000.0);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult CreateElasticMat(FoundationSupportDirection direction, double subgradeModulus, bool printInfluenceAreas = false, FoundationSpringType springType = FoundationSpringType.None) => service.CreateElasticMat(direction, subgradeModulus, printInfluenceAreas, springType);

        /// <summary>Creates an elastic-footing definition without assigning it.</summary>
        /// <param name="length">Finite positive footing length in current native length units.</param>
        /// <param name="width">Finite positive footing width in current native length units.</param>
        /// <param name="direction">FoundationSupportDirection 0..5. X/Y/Z and XOnly/YOnly/ZOnly retain distinct native meanings; plate-mat All is not accepted.</param>
        /// <param name="subgradeModulus">Finite nonnegative scalar subgrade modulus in current native force/length cubed units. Zero is passed explicitly and native acceptance is reported.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: Length and width must be finite and positive in current native length units. Subgrade is finite and nonnegative in force/length cubed, not a nodal spring stiffness. Direction 0..5 preserves X/Y/Z versus XOnly/YOnly/ZOnly. Positive return is a definition ID; zero is native failure.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.CreateElasticFooting(2.0, 3.0, FoundationSupportDirection.Y, 25000.0);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult CreateElasticFooting(double length, double width, FoundationSupportDirection direction, double subgradeModulus) => service.CreateElasticFooting(length, width, direction, subgradeModulus);

        /// <summary>Removes an elastic-mat definition by its support reference ID.</summary>
        /// <param name="supportId">Positive support definition/reference ID; not an analytical node, plate ID or zero-based list index.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: This definition-level call differs from RemoveElasticMatFromNode. Shared-assignment consequences are left to STAAD and are not enumerated or certified. Actual Boolean or integral 1/0 acknowledgements are supported; undocumented negative values are rejected.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.RemoveElasticMat(7);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult RemoveElasticMat(int supportId) => service.RemoveElasticMat(supportId);

        /// <summary>Removes the elastic-mat assignment from one analytical node.</summary>
        /// <param name="nodeId">Positive analytical node ID; not a support definition/reference ID.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: The argument is a node ID, not a support definition ID. No shared-definition deletion is inferred. TRUE/FALSE is decoded independently of the zero-success legacy AssignSupportToNodes route. Actual Boolean or integral 1/0 acknowledgements are supported; undocumented negative values are rejected.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.RemoveElasticMatFromNode(17);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult RemoveElasticMatFromNode(int nodeId) => service.RemoveElasticMatFromNode(nodeId);

        /// <summary>Removes a plate-mat definition by its support reference ID.</summary>
        /// <param name="supportId">Positive support definition/reference ID; not an analytical node, plate ID or zero-based list index.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: Use a definition ID from the plate mat support reader to remove the entire definition. STAAD determines the effect on shared assignments. The method accepts a native Boolean or integral 1/0 status. An undocumented status raises an exception.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.RemovePlateMat(7);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult RemovePlateMat(int supportId) => service.RemovePlateMat(supportId);

        /// <summary>Removes an elastic-footing definition by its support reference ID.</summary>
        /// <param name="supportId">Positive support definition/reference ID; not an analytical node, plate ID or zero-based list index.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: This definition-level operation differs from node-specific removal. Its documented numeric 1/0 convention is decoded narrowly; integral -1 is rejected, not treated as true. No assignment enumeration, effect verification or automatic deletion of other foundations is promised.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.RemoveElasticFooting(7);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult RemoveElasticFooting(int supportId) => service.RemoveElasticFooting(supportId);

        /// <summary>Removes the elastic-footing assignment from one analytical node.</summary>
        /// <param name="nodeId">Positive analytical node ID; not a support definition/reference ID.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: The argument is an analytical node ID, not a support definition ID. Native 1/true acknowledges and 0/false fails. Integral -1 is not a success flag for this operation. Shared definition deletion is not inferred.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.RemoveElasticFootingFromNode(17);
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult RemoveElasticFootingFromNode(int nodeId) => service.RemoveElasticFootingFromNode(nodeId);

        /// <summary>Assigns a support through the native entity-list route with an explicit requested entity family.</summary>
        /// <param name="supportId">Positive support definition/reference ID; not an analytical node, plate ID or zero-based list index.</param>
        /// <param name="entityKind">Managed Nodes or Plates request family. Must match the actual native definition; it is not sent as a native type selector.</param>
        /// <param name="entityIds">Non-null sequence of positive analytical node or plate IDs matching entityKind. Enumerated once, bounded and copied; input order and duplicates remain.</param>
        /// <param name="maximumResults">Managed input limit from 1 through 100000. Oversized inputs are rejected before native invocation.</param>
        /// <returns>A named SupportMutationResult receipt with actual native evidence and operation-specific status. No Data property, native reference output, fabricated identifier or analysis result is returned.</returns>
        /// <remarks><para>When to use: Calls AssignSupportToEntityList(supportId, Int32[]), preserving order/duplicates in an owned packet. Plates are required for plate-mat definitions; nodes for other types. entityKind records caller intent and is not a native selector or proof of the definition type. The caller must choose the matching family. Unlike AssignSupportToNodes, native TRUE/FALSE uses actual Boolean or integral 1/0 rather than integral zero-success. Empty input is NoOperation without native invocation. Receipts preserve EntityIds/EntityKind; NodeIds is empty for plates.</para><para>Runs synchronously on the caller's established COM apartment under the existing Support gate, with captured binding checks before and after work. No save, retry, rollback, automatic analysis, unit conversion, geometry hydration or effect verification occurs. Native changes, including partial assignments, may precede a failure or post-call exception. Other adapters, raw access and external edits are not excluded. Reviewed declarations and non-example contracts match across installed STAAD.Pro 2024, 2025 and 2026; one common internal service supplies these routes. Binding presence and managed tests do not certify live engineering behavior. Reacquire the adapter after wrapper refresh.</para></remarks>
        /// <exception cref="ArgumentException">A required input is null, an identifier/enum/limit is invalid, or a numeric setting violates its documented finite/range requirements; no native mutation is invoked.</exception>
        /// <exception cref="InvalidOperationException">The binding is disposed/replaced, or native acknowledgement/identifier has an undocumented type or value. A post-call error can follow native changes.</exception>
        /// <exception cref="System.Runtime.InteropServices.COMException">The original native transport exception propagates; no retry or fallback mutation occurs.</exception>
        /// <exception cref="Microsoft.CSharp.RuntimeBinder.RuntimeBinderException">The acquired receiver does not expose the required compatible native operation.</exception>
        /// <example><code>bool applyChanges = false;
        /// if (applyChanges)
        /// {
        ///     var result = support.AssignSupportToEntities(7, StaadPro.Interop.Enums.Support.SupportEntityKind.Nodes, new[] { 17, 41 });
        ///     System.Console.WriteLine(result.Status);
        /// }</code></example>
        public SupportMutationResult AssignSupportToEntities(int supportId, SupportEntityKind entityKind, IEnumerable<int> entityIds, int maximumResults = 100000) => service.AssignSupportToEntities(supportId, entityKind, entityIds, maximumResults);
    }
}
