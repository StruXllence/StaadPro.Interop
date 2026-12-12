using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace PackageVerification
{
    /// <summary>Managed exact-signature fixture; no STAAD process is activated or changed.</summary>
    public static class SupportFoundationFixture
    {
        public sealed class Root
        {
            public object Support { get; set; }
            public object Geometry { get; set; }
            public object Load { get; set; }
            public int Major = 26;
            public int Revision;
            public object GetApplicationVersion(ref object major, ref object update, ref object revision, ref object build)
            {
                major = Major;
                update = 0;
                revision = Revision;
                build = 340;
                return $"{Major}.0.{Revision}.340";
            }
        }
        public sealed class EnforcedDisplacementLoad
        {
            public readonly List<string> Calls = new List<string>();
            public int[] PrimaryIds { get; set; } = new[] { 17 };
            public object ActivationResult { get; set; } = true;
            public object AddResult { get; set; } = 0;
            public int? ActiveOverride { get; set; }
            public bool SwitchAfterWrite { get; set; }
            public int ActiveCase { get; private set; }
            public int[] Nodes { get; private set; }
            public int Direction { get; private set; }
            public double Displacement { get; private set; }

            public int GetPrimaryLoadCaseCount() => PrimaryIds.Length;
            public bool GetPrimaryLoadCaseNumbers(ref object ids)
            {
                ids = (int[])PrimaryIds.Clone();
                return true;
            }

            public object SetLoadActive(int id)
            {
                Calls.Add(nameof(SetLoadActive));
                ActiveCase = ActiveOverride ?? id;
                return ActivationResult;
            }

            public int GetActiveLoad() => ActiveCase;

            public object AddSupportDisplacement(int[] nodes, int direction, double displacement)
            {
                Calls.Add(nameof(AddSupportDisplacement));
                Nodes = (int[])nodes.Clone();
                Direction = direction;
                Displacement = displacement;
                if (SwitchAfterWrite)
                    ActiveCase++;
                return AddResult;
            }
        }

        public sealed class NodeGeometry
        {
            public readonly List<int> Calls = new List<int>();
            public readonly List<int> PlateCalls = new List<int>();
            public int? UnwrittenNode;
            public Action<int> OnCall;
            public object PlateStatus = 0;
            public int? UnwrittenPlate;
            public Action<int> OnPlateCall;

            public object GetPlateIncidence(int id, ref object a, ref object b, ref object c, ref object d)
            {
                PlateCalls.Add(id);
                OnPlateCall?.Invoke(id);
                a = 11;
                b = 12;
                c = 13;
                if (id != UnwrittenPlate)
                    d = id == 12 ? 14 : 0;
                return PlateStatus;
            }

            public void GetNodeCoordinates(int id, ref object x, ref object y, ref object z)
            {
                Calls.Add(id);
                OnCall?.Invoke(id);
                x = id + 0.25;
                y = -id * 0.5;
                if (id != UnwrittenNode)
                    z = 0d;
            }
        }
        public sealed class OneWaySpringNative : Native
        {
            public int[] SpringStates { get; set; } = new[] { -1, -1, -1, 0, 0, 0 };
            public double[] SpringConstants { get; set; } = new double[] { 25, 40, 55, 0, 0, 0 };
            public object Reply { get; set; } = 0;

            public OneWaySpringNative()
            {
                TypeCode = 3;
                ReplaceArray = (role, _) => role == "states" ? (object)SpringStates.Clone() : SpringConstants.Clone();
            }

            public object SetSupportSpringBehavior(int mode, int[] nodes, int[] axes) =>
                R(nameof(SetSupportSpringBehavior), Reply, mode, nodes, axes);
        }

        public class Native
        {
            public readonly List<string> Calls=new List<string>();
            public readonly List<object[]> Arguments=new List<object[]>();
            public readonly List<int> Threads=new List<int>();
            public readonly Dictionary<string,Queue<object>> Returns=new Dictionary<string,Queue<object>>();
            public readonly Dictionary<string,object> Values=new Dictionary<string,object>();
            public readonly Dictionary<string,Array> Buffers=new Dictionary<string,Array>();
            public Action<string> OnCall;public Func<string,Array,object> ReplaceArray;
            public bool WriteOutputs=true;public int NodeCount=2,AssignmentCount=2;public object TypeCode=3,CreatedId=4;
            public object R(string op,object fallback,params object[] args){Calls.Add(op);Arguments.Add(args);Threads.Add(Thread.CurrentThread.ManagedThreadId);OnCall?.Invoke(op);return Returns.TryGetValue(op,out var q)&&q.Count>0?q.Dequeue():fallback;}
            private object V(string field,object fallback)=>Values.TryGetValue(field,out var value)?value:fallback;
            private void Fill(ref object output,string role)
            {
                var array=(Array)output;Buffers[role]=array;if(!WriteOutputs)return;
                if(ReplaceArray!=null){output=ReplaceArray(role,array);return;}
                int lower=array.GetLowerBound(0);
                for(int i=0;i<array.Length;i++)array.SetValue(array.GetType().GetElementType()==typeof(int)?(object)(role=="states"?new[]{-1,0,1,0,1,0}[i]:11+i):i+.25,lower+i);
            }
            public object GetSupportCount()=>R(nameof(GetSupportCount),NodeCount);
            public object GetSupportNodes(ref object nodes){var r=R(nameof(GetSupportNodes),NodeCount);Fill(ref nodes,"nodes");return r;}
            public bool ObserveNewAssignments;
            public readonly Dictionary<int, int> NodalTypes = new Dictionary<int, int>();
            public readonly Dictionary<int, int> NodalDefinitions = new Dictionary<int, int>();
            private object NodalType(object node) => NodalTypes.TryGetValue((int)node, out int code) ? code : TypeCode;
            public object GetSupportType(object node) => R(nameof(GetSupportType), NodalType(node), node);
            public object GetSupportInformationEx(object node, ref object reference, ref object type, ref object states, ref object springs)
            {
                object currentType = NodalType(node);
                object result = R(nameof(GetSupportInformationEx), currentType, node);
                if (WriteOutputs)
                {
                    int id = NodalDefinitions.TryGetValue((int)node, out int definition) ? definition : 4;
                    reference = V("nodalReference", id);
                    type = V("nodalTypeOutput", currentType);
                }
                Fill(ref states, "states");
                Fill(ref springs, "springs");
                return result;
            }
            public object GetSupportInformation(object node,ref object states,ref object springs){var r=R(nameof(GetSupportInformation),TypeCode,node);Fill(ref states,"states");Fill(ref springs,"springs");return r;}
            public object GetSupportUniqueID(object support)=>R(nameof(GetSupportUniqueID),V("guid","DFE2CB8E-1B42-487F-A02C-953AC006D64A"),support);
            public object GetCountOfElasticMat()=>R(nameof(GetCountOfElasticMat),2);
            public object GetCountOfPlateMat()=>R(nameof(GetCountOfPlateMat),2);
            public object GetPlateMatSupportId(object index) => R(nameof(GetPlateMatSupportId), (int)index == 0 ? 17 : 29, index);
            public object GetPlateMatDetail(object id, ref object direction, ref object subgrade1, ref object subgrade2,
                ref object subgrade3, ref object print, ref object springType, ref object count)
            {
                object status = R(nameof(GetPlateMatDetail), true, id);
                if (WriteOutputs)
                {
                    direction = V("plateDirection", 6);
                    subgrade1 = V("plateSubgrade1", 125.0);
                    subgrade2 = V("plateSubgrade2", 250.0);
                    subgrade3 = V("plateSubgrade3", 375.0);
                    print = V("platePrint", 1);
                    springType = V("plateSpringType", 2);
                    count = V("plateAssignmentCount", AssignmentCount);
                }
                return status;
            }
            public object GetPlateMatAssignmentList(object id, ref object plates)
            {
                object status = R(nameof(GetPlateMatAssignmentList), true, id);
                Fill(ref plates, "matPlates");
                return status;
            }
            public object GetCountOfElasticFooting()=>R(nameof(GetCountOfElasticFooting),2);
            public object GetElasticMatDetail(object id,ref object direction,ref object subgrade,ref object print,ref object springType,ref object count)
            {var r=R(nameof(GetElasticMatDetail),true,id);if(WriteOutputs){direction=V("direction",4);subgrade=V("subgrade",125.0);print=V("print",1);springType=V("springType",1);count=V("assignmentCount",AssignmentCount);}return r;}
            public object GetElasticFootingDetail(object id,ref object length,ref object width,ref object direction,ref object subgrade,ref object count)
            {var r=R(nameof(GetElasticFootingDetail),1,id);if(WriteOutputs){length=V("length",2.5);width=V("width",3.0);direction=V("direction",1);subgrade=V("subgrade",125.0);count=V("assignmentCount",AssignmentCount);}return r;}
            public object GetElasticMatAssignmentList(object id,ref object nodes){var r=R(nameof(GetElasticMatAssignmentList),true,id);Fill(ref nodes,"matNodes");return r;}
            public object GetElasticFootingAssignmentList(object id,ref object nodes){var r=R(nameof(GetElasticFootingAssignmentList),1,id);Fill(ref nodes,"footingNodes");return r;}
            public object CreateSupportFixed()=>R(nameof(CreateSupportFixed),CreatedId);
            public object CreateSupportPinned()=>R(nameof(CreateSupportPinned),CreatedId);
            public object CreateSupportFixedBut(object releases,object springs)=>R(nameof(CreateSupportFixedBut),CreatedId,releases,springs);
            public object CreateElasticMat(int direction, double modulus, int print, int spring) => R(nameof(CreateElasticMat), CreatedId, direction, modulus, print, spring);
            public object CreateElasticFooting(double length, double width, int direction, double modulus) => R(nameof(CreateElasticFooting), CreatedId, length, width, direction, modulus);
            public object CreatePlateMat(int direction, object moduli, int print, int spring) => R(nameof(CreatePlateMat), CreatedId, direction, moduli, print, spring);
            public object AssignSupportToNode(object nodes, object support)
            {
                object result = R(nameof(AssignSupportToNode), 0, nodes, support);
                if (ObserveNewAssignments && Equals(result, 0))
                {
                    foreach (int node in (int[])nodes)
                    {
                        NodalTypes[node] = 3;
                        NodalDefinitions[node] = (int)support;
                    }
                }
                return result;
            }
            public object RemoveSupportFromNode(object node)=>R(nameof(RemoveSupportFromNode),1,node);
            public object DeleteSupport(object support)=>R(nameof(DeleteSupport),0,support);
            public void SetSupportUniqueID(object support,object guid){R(nameof(SetSupportUniqueID),null,support,guid);}
        }
    }
}
