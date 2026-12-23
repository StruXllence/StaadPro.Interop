namespace StaadPro.Interop.Enums
{
    /// <summary>Identifies the diagram or rendering mode used by <c>SetDiagramMode</c>.</summary>
    /// <remarks>The adapter translates member values to the native diagram codes for the acquired STAAD.Pro version.</remarks>
    public enum DiagramType
    {
        /// <summary>Applied load diagrams.</summary>
        Load = 0,

        /// <summary>Displacement diagrams.</summary>
        Displacement = 1,

        /// <summary>Member bending moment about the local Y axis.</summary>
        MY = 2,

        /// <summary>Member bending moment about the local Z axis.</summary>
        MZ = 3,

        /// <summary>Member shear force along the local Y axis.</summary>
        FY = 4,

        /// <summary>Member shear force along the local Z axis.</summary>
        FZ = 5,

        /// <summary>Member axial force.</summary>
        AX = 6,

        /// <summary>Member torsion.</summary>
        TR = 7,

        /// <summary>Structure diagram.</summary>
        Structure = 8,

        /// <summary>Full section display.</summary>
        FullSection = 9,

        /// <summary>Section outline display.</summary>
        SectionOutline = 10,

        /// <summary>Stress display.</summary>
        Stress = 11,

        /// <summary>Shrunk geometry display.</summary>
        Shrink = 12,

        /// <summary>Perspective display.</summary>
        Perspective = 13,

        /// <summary>Structure hiding mode.</summary>
        HideStructure = 14,

        /// <summary>Filled plate and solid display.</summary>
        FillPlatesAndSolids = 15,

        /// <summary>Plate and solid hiding mode.</summary>
        HidePlatesAndSolids = 16,

        /// <summary>Piping hiding mode.</summary>
        HidePiping = 18,

        /// <summary>Geometry sorting mode.</summary>
        SortGeometry = 19,

        /// <summary>Node sorting mode.</summary>
        SortNodes = 20,

        /// <summary>Plate stress contours.</summary>
        PlateStress = 21,

        /// <summary>Solid stress contours.</summary>
        SolidStress = 22,

        /// <summary>Mode shape display.</summary>
        ModeShape = 23,

        /// <summary>Stress animation.</summary>
        StressAnimation = 24,

        /// <summary>Plate reinforcement display.</summary>
        PlateReinforcement = 25,

        /// <summary>Deck influence diagram. Requires STAAD.beava.</summary>
        DeckInfluenceDiagram = 26,

        /// <summary>Deck carriageway display. Requires STAAD.beava.</summary>
        DeckCarriageways = 27,

        /// <summary>Deck triangulation display. Requires STAAD.beava.</summary>
        DeckTriangulation = 28,

        /// <summary>Deck load display. Requires STAAD.beava.</summary>
        DeckLoads = 29,

        /// <summary>Deck vehicle display. Requires STAAD.beava.</summary>
        DeckVehicles = 30
    }
}
