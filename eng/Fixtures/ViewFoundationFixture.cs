using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace PackageVerification
{
    public static class ViewFoundationFixture
    {
        public static void VerifySectionViewAndScaleCount()
        {
            var native = new Native { ScaleCountResult = (short)14 };
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                view.SetSectionView(plane: StaadPro.Interop.Enums.Plane.YZ, minValue: -0.4, maxValue: 0.6);
                if (native.Sections.Count != 1 || native.Sections[0] != (1, -0.4, 0.6))
                    throw new InvalidOperationException("The section view did not preserve its plane or bounds.");
                if (new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper).GetScaleCount() != 14)
                    throw new InvalidOperationException("The scale count did not accept a native integer.");
                native.ScaleCountResult = -2;
                if (view.GetScaleCount() != -2)
                    throw new InvalidOperationException("The scale count did not preserve a native failure result.");
            }

            if (native.Calls.Count != 3 || native.Calls[0] != "SetSectionView" ||
                native.Calls[1] != "GetScaleCount" || native.Calls[2] != "GetScaleCount")
                throw new InvalidOperationException("A section or scale request dispatched unexpected native calls.");
        }

        public static void VerifyWorkflowModes()
        {
            var native = new Native { InterfaceModeResult = (short)1, WorkflowStatus = true };
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                if (wrapper.View.GetInterfaceMode() != StaadPro.Interop.Enums.InterfaceMode.PostProcessing)
                    throw new InvalidOperationException("The interface query did not decode post-processing mode.");

                var view = new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper);
                if (view.SetWorkflowMode(workflowMode: StaadPro.Interop.Enums.WorkflowMode.PostProcessing) != 1 ||
                    native.RequestedWorkflow != 5)
                    throw new InvalidOperationException("The workflow request did not use the setter's post-processing code.");

                native.WorkflowStatus = (short)0;
                if (wrapper.View.SetWorkflowMode(workflowMode: StaadPro.Interop.Enums.WorkflowMode.Piping) != 0 ||
                    native.RequestedWorkflow != 3)
                    throw new InvalidOperationException("The workflow request did not preserve the native rejection.");
            }

            if (native.Calls.Count != 3 || native.Calls[0] != "GetInterfaceMode" ||
                native.Calls[1] != "SetInterfaceMode" || native.Calls[2] != "SetInterfaceMode")
                throw new InvalidOperationException("The workflow methods issued unexpected requests.");
        }

        public static void VerifyUnitsAndPicture()
        {
            var native = new Native();
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                var adapter = new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper);
                adapter.SetUnitsForActiveView(quantityType: StaadPro.Interop.Enums.QuantityType.Force, unitString: "kN");
                if (native.UnitQuantity != 5 || native.UnitText != "kN")
                    throw new InvalidOperationException("The view unit request changed the native quantity or unit text.");

                var result = wrapper.View.CopyPicture();
                if (!result.Succeeded || result.WidthPixels != 900 || result.HeightPixels != 620)
                    throw new InvalidOperationException("The clipboard result did not preserve the outcome and dimensions.");

                native.PictureCopyStatus = (short)0;
                result = adapter.CopyPicture();
                if (result.Succeeded || result.WidthPixels != 0 || result.HeightPixels != 0)
                    throw new InvalidOperationException("The clipboard result retained dimensions after a rejected copy.");
            }

            if (native.Calls.Count != 3 || native.Calls[0] != "SetUnits" ||
                native.Calls[1] != "CopyPicture" || native.Calls[2] != "CopyPicture")
                throw new InvalidOperationException("The units and clipboard methods issued unexpected requests.");
        }

        public static void VerifyImageExport()
        {
            var native = new Native();
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                if (view.ExportActiveView(fileLocation: @"C:\Review Images", fileName: "frame.front",
                        imageExportType: StaadPro.Interop.Enums.ImageExportType.JPEG) != 1 ||
                    native.ExportFolder != @"C:\Review Images" || native.ExportName != "frame.front" ||
                    native.ExportFormat != 1 || !native.ExportOverwrite)
                    throw new InvalidOperationException("The folder overload changed the native export arguments.");

                native.ExportReply = (short)-1003;
                var concrete = new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper);
                if (concrete.ExportActiveView(filePath: @"C:\Review Images\frame.TIFF",
                        imageExportType: StaadPro.Interop.Enums.ImageExportType.TIFF, overwrite: false) != -1003 ||
                    native.ExportFolder != @"C:\Review Images" || native.ExportName != "frame" ||
                    native.ExportFormat != 3 || native.ExportOverwrite)
                    throw new InvalidOperationException("The path overload changed the image name, format, overwrite flag or status.");
            }

            if (native.Calls.Count != 2 || native.Calls[0] != "ExportView" || native.Calls[1] != "ExportView")
                throw new InvalidOperationException("An export issued unexpected native calls.");
        }

        public static void VerifyBeamInventory()
        {
            var backendIds = Array.CreateInstance(typeof(int), new[] { 3 }, new[] { 4 });
            backendIds.SetValue(31, 4);
            backendIds.SetValue(12, 5);
            backendIds.SetValue(27, 6);
            var native = new Native { ViewBeamCount = (short)3, BeamListCount = 3L, BeamInventory = backendIds };
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                if (wrapper.View.GetNumberOfBeamsInView() != 3)
                    throw new InvalidOperationException("The view count did not accept the native integer.");

                var concrete = new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper);
                var ids = concrete.GetBeamsInView();
                backendIds.SetValue(44, 4);
                if (!ids.SequenceEqual(new[] { 31, 12, 27 }) || native.BeamBufferSize != 3)
                    throw new InvalidOperationException("The View beam inventory lost order or retained a reference to the native array.");
            }
            if (!native.Calls.SequenceEqual(new[] { "GetNoOfBeamsInView", "GetNoOfBeamsInView",
                    "GetBeamsInView", "GetNoOfBeamsInView" }))
                throw new InvalidOperationException("The View beam inventory did not check the native count.");
        }

        public static void VerifyScaleWrites()
        {
            var native = new Native { SingleScaleUpdateStatus = true, ScaleArrayUpdateStatus = (short)-1 };
            var values = new double[14];
            for (int i = 0; i < values.Length; i++)
                values[i] = i + 0.5;
            var scales = StaadPro.Interop.Models.Scales.FromArray(values);
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                if (wrapper.View.SetScaleValueByType(scaleTypeId: 6, scaleValue: 3.25) != 1 ||
                    native.UpdatedScaleId != 6 || native.UpdatedScale != 3.25)
                    throw new InvalidOperationException("The individual scale write changed the arguments or acknowledgement.");

                native.OnCall = () => scales.ResultsBendingZ = 100;
                var adapter = new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper);
                if (adapter.SetScaleValues(scales: scales) != -1 ||
                    native.UpdatedScales == null || native.UpdatedScales.Length != values.Length)
                    throw new InvalidOperationException("The bulk scale write returned an unexpected result or array.");
                for (int i = 0; i < values.Length; i++)
                    if (native.UpdatedScales[i] != values[i])
                        throw new InvalidOperationException("The bulk scale write did not preserve the captured native order.");
            }

            if (native.Calls.Count != 3 || native.Calls[0] != "SetScaleValueByType" ||
                native.Calls[1] != "GetScaleCount" || native.Calls[2] != "SetScaleValues")
                throw new InvalidOperationException("A scale update dispatched unexpected native calls.");
        }

        public static void VerifyScaleQueries()
        {
            var native = new Native();
            using (var wrapper = new StaadPro.Interop.Models.OpenStaadWrapper(new Root { View = native }))
            {
                var view = wrapper.View;
                var adapter = new StaadPro.Interop.Adapters.Models.OSViewAdapter(wrapper);
                double bendingZ = view.GetScaleValueByType(scaleTypeId: 6);
                var values = adapter.GetScaleValues();
                if (bendingZ != 6.25 || values.ResultsBendingY != 5.25 || values.ResultsBendingZ != bendingZ ||
                    values.ResultsShearY != 7.25 || values.ResultsDisplacement != 11.25 || values.ResultsModeShape != 13.25)
                    throw new InvalidOperationException("The display scale reads did not match the documented native order.");
                double[] array = values.ToArray();
                for (int i = 0; i < array.Length; i++)
                    if (array[i] != i + 0.25) throw new InvalidOperationException("Unexpected display scale array order.");
                array[6] = -12;
                if (values.ResultsBendingZ != bendingZ || array.Length != 14)
                    throw new InvalidOperationException("The display scale model did not provide an independent array.");
            }

            if (native.Calls.Count != 3 || native.Calls[0] != "GetScaleValueByType" ||
                native.Calls[1] != "GetScaleCount" || native.Calls[2] != "GetScaleValues" ||
                native.ScaleIds.Count != 1 || native.ScaleIds[0] != 6)
                throw new InvalidOperationException("A scale query dispatched unexpected native calls.");
        }

        public sealed class Root
        {
            public object View { get; set; }
            public int Major = 26;
            public object GetApplicationVersion(ref object major, ref object update, ref object revision, ref object build)
            { major = Major; update = 0; revision = 0; build = 340; return Major + ".00.00.340"; }
        }
        public sealed class Native
        {
            public readonly List<string> Calls = new List<string>();
            public readonly List<int> Threads = new List<int>();
            public readonly List<double> RotationAngles = new List<double>();
            public readonly List<int> ShownMemberIds = new List<int>();
            public readonly List<int> HiddenMemberIds = new List<int>();
            public readonly List<int> HiddenPlateIds = new List<int>();
            public readonly List<int> HiddenSolidIds = new List<int>();
            public readonly List<int> HiddenSurfaceIds = new List<int>();
            public readonly List<int> HiddenEntityIds = new List<int>();
            public readonly List<int[]> ShownMemberBatches = new List<int[]>();
            public readonly List<int[]> HiddenMemberBatches = new List<int[]>();
            public readonly List<int> SelectedEntityTypeCodes = new List<int>();
            public readonly List<int[]> SelectedEntityBatches = new List<int[]>();
            public readonly List<string> SelectedGroups = new List<string>();
            public object SelectGroupReply = true;
            public Action OnCall;
            public object CloseReply = true;
            public object CloseActiveWindow()
            {
                Record("CloseActiveWindow");
                return CloseReply;
            }
            public object ActiveWindowReply = true;
            public object SetActiveWindow(int windowId)
            {
                WindowIds.Add(windowId);
                Record("SetActiveWindow");
                return ActiveWindowReply;
            }

            public object WindowPositionReply = true;
            public int[] WindowPosition;
            public object DesktopSizeReply = true;
            public int? DesktopWidth = 1280;
            public int? DesktopHeight = 720;
            public int UnitQuantity;
            public string UnitText;
            public object PictureCopyStatus = true;
            public int? PictureWidth = 900;
            public int? PictureHeight = 620;
            public object ExportReply = 1;
            public string ExportFolder;
            public string ExportName;
            public int ExportFormat;
            public bool ExportOverwrite;
            public object ViewBeamCount = 0;
            public object BeamListCount = 0;
            public Array BeamInventory;
            public int BeamBufferSize;

            public object GetNoOfBeamsInView()
            {
                Record(nameof(GetNoOfBeamsInView));
                return ViewBeamCount;
            }

            public object GetBeamsInView(ref object buffer)
            {
                BeamBufferSize = ((int[])buffer).Length;
                if (BeamInventory != null)
                    buffer = BeamInventory;
                Record(nameof(GetBeamsInView));
                return BeamListCount;
            }

            public object ExportView(string fileLocation, string fileName, int fileFormat, bool overwrite)
            {
                ExportFolder = fileLocation;
                ExportName = fileName;
                ExportFormat = fileFormat;
                ExportOverwrite = overwrite;
                Record(nameof(ExportView));
                return ExportReply;
            }

            public void SetUnits(object quantityType, object unitString)
            {
                UnitQuantity = (int)quantityType;
                UnitText = (string)unitString;
                Record(nameof(SetUnits));
            }

            public object CopyPicture(ref int width, ref int height)
            {
                if (PictureWidth.HasValue) width = PictureWidth.Value;
                if (PictureHeight.HasValue) height = PictureHeight.Value;
                Record(nameof(CopyPicture));
                return PictureCopyStatus;
            }

            public object GetApplicationDesktopSize(ref int width, ref int height)
            {
                if (DesktopWidth.HasValue) width = DesktopWidth.Value;
                if (DesktopHeight.HasValue) height = DesktopHeight.Value;
                Record("GetApplicationDesktopSize");
                return DesktopSizeReply;
            }

            public void CreateNewViewForSelections() => Record("CreateNewViewForSelections");

            public readonly List<int> ViewOptionCodes = new List<int>();
            public object SelectionViewReply = true;
            public object OpenViewReply = 1;
            public string OpenedViewName;
            public object SaveViewReply = 1;
            public object RenameViewReply = 1;
            public string SavedViewName;
            public string RenamedViewName;
            public int SaveOverwriteOption;
            public object DetachViewReply = 1;

            public object CreateNewViewForSelectionsEx(int option)
            {
                ViewOptionCodes.Add(option);
                Record("CreateNewViewForSelectionsEx");
                return SelectionViewReply;
            }

            public object OpenView(string viewName, int option)
            {
                OpenedViewName = viewName;
                ViewOptionCodes.Add(option);
                Record("OpenView");
                return OpenViewReply;
            }

            public object SaveView(string viewName, int overwriteOption)
            {
                SavedViewName = viewName;
                SaveOverwriteOption = overwriteOption;
                Record("SaveView");
                return SaveViewReply;
            }

            public object RenameView(string viewName)
            {
                RenamedViewName = viewName;
                Record("RenameView");
                return RenameViewReply;
            }

            public object DetachView()
            {
                Record("DetachView");
                return DetachViewReply;
            }

            public void RefreshView() => Record("RefreshView");

            public object SetWindowPosition(int left, int top, int width, int height)
            {
                WindowPosition = new[] { left, top, width, height };
                Record("SetWindowPosition");
                return WindowPositionReply;
            }

            public object WindowCountReply = 2;
            public object WindowTitleReply = "Graphic window";
            public readonly List<int> WindowIds = new List<int>();
            public object GetWindowCount()
            {
                Record("GetWindowCount");
                return WindowCountReply;
            }

            public object GetWindowTitle(int windowId)
            {
                WindowIds.Add(windowId);
                Record("GetWindowTitle");
                return WindowTitleReply;
            }

            public void ShowFront()
            { Record("ShowFront"); }
            public void ShowBack()
            { Record("ShowBack"); }
            public void ShowLeft()
            { Record("ShowLeft"); }
            public void ShowRight()
            { Record("ShowRight"); }
            public void ShowPlan()
            { Record("ShowPlan"); }
            public void ShowBottom()
            { Record("ShowBottom"); }
            public void ShowIsometric()
            { Record("ShowIsometric"); }
            public void RotateUp(object angleDegrees)
            {
                if (!(angleDegrees is double))
                    throw new ArgumentException("RotateUp must receive a boxed Double.", nameof(angleDegrees));
                RotationAngles.Add((double)angleDegrees);
                Record("RotateUp");
            }
            public void RotateDown(object angle) => RecordAngle("RotateDown", angle);
            public void RotateLeft(object angle) => RecordAngle("RotateLeft", angle);
            public void RotateRight(object angle) => RecordAngle("RotateRight", angle);
            public void SpinLeft(object angle) => RecordAngle("SpinLeft", angle);
            public void SpinRight(object angle) => RecordAngle("SpinRight", angle);
            public void ZoomAll() => Record("ZoomAll");
            public void ZoomExtentsMainView() => Record("ZoomExtentsMainView");
            public void ShowAllMembers() => Record("ShowAllMembers");
            public void HideAllMembers() => Record("HideAllMembers");
            public void ShowMember(object memberId)
            {
                if (!(memberId is int))
                    throw new ArgumentException("ShowMember must receive a boxed Int32.", nameof(memberId));
                ShownMemberIds.Add((int)memberId);
                Record("ShowMember");
            }

            public void HideMember(object memberId)
            {
                if (!(memberId is int)) throw new ArgumentException("HideMember requires a boxed Int32.", nameof(memberId));
                HiddenMemberIds.Add((int)memberId);
                Record("HideMember");
            }
            public void ShowMembers(object count, object memberIds) => RecordIdList("ShowMembers", count, memberIds, ShownMemberBatches);
            public void HideMembers(object count, object memberIds) => RecordIdList("HideMembers", count, memberIds, HiddenMemberBatches);

            public void HidePlate(object plateId) => RecordEntity("HidePlate", plateId, HiddenPlateIds);
            public void HideSolid(object solidId) => RecordEntity("HideSolid", solidId, HiddenSolidIds);
            public void HideSurface(object surfaceId) => RecordEntity("HideSurface", surfaceId, HiddenSurfaceIds);
            public void HideEntity(object entityId) => RecordEntity("HideEntity", entityId, HiddenEntityIds);
            public void SelectByItemList(object typeCode, object count, object entityIds)
            {
                if (!(typeCode is int code) || code < 1 || code > 5)
                    throw new ArgumentException("Selection requires a boxed OpenSTAAD type code from 1 to 5.", nameof(typeCode));
                SelectedEntityTypeCodes.Add(code);
                RecordIdList("SelectByItemList", count, entityIds, SelectedEntityBatches);
            }

            public readonly List<int> InverseSelectionTypeCodes = new List<int>();

            public void SelectInverse(object typeCode)
            {
                if (!(typeCode is int code))
                    throw new ArgumentException("Inverse selection requires a boxed Int32 type code.", nameof(typeCode));
                InverseSelectionTypeCodes.Add(code);
                Record("SelectInverse");
            }

            public readonly List<int> MissingAttributeCodes = new List<int>();
            public readonly List<string> ParallelSelectionAxes = new List<string>();
            public readonly List<int> ConnectedSelectionTypes = new List<int>();
            public readonly List<int> ConnectedSelectionMembers = new List<int>();
            public readonly List<int> ConnectedSelectionNodes = new List<int>();
            public readonly List<int> ConnectedSelectionPlates = new List<int>();
            public readonly List<int> ConnectedSelectionSolids = new List<int>();
            public readonly List<(int Diagram, int Placement, bool Refresh)> BeamAnnotations =
                new List<(int Diagram, int Placement, bool Refresh)>();

            public void SelectMembersParallelTo(object axis)
            {
                if (!(axis is string direction) || (direction != "X" && direction != "Y" && direction != "Z"))
                    throw new ArgumentException("Parallel selection requires an X, Y or Z axis string.", nameof(axis));
                ParallelSelectionAxes.Add(direction);
                Record("SelectMembersParallelTo");
            }

            public void SelectEntitiesConnectedToMember(object entityType, object memberNo) =>
                RecordConnected(nameof(SelectEntitiesConnectedToMember), entityType, memberNo, ConnectedSelectionMembers);

            public void SelectEntitiesConnectedToNode(object entityType, object nodeNo) =>
                RecordConnected(nameof(SelectEntitiesConnectedToNode), entityType, nodeNo, ConnectedSelectionNodes);

            public void SelectEntitiesConnectedToPlate(object entityType, object plateNo) =>
                RecordConnected(nameof(SelectEntitiesConnectedToPlate), entityType, plateNo, ConnectedSelectionPlates);

            public void SelectEntitiesConnectedToSolid(object entityType, object solidNo) =>
                RecordConnected(nameof(SelectEntitiesConnectedToSolid), entityType, solidNo, ConnectedSelectionSolids);

            public void SetBeamAnnotationMode(object type, object flags, object refreshFlag)
            {
                if (!(type is int diagram) || diagram < 0 || diagram > 5 ||
                    !(flags is int placement) || placement < 1 || placement > 3 || !(refreshFlag is bool refresh))
                    throw new ArgumentException("Beam annotation requires two documented Int32 codes and a Boolean refresh flag.");
                BeamAnnotations.Add((diagram, placement, refresh));
                Record(nameof(SetBeamAnnotationMode));
            }

            public readonly List<(int Code, bool Refresh)> NodeAnnotations = new List<(int Code, bool Refresh)>();
            public readonly List<(int Code, bool Refresh)> ReactionAnnotations = new List<(int Code, bool Refresh)>();

            public void SetNodeAnnotationMode(object dFlag, object refreshFlag)
            {
                if (!(dFlag is int code) || code < 1 || code > 4 || !(refreshFlag is bool refresh))
                    throw new ArgumentException("Node annotation requires an Int32 selection and a Boolean refresh flag.");
                NodeAnnotations.Add((code, refresh));
                Record(nameof(SetNodeAnnotationMode));
            }

            public void SetReactionAnnotationMode(object dFlag, object refreshFlag)
            {
                if (!(dFlag is int code) || code < 1 || code > 7 || !(refreshFlag is bool refresh))
                    throw new ArgumentException("Reaction annotation requires an Int32 selection and a Boolean refresh flag.");
                ReactionAnnotations.Add((code, refresh));
                Record(nameof(SetReactionAnnotationMode));
            }

            public readonly List<(int Code, bool Show, bool Refresh)> DiagramModes = new List<(int Code, bool Show, bool Refresh)>();

            public void SetDiagramMode(object mode, object showFlag, object refreshFlag)
            {
                if (!(mode is int code) || !(showFlag is bool show) || !(refreshFlag is bool refresh))
                    throw new ArgumentException("Diagram mode requires a boxed Int32 code and two Boolean flags.");
                DiagramModes.Add((code, show, refresh));
                Record(nameof(SetDiagramMode));
            }

            public readonly List<(int Utilization, int Color, int ShowValues)> DesignResults = new List<(int Utilization, int Color, int ShowValues)>();
            public readonly List<(int Kind, bool Visible)> Labels = new List<(int Kind, bool Visible)>();
            public object DesignResultStatus = 1;

            public object SetDesignResults(int utilization, int color, int showValues)
            {
                if (utilization < 0 || utilization > 2 || color < 0 || color > 1 || showValues < 0 || showValues > 1)
                    throw new ArgumentOutOfRangeException(nameof(utilization), "Unexpected native design results options.");
                DesignResults.Add((utilization, color, showValues));
                Record(nameof(SetDesignResults));
                return DesignResultStatus;
            }

            public void SetLabel(object which, object showFlag)
            {
                if (!(which is int type) || type < 0 || type > 21 || !(showFlag is bool visible))
                    throw new ArgumentException("A label request requires an Int32 label code and a Boolean flag.");
                Labels.Add((type, visible));
                Record(nameof(SetLabel));
            }

            public readonly List<(int Plane, double Minimum, double Maximum)> Sections = new List<(int Plane, double Minimum, double Maximum)>();
            public object ScaleCountResult = 14;

            public void SetSectionView(object plane, object minimum, object maximum)
            {
                if (!(plane is int code) || code < 0 || code > 2 ||
                    !(minimum is double minValue) || !(maximum is double maxValue))
                    throw new ArgumentException("A section requires a boxed Int32 plane and two boxed Double coordinates.");
                Sections.Add((code, minValue, maxValue));
                Record(nameof(SetSectionView));
            }

            public object GetScaleCount()
            {
                Record(nameof(GetScaleCount));
                return ScaleCountResult;
            }

            public readonly List<int> ScaleIds = new List<int>();
            public object SingleScaleStatus = true;
            public object ScaleArrayStatus = 1;
            public bool WriteSingleScale = true;
            public bool WriteScaleArray = true;
            public Array ScaleArrayReplacement;
            public double? SingleScaleOverride;

            public object GetScaleValueByType(object scaleTypeId, ref double value)
            {
                if (!(scaleTypeId is int id) || id < 0 || id > 13)
                    throw new ArgumentException("Scale selection requires a boxed Int32 ID from 0 through 13.");
                ScaleIds.Add(id);
                Record(nameof(GetScaleValueByType));
                if (WriteSingleScale)
                    value = SingleScaleOverride ?? (id + 0.25);
                return SingleScaleStatus;
            }

            public object GetScaleValues(ref object scaleValues)
            {
                if (!(scaleValues is double[] output) || output.Length != 14)
                    throw new ArgumentException("Scale reading requires a fourteen-element Double array by reference.");
                Record(nameof(GetScaleValues));
                if (ScaleArrayReplacement != null)
                    scaleValues = ScaleArrayReplacement;
                else if (WriteScaleArray)
                    for (int i = 0; i < output.Length; i++)
                        output[i] = i + 0.25;
                return ScaleArrayStatus;
            }

            public object SingleScaleUpdateStatus = true;
            public object ScaleArrayUpdateStatus = 1;
            public int UpdatedScaleId;
            public double UpdatedScale;
            public double[] UpdatedScales;

            public object SetScaleValueByType(object scaleTypeId, object scaleValue)
            {
                if (!(scaleTypeId is int id) || !(scaleValue is double value))
                    throw new ArgumentException("A scale update requires a boxed Int32 ID and Double value.");

                UpdatedScaleId = id;
                UpdatedScale = value;
                Record(nameof(SetScaleValueByType));
                return SingleScaleUpdateStatus;
            }

            public object SetScaleValues(object scaleValues)
            {
                if (!(scaleValues is double[] values) || values.Length != 14)
                    throw new ArgumentException("A bulk scale update requires a fourteen-element Double array.");

                UpdatedScales = values;
                Record(nameof(SetScaleValues));
                return ScaleArrayUpdateStatus;
            }

            public object InterfaceModeResult = 0;
            public object WorkflowStatus = true;
            public int RequestedWorkflow;

            public object GetInterfaceMode()
            {
                Record(nameof(GetInterfaceMode));
                return InterfaceModeResult;
            }

            public object SetInterfaceMode(object workflow)
            {
                if (!(workflow is int code))
                    throw new ArgumentException("A workflow request requires a boxed Int32.", nameof(workflow));
                RequestedWorkflow = code;
                Record(nameof(SetInterfaceMode));
                return WorkflowStatus;
            }

            private void RecordConnected(string operation, object entityType, object sourceNo, List<int> sources)
            {
                if (!(entityType is int code) || code < 1 || code > 3 || !(sourceNo is int id) || id <= 0)
                    throw new ArgumentException("Connected selection requires an Int32 selection code and positive Int32 source ID.");
                ConnectedSelectionTypes.Add(code);
                sources.Add(id);
                Record(operation);
            }

            public void SelectByMissingAttribute(object attributeCode)
            {
                if (!(attributeCode is int code))
                    throw new ArgumentException("Missing attribute selection requires a boxed Int32 code.", nameof(attributeCode));
                MissingAttributeCodes.Add(code);
                Record("SelectByMissingAttribute");
            }

            public object SelectGroup(object groupName)
            {
                if (!(groupName is string name))
                    throw new ArgumentException("Native group selection requires a string.", nameof(groupName));
                SelectedGroups.Add(name);
                Record("SelectGroup");
                return SelectGroupReply;
            }

            private void RecordEntity(string operation, object entityId, List<int> ids)
            {
                if (!(entityId is int)) throw new ArgumentException("Native visibility requires a boxed Int32.", nameof(entityId));
                ids.Add((int)entityId);
                Record(operation);
            }
            private void RecordIdList(string operation, object count, object entityIds, List<int[]> batches)
            {
                var ids = entityIds as int[];
                if (!(count is int) || ids == null || (int)count != ids.Length)
                    throw new ArgumentException("Native entity lists require a matching boxed Int32 count and Int32 array.");
                if (ids.Rank != 1 || ids.GetLowerBound(0) != 0)
                    throw new ArgumentException("Native entity lists must be one-dimensional and zero-based.");
                batches.Add(ids);
                Record(operation);
            }

            private void RecordAngle(string operation, object angle)
            {
                if (!(angle is double)) throw new ArgumentException("Native rotation requires a boxed Double.", nameof(angle));
                RotationAngles.Add((double)angle);
                Record(operation);
            }
            private void Record(string nativeFunction)
            { Calls.Add(nativeFunction); Threads.Add(Thread.CurrentThread.ManagedThreadId); OnCall?.Invoke(); }
        }
    }
}
