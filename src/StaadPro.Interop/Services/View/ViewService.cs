using System;
using System.Collections.Generic;
using System.IO;
using StaadPro.Interop.Common;
using StaadPro.Interop.Entities;
using StaadPro.Interop.Enums;
using StaadPro.Interop.Models;
using StaadPro.Interop.Models.View;
using StaadPro.Interop.Services.Interop;
using StaadPro.Interop.Services.Property;

namespace StaadPro.Interop.Services.View
{
    internal sealed class ViewService
    {
        private readonly OpenStaadWrapper wrapper;
        private readonly object native;
        private readonly object gate = new object();

        internal ViewService(OpenStaadWrapper wrapper, object native)
        {
            this.wrapper = wrapper;
            this.native = native;
        }

        internal bool CloseActiveWindow() =>
            WithBinding(view => NativeValues.ReadBoolean((object)view.CloseActiveWindow(), "CloseActiveWindow status"));

        internal int GetWindowCount() =>
            WithBinding(view =>
            {
                int count = NativeValues.ReadInt32((object)view.GetWindowCount(), "window count");
                if (count < 0)
                    throw new InvalidOperationException("OpenSTAAD returned a negative window count.");
                return count;
            });

        internal string GetWindowTitle(int windowId)
        {
            if (windowId <= 0)
                throw new ArgumentOutOfRangeException(nameof(windowId), "Window IDs start at one.");

            return WithBinding(view =>
            {
                object title = view.GetWindowTitle(windowId);
                return title == null ? string.Empty : NativeValues.ReadText(title, "window title");
            });
        }

        internal int SetActiveWindow(int windowId)
        {
            if (windowId <= 0)
                throw new ArgumentOutOfRangeException(nameof(windowId), "Window IDs start at one.");

            return WithBinding(view =>
                NativeValues.ReadBoolean((object)view.SetActiveWindow(windowId), "SetActiveWindow status") ? 1 : 0);
        }

        internal int SetActiveWindowPositionAndSize(int left, int top, int pxWidth, int pxHeight)
        {
            if (left < 0)
                throw new ArgumentOutOfRangeException(nameof(left), "The left offset must be nonnegative.");
            if (top < 0)
                throw new ArgumentOutOfRangeException(nameof(top), "The top offset must be nonnegative.");
            if (pxWidth <= 0 || pxWidth > int.MaxValue - left)
                throw new ArgumentOutOfRangeException(nameof(pxWidth), "The width must be positive and its right edge must fit in an Int32.");
            if (pxHeight <= 0 || pxHeight > int.MaxValue - top)
                throw new ArgumentOutOfRangeException(nameof(pxHeight), "The height must be positive and its bottom edge must fit in an Int32.");

            return WithBinding(view => NativeValues.ReadBoolean(
                (object)view.SetWindowPosition(left, top, pxWidth, pxHeight), "SetWindowPosition status") ? 1 : 0);
        }

        internal ApplicationDesktopSize GetApplicationDesktopSize() =>
            WithBinding(view =>
            {
                int width = int.MinValue;
                int height = int.MinValue;
                object acknowledgement = view.GetApplicationDesktopSize(ref width, ref height);
                if (!NativeValues.ReadBoolean(acknowledgement, "GetApplicationDesktopSize status") || width <= 0 || height <= 0)
                    throw new InvalidOperationException("OpenSTAAD did not report a valid application desktop size.");

                return new ApplicationDesktopSize(width, height);
            });

        internal void CreateNewViewForSelections() =>
            WithBinding(view =>
            {
                view.CreateNewViewForSelections();
                return true;
            });

        internal void CreateNewViewForSelections(ViewOptions viewOptions)
        {
            int option = ToWindowOption(viewOptions);
            WithBinding(view =>
            {
                object reply = view.CreateNewViewForSelectionsEx(option);
                if (!NativeValues.ReadBoolean(reply, "CreateNewViewForSelectionsEx status"))
                    throw new InvalidOperationException("OpenSTAAD did not confirm creation of the selection view.");
                return true;
            });
        }

        internal int OpenView(string viewName, ViewOptions viewOptions)
        {
            ValidateSavedViewName(viewName, nameof(viewName));
            int option = ToWindowOption(viewOptions);
            return WithBinding(view => NativeValues.ReadInt32((object)view.OpenView(viewName, option), "OpenView status"));
        }

        internal int SaveView(string viewName, bool overwrite)
        {
            ValidateSavedViewName(viewName, nameof(viewName));
            int overwriteOption = overwrite ? 1 : 0;
            return WithBinding(view => NativeValues.ReadInt32((object)view.SaveView(viewName, overwriteOption), "SaveView status"));
        }

        internal int RenameActiveView(string newName)
        {
            ValidateSavedViewName(newName, nameof(newName));
            return WithBinding(view => NativeValues.ReadInt32((object)view.RenameView(newName), "RenameView status"));
        }

        internal void DetachActiveView() =>
            WithBinding(view =>
            {
                int status = NativeValues.ReadInt32((object)view.DetachView(), "DetachView status");
                if (status != 1)
                    throw new InvalidOperationException($"OpenSTAAD did not detach the active saved view (status {status}).");
                return true;
            });

        internal void RefreshView() =>
            WithBinding(view =>
            {
                view.RefreshView();
                return true;
            });

        private static void ValidateSavedViewName(string name, string parameterName)
        {
            if (name == null)
                throw new ArgumentNullException(parameterName);
            if (string.IsNullOrWhiteSpace(name) || name.IndexOf('\0') >= 0)
                throw new ArgumentException("Supply a nonblank saved view name without null characters.", parameterName);
        }

        private static int ToWindowOption(ViewOptions viewOptions)
        {
            if (viewOptions != ViewOptions.ViewInNewWindow && viewOptions != ViewOptions.ViewInActiveWindow)
                throw new ArgumentOutOfRangeException(nameof(viewOptions));
            return (int)viewOptions;
        }

        internal ViewOperationResult ShowFront() => RequestOrientation("ShowFront", view => view.ShowFront());
        internal ViewOperationResult ShowBack() => RequestOrientation("ShowBack", view => view.ShowBack());
        internal ViewOperationResult ShowLeft() => RequestOrientation("ShowLeft", view => view.ShowLeft());
        internal ViewOperationResult ShowRight() => RequestOrientation("ShowRight", view => view.ShowRight());
        internal ViewOperationResult ShowPlan() => RequestOrientation("ShowPlan", view => view.ShowPlan());
        internal ViewOperationResult ShowBottom() => RequestOrientation("ShowBottom", view => view.ShowBottom());
        internal ViewOperationResult ShowIsometric() => RequestOrientation("ShowIsometric", view => view.ShowIsometric());

        internal ViewOperationResult RotateUp(double angleDegrees)
        {
            if (double.IsNaN(angleDegrees) || double.IsInfinity(angleDegrees))
                throw new ArgumentOutOfRangeException(nameof(angleDegrees), "The rotation angle must be finite.");

            return RequestOrientation("RotateUp", view => view.RotateUp(angleDegrees));
        }

        internal ViewOperationResult RotateDown(double angle) => RequestRotation("RotateDown", angle, view => view.RotateDown(angle));
        internal ViewOperationResult RotateLeft(double angle) => RequestRotation("RotateLeft", angle, view => view.RotateLeft(angle));
        internal ViewOperationResult RotateRight(double angle) => RequestRotation("RotateRight", angle, view => view.RotateRight(angle));
        internal ViewOperationResult SpinLeft(double angle) => RequestRotation("SpinLeft", angle, view => view.SpinLeft(angle));
        internal ViewOperationResult SpinRight(double angle) => RequestRotation("SpinRight", angle, view => view.SpinRight(angle));

        internal ViewOperationResult ZoomAll() => RequestOrientation("ZoomAll", view => view.ZoomAll());
        internal ViewOperationResult ZoomExtentsMainView() => RequestOrientation("ZoomExtentsMainView", view => view.ZoomExtentsMainView());
        internal ViewOperationResult ShowAllMembers() => RequestOrientation("ShowAllMembers", view => view.ShowAllMembers());
        internal ViewOperationResult HideAllMembers() => RequestOrientation("HideAllMembers", view => view.HideAllMembers());

        internal ViewOperationResult ShowMember(Beam beam)
        {
            if (beam == null)
                throw new ArgumentNullException(nameof(beam));

            int memberId = beam.Id;
            if (memberId <= 0)
                throw new ArgumentOutOfRangeException(nameof(beam), "The beam must identify a positive analytical member number in the acquired model.");

            return RequestOrientation("ShowMember", view => view.ShowMember(memberId));
        }

        internal ViewOperationResult HideMember(Beam beam)
        {
            if (beam == null)
                throw new ArgumentNullException(nameof(beam));
            int memberId = beam.Id;
            if (memberId <= 0)
                throw new ArgumentOutOfRangeException(nameof(beam), "The beam must identify a positive analytical member number in the acquired model.");
            return RequestOrientation("HideMember", view => view.HideMember(memberId));
        }

        internal ViewOperationResult ShowMembers(IEnumerable<Beam> beams)
        {
            int[] memberIds = SnapshotMemberIds(beams);
            return RequestOrientation("ShowMembers", view => view.ShowMembers(memberIds.Length, memberIds));
        }

        internal ViewOperationResult HideMembers(IEnumerable<Beam> beams)
        {
            int[] memberIds = SnapshotMemberIds(beams);
            return RequestOrientation("HideMembers", view => view.HideMembers(memberIds.Length, memberIds));
        }

        internal ViewOperationResult HidePlate(Plate plate)
        {
            if (plate == null) throw new ArgumentNullException(nameof(plate));
            int plateId = plate.Id;
            if (plateId <= 0)
                throw new ArgumentOutOfRangeException(nameof(plate), "The plate must identify a positive analytical plate number in the acquired model.");
            return RequestOrientation("HidePlate", view => view.HidePlate(plateId));
        }

        internal void HidePlates(IEnumerable<Plate> plates)
        {
            if (plates == null)
                throw new ArgumentNullException(nameof(plates));

            var plateIds = new List<int>();
            foreach (Plate plate in plates)
            {
                if (plate == null)
                    throw new ArgumentException("The sequence contains a null plate.", nameof(plates));
                int id = plate.Id;
                if (id <= 0)
                    throw new ArgumentOutOfRangeException(nameof(plates), "Every plate must identify a positive analytical plate number.");
                plateIds.Add(id);
            }

            HideEntities(plateIds, (view, id) => view.HidePlate(id));
        }

        internal ViewOperationResult HideSolid(int solidId)
        {
            if (solidId <= 0)
                throw new ArgumentOutOfRangeException(nameof(solidId), "A positive solid number in the acquired model is required.");
            return RequestOrientation("HideSolid", view => view.HideSolid(solidId));
        }

        internal void HideSolids(IEnumerable<int> solidIds) =>
            HideEntities(SnapshotVisibilityIds(solidIds, nameof(solidIds), "solid"), (view, id) => view.HideSolid(id));

        internal ViewOperationResult HideSurface(int surfaceId)
        {
            if (surfaceId <= 0)
                throw new ArgumentOutOfRangeException(nameof(surfaceId), "A positive surface number in the acquired model is required.");
            return RequestOrientation("HideSurface", view => view.HideSurface(surfaceId));
        }

        internal void HideSurfaces(IEnumerable<int> surfaceIds) =>
            HideEntities(SnapshotVisibilityIds(surfaceIds, nameof(surfaceIds), "surface"), (view, id) => view.HideSurface(id));

        internal void HideEntity(IEntity entity)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));
            int entityId = entity.Id;
            if (entityId <= 0)
                throw new ArgumentOutOfRangeException(nameof(entity), "The entity must identify a positive analytical entity number.");

            WithBinding(view =>
            {
                view.HideEntity(entityId);
                return true;
            });
        }

        internal void SelectEntities(EntityType entityType, IEnumerable<IEntity> entities)
        {
            int typeCode = GetSelectionTypeCode(entityType);

            if (entities == null)
                throw new ArgumentNullException(nameof(entities));

            var ids = new List<int>();
            foreach (IEntity entity in entities)
            {
                if (entity == null)
                    throw new ArgumentException("The selection must not contain a null entity.", nameof(entities));
                int id = entity.Id;
                if (id <= 0)
                    throw new ArgumentOutOfRangeException(nameof(entities), "Every entity number must be positive.");
                ids.Add(id);
            }

            if (ids.Count == 0)
                return;

            int[] selection = ids.ToArray();
            WithBinding(view =>
            {
                view.SelectByItemList(typeCode, selection.Length, selection);
                return true;
            });
        }

        internal void SelectGroup(string groupName)
        {
            if (groupName == null)
                throw new ArgumentNullException(nameof(groupName));
            if (string.IsNullOrWhiteSpace(groupName) || groupName.IndexOf('\0') >= 0)
                throw new ArgumentException("Supply a nonblank group name without null characters.", nameof(groupName));

            WithBinding(view =>
            {
                if (!NativeValues.ReadBoolean((object)view.SelectGroup(groupName), "SelectGroup status"))
                    throw new InvalidOperationException("OpenSTAAD did not select the requested group.");
                return true;
            });
        }

        internal void SelectInverse(EntityType entityType)
        {
            int typeCode = GetSelectionTypeCode(entityType);
            WithBinding(view =>
            {
                view.SelectInverse(typeCode);
                return true;
            });
        }

        internal void SelectByMissingAttribute(MissingAttribute missingAttribute)
        {
            int attributeCode = (int)missingAttribute;
            if (attributeCode < (int)MissingAttribute.Property || attributeCode > (int)MissingAttribute.PoissonRatio)
                throw new ArgumentOutOfRangeException(nameof(missingAttribute));

            WithBinding(view =>
            {
                view.SelectByMissingAttribute(attributeCode);
                return true;
            });
        }

        internal void SelectMembersParallelTo(GlobalAxis globalAxis)
        {
            string axis = globalAxis switch
            {
                GlobalAxis.X => "X",
                GlobalAxis.Y => "Y",
                GlobalAxis.Z => "Z",
                _ => throw new ArgumentOutOfRangeException(nameof(globalAxis))
            };

            WithBinding(view =>
            {
                view.SelectMembersParallelTo(axis);
                return true;
            });
        }

        internal void SelectEntitiesConnectedToMember(EntityType entityType, Beam beam) =>
            SelectConnected(entityType, beam, nameof(beam), (view, type, id) => view.SelectEntitiesConnectedToMember(type, id));

        internal void SelectEntitiesConnectedToNode(EntityType entityType, Node node) =>
            SelectConnected(entityType, node, nameof(node), (view, type, id) => view.SelectEntitiesConnectedToNode(type, id));

        internal void SelectEntitiesConnectedToPlate(EntityType entityType, Plate plate) =>
            SelectConnected(entityType, plate, nameof(plate), (view, type, id) => view.SelectEntitiesConnectedToPlate(type, id));

        internal void SelectEntitiesConnectedToSolid(EntityType entityType, int solidId)
        {
            int typeCode = GetConnectedSelectionTypeCode(entityType);
            if (solidId <= 0)
                throw new ArgumentOutOfRangeException(nameof(solidId), "Supply a positive analytical solid number.");

            WithBinding(view =>
            {
                view.SelectEntitiesConnectedToSolid(typeCode, solidId);
                return true;
            });
        }

        internal void SetBeamAnnotationMode(AnnotationType annotationType, DiagramValueDisplayMode displayMode, bool refreshView)
        {
            if (!Enum.IsDefined(typeof(AnnotationType), annotationType))
                throw new ArgumentOutOfRangeException(nameof(annotationType));
            if (!Enum.IsDefined(typeof(DiagramValueDisplayMode), displayMode))
                throw new ArgumentOutOfRangeException(nameof(displayMode));

            WithBinding(view =>
            {
                view.SetBeamAnnotationMode((int)annotationType, (int)displayMode, refreshView);
                return true;
            });
        }

        internal void SetNodeAnnotationMode(NodeAnnotationType nodeAnnotationType, bool refresh)
        {
            if (!Enum.IsDefined(typeof(NodeAnnotationType), nodeAnnotationType))
                throw new ArgumentOutOfRangeException(nameof(nodeAnnotationType));

            WithBinding(view =>
            {
                view.SetNodeAnnotationMode((int)nodeAnnotationType, refresh);
                return true;
            });
        }

        internal void SetReactionAnnotationMode(ReactionAnnotationType reactionAnnotationType, bool refresh)
        {
            if (!Enum.IsDefined(typeof(ReactionAnnotationType), reactionAnnotationType))
                throw new ArgumentOutOfRangeException(nameof(reactionAnnotationType));

            WithBinding(view =>
            {
                view.SetReactionAnnotationMode((int)reactionAnnotationType, refresh);
                return true;
            });
        }

        internal void SetDiagramMode(DiagramType diagramType, bool showLabel, bool refreshView)
        {
            if (!Enum.IsDefined(typeof(DiagramType), diagramType))
                throw new ArgumentOutOfRangeException(nameof(diagramType));

            WithBinding(view =>
            {
                int code = (int)diagramType;
                if (code >= (int)DiagramType.HidePiping)
                {
                    // STAAD.Pro 2026 removed the gap at native diagram code 17.
                    code = wrapper.StaadVersion?.Major switch
                    {
                        24 or 25 => code,
                        26 => code - 1,
                        _ => throw new NotSupportedException("The selected diagram mode requires a recognized STAAD.Pro 2024, 2025 or 2026 version.")
                    };
                }

                view.SetDiagramMode(code, showLabel, refreshView);
                return true;
            });
        }

        internal int SetDesignResults(UtilizationRatioType urType, ColorMode colorMode, bool showValues)
        {
            if (!Enum.IsDefined(typeof(UtilizationRatioType), urType))
                throw new ArgumentOutOfRangeException(nameof(urType));
            if (!Enum.IsDefined(typeof(ColorMode), colorMode))
                throw new ArgumentOutOfRangeException(nameof(colorMode));

            // The native BOOL parameters in this signature are Int32 values.
            return WithBinding(view => NativeValues.ReadInt32(
                (object)view.SetDesignResults((int)urType, (int)colorMode, showValues ? 1 : 0), "SetDesignResults status"));
        }

        internal void SetLabel(LabelType labelType, bool showLabel)
        {
            if (!Enum.IsDefined(typeof(LabelType), labelType))
                throw new ArgumentOutOfRangeException(nameof(labelType));

            WithBinding(view =>
            {
                view.SetLabel((int)labelType, showLabel);
                return true;
            });
        }

        internal void SetSectionView(Plane plane, double minValue, double maxValue)
        {
            if (!Enum.IsDefined(typeof(Plane), plane))
                throw new ArgumentOutOfRangeException(nameof(plane));
            if (double.IsNaN(minValue) || double.IsInfinity(minValue))
                throw new ArgumentOutOfRangeException(nameof(minValue), "Supply a finite lower section coordinate.");
            if (double.IsNaN(maxValue) || double.IsInfinity(maxValue) || maxValue < minValue)
                throw new ArgumentOutOfRangeException(nameof(maxValue), "Supply a finite upper section coordinate at or above the lower coordinate.");

            WithBinding(view =>
            {
                view.SetSectionView((int)plane, minValue, maxValue);
                return true;
            });
        }

        internal int GetScaleCount() =>
            WithBinding(view => NativeValues.ReadInt32((object)view.GetScaleCount(), "GetScaleCount result"));

        internal double GetScaleValueByType(int scaleTypeId)
        {
            ValidateScaleTypeId(scaleTypeId);

            return WithBinding(view =>
            {
                double value = double.NaN;
                object status = view.GetScaleValueByType(scaleTypeId, ref value);
                if (!NativeValues.ReadBoolean(status, "GetScaleValueByType status"))
                    throw new InvalidOperationException($"OpenSTAAD could not read display scale {scaleTypeId}.");
                return RequireFiniteScale(value, "GetScaleValueByType");
            });
        }

        internal Scales GetScaleValues() =>
            WithBinding(view =>
            {
                int count = ReadDocumentedScaleCount((object)view);

                var values = new double[count];
                for (int i = 0; i < values.Length; i++)
                    values[i] = double.NaN;
                object buffer = values;
                int status = NativeValues.ReadInt32((object)view.GetScaleValues(ref buffer), "GetScaleValues status");
                if (status != 1)
                    throw new InvalidOperationException($"OpenSTAAD could not read the display scales (status {status}).");

                if (!(buffer is Array returned) || returned.Rank != 1 || returned.Length != count ||
                    returned.GetType().GetElementType() != typeof(double))
                    throw new InvalidOperationException("OpenSTAAD returned an invalid scale array shape or element type.");

                int index = 0;
                foreach (double value in returned)
                    values[index++] = RequireFiniteScale(value, "GetScaleValues");
                return Scales.FromArray(values);
            });

        internal int SetScaleValueByType(int scaleTypeId, double scaleValue)
        {
            ValidateScaleTypeId(scaleTypeId);
            if (double.IsNaN(scaleValue) || double.IsInfinity(scaleValue))
                throw new ArgumentOutOfRangeException(nameof(scaleValue), "Supply a finite display scale in base units.");

            return WithBinding(view => NativeValues.ReadBoolean(
                (object)view.SetScaleValueByType(scaleTypeId, scaleValue), "SetScaleValueByType status") ? 1 : 0);
        }

        internal int SetScaleValues(Scales scales)
        {
            if (scales == null)
                throw new ArgumentNullException(nameof(scales));

            double[] values = scales.ToArray();
            if (Array.Exists(values, value => double.IsNaN(value) || double.IsInfinity(value)))
                throw new ArgumentOutOfRangeException(nameof(scales), "Supply finite values for all display scales.");

            return WithBinding(view =>
            {
                ReadDocumentedScaleCount((object)view);
                CheckBinding();
                return NativeValues.ReadInt32((object)view.SetScaleValues(values), "SetScaleValues status");
            });
        }

        internal InterfaceMode GetInterfaceMode() =>
            WithBinding(view => (InterfaceMode)NativeValues.ReadInt32((object)view.GetInterfaceMode(), "GetInterfaceMode result"));

        internal int SetWorkflowMode(WorkflowMode workflowMode)
        {
            if (!Enum.IsDefined(typeof(WorkflowMode), workflowMode))
                throw new ArgumentOutOfRangeException(nameof(workflowMode), "Supply a documented STAAD.Pro workflow.");

            return WithBinding(view => NativeValues.ReadBoolean(
                (object)view.SetInterfaceMode((int)workflowMode), "SetInterfaceMode status") ? 1 : 0);
        }

        internal void SetUnitsForActiveView(QuantityType quantityType, string unitString)
        {
            if (!Enum.IsDefined(typeof(QuantityType), quantityType))
                throw new ArgumentOutOfRangeException(nameof(quantityType), "Supply a documented display quantity.");
            if (unitString == null)
                throw new ArgumentNullException(nameof(unitString));
            if (unitString.IndexOf('\0') >= 0 || (quantityType != QuantityType.NoUnit && string.IsNullOrWhiteSpace(unitString)))
                throw new ArgumentException("Supply a unit string for the selected quantity without NUL characters.", nameof(unitString));

            WithBinding(view =>
            {
                view.SetUnits((int)quantityType, unitString);
                return true;
            });
        }

        internal PictureCopyResult CopyPicture() =>
            WithBinding(view =>
            {
                int width = 0;
                int height = 0;
                object status = view.CopyPicture(ref width, ref height);
                if (!NativeValues.ReadBoolean(status, "CopyPicture status"))
                    return new PictureCopyResult(false, 0, 0);
                if (width <= 0 || height <= 0)
                    throw new InvalidOperationException("OpenSTAAD reported a successful copy without positive image dimensions.");

                return new PictureCopyResult(true, width, height);
            });

        internal int ExportActiveView(string fileLocation, string fileName, ImageExportType imageExportType, bool overwrite)
        {
            ValidateExportPath(fileLocation, nameof(fileLocation));
            return ExportViewImage(fileLocation, fileName, imageExportType, overwrite, nameof(fileName));
        }

        internal int ExportActiveView(string filePath, ImageExportType imageExportType, bool overwrite)
        {
            ValidateExportPath(filePath, nameof(filePath));
            string root = Path.GetPathRoot(filePath);
            if (root.Length < 3)
                throw new ArgumentException("Supply a fully qualified image file path.", nameof(filePath));

            string folder = Path.GetDirectoryName(filePath);
            if (string.IsNullOrEmpty(folder))
                throw new ArgumentException("The image path must include a destination directory and file name.", nameof(filePath));
            return ExportViewImage(folder, Path.GetFileName(filePath), imageExportType, overwrite, nameof(filePath));
        }

        internal int GetNumberOfBeamsInView() => WithBinding(view => ReadViewBeamCount((object)view));

        internal IEnumerable<int> GetBeamsInView() => WithBinding<IEnumerable<int>>(view =>
        {
            int count = ReadViewBeamCount((object)view);
            if (count == 0)
                return Array.Empty<int>();

            CheckBinding();
            object buffer = new int[count];
            object reply = view.GetBeamsInView(ref buffer);
            int written = NativeValues.ReadInt32(reply, "GetBeamsInView count");
            CheckBinding();
            if (written != count || ReadViewBeamCount((object)view) != count)
                throw new InvalidOperationException("OpenSTAAD returned a beam inventory that did not match the active view count.");

            int[] ids = PropertyValueReader.IntegerArray(buffer, count, "GetBeamsInView");
            if (Array.Exists(ids, id => id <= 0))
                throw new InvalidOperationException("OpenSTAAD returned an unwritten or nonpositive beam ID in the active view.");

            return Array.AsReadOnly(ids);
        });

        private static int ReadViewBeamCount(object view)
        {
            int count = NativeValues.ReadInt32((object)((dynamic)view).GetNoOfBeamsInView(), "GetNoOfBeamsInView count");
            if (count < 0)
                throw new InvalidOperationException("OpenSTAAD returned a negative beam count for the active view.");
            return count;
        }

        private int ExportViewImage(string folder, string fileName, ImageExportType imageExportType, bool overwrite, string nameArgument)
        {
            if (!Enum.IsDefined(typeof(ImageExportType), imageExportType))
                throw new ArgumentOutOfRangeException(nameof(imageExportType), "Supply a supported image format.");
            ValidateExportName(fileName, nameArgument);

            ImageExportType? namedFormat = ReadExportExtension(Path.GetExtension(fileName));
            if (namedFormat.HasValue)
            {
                if (namedFormat.Value != imageExportType)
                    throw new ArgumentException("The file extension must match the image format.", nameArgument);
                fileName = Path.GetFileNameWithoutExtension(fileName);
                ValidateExportName(fileName, nameArgument);
            }

            return WithBinding(view => NativeValues.ReadInt32(
                (object)view.ExportView(folder, fileName, (int)imageExportType, overwrite), "ExportView status"));
        }

        private static ImageExportType? ReadExportExtension(string extension)
        {
            switch (extension.ToLowerInvariant())
            {
                case ".bmp": return ImageExportType.Bitmap;
                case ".jpg":
                case ".jpeg": return ImageExportType.JPEG;
                case ".tga": return ImageExportType.TGA;
                case ".tif":
                case ".tiff": return ImageExportType.TIFF;
                default: return null;
            }
        }

        private static void ValidateExportPath(string path, string argument)
        {
            if (path == null)
                throw new ArgumentNullException(argument);
            if (string.IsNullOrWhiteSpace(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                throw new ArgumentException("Supply a valid Windows file or folder path.", argument);
        }

        private static void ValidateExportName(string fileName, string argument)
        {
            if (fileName == null)
                throw new ArgumentNullException(argument);
            if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                fileName.EndsWith(".", StringComparison.Ordinal) || fileName.EndsWith(" ", StringComparison.Ordinal))
                throw new ArgumentException("Supply an image name without a directory separator or invalid filename characters.", argument);
        }

        private static void ValidateScaleTypeId(int scaleTypeId)
        {
            if (scaleTypeId < 0 || scaleTypeId >= Scales.ScaleCount)
                throw new ArgumentOutOfRangeException(nameof(scaleTypeId), "Supply a display scale ID from 0 through 13.");
        }

        private static int ReadDocumentedScaleCount(object view)
        {
            int count = NativeValues.ReadInt32((object)((dynamic)view).GetScaleCount(), "GetScaleCount result");
            if (count != Scales.ScaleCount)
                throw new InvalidOperationException($"OpenSTAAD reported {count} scale slots. The documented layout requires {Scales.ScaleCount}.");
            return count;
        }

        private static double RequireFiniteScale(double value, string operation)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new InvalidOperationException($"OpenSTAAD {operation} returned an unwritten or nonfinite scale.");
            return value;
        }

        private void SelectConnected(EntityType entityType, IEntity source, string parameterName, Action<dynamic, int, int> select)
        {
            int typeCode = GetConnectedSelectionTypeCode(entityType);

            if (source == null)
                throw new ArgumentNullException(parameterName);
            int sourceId = source.Id;
            if (sourceId <= 0)
                throw new ArgumentOutOfRangeException(parameterName, "Supply a positive analytical entity number.");

            WithBinding(view =>
            {
                select((object)view, typeCode, sourceId);
                return true;
            });
        }

        // Connected selection uses its own type codes. Code zero denotes general geometry.
        private static int GetConnectedSelectionTypeCode(EntityType entityType) => entityType switch
        {
            EntityType.Beam => 1,
            EntityType.Plate => 2,
            EntityType.Solid => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(entityType), "Supply an analytical beam, plate or solid type.")
        };

        // OpenSTAAD uses one-based type codes independently of the public enum ordinals.
        private static int GetSelectionTypeCode(EntityType entityType) => entityType switch
        {
            EntityType.Node => 1,
            EntityType.Beam => 2,
            EntityType.Plate => 3,
            EntityType.Solid => 4,
            EntityType.Surface => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(entityType), "Supply an analytical node, beam, plate, solid or surface type.")
        };

        private static List<int> SnapshotVisibilityIds(IEnumerable<int> entityIds, string parameterName, string entityKind)
        {
            if (entityIds == null)
                throw new ArgumentNullException(parameterName);

            var ids = new List<int>();
            foreach (int id in entityIds)
            {
                if (id <= 0)
                    throw new ArgumentOutOfRangeException(parameterName, $"Every {entityKind} number must be positive.");
                ids.Add(id);
            }
            return ids;
        }

        private void HideEntities(List<int> ids, Action<dynamic, int> hide)
        {
            if (ids.Count == 0)
                return;

            WithBinding(view =>
            {
                foreach (int id in ids)
                {
                    hide((object)view, id);
                    CheckBinding();
                }
                return true;
            });
        }

        private static int[] SnapshotMemberIds(IEnumerable<Beam> beams)
        {
            if (beams == null)
                throw new ArgumentNullException(nameof(beams));
            var ids = new List<int>();
            foreach (Beam beam in beams)
            {
                if (beam == null)
                    throw new ArgumentException("The sequence must not contain a null beam.", nameof(beams));
                int memberId = beam.Id;
                if (memberId <= 0)
                    throw new ArgumentOutOfRangeException(nameof(beams), "Every beam must identify a positive analytical member number in the acquired model.");
                ids.Add(memberId);
            }
            return ids.ToArray();
        }

        private ViewOperationResult RequestRotation(string nativeFunction, double angle, Action<dynamic> request)
        {
            if (double.IsNaN(angle) || double.IsInfinity(angle))
                throw new ArgumentOutOfRangeException(nameof(angle), "The rotation angle must be finite degrees.");
            return RequestOrientation(nativeFunction, request);
        }

        private void CheckBinding()
        {
            if (wrapper.RawOpenStaad == null || !ReferenceEquals((object)wrapper.RawView, native))
                throw new InvalidOperationException("The View binding is disposed or replaced. Reacquire wrapper.View.");
        }

        private ViewOperationResult RequestOrientation(string nativeFunction, Action<dynamic> request)
        {
            return WithBinding(view =>
            {
                request(view);
                return new ViewOperationResult(nativeFunction);
            });
        }

        private T WithBinding<T>(Func<dynamic, T> request)
        {
            lock (gate)
            {
                CheckBinding();
                T result = request(native);
                CheckBinding();
                return result;
            }
        }
    }
}
