using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace VTOLVRTacviewSPRecorder.Core;

/// <summary>
/// Extent and raster dimensions of a mesh terrain, predicted from its triangle
/// snapshot with exactly the arithmetic <see cref="TacviewMeshTerrainGridBuilder.BuildOwned"/>
/// uses. This lets the terrain MapId and Tacview XML be prepared before the
/// expensive index/lattice build, which can then run in the background.
/// </summary>
public sealed class TacviewMeshTerrainLayout
{
    private TacviewMeshTerrainLayout(
        int triangleCount,
        double minX,
        double minZ,
        double maxX,
        double maxZ,
        int sourceWidth,
        int sourceHeight,
        int exportWidth,
        int exportHeight)
    {
        TriangleCount = triangleCount;
        MinX = minX;
        MinZ = minZ;
        MaxX = maxX;
        MaxZ = maxZ;
        SourceWidth = sourceWidth;
        SourceHeight = sourceHeight;
        ExportWidth = exportWidth;
        ExportHeight = exportHeight;
    }

    public int TriangleCount { get; }

    /// <summary>Exact global extent of the snapshot.</summary>
    public double MinX { get; }

    public double MinZ { get; }

    public double MaxX { get; }

    public double MaxZ { get; }

    public int SourceWidth { get; }

    public int SourceHeight { get; }

    public int ExportWidth { get; }

    public int ExportHeight { get; }

    /// <summary>
    /// Extent rounded to whole metres. Global terrain positions come from
    /// float Unity world coordinates, so their low bits vary with the
    /// floating-origin offset (the player's spawn point). Rounding keeps the
    /// MapId and XML corners stable between sessions; half a metre is far
    /// below the ~200 m spacing of the exported Akutan lattice.
    /// </summary>
    public double QuantizedMinX => Quantize(MinX);

    public double QuantizedMinZ => Quantize(MinZ);

    public double QuantizedMaxX => Quantize(MaxX);

    public double QuantizedMaxZ => Quantize(MaxZ);

    public static double Quantize(double meters)
    {
        return Math.Round(meters, MidpointRounding.AwayFromZero);
    }

    public static TacviewMeshTerrainLayout Predict(
        IReadOnlyList<TacviewMeshTerrainTriangle> triangles,
        int maximumExportDimension)
    {
        if (triangles == null)
        {
            throw new ArgumentNullException(nameof(triangles));
        }

        if (triangles.Count == 0)
        {
            throw new ArgumentException("At least one terrain mesh triangle is required.", nameof(triangles));
        }

        if (maximumExportDimension < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumExportDimension));
        }

        double minX = triangles[0].MinX;
        double minZ = triangles[0].MinZ;
        double maxX = triangles[0].MaxX;
        double maxZ = triangles[0].MaxZ;
        for (int index = 1; index < triangles.Count; index++)
        {
            TacviewMeshTerrainTriangle triangle = triangles[index];
            minX = Math.Min(minX, triangle.MinX);
            minZ = Math.Min(minZ, triangle.MinZ);
            maxX = Math.Max(maxX, triangle.MaxX);
            maxZ = Math.Max(maxZ, triangle.MaxZ);
        }

        if (!TacviewMeshTerrainPoint.IsFinite(minX) ||
            !TacviewMeshTerrainPoint.IsFinite(minZ) ||
            !TacviewMeshTerrainPoint.IsFinite(maxX) ||
            !TacviewMeshTerrainPoint.IsFinite(maxZ) ||
            maxX - minX <= TacviewMeshTerrainTriangle.CoordinateTolerance ||
            maxZ - minZ <= TacviewMeshTerrainTriangle.CoordinateTolerance)
        {
            throw new ArgumentException(
                "Terrain mesh bounds must form a finite non-zero global X/Z rectangle.",
                nameof(triangles));
        }

        TacviewMeshTerrainGridBuilder.CalculateRasterDimensions(
            triangles.Count,
            maxX - minX,
            maxZ - minZ,
            maximumExportDimension,
            out int sourceWidth,
            out int sourceHeight,
            out int exportWidth,
            out int exportHeight);
        return new TacviewMeshTerrainLayout(
            triangles.Count,
            minX,
            minZ,
            maxX,
            maxZ,
            sourceWidth,
            sourceHeight,
            exportWidth,
            exportHeight);
    }

    /// <summary>
    /// True when a built grid has exactly the predicted extent and dimensions,
    /// i.e. the heightfield matches the MapId that was already prepared.
    /// </summary>
    public bool Matches(TacviewMeshTerrainGrid grid)
    {
        return grid != null &&
            grid.Triangles.Count == TriangleCount &&
            grid.MinX.Equals(MinX) &&
            grid.MinZ.Equals(MinZ) &&
            grid.MaxX.Equals(MaxX) &&
            grid.MaxZ.Equals(MaxZ) &&
            grid.SourceWidth == SourceWidth &&
            grid.SourceHeight == SourceHeight &&
            grid.ExportWidth == ExportWidth &&
            grid.ExportHeight == ExportHeight;
    }
}

/// <summary>
/// Result of indexing and resolving a mesh terrain snapshot off Unity's thread.
/// </summary>
public sealed class TacviewMeshTerrainBuild
{
    internal TacviewMeshTerrainBuild(
        TacviewMeshTerrainGrid grid,
        TacviewAkutanRaster raster,
        long workerMilliseconds)
    {
        Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        Raster = raster ?? throw new ArgumentNullException(nameof(raster));
        WorkerMilliseconds = workerMilliseconds;
    }

    public TacviewMeshTerrainGrid Grid { get; }

    public TacviewAkutanRaster Raster { get; }

    public long WorkerMilliseconds { get; }
}

/// <summary>
/// Background boundary for the CPU-heavy part of Akutan terrain preparation:
/// sorting and spatially indexing ~1.15M triangles and resolving the 508x508
/// lattice. Both steps are pure Core math over an already captured global
/// coordinate snapshot, so they run on a worker thread while the mission is
/// already being recorded. No Unity object can cross this API.
/// </summary>
public static class TacviewMeshTerrainBackground
{
    /// <summary>
    /// Takes ownership of <paramref name="triangles"/>; the caller must not
    /// touch the list after this call.
    /// </summary>
    public static Task<TacviewMeshTerrainBuild> BuildAkutanAsync(
        List<TacviewMeshTerrainTriangle> triangles,
        int maximumExportDimension,
        CancellationToken cancellationToken)
    {
        if (triangles == null)
        {
            throw new ArgumentNullException(nameof(triangles));
        }

        return Task.Run(
            () => BuildAkutan(triangles, maximumExportDimension, cancellationToken),
            cancellationToken);
    }

    internal static TacviewMeshTerrainBuild BuildAkutan(
        List<TacviewMeshTerrainTriangle> triangles,
        int maximumExportDimension,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        TacviewMeshTerrainGrid grid = TacviewMeshTerrainGridBuilder.BuildOwned(
            triangles,
            maximumExportDimension);
        // The mission may have ended while indexing; skip the resolution.
        cancellationToken.ThrowIfCancellationRequested();
        // Boundary-connected no-hit components are ocean; ambiguity and
        // enclosed holes throw and fail the build (fail closed).
        TacviewAkutanRaster raster = TacviewAkutanRasterResolver.ResolveProduction(grid);
        stopwatch.Stop();
        return new TacviewMeshTerrainBuild(grid, raster, stopwatch.ElapsedMilliseconds);
    }
}
