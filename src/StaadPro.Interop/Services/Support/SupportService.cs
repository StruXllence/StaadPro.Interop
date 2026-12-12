using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;
using StaadPro.Interop.Adapters.Interfaces;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Interfaces;
using StaadPro.Interop.Enums.Support;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.Support;
using StaadPro.Interop.Services.Interop;
using StaadPro.Interop.Services.Wrapper;
using static StaadPro.Interop.Services.Property.PropertyValueReader;
namespace StaadPro.Interop.Services.Support
{
    // Reviewed common contracts. Existing strict native readers are shared; no per-year clones.
    internal sealed class SupportService
    {
        private readonly OpenStaadWrapper wrapper;
        private readonly object native;
        private readonly object gate=new object();
        internal SupportService(OpenStaadWrapper wrapper,object native){this.wrapper=wrapper;this.native=native;}
        private dynamic Binding()
        {if(wrapper.RawOpenStaad==null||!ReferenceEquals((object)wrapper.RawSupport,native))throw new InvalidOperationException("The Support binding is disposed or replaced. Reacquire wrapper.Support.");return native;}
        private T Run<T>(Func<dynamic,T> operation){lock(gate){dynamic receiver=Binding();T result=operation(receiver);Binding();return result;}}
        private static SupportQueryResult<T> Q<T>(string op,T data=default,SupportQueryStatus status=SupportQueryStatus.Success,object raw=null,int? node=null,int? support=null,string diagnostic=null)=>
            new SupportQueryResult<T>(op,status,data,node,support,raw,diagnostic);
        private static int Maximum(int maximumResults){if(maximumResults<1||maximumResults>100000)throw new ArgumentOutOfRangeException(nameof(maximumResults));return maximumResults;}
        private static int[] Nodes(IEnumerable<int> nodeIds, int maximumResults, string parameterName = "nodeIds")
        {
            if (nodeIds == null)
                throw new ArgumentNullException(parameterName);
            Maximum(maximumResults);
            int[] copy = nodeIds.Take(maximumResults + 1).ToArray();
            if (copy.Length > maximumResults)
                throw new ArgumentException("Selection exceeds maximumResults.", parameterName);
            if (copy.Any(id => id <= 0))
                throw new ArgumentOutOfRangeException(parameterName);
            return copy;
        }
        private static int[] IdBuffer(int count)=>Enumerable.Repeat(int.MinValue,count).ToArray();
        private static int[] NodeArray(object buffer,int count,string op)
        {int[] ids=IntegerArray(buffer,count,op);if(ids.Any(x=>x<=0))throw new InvalidOperationException(op+" returned unwritten or invalid node IDs.");return ids;}
        private static FoundationSupportDirection Direction(object raw,string op)
        {int value=Integer(raw,op);if(value<0||value>5)throw new InvalidOperationException(op+" returned an unknown foundation direction.");return (FoundationSupportDirection)value;}
        private static double NonnegativeNumber(object raw,string op)
        {double value=Number(raw,op);if(value<0)throw new InvalidOperationException(op+" returned a negative value.");return value;}
        internal SupportQueryResult<int> GetSupportedNodeCount()=>Run(p=>{const string op="GetSupportCount";object raw=p.GetSupportCount();return Q(op,Count(raw,op),raw:raw);});
        internal SupportQueryResult<int> GetElasticMatDefinitionCount()=>Run(p=>{const string op="GetCountOfElasticMat";object raw=p.GetCountOfElasticMat();return Q(op,Count(raw,op),raw:raw);});
        internal SupportQueryResult<int> GetPlateMatDefinitionCount()=>Run(p=>{const string op="GetCountOfPlateMat";object raw=p.GetCountOfPlateMat();return Q(op,Count(raw,op),raw:raw);});
        internal SupportQueryResult<int> GetElasticFootingDefinitionCount()=>Run(p=>{const string op="GetCountOfElasticFooting";object raw=p.GetCountOfElasticFooting();return Q(op,Count(raw,op),raw:raw);});
        internal SupportQueryResult<IReadOnlyList<int>> GetSupportedNodeIds(int maximumResults)
        {
            Maximum(maximumResults);
            return Run(p=>{const string op="GetSupportNodes";int before=Count((object)p.GetSupportCount(),op+" preflight");
                if(before>maximumResults)return Q<IReadOnlyList<int>>(op,status:SupportQueryStatus.LimitExceeded,diagnostic:"Supported-node count exceeded maximumResults.");
                if(before==0){int afterEmpty=Count((object)p.GetSupportCount(),op+" recheck");return afterEmpty==0?Q<IReadOnlyList<int>>(op,Array.AsReadOnly(new int[0])):Q<IReadOnlyList<int>>(op,status:SupportQueryStatus.StateChanged);}
                object values=IdBuffer(before);object raw=p.GetSupportNodes(ref values);int returned=Integer(raw,op);
                if(returned==-1)return Q<IReadOnlyList<int>>(op,status:SupportQueryStatus.NativeFailure,raw:raw);
                if(returned<0)throw new InvalidOperationException(op+" returned an undocumented negative count.");
                int after=Count((object)p.GetSupportCount(),op+" recheck");
                if(before!=returned||before!=after)return Q<IReadOnlyList<int>>(op,status:SupportQueryStatus.StateChanged,raw:raw);
                return Q<IReadOnlyList<int>>(op,Array.AsReadOnly(NodeArray(values,before,op)),raw:raw);});
        }
        internal SupportQueryResult<SupportTypeObservation> GetSupportType(int nodeId)
        {
            Positive(nodeId,nameof(nodeId));return Run(p=>{const string op="GetSupportType";
                // Help's logical input is a mutable reference in C++, but exported CLR metadata takes Object by value.
                object raw=p.GetSupportType(nodeId);int code=Integer(raw,op);
                if(code==-1)return Q<SupportTypeObservation>(op,status:SupportQueryStatus.NativeFailure,raw:raw,node:nodeId);
                if(code<0)throw new InvalidOperationException(op+" returned an undocumented negative type.");
                return Q(op,new SupportTypeObservation(nodeId,code,code<=13?(SupportType?)code:null),raw:raw,node:nodeId);});
        }
        internal Dictionary<int, SupportType> GetSupportTypesOfNodes(IEnumerable<int> nodeIds)
        {
            int[] ids = Nodes(nodeIds, 100000);
            return Run(_ =>
            {
                IOSSupport current = wrapper.Support;
                var result = new Dictionary<int, SupportType>();
                foreach (int id in ids.Distinct().OrderBy(id => id))
                {
                    var observed = GetSupportType(id);
                    CheckCurrentSupportBinding(current);
                    if (!observed.IsSuccessful)
                        throw new InvalidOperationException($"OpenSTAAD could not determine the support type for node {id}.");

                    var type = observed.Data;
                    if (!type.KnownType.HasValue)
                        throw new InvalidOperationException($"OpenSTAAD reported unrecognized support type {type.NativeTypeCode} for node {id}.");
                    result.Add(id, type.KnownType.Value);
                }
                return result;
            });
        }

        internal SupportQueryResult<SupportInformation> GetSupportInformation(int nodeId)
        {
            Positive(nodeId,nameof(nodeId));return Run(p=>{const string op="GetSupportInformation";object states=IdBuffer(6),springs=Buffer(6);
                object raw=p.GetSupportInformation(nodeId,ref states,ref springs);int code=Integer(raw,op);
                if(code==-1)return Q<SupportInformation>(op,status:SupportQueryStatus.NativeFailure,raw:raw,node:nodeId);
                if(code==0)return Q<SupportInformation>(op,status:SupportQueryStatus.NoSupport,raw:raw,node:nodeId);
                if(code<0)throw new InvalidOperationException(op+" returned an undocumented negative type.");
                if(code>13)return Q<SupportInformation>(op,status:SupportQueryStatus.UnsupportedNativeType,raw:raw,node:nodeId);
                return Q(op,DecodeSupportInformation(nodeId,(SupportType)code,states,springs,op),raw:raw,node:nodeId);});
        }
        private static SupportInformation DecodeSupportInformation(int nodeId, SupportType type, object states, object springs, string operation)
        {
            int[] statesByDof = IntegerArray(states, 6, operation);
            double[] stiffnessByDof = FloatingArray(springs, 6, operation);
            if (statesByDof.Any(state => state < -1 || state > 1) || stiffnessByDof.Any(value => value < 0))
                throw new InvalidOperationException(operation + " returned invalid DOF states or stiffnesses.");
            var degrees = statesByDof.Select((state, i) => new SupportDof((SupportDofState)state, stiffnessByDof[i])).ToArray();
            return new SupportInformation(nodeId, type, degrees[0], degrees[1], degrees[2], degrees[3], degrees[4], degrees[5]);
        }
        internal SupportQueryResult<SupportUniqueId> GetSupportUniqueId(int supportId)
        {
            Positive(supportId,nameof(supportId));return Run(p=>{const string op="GetSupportUniqueID";object raw=p.GetSupportUniqueID(supportId);
                if(raw==null||raw==DBNull.Value||raw is string empty&&empty.Length==0)return Q<SupportUniqueId>(op,status:SupportQueryStatus.EmptyOrUnavailable,support:supportId);
                if(!(raw is string text)||text.IndexOf('\0')>=0||!Guid.TryParse(text,out Guid guid))throw new InvalidOperationException(op+" returned malformed GUID text.");
                return Q(op,new SupportUniqueId(supportId,guid,text),support:supportId);});
        }
        internal SupportQueryResult<ElasticMatObservation> GetElasticMat(int supportId)
        {Positive(supportId,nameof(supportId));return Run(p=>(SupportQueryResult<ElasticMatObservation>)Mat(p,supportId));}
        private static SupportQueryResult<ElasticMatObservation> Mat(dynamic p,int supportId)
        {
            const string op="GetElasticMatDetail";object direction=int.MinValue,subgrade=double.NaN,print=int.MinValue,springType=int.MinValue,count=int.MinValue;
            object raw=p.GetElasticMatDetail(supportId,ref direction,ref subgrade,ref print,ref springType,ref count);
            if(!Flag(raw,op,true))return Q<ElasticMatObservation>(op,status:SupportQueryStatus.NativeFailure,raw:raw,support:supportId);
            int printing=Integer(print,op),kind=Integer(springType,op);
            if(printing<0||printing>1||kind<0||kind>2)throw new InvalidOperationException(op+" returned unknown print/spring codes.");
            return Q(op,new ElasticMatObservation(supportId,Direction(direction,op),NonnegativeNumber(subgrade,op),printing==1,(FoundationSpringType)kind,Count(count,op)),raw:raw,support:supportId);
        }
        internal SupportQueryResult<ElasticFootingObservation> GetElasticFooting(int supportId)
        {Positive(supportId,nameof(supportId));return Run(p=>(SupportQueryResult<ElasticFootingObservation>)Footing(p,supportId));}
        private static SupportQueryResult<ElasticFootingObservation> Footing(dynamic p,int supportId)
        {
            const string op="GetElasticFootingDetail";object length=double.NaN,width=double.NaN,direction=int.MinValue,subgrade=double.NaN,count=int.MinValue;
            object raw=p.GetElasticFootingDetail(supportId,ref length,ref width,ref direction,ref subgrade,ref count);
            if(!Flag(raw,op))return Q<ElasticFootingObservation>(op,status:SupportQueryStatus.NativeFailure,raw:raw,support:supportId);
            double l=Number(length,op),w=Number(width,op);if(l<=0||w<=0)throw new InvalidOperationException(op+" returned invalid footing dimensions.");
            return Q(op,new ElasticFootingObservation(supportId,l,w,Direction(direction,op),NonnegativeNumber(subgrade,op),Count(count,op)),raw:raw,support:supportId);
        }
        private static bool Same(ElasticMatObservation a,ElasticMatObservation b)=>a.SupportId==b.SupportId&&a.Direction==b.Direction&&a.SubgradeModulus==b.SubgradeModulus&&a.PrintInfluence==b.PrintInfluence&&a.SpringType==b.SpringType&&a.AssignedNodeCount==b.AssignedNodeCount;
        private static bool Same(ElasticFootingObservation a,ElasticFootingObservation b)=>a.SupportId==b.SupportId&&a.Length==b.Length&&a.Width==b.Width&&a.Direction==b.Direction&&a.SubgradeModulus==b.SubgradeModulus&&a.AssignedNodeCount==b.AssignedNodeCount;
        internal SupportQueryResult<IReadOnlyList<int>> GetElasticMatAssignedNodeIds(int supportId, int maximumResults) =>
            Assignments(supportId, maximumResults, true);

        internal SupportQueryResult<IReadOnlyList<int>> GetElasticFootingAssignedNodeIds(int supportId, int maximumResults) =>
            Assignments(supportId, maximumResults, false);

        private const int MaximumElasticMatSelection = 100000;

        internal IEnumerable<ISupport> GetAllNodalSupports(IEnumerable<Node> allNodesInModel)
        {
            if (allNodesInModel == null)
                throw new ArgumentNullException(nameof(allNodesInModel));
            var nodes = MapSuppliedNodes(allNodesInModel);
            if (nodes.Count == 0)
                return Array.Empty<ISupport>();

            return ReadNodalSnapshots(nodeId => nodes[nodeId], nodes.ContainsKey);
        }

        internal IEnumerable<ISupport> GetAllNodalSupports(IOSGeometry geometry)
        {
            ValidateGeometryOwner(geometry);
            object binding = geometry.ComObject;
            return ReadNodalSnapshots(nodeId => ReadSupportNode(geometry, binding, nodeId),
                checkGeometry: () => CheckGeometryBinding(geometry, binding));
        }

        internal HashSet<Node> GetAllSupportNodes(IOSGeometry geometry, int nThreads)
        {
            ValidateGeometryOwner(geometry);
            if (nThreads < 1 || nThreads > 512)
                throw new ArgumentOutOfRangeException(nameof(nThreads));

            object geometryBinding = geometry.ComObject;
            return Run(_ =>
            {
                CheckGeometryBinding(geometry, geometryBinding);
                var inventory = GetSupportedNodeIds(100000);
                CheckGeometryBinding(geometry, geometryBinding);
                if (!inventory.IsSuccessful)
                    throw new InvalidOperationException($"OpenSTAAD could not qualify the supported-node inventory: {inventory.Status}.");

                var nodes = new HashSet<Node>();
                foreach (int id in inventory.Data.Distinct())
                    nodes.Add(ReadSupportNode(geometry, geometryBinding, id));

                return nodes;
            });
        }


        internal HashSet<Node> GetSupportedNodes(HashSet<Node> fromNodes, int nThreads)
        {
            if (fromNodes == null)
                throw new ArgumentNullException(nameof(fromNodes));
            if (nThreads < 1 || nThreads > 512)
                throw new ArgumentOutOfRangeException(nameof(nThreads));

            return Run(_ =>
            {
                if (fromNodes.Count == 0)
                    return new HashSet<Node>(fromNodes.Comparer);

                var inventory = GetSupportedNodeIds(100000);
                if (!inventory.IsSuccessful)
                    throw new InvalidOperationException($"OpenSTAAD could not qualify the supported-node inventory: {inventory.Status}.");

                var ids = new HashSet<int>(inventory.Data);
                return new HashSet<Node>(fromNodes.Where(node => node != null && ids.Contains(node.Id)), fromNodes.Comparer);
            });
        }

        internal IEnumerable<ISupport> GetAllSupports(IEnumerable<Node> forNodes, IEnumerable<Plate> forPlates,
            IEnumerable<Plate> allPlates)
        {
            if (forNodes == null)
                throw new ArgumentNullException(nameof(forNodes));
            if (forPlates == null)
                throw new ArgumentNullException(nameof(forPlates));
            if (allPlates == null)
                throw new ArgumentNullException(nameof(allPlates));

            var nodes = MapSuppliedNodes(forNodes);
            var selected = MapSuppliedPlates(forPlates, nameof(forPlates));
            Dictionary<int, Plate> catalog = null;
            if (selected.Count != 0)
                catalog = ReferenceEquals(forPlates, allPlates) ? selected : MapSuppliedPlates(allPlates, nameof(allPlates));

            return Run<IEnumerable<ISupport>>(_ =>
            {
                var snapshots = new List<ISupport>();
                if (nodes.Count != 0)
                    snapshots.AddRange(ReadNodalSnapshots(id => nodes[id], nodes.ContainsKey));
                if (catalog != null)
                {
                    snapshots.AddRange(ReadMatchingPlateMatSupports(catalog, selected.ContainsKey));
                }
                return snapshots.AsReadOnly();
            });
        }

        private const int MaximumPlateMatAssignments = 1_000_000;

        internal HashSet<ISupport> GetAllPlateMatSupports(IEnumerable<Plate> allPlates)
        {
            if (allPlates == null)
                throw new ArgumentNullException(nameof(allPlates));

            var platesById = MapSuppliedPlates(allPlates, nameof(allPlates));
            return new HashSet<ISupport>(ReadPlateMatSupports(id => platesById.TryGetValue(id, out Plate plate) ? plate : null));
        }

        internal HashSet<ISupport> GetPlateMatSupports(IEnumerable<Plate> forPlates, IEnumerable<Plate> allPlates)
        {
            if (forPlates == null)
                throw new ArgumentNullException(nameof(forPlates));
            if (allPlates == null)
                throw new ArgumentNullException(nameof(allPlates));

            var selected = MapSuppliedPlates(forPlates, nameof(forPlates));
            if (selected.Count == 0)
                return new HashSet<ISupport>();

            var catalog = ReferenceEquals(forPlates, allPlates) ? selected : MapSuppliedPlates(allPlates, nameof(allPlates));
            var selectedIds = new HashSet<int>(selected.Keys);
            selectedIds.IntersectWith(catalog.Keys);
            if (selectedIds.Count == 0)
                return new HashSet<ISupport>();

            return new HashSet<ISupport>(ReadMatchingPlateMatSupports(catalog, selectedIds.Contains));
        }

        private IEnumerable<PlateMatSupportSnapshot> ReadMatchingPlateMatSupports(
            Dictionary<int, Plate> catalog, Func<int, bool> containsSelectedId)
        {
            return ReadPlateMatSupports(null)
                .Where(mat => mat.AssignedPlateIds.Any(containsSelectedId))
                .Select(mat => ResolvePlateMatAssignments(mat, id => catalog.TryGetValue(id, out Plate plate) ? plate : null));
        }

        private static Dictionary<int, Plate> MapSuppliedPlates(IEnumerable<Plate> plates, string parameter)
        {
            var platesById = new Dictionary<int, Plate>();
            int suppliedCount = 0;
            foreach (Plate plate in plates)
            {
                if (++suppliedCount > MaximumPlateMatAssignments)
                    throw new ArgumentException("Supply at most 1,000,000 plate entries.", parameter);
                int id = plate?.Id ?? 0;
                if (id > 0 && !platesById.ContainsKey(id))
                    platesById.Add(id, plate);
            }

            return platesById;
        }

        internal HashSet<ISupport> GetAllPlateMatSupports(IOSGeometry geometry)
        {
            ValidateGeometryOwner(geometry);
            object binding = geometry.ComObject;
            var plates = new Dictionary<int, Plate>();
            var nodes = new Dictionary<int, Node>();
            return new HashSet<ISupport>(ReadPlateMatSupports(ResolvePlate, () => CheckGeometryBinding(geometry, binding)));

            Plate ResolvePlate(int id)
            {
                if (!plates.TryGetValue(id, out Plate plate))
                {
                    plate = ReadSupportPlate(geometry, binding, id, ResolveNode);
                    plates.Add(id, plate);
                }
                return plate;
            }

            Node ResolveNode(int id)
            {
                if (!nodes.TryGetValue(id, out Node node))
                {
                    node = ReadSupportNode(geometry, binding, id);
                    nodes.Add(id, node);
                }
                return node;
            }
        }

        private List<PlateMatSupportSnapshot> ReadPlateMatSupports(Func<int, Plate> resolvePlate, Action checkBinding = null)
        {
            return Run(receiver =>
            {
                checkBinding?.Invoke();
                const string countOperation = "GetCountOfPlateMat";
                const string idOperation = "GetPlateMatSupportId";
                int count = Count((object)receiver.GetCountOfPlateMat(), countOperation);
                if (count > 100_000)
                    throw new InvalidOperationException("OpenSTAAD reported more than 100,000 plate mat definitions.");

                var definitions = new HashSet<int>();
                var snapshots = new List<PlateMatSupportSnapshot>(count);
                int remaining = MaximumPlateMatAssignments;
                for (int index = 0; index < count; index++)
                {
                    Binding();
                    int id = Integer((object)receiver.GetPlateMatSupportId(index), idOperation);
                    if (id <= 0 || !definitions.Add(id))
                        throw new InvalidOperationException($"{idOperation} returned an invalid or repeated definition ID at index {index}.");

                    checkBinding?.Invoke();
                    var snapshot = ReadPlateMatSnapshot((object)receiver, id, resolvePlate, remaining);
                    checkBinding?.Invoke();
                    remaining -= snapshot.AssignedPlateIds.Count;
                    snapshots.Add(snapshot);
                }

                Binding();
                if (Count((object)receiver.GetCountOfPlateMat(), countOperation) != count)
                    throw new InvalidOperationException("The plate mat inventory changed during the read.");
                checkBinding?.Invoke();
                return snapshots;
            });
        }

        internal PlateMatSupportSnapshot GetPlateMatSupport(int supportId, Func<int, Plate> getPlateById)
        {
            Positive(supportId, nameof(supportId));
            if (getPlateById == null)
                throw new ArgumentNullException(nameof(getPlateById));

            IOSSupport current = wrapper.Support;
            PlateMatSupportSnapshot snapshot = Run(receiver =>
                ReadPlateMatSnapshot((object)receiver, supportId, null, MaximumPlateMatAssignments));
            CheckCurrentSupportBinding(current);

            return ResolvePlateMatAssignments(snapshot, id => ResolveVerifiedPlate(id, getPlateById, current));
        }

        internal PlateMatSupport PopulatePlateMatSupport(PlateMatSupport pmSupport, Func<int, Plate> getPlateById)
        {
            if (pmSupport == null)
                throw new ArgumentNullException(nameof(pmSupport));

            PlateMatSupportSnapshot observation = GetPlateMatSupport(pmSupport.Id, getPlateById);
            pmSupport.SetSnapshot(observation);
            return pmSupport;
        }

        internal HashSet<ISupport> GetPlateMatSupports(Func<int, Plate> getPlateById)
        {
            if (getPlateById == null)
                throw new ArgumentNullException(nameof(getPlateById));

            IOSSupport current = wrapper.Support;
            var definitions = ReadPlateMatSupports(null, () => CheckCurrentSupportBinding(current));
            var resolved = new Dictionary<int, Plate>();
            var snapshots = new HashSet<ISupport>();
            foreach (var definition in definitions)
                snapshots.Add(ResolvePlateMatAssignments(definition, ResolveOnce));
            return snapshots;

            Plate ResolveOnce(int id)
            {
                if (!resolved.TryGetValue(id, out Plate plate))
                {
                    plate = ResolveVerifiedPlate(id, getPlateById, current);
                    resolved.Add(id, plate);
                }
                return plate;
            }
        }

        private Plate ResolveVerifiedPlate(int id, Func<int, Plate> getPlateById, IOSSupport current)
        {
            CheckCurrentSupportBinding(current);
            Plate plate = getPlateById(id);
            CheckCurrentSupportBinding(current);
            if (plate != null && plate.Id != id)
                throw new InvalidOperationException($"The plate resolver returned ID {plate.Id} for requested plate {id}.");
            return plate;
        }

        private void CheckCurrentSupportBinding(IOSSupport current)
        {
            Binding();
            if (!ReferenceEquals(current, wrapper.Support))
                throw new InvalidOperationException("The Support adapter changed during the operation. Reacquire wrapper.Support.");
        }

        private static PlateMatSupportSnapshot ResolvePlateMatAssignments(PlateMatSupportSnapshot snapshot, Func<int, Plate> resolvePlate)
        {
            var plates = new List<Plate>();
            foreach (int plateId in snapshot.AssignedPlateIds)
            {
                Plate plate = resolvePlate(plateId);
                if (plate != null)
                    plates.Add(plate);
            }
            return plates.Count == 0 ? snapshot : snapshot.WithResolvedPlates(plates.ToArray());
        }

        private static PlateMatSupportSnapshot ReadPlateMatSnapshot(object binding, int id,
            Func<int, Plate> resolvePlate, int remaining)
        {
            const string operation = "GetPlateMatAssignmentList";
            var detail = ReadPlateMatDetail(binding, id);
            if (detail.Count > 100_000 || detail.Count > remaining)
                throw new InvalidOperationException("The plate mat assignments exceed the supported inventory bounds.");

            int[] plateIds = Array.Empty<int>();
            if (detail.Count > 0)
            {
                dynamic receiver = binding;
                object values = IdBuffer(detail.Count);
                if (!Flag((object)receiver.GetPlateMatAssignmentList(id, ref values), operation, true))
                    throw new InvalidOperationException($"{operation} failed for support {id}.");

                plateIds = IntegerArray(values, detail.Count, operation);
                if (plateIds.Any(plateId => plateId <= 0) || plateIds.Distinct().Count() != plateIds.Length)
                    throw new InvalidOperationException($"{operation} returned invalid or repeated plate IDs for support {id}.");
                if (ReadPlateMatDetail(binding, id) != detail)
                    throw new InvalidOperationException($"Plate mat support {id} changed while its assignments were read.");
            }

            var plates = new List<Plate>();
            if (resolvePlate != null)
            {
                foreach (int plateId in plateIds)
                {
                    Plate plate = resolvePlate(plateId);
                    if (plate != null)
                        plates.Add(plate);
                }
            }

            return new PlateMatSupportSnapshot(id, detail.Direction, detail.First, detail.Second, detail.Third,
                detail.Print, detail.Spring, plateIds, plates.ToArray());
        }

        private static (FoundationSupportDirection Direction, double First, double Second, double Third,
            bool Print, FoundationSpringType Spring, int Count) ReadPlateMatDetail(object binding, int id)
        {
            const string operation = "GetPlateMatDetail";
            dynamic receiver = binding;
            object direction = int.MinValue, subgrade1 = double.NaN, subgrade2 = double.NaN, subgrade3 = double.NaN;
            object print = int.MinValue, spring = int.MinValue, count = int.MinValue;
            object status = receiver.GetPlateMatDetail(id, ref direction, ref subgrade1, ref subgrade2, ref subgrade3,
                ref print, ref spring, ref count);
            if (!Flag(status, operation, true))
                throw new InvalidOperationException($"{operation} failed for support {id}.");

            int directionCode = Integer(direction, operation);
            int printCode = Integer(print, operation);
            int springCode = Integer(spring, operation);
            if ((uint)directionCode > 6 || (uint)printCode > 1 || (uint)springCode > 2)
                throw new InvalidOperationException($"{operation} returned an unknown direction, print or spring code for support {id}.");

            return ((FoundationSupportDirection)directionCode, NonnegativeNumber(subgrade1, operation),
                NonnegativeNumber(subgrade2, operation), NonnegativeNumber(subgrade3, operation), printCode == 1,
                (FoundationSpringType)springCode, Count(count, operation));
        }

        internal Dictionary<int, SupportType> GetDistinctSupports()
        {
            return Run(receiver =>
            {
                var inventory = GetSupportedNodeIds(100000);
                if (!inventory.IsSuccessful)
                    throw new InvalidOperationException($"OpenSTAAD could not qualify the supported-node inventory: {inventory.Status}.");

                var definitions = new Dictionary<int, SupportType>();
                foreach (int nodeId in inventory.Data.Distinct())
                {
                    var observed = GetSupportType(nodeId);
                    if (!observed.IsSuccessful || !observed.Data.KnownType.HasValue)
                        throw new InvalidOperationException($"OpenSTAAD could not qualify the support type for node {nodeId}.");

                    SupportType type = observed.Data.KnownType.Value;
                    if (type == SupportType.NoSupport)
                        continue;

                    int reference = ReadSupportReference((object)receiver, nodeId, (int)type, out _, out _);
                    if (definitions.TryGetValue(reference, out SupportType recorded) && recorded != type)
                        throw new InvalidOperationException($"Support definition {reference} was reported with conflicting types.");
                    definitions[reference] = type;
                }
                return definitions;
            });
        }

        internal NodalSupportDefinition GetSupport(int nodeId)
        {
            Positive(nodeId, nameof(nodeId));
            return Run<NodalSupportDefinition>(receiver =>
            {
                var observed = GetSupportType(nodeId);
                if (!observed.IsSuccessful || !observed.Data.KnownType.HasValue)
                    throw new InvalidOperationException($"OpenSTAAD could not qualify the support type for node {nodeId}.");

                SupportType type = observed.Data.KnownType.Value;
                if (type < SupportType.Pinned || type > SupportType.EnforcedBut)
                    return null;

                int id = ReadSupportReference((object)receiver, nodeId, (int)type, out object states, out object springs);
                return new NodalSupportDefinition(id, DecodeSupportInformation(nodeId, type, states, springs, SupportInformationEx));
            });
        }


        internal ISupport GetSupport(int nId, IEnumerable<ISupport> allSupports)
        {
            Positive(nId, nameof(nId));
            if (allSupports == null)
                throw new ArgumentNullException(nameof(allSupports));

            IOSSupport current = wrapper.Support;
            NodalSupportDefinition observed = GetSupport(nId);
            CheckCurrentSupportBinding(current);
            if (observed == null)
                return null;

            ISupport match = allSupports.FirstOrDefault(definition => definition != null && definition.Id == observed.Id);
            CheckCurrentSupportBinding(current);
            return match;
        }

        internal void SetOneWaySpring2026(int node, GlobalAxis axis, OneWaySpringBehavior behavior)
        {
            Positive(node, nameof(node));
            if (axis is not (GlobalAxis.X or GlobalAxis.Y or GlobalAxis.Z))
                throw new ArgumentOutOfRangeException(nameof(axis));
            if (behavior is not (OneWaySpringBehavior.CompressionOnly or OneWaySpringBehavior.TensionOnly))
                throw new ArgumentOutOfRangeException(nameof(behavior));

            Run(receiver =>
            {
                const string requirement = "SetOneWaySpring2026 requires STAAD.Pro 2026.0.1 or later with the native SetSupportSpringBehavior member.";
                IOSSupport current = wrapper.Support;
                ApplicationVersion version = wrapper.StaadVersion;
                if (version == null || new Version(version.Major, version.Update, version.Revision) < new Version(26, 0, 1))
                    throw new NotSupportedException(requirement);

                var observation = GetSupportInformation(node);
                CheckCurrentSupportBinding(current);
                if (!observation.IsSuccessful || observation.Data.Type != SupportType.FixedBut)
                    throw new InvalidOperationException($"Node {node} must have an ordinary FIXED BUT spring along global {axis}.");
                var degree = axis switch
                {
                    GlobalAxis.X => observation.Data.Fx,
                    GlobalAxis.Y => observation.Data.Fy,
                    _ => observation.Data.Fz
                };
                if (degree.State != SupportDofState.Spring || degree.SpringStiffness <= 0)
                    throw new InvalidOperationException($"Node {node} must have a positive finite spring stiffness along global {axis}.");

                var flags = new int[3];
                flags[(int)axis] = 1;
                object result;
                try
                {
                    result = receiver.SetSupportSpringBehavior((int)behavior, new[] { node }, flags);
                }
                catch (Exception error) when (error is RuntimeBinderException ||
                    error is COMException comError && BoundStaadModelServices.IsMissingMember(comError))
                {
                    throw new NotSupportedException(requirement, error);
                }

                CheckCurrentSupportBinding(current);
                bool accepted = result is bool flag ? flag : Integer(result, "SetSupportSpringBehavior status") == 0;
                if (!accepted)
                    throw new InvalidOperationException($"OpenSTAAD did not accept the requested global {axis} spring behavior on node {node}.");
                return true;
            });
        }

        internal int AssignNewLinearSupport(SlotBaseRestraints definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            return Run(receiver =>
            {
                IOSSupport current = wrapper.Support;
                IOSGeometry geometry = wrapper.Geometry;
                object geometryBinding = wrapper.RawGeometry;
                int nodeId = definition.Node;
                ReadSupportNode(geometry, geometryBinding, nodeId);

                var observed = GetSupportType(nodeId);
                CheckBindings();
                if (!observed.IsSuccessful || !observed.Data.KnownType.HasValue)
                    throw new InvalidOperationException($"OpenSTAAD could not determine the support type for node {nodeId}.");
                if (observed.Data.KnownType.Value != SupportType.NoSupport)
                    throw new InvalidOperationException($"Node {nodeId} already has a support.");

                var created = CreateFixedButSupport(FixedButSupportDefinition.FromSlotRestraints(definition));
                CheckBindings();
                if (!created.IsSuccessful || !created.SupportId.HasValue)
                    throw new InvalidOperationException("OpenSTAAD did not report a new linear support definition.");

                int supportId = created.SupportId.Value;
                var assigned = AssignSupportToNodes(supportId, new[] { nodeId }, 1);
                CheckBindings();
                if (!assigned.IsSuccessful)
                    throw new InvalidOperationException($"OpenSTAAD could not assign support {supportId} to node {nodeId}.");

                var assignedType = GetSupportType(nodeId);
                CheckBindings();
                if (!assignedType.IsSuccessful || !assignedType.Data.KnownType.HasValue ||
                    assignedType.Data.KnownType.Value < SupportType.Pinned || assignedType.Data.KnownType.Value > SupportType.FixedBut)
                    throw new InvalidOperationException($"OpenSTAAD did not report an ordinary linear support on node {nodeId}.");

                int reference = ReadSupportReference((object)receiver, nodeId, (int)assignedType.Data.KnownType.Value,
                    out _, out _, CheckBindings);
                if (reference != supportId)
                    throw new InvalidOperationException($"OpenSTAAD could not verify support {supportId} on node {nodeId}.");
                return supportId;

                void CheckBindings()
                {
                    CheckGeometryBinding(geometry, geometryBinding);
                    CheckCurrentSupportBinding(current);
                }
            });
        }

        private const string SupportInformationEx = "GetSupportInformationEx";

        private int ReadSupportReference(object binding, int nodeId, int code, out object states, out object springs,
            Action checkGeometry = null)
        {
            dynamic receiver = binding;
            object reference = 0, reportedType = code;
            states = IdBuffer(6);
            springs = Buffer(6);
            object reply = receiver.GetSupportInformationEx(nodeId, ref reference, ref reportedType, ref states, ref springs);
            Binding();
            checkGeometry?.Invoke();
            if (Integer(reply, SupportInformationEx + " type result") != code ||
                Integer(reportedType, SupportInformationEx + " type output") != code)
                throw new InvalidOperationException($"{SupportInformationEx} disagreed with the observed support type for node {nodeId}.");

            int definitionId = Integer(reference, SupportInformationEx + " reference");
            if (definitionId <= 0)
                throw new InvalidOperationException($"{SupportInformationEx} did not report a positive definition reference for node {nodeId}.");
            return definitionId;
        }

        private IEnumerable<ISupport> ReadNodalSnapshots(Func<int, Node> readNode, Predicate<int> includeNode = null,
            Action checkGeometry = null)
        {
            return Run<IEnumerable<ISupport>>(receiver =>
            {
                checkGeometry?.Invoke();
                var inventory = GetSupportedNodeIds(100000);
                checkGeometry?.Invoke();
                if (!inventory.IsSuccessful)
                    throw new InvalidOperationException($"OpenSTAAD could not qualify the supported-node inventory: {inventory.Status}.");

                var observations = new List<(int DefinitionId, Node Node, SupportInformation Information)>();
                foreach (int nodeId in inventory.Data.Distinct())
                {
                    if (includeNode != null && !includeNode(nodeId))
                        continue;

                    var type = GetSupportType(nodeId);
                    checkGeometry?.Invoke();
                    if (!type.IsSuccessful)
                        throw new InvalidOperationException($"OpenSTAAD could not read the support type for node {nodeId}: {type.Status}.");
                    int code = type.Data.NativeTypeCode;
                    if (code < (int)SupportType.Pinned || code > (int)SupportType.EnforcedBut)
                        continue;

                    int definitionId = ReadSupportReference((object)receiver, nodeId, code, out object states, out object springs, checkGeometry);
                    var information = DecodeSupportInformation(nodeId, (SupportType)code, states, springs, SupportInformationEx);
                    observations.Add((definitionId, readNode(nodeId), information));
                }

                var snapshots = new List<ISupport>();
                foreach (var group in observations.GroupBy(item => item.DefinitionId))
                {
                    var information = group.Select(item => item.Information).ToArray();
                    SupportType type = information[0].Type;
                    if (information.Any(item => item.Type != type))
                        throw new InvalidOperationException($"Support definition {group.Key} was reported with conflicting types.");

                    snapshots.Add(new NodalSupportSnapshot(group.Key, group.Select(item => item.Node).ToArray(), information));
                }
                return Array.AsReadOnly(snapshots.ToArray());
            });
        }

        private static Dictionary<int, Node> MapSuppliedNodes(IEnumerable<Node> nodes)
        {
            var byId = new Dictionary<int, Node>();
            foreach (Node node in nodes)
            {
                int id = node?.Id ?? 0;
                if (id > 0 && !byId.ContainsKey(id))
                    byId.Add(id, node);
            }
            return byId;
        }

        internal HashSet<ISupport> GetAllElasticMatSupports(IEnumerable<Node> allNodes, IEnumerable<int> emSupportIds)
        {
            if (allNodes == null)
                throw new ArgumentNullException(nameof(allNodes));
            int[] supportIds = Nodes(emSupportIds, MaximumElasticMatSelection, nameof(emSupportIds)).Distinct().ToArray();
            if (supportIds.Length == 0)
                return new HashSet<ISupport>();

            var nodesById = MapSuppliedNodes(allNodes);

            return Run(receiver => ReadElasticMatSnapshots((object)receiver, supportIds,
                nodeId => nodesById.TryGetValue(nodeId, out var node) ? node : null));
        }

        internal HashSet<ISupport> GetAllElasticMatSupports(IOSGeometry geometry, IEnumerable<int> emSupportIds)
        {
            ValidateGeometryOwner(geometry);

            int[] supportIds = Nodes(emSupportIds, MaximumElasticMatSelection, nameof(emSupportIds)).Distinct().ToArray();
            object geometryBinding = geometry.ComObject;
            CheckGeometryBinding(geometry, geometryBinding);
            if (supportIds.Length == 0)
                return new HashSet<ISupport>();

            var nodesById = new Dictionary<int, Node>();
            return Run(receiver => ReadElasticMatSnapshots((object)receiver, supportIds, ReadNode,
                () => CheckGeometryBinding(geometry, geometryBinding)));

            Node ReadNode(int nodeId)
            {
                if (!nodesById.TryGetValue(nodeId, out var cached))
                {
                    cached = ReadSupportNode(geometry, geometryBinding, nodeId);
                    nodesById.Add(nodeId, cached);
                }
                return cached;
            }
        }

        private void ValidateGeometryOwner(IOSGeometry geometry)
        {
            if (geometry == null)
                throw new ArgumentNullException(nameof(geometry));
            if (!ReferenceEquals(geometry.Wrapper, wrapper))
                throw new ArgumentException("Use the Geometry adapter from this Support adapter's wrapper.", nameof(geometry));
        }

        private void CheckGeometryBinding(IOSGeometry geometry, object binding)
        {
            Binding();
            if (binding == null || !ReferenceEquals(geometry, wrapper.Geometry) ||
                !ReferenceEquals(binding, (object)wrapper.RawGeometry))
                throw new InvalidOperationException("The Geometry binding is disposed or replaced. Reacquire wrapper.Geometry.");
        }

        private Node ReadSupportNode(IOSGeometry geometry, object binding, int nodeId)
        {
            CheckGeometryBinding(geometry, binding);
            object x = double.NaN, y = double.NaN, z = double.NaN;
            ((dynamic)binding).GetNodeCoordinates(nodeId, ref x, ref y, ref z);
            CheckGeometryBinding(geometry, binding);
            return new Node(nodeId,
                Number(x, "GetNodeCoordinates X"), Number(y, "GetNodeCoordinates Y"), Number(z, "GetNodeCoordinates Z"));
        }

        private Plate ReadSupportPlate(IOSGeometry geometry, object binding, int plateId, Func<int, Node> resolveNode)
        {
            const string operation = "GetPlateIncidence";
            CheckGeometryBinding(geometry, binding);
            object a = int.MinValue, b = int.MinValue, c = int.MinValue, d = int.MinValue;
            object raw = ((dynamic)binding).GetPlateIncidence(plateId, ref a, ref b, ref c, ref d);
            CheckGeometryBinding(geometry, binding);
            int status = Integer(raw, operation);
            if (status != 0)
                throw new InvalidOperationException($"{operation} failed for plate {plateId} with status {status}.");

            int first = Integer(a, operation);
            int second = Integer(b, operation);
            int third = Integer(c, operation);
            int fourth = Integer(d, operation);
            if (first <= 0 || second <= 0 || third <= 0 || fourth < 0 ||
                first == second || first == third || second == third)
                throw new InvalidOperationException($"{operation} returned invalid or incomplete incidence for plate {plateId}.");

            return new Plate(plateId, resolveNode(first), resolveNode(second), resolveNode(third),
                fourth == 0 ? null : resolveNode(fourth));
        }

        internal ElasticMatSupportSnapshot GetElasticMatSupport(int supportId, Func<int, Node> getNodeById)
        {
            Positive(supportId, nameof(supportId));
            return ResolveElasticMatSnapshots(new[] { supportId }, getNodeById)[0];
        }

        internal ElasticMatSupport PopulateElasticMatSupport(ElasticMatSupport emSupport, Func<int, Node> getNodeById)
        {
            if (emSupport == null)
                throw new ArgumentNullException(nameof(emSupport));

            ElasticMatSupportSnapshot observation = GetElasticMatSupport(emSupport.Id, getNodeById);
            emSupport.SetSnapshot(observation);
            return emSupport;
        }

        internal HashSet<ISupport> GetElasticMatSupports(IEnumerable<int> emSupportIds, Func<int, Node> getNodeById)
        {
            int[] supportIds = Nodes(emSupportIds, MaximumElasticMatSelection, nameof(emSupportIds)).Distinct().ToArray();
            return new HashSet<ISupport>(ResolveElasticMatSnapshots(supportIds, getNodeById));
        }

        private ElasticMatSupportSnapshot[] ResolveElasticMatSnapshots(int[] supportIds, Func<int, Node> getNodeById)
        {
            if (getNodeById == null)
                throw new ArgumentNullException(nameof(getNodeById));

            IOSSupport currentSupport = wrapper.Support;
            var observations = Run(receiver =>
            {
                const int maximumBatchAssignments = 1000000;
                int assignmentCount = 0;
                var definitions = new (ElasticMatObservation Definition, IReadOnlyList<int> NodeIds)[supportIds.Length];
                for (int index = 0; index < supportIds.Length; index++)
                {
                    CheckCurrentSupport();
                    int supportId = supportIds[index];
                    var assignments = ReadAssignments((object)receiver, supportId, MaximumElasticMatSelection, true, out var definition);
                    CheckCurrentSupport();
                    if (!assignments.IsSuccessful)
                        throw new InvalidOperationException($"OpenSTAAD could not qualify elastic mat {supportId}: {assignments.Status}.");

                    assignmentCount += assignments.Data.Count;
                    if (assignmentCount > maximumBatchAssignments)
                        throw new InvalidOperationException($"The elastic mat batch exceeds {maximumBatchAssignments} node assignments.");

                    definitions[index] = (definition, assignments.Data);
                }
                return definitions;
            });
            CheckCurrentSupport();

            var snapshots = new ElasticMatSupportSnapshot[observations.Length];
            var resolved = new Dictionary<int, Node>();
            for (int index = 0; index < observations.Length; index++)
            {
                var observation = observations[index];
                var nodes = new List<Node>();
                foreach (int id in observation.NodeIds)
                {
                    if (!resolved.TryGetValue(id, out Node node))
                    {
                        CheckCurrentSupport();
                        node = getNodeById(id);
                        CheckCurrentSupport();
                        if (node != null && node.Id != id)
                            throw new InvalidOperationException($"The node resolver returned ID {node.Id} for requested node {id}.");

                        resolved.Add(id, node);
                    }
                    if (node != null)
                        nodes.Add(node);
                }
                snapshots[index] = new ElasticMatSupportSnapshot(observation.Definition, observation.NodeIds, nodes.ToArray());
            }
            return snapshots;

            void CheckCurrentSupport()
            {
                Binding();
                if (!ReferenceEquals(currentSupport, wrapper.Support))
                    throw new InvalidOperationException("The Support adapter changed during the elastic mat lookup. Reacquire wrapper.Support.");
            }
        }

        private static HashSet<ISupport> ReadElasticMatSnapshots(object receiver, int[] supportIds, Func<int, Node> readNode,
            Action checkBindings = null)
        {
            var snapshots = new HashSet<ISupport>();
            foreach (int id in supportIds)
            {
                checkBindings?.Invoke();
                var assignments = ReadAssignments(receiver, id, MaximumElasticMatSelection, true, out var definition);
                checkBindings?.Invoke();
                if (!assignments.IsSuccessful)
                    throw new InvalidOperationException($"OpenSTAAD could not qualify elastic mat {id}: {assignments.Status}.");

                var matched = new List<Node>();
                foreach (int nodeId in assignments.Data)
                {
                    Node node = readNode(nodeId);
                    if (node != null)
                        matched.Add(node);
                }
                snapshots.Add(new ElasticMatSupportSnapshot(definition, assignments.Data, matched.ToArray()));
            }
            return snapshots;
        }

        private SupportQueryResult<IReadOnlyList<int>> Assignments(int supportId, int maximumResults, bool mat)
        {
            Positive(supportId, nameof(supportId));
            Maximum(maximumResults);
            return Run(p => ReadAssignments((object)p, supportId, maximumResults, mat, out _));
        }

        private static SupportQueryResult<IReadOnlyList<int>> ReadAssignments(object binding, int supportId, int maximumResults,
            bool mat, out ElasticMatObservation definition)
        {
            definition = null;
            dynamic receiver = binding;
            string operation = mat ? "GetElasticMatAssignmentList" : "GetElasticFootingAssignmentList";
            var beforeMat = mat ? Mat(binding, supportId) : null;
            var beforeFoot = mat ? null : Footing(binding, supportId);
            bool ready = mat ? beforeMat.IsSuccessful : beforeFoot.IsSuccessful;
            if (!ready)
                return Q<IReadOnlyList<int>>(operation, status: SupportQueryStatus.NativeFailure, support: supportId,
                    diagnostic: "Foundation detail preflight failed; no assignment list was invoked.");

            int count = mat ? beforeMat.Data.AssignedNodeCount : beforeFoot.Data.AssignedNodeCount;
            if (count > maximumResults)
                return Q<IReadOnlyList<int>>(operation, status: SupportQueryStatus.LimitExceeded, support: supportId);

            object ids = IdBuffer(count), raw = null;
            if (count > 0)
            {
                raw = mat ? receiver.GetElasticMatAssignmentList(supportId, ref ids) : receiver.GetElasticFootingAssignmentList(supportId, ref ids);
                if (!Flag(raw, operation, mat))
                    return Q<IReadOnlyList<int>>(operation, status: SupportQueryStatus.NativeFailure, raw: raw, support: supportId);
            }

            int[] copy = NodeArray(ids, count, operation);
            bool stable;
            if (mat)
            {
                var after = Mat(binding, supportId);
                stable = after.IsSuccessful && Same(beforeMat.Data, after.Data);
                if (stable)
                    definition = beforeMat.Data;
            }
            else
            {
                var after = Footing(binding, supportId);
                stable = after.IsSuccessful && Same(beforeFoot.Data, after.Data);
            }
            return stable ? Q<IReadOnlyList<int>>(operation, Array.AsReadOnly(copy), raw: raw, support: supportId)
                : Q<IReadOnlyList<int>>(operation, status: SupportQueryStatus.StateChanged, raw: raw, support: supportId);
        }
        internal SupportMutationResult CreateFixedSupport()=>Run(p=>Creation("CreateSupportFixed",(object)p.CreateSupportFixed()));
        internal SupportMutationResult CreatePinnedSupport()=>Run(p=>Creation("CreateSupportPinned",(object)p.CreateSupportPinned()));
        internal SupportMutationResult CreateFixedButSupport(FixedButSupportDefinition definition)
        {
            if(definition==null)throw new ArgumentNullException(nameof(definition));
            double[] releases=definition.NativeReleases(),springs=definition.NativeSprings();
            return Run(p=>Creation("CreateSupportFixedBut",(object)p.CreateSupportFixedBut(releases,springs)));
        }
        private static SupportMutationResult Creation(string op,object raw)
        {
            int id=Integer(raw,op);
            if(id==-1)return new SupportMutationResult(op,SupportMutationStatus.NativeFailure,raw);
            if(id<=0)throw new InvalidOperationException(op+" did not return a qualified positive support reference.");
            return new SupportMutationResult(op,SupportMutationStatus.Succeeded,raw,id);
        }
        internal SupportMutationResult AssignSupportToNodes(int supportId, IEnumerable<int> nodeIds, int maximumResults, string parameterName = "nodeIds")
        {
            Positive(supportId, nameof(supportId));
            int[] ids = Nodes(nodeIds, maximumResults, parameterName);
            return Run(p=>{const string op="AssignSupportToNode";
                if(ids.Length==0)return new SupportMutationResult(op,SupportMutationStatus.NoOperation,supportId:supportId,nodes:ids);
                object input=(int[])ids.Clone();object raw=p.AssignSupportToNode(input,supportId);
                return new SupportMutationResult(op,Zero(raw,op),raw,supportId,ids);});
        }
        private static SupportMutationStatus Zero(object raw,string op)
        {int code=Integer(raw,op);if(code!=0&&code!=-1)throw new InvalidOperationException(op+" returned an undocumented status.");return code==0?SupportMutationStatus.Succeeded:SupportMutationStatus.NativeFailure;}
        internal SupportMutationResult RemoveSupportFromNode(int nodeId)
        {Positive(nodeId,nameof(nodeId));return Run(p=>{const string op="RemoveSupportFromNode";object raw=p.RemoveSupportFromNode(nodeId);return new SupportMutationResult(op,Flag(raw,op)?SupportMutationStatus.Succeeded:SupportMutationStatus.NativeFailure,raw,nodes:new[]{nodeId});});}
        internal SupportMutationResult DeleteSupport(int supportId)
        {Positive(supportId,nameof(supportId));return Run(p=>{const string op="DeleteSupport";object raw=p.DeleteSupport(supportId);return new SupportMutationResult(op,Zero(raw,op),raw,supportId);});}
        internal SupportMutationResult SetSupportUniqueId(int supportId,Guid uniqueId)
        {
            Positive(supportId,nameof(supportId));if(uniqueId==Guid.Empty)throw new ArgumentException("Supply an explicit nonempty support GUID.",nameof(uniqueId));
            string text=uniqueId.ToString("D");
            return Run(p=>{const string op="SetSupportUniqueID";p.SetSupportUniqueID(supportId,text);
                return new SupportMutationResult(op,SupportMutationStatus.InvokedWithoutAcknowledgement,supportId:supportId,uniqueId:uniqueId);});
        }
        private static void FoundationInput(FoundationSupportDirection direction,double subgradeModulus)
        {if((uint)direction>5)throw new ArgumentOutOfRangeException(nameof(direction));if(double.IsNaN(subgradeModulus)||double.IsInfinity(subgradeModulus)||subgradeModulus<0)throw new ArgumentOutOfRangeException(nameof(subgradeModulus));}
        private static SupportMutationResult FoundationCreation(string op,object raw)
        {int id=Integer(raw,op);if(id==0)return new SupportMutationResult(op,SupportMutationStatus.NativeFailure,raw);if(id<0)throw new InvalidOperationException(op+" returned an undocumented negative reference.");return new SupportMutationResult(op,SupportMutationStatus.Succeeded,raw,id);}
        internal SupportMutationResult CreateElasticMat(FoundationSupportDirection direction,double subgradeModulus,bool printInfluenceAreas,FoundationSpringType springType)
        {FoundationInput(direction,subgradeModulus);if(!Enum.IsDefined(typeof(FoundationSpringType),springType))throw new ArgumentOutOfRangeException(nameof(springType));return Run(p=>FoundationCreation("CreateElasticMat",(object)p.CreateElasticMat((int)direction,subgradeModulus,printInfluenceAreas?1:0,(int)springType)));}
        internal SupportMutationResult CreateElasticFooting(double length,double width,FoundationSupportDirection direction,double subgradeModulus)
        {FoundationInput(direction,subgradeModulus);if(double.IsNaN(length)||double.IsInfinity(length)||length<=0)throw new ArgumentOutOfRangeException(nameof(length));if(double.IsNaN(width)||double.IsInfinity(width)||width<=0)throw new ArgumentOutOfRangeException(nameof(width));return Run(p=>FoundationCreation("CreateElasticFooting",(object)p.CreateElasticFooting(length,width,(int)direction,subgradeModulus)));}
        internal SupportMutationResult CreatePlateMat(SupportCreation request)
        {
            if (request.Direction.HasValue && (uint)request.Direction.Value > 5)
                throw new ArgumentOutOfRangeException(nameof(request), "The plate mat direction is undefined.");
            if (!Enum.IsDefined(typeof(FoundationSpringType), request.SpringType) ||
                request.PlateModuli.Any(value => double.IsNaN(value) || double.IsInfinity(value) || value < 0))
                throw new ArgumentException("Plate mat moduli and spring type are invalid.", nameof(request));

            int direction = request.Direction.HasValue ? (int)request.Direction.Value : 6;
            object moduli = request.Direction.HasValue ? (object)request.PlateModuli[0] : request.PlateModuli.Clone();
            return Run(receiver => FoundationCreation("CreatePlateMat",
                (object)receiver.CreatePlateMat(direction, moduli, request.PrintInfluenceAreas ? 1 : 0, (int)request.SpringType)));
        }

        private SupportMutationResult RemoveFoundation(string op,int id,bool node,bool variantBoolean)
        {Positive(id,node?"nodeId":"supportId");return Run(p=>{object raw;switch(op){case "RemoveElasticMat":raw=p.RemoveElasticMat(id);break;case "RemoveElasticMatFromNode":raw=p.RemoveElasticMatFromNode(id);break;case "RemovePlateMat":raw=p.RemovePlateMat(id);break;case "RemoveElasticFooting":raw=p.RemoveElasticFooting(id);break;case "RemoveElasticFootingFromNode":raw=p.RemoveElasticFootingFromNode(id);break;default:throw new InvalidOperationException("Unknown foundation operation.");}return new SupportMutationResult(op,Flag(raw,op,variantBoolean)?SupportMutationStatus.Succeeded:SupportMutationStatus.NativeFailure,raw,node?(int?)null:id,node?new[]{id}:null);});}
        internal SupportMutationResult RemoveElasticMat(int supportId)=>RemoveFoundation("RemoveElasticMat",supportId,false,false);
        internal SupportMutationResult RemoveElasticMatFromNode(int nodeId)=>RemoveFoundation("RemoveElasticMatFromNode",nodeId,true,false);
        internal SupportMutationResult RemovePlateMat(int supportId)=>RemoveFoundation("RemovePlateMat",supportId,false,false);
        internal SupportMutationResult RemoveElasticFooting(int supportId)=>RemoveFoundation("RemoveElasticFooting",supportId,false,false);
        internal SupportMutationResult RemoveElasticFootingFromNode(int nodeId)=>RemoveFoundation("RemoveElasticFootingFromNode",nodeId,true,false);
        internal SupportMutationResult AssignSupportToEntities(int supportId,SupportEntityKind entityKind,IEnumerable<int> entityIds,int maximumResults)
        {Positive(supportId,nameof(supportId));if(!Enum.IsDefined(typeof(SupportEntityKind),entityKind))throw new ArgumentOutOfRangeException(nameof(entityKind));int[] ids=Nodes(entityIds,maximumResults);return Run(p=>{const string op="AssignSupportToEntityList";if(ids.Length==0)return new SupportMutationResult(op,SupportMutationStatus.NoOperation,supportId:supportId,nodes:entityKind==SupportEntityKind.Nodes?ids:null,entityKind:entityKind,entities:ids);object raw=p.AssignSupportToEntityList(supportId,(object)(int[])ids.Clone());return new SupportMutationResult(op,Flag(raw,op)?SupportMutationStatus.Succeeded:SupportMutationStatus.NativeFailure,raw,supportId,entityKind==SupportEntityKind.Nodes?ids:null,entityKind:entityKind,entities:ids);});}
    }
}
