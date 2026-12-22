using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VTOLVRTacviewSPRecorder.Core;
using Xunit;

namespace VTOLVRTacviewSPRecorder.Core.Tests;

public sealed class MeshTerrainBackgroundTests
{
    [Fact]
    public void LayoutPredictionMatchesTheBuiltGridExactly()
    {
        List<TacviewMeshTerrainTriangle> triangles = Tiles(columns: 6, rows: 4, cellSize: 250.0, originX: 1000.25, originZ: -3000.75);
        TacviewMeshTerrainLayout layout = TacviewMeshTerrainLayout.Predict(triangles, maximumExportDimension: 65);

        TacviewMeshTerrainGrid grid = TacviewMeshTerrainGridBuilder.BuildOwned(
            new List<TacviewMeshTerrainTriangle>(triangles),
            maximumExportDimension: 65);

        Assert.True(layout.Matches(grid));
        Assert.Equal(grid.MinX, layout.MinX);
        Assert.Equal(grid.MaxZ, layout.MaxZ);
        Assert.Equal(grid.ExportWidth, layout.ExportWidth);
        Assert.Equal(grid.ExportHeight, layout.ExportHeight);
        Assert.Equal(grid.Triangles.Count, layout.TriangleCount);
    }

    [Fact]
    public void LayoutRejectsAGridBuiltFromDifferentGeometry()
    {
        TacviewMeshTerrainLayout layout = TacviewMeshTerrainLayout.Predict(
            Tiles(columns: 4, rows: 4, cellSize: 100.0, originX: 0.0, originZ: 0.0),
            maximumExportDimension: 65);
        TacviewMeshTerrainGrid shifted = TacviewMeshTerrainGridBuilder.BuildOwned(
            Tiles(columns: 4, rows: 4, cellSize: 100.0, originX: 0.5, originZ: 0.0),
            maximumExportDimension: 65);

        Assert.False(layout.Matches(shifted));
        Assert.False(layout.Matches(null));
    }

    [Fact]
    public void QuantizedExtentIgnoresFloatingOriginNoise()
    {
        // The same terrain observed from two spawn points differs only by
        // float rounding of world coordinates (millimetres at ~100 km).
        TacviewMeshTerrainLayout first = TacviewMeshTerrainLayout.Predict(
            Tiles(columns: 4, rows: 4, cellSize: 25000.0, originX: -50000.2, originZ: 12000.3),
            maximumExportDimension: 65);
        TacviewMeshTerrainLayout second = TacviewMeshTerrainLayout.Predict(
            Tiles(columns: 4, rows: 4, cellSize: 25000.0, originX: -50000.2 + 0.006, originZ: 12000.3 - 0.004),
            maximumExportDimension: 65);

        Assert.NotEqual(first.MinX, second.MinX);
        Assert.Equal(first.QuantizedMinX, second.QuantizedMinX);
        Assert.Equal(first.QuantizedMinZ, second.QuantizedMinZ);
        Assert.Equal(first.QuantizedMaxX, second.QuantizedMaxX);
        Assert.Equal(first.QuantizedMaxZ, second.QuantizedMaxZ);
        Assert.Equal(-50000.0, first.QuantizedMinX);
    }

    [Fact]
    public void GeometryHashIsDeterministicAndSensitiveToVertexAndIndexChanges()
    {
        string Hash(float y, int index)
        {
            var hash = new TacviewGeometryHash();
            hash.Add(3);
            hash.Add(index);
            hash.Add(1.5f);
            hash.Add(y);
            hash.Add(-2.25f);
            return hash.ToHex();
        }

        Assert.Equal(Hash(10.0f, 7), Hash(10.0f, 7));
        Assert.Equal(16, Hash(10.0f, 7).Length);
        // A vertex moved by one float ULP, or a re-ordered index, changes it.
        Assert.NotEqual(Hash(10.0f, 7), Hash(10.000001f, 7));
        Assert.NotEqual(Hash(10.0f, 7), Hash(10.0f, 8));
        Assert.Equal(14695981039346656037UL, new TacviewGeometryHash().Value);
    }

    [Fact]
    public void FingerprintCanIdentifyHeightsThroughTheSourceSignature()
    {
        TacviewTerrainFingerprintInput withHeights = Input();
        withHeights.MinimumHeightMeters = 0.0;
        withHeights.MaximumHeightMeters = 900.0;
        withHeights.SparseHeightSamples = new[] { 0.0, 900.0 };

        TacviewTerrainFingerprintInput signatureOnly = Input();
        signatureOnly.HeightsIdentifiedBySourceSignature = true;
        TacviewTerrainFingerprintInput signatureOnlyWithStaleHeights = Input();
        signatureOnlyWithStaleHeights.HeightsIdentifiedBySourceSignature = true;
        signatureOnlyWithStaleHeights.SparseHeightSamples = new[] { 123.0 };
        TacviewTerrainFingerprintInput otherGeometry = Input();
        otherGeometry.HeightsIdentifiedBySourceSignature = true;
        otherGeometry.SourceSignature = "mesh-terrain-v2|other";

        string signatureHash = TacviewTerrainId.ComputeFingerprint(signatureOnly);

        Assert.NotEqual(TacviewTerrainId.ComputeFingerprint(withHeights), signatureHash);
        Assert.Equal(signatureHash, TacviewTerrainId.ComputeFingerprint(signatureOnlyWithStaleHeights));
        Assert.NotEqual(signatureHash, TacviewTerrainId.ComputeFingerprint(otherGeometry));
    }

    [Fact]
    public void SignatureIdentityStillRequiresASignatureAndValidCorners()
    {
        TacviewTerrainFingerprintInput missingSignature = Input();
        missingSignature.HeightsIdentifiedBySourceSignature = true;
        missingSignature.SourceSignature = " ";
        Assert.Throws<ArgumentException>(() => TacviewTerrainId.ComputeFingerprint(missingSignature));

        TacviewTerrainFingerprintInput badCorner = Input();
        badCorner.HeightsIdentifiedBySourceSignature = true;
        badCorner.TopLeft = new TacviewTerrainGeoPoint(double.NaN, 54.0);
        Assert.ThrowsAny<ArgumentException>(() => TacviewTerrainId.ComputeFingerprint(badCorner));

        // Without the flag, heights remain mandatory.
        Assert.Throws<ArgumentException>(() => TacviewTerrainId.ComputeFingerprint(Input()));
    }

    [Fact]
    public async Task BackgroundBuildSurfacesFailClosedErrors()
    {
        // A small mesh cannot form the fixed 508x508 production lattice.
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => TacviewMeshTerrainBackground.BuildAkutanAsync(
                Tiles(columns: 2, rows: 2, cellSize: 10.0, originX: 0.0, originZ: 0.0),
                TacviewAkutanRasterResolver.ProductionDimension,
                CancellationToken.None));
    }

    [Fact]
    public async Task BackgroundBuildHonoursCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => TacviewMeshTerrainBackground.BuildAkutanAsync(
                Tiles(columns: 2, rows: 2, cellSize: 10.0, originX: 0.0, originZ: 0.0),
                TacviewAkutanRasterResolver.ProductionDimension,
                cancellation.Token));
    }

    [Fact]
    public void BackgroundBuildRejectsANullSnapshotSynchronously()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = TacviewMeshTerrainBackground.BuildAkutanAsync(null, 508, CancellationToken.None);
        });
    }

    private static TacviewTerrainFingerprintInput Input()
    {
        return new TacviewTerrainFingerprintInput
        {
            MapIdentity = "map_akutan",
            SourceSignature = "mesh-terrain-v2|akutan",
            WorldSizeMeters = 100000.0,
            SourceWidth = 508,
            SourceHeight = 508,
            ExportWidth = 508,
            ExportHeight = 508,
            BottomLeft = new TacviewTerrainGeoPoint(-166.5, 53.9),
            BottomRight = new TacviewTerrainGeoPoint(-165.5, 53.9),
            TopRight = new TacviewTerrainGeoPoint(-165.5, 54.4),
            TopLeft = new TacviewTerrainGeoPoint(-166.5, 54.4)
        };
    }

    private static List<TacviewMeshTerrainTriangle> Tiles(
        int columns,
        int rows,
        double cellSize,
        double originX,
        double originZ)
    {
        var triangles = new List<TacviewMeshTerrainTriangle>(columns * rows * 2);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                double minX = originX + (column * cellSize);
                double minZ = originZ + (row * cellSize);
                double maxX = minX + cellSize;
                double maxZ = minZ + cellSize;
                var lowerLeft = new TacviewMeshTerrainPoint(minX, minZ, 10.0);
                var lowerRight = new TacviewMeshTerrainPoint(maxX, minZ, 20.0);
                var upperLeft = new TacviewMeshTerrainPoint(minX, maxZ, 30.0);
                var upperRight = new TacviewMeshTerrainPoint(maxX, maxZ, 40.0);
                triangles.Add(new TacviewMeshTerrainTriangle(lowerLeft, lowerRight, upperLeft));
                triangles.Add(new TacviewMeshTerrainTriangle(lowerRight, upperRight, upperLeft));
            }
        }

        return triangles;
    }
}
