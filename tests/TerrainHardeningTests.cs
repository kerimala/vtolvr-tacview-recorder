using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VTOLVRTacviewSPRecorder.Core;
using Xunit;

namespace VTOLVRTacviewSPRecorder.Core.Tests;

public sealed class TerrainHardeningTests
{
    private const string TempSuffix = "0123456789abcdef0123456789abcdef";

    [Fact]
    public void GeodeticProjectionReproducesTheGameFormulaOnGlobalCoordinates()
    {
        TacviewTerrainGeoPoint origin = VtolGeodeticProjection.FromGlobal(0.0, 0.0, 10.0, 20.0);
        Assert.Equal(10.0, origin.Latitude, 12);
        Assert.Equal(20.0, origin.Longitude, 12);

        TacviewTerrainGeoPoint oneDegree = VtolGeodeticProjection.FromGlobal(
            VtolGeodeticProjection.MetersPerDegree,
            VtolGeodeticProjection.MetersPerDegree,
            0.0,
            0.0);
        Assert.Equal(1.0, oneDegree.Latitude, 12);
        Assert.Equal(
            1.0 / Math.Cos(1.0 * VtolGeodeticProjection.DegreesToRadians),
            oneDegree.Longitude,
            12);
    }

    [Fact]
    public void GeodeticProjectionCrossCheckAcceptsFloatNoiseButRejectsFormulaDrift()
    {
        var exact = new TacviewTerrainGeoPoint(-150.0, 54.0);

        Assert.True(VtolGeodeticProjection.AgreesWith(exact, new TacviewTerrainGeoPoint(-150.0000002, 54.0000001)));
        Assert.False(VtolGeodeticProjection.AgreesWith(exact, new TacviewTerrainGeoPoint(-150.001, 54.0)));
        Assert.False(VtolGeodeticProjection.AgreesWith(
            new TacviewTerrainGeoPoint(double.NaN, 54.0),
            exact));
    }

    [Theory]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.raw.tmp-" + TempSuffix, true)]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.xml.tmp-" + TempSuffix, true)]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.sha256.tmp-" + TempSuffix, true)]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.raw", false)]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.raw.tmp-notahexsuffix", false)]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.raw.tmp-0123456789ABCDEF0123456789ABCDEF", false)]
    [InlineData("VTOLVR.e-coast-bay.0123456789abcdef.png.tmp-" + TempSuffix, false)]
    [InlineData("Other.terrain.raw.tmp-" + TempSuffix, false)]
    [InlineData("CustomHeightmapList.xml.tmp-" + TempSuffix, false)]
    public void TemporaryFileRecognitionIsLimitedToRecorderInstallNames(string fileName, bool expected)
    {
        Assert.Equal(expected, TacviewTerrainCache.IsRecorderTemporaryFileName(fileName));
    }

    [Fact]
    public void StaleTemporaryCleanupDeletesOnlyOldRecorderLeftovers()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            DateTime now = new DateTime(2026, 11, 8, 12, 0, 0, DateTimeKind.Utc);
            string staleRecorder = Touch(directory, "VTOLVR.e-coast-bay.0123456789abcdef.raw.tmp-" + TempSuffix, now.AddHours(-2));
            string freshRecorder = Touch(directory, "VTOLVR.e-coast-bay.0123456789abcdef.xml.tmp-" + TempSuffix, now.AddMinutes(-5));
            string staleForeign = Touch(directory, "Other.terrain.raw.tmp-" + TempSuffix, now.AddHours(-2));
            string publishedRaw = Touch(directory, "VTOLVR.e-coast-bay.0123456789abcdef.raw", now.AddHours(-2));
            var cache = new TacviewTerrainCache(directory);

            int deleted = cache.DeleteStaleTemporaryFiles(TimeSpan.FromHours(1), now);

            Assert.Equal(1, deleted);
            Assert.False(File.Exists(staleRecorder));
            Assert.True(File.Exists(freshRecorder));
            Assert.True(File.Exists(staleForeign));
            Assert.True(File.Exists(publishedRaw));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void StaleTemporaryCleanupToleratesAMissingRoot()
    {
        string directory = Path.Combine(Path.GetTempPath(), "VTOLVRTacviewTerrainTests", Guid.NewGuid().ToString("N"));
        var cache = new TacviewTerrainCache(directory);

        Assert.Equal(0, cache.DeleteStaleTemporaryFiles(TimeSpan.FromHours(1), DateTime.UtcNow));
        Assert.False(Directory.Exists(directory));
    }

    [Fact]
    public void WriteProbeSucceedsWithoutLeavingFiles()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            var cache = new TacviewTerrainCache(directory);

            Assert.True(cache.CanWrite(Definition(), out string error));
            Assert.Null(error);
            Assert.Empty(Directory.GetFiles(directory));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public async Task UnwritableRootIsReportedBeforeAnyTerrainIsSampled()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            // A file where the terrain directory should be makes the folder
            // impossible to create, like a read-only or redirected AppData.
            string blockedRoot = Path.Combine(directory, "Custom");
            File.WriteAllText(blockedRoot, "not a directory");
            var cache = new TacviewTerrainCache(blockedRoot);

            TacviewTerrainCacheProbe probe =
                await TacviewTerrainBackground.CheckCacheAsync(cache, Definition());

            Assert.False(probe.IsCurrent);
            Assert.False(probe.CanWrite);
            Assert.False(string.IsNullOrWhiteSpace(probe.Error));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void InstallThatLosesAConcurrentRaceStillReportsVerifiedTerrain()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            TacviewTerrainDefinition definition = Definition();
            byte[] raw = SampleRaw(definition);
            var cache = new TacviewTerrainCache(
                directory,
                new ConcurrentWinnerThenThrowWriter(directory, definition, raw));

            TacviewTerrainInstallResult result = cache.TryInstall(definition, raw);

            Assert.Equal(TacviewTerrainInstallStatus.AlreadyCurrent, result.Status);
            Assert.Null(result.Error);
            Assert.True(cache.IsCurrent(definition));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void FingerprintDeclaresSchemaAndExportFormatVersions()
    {
        Assert.True(TacviewTerrainId.FingerprintSchemaVersion >= 2);
        Assert.True(TacviewTerrainId.ExportFormatVersion >= 1);
    }

    private static TacviewTerrainDefinition Definition()
    {
        return new TacviewTerrainDefinition(
            "VTOLVR.e-coast-bay.0123456789abcdef",
            3,
            2,
            new TacviewTerrainGeoPoint(7.0, 51.0),
            new TacviewTerrainGeoPoint(8.0, 51.1),
            new TacviewTerrainGeoPoint(8.1, 52.0),
            new TacviewTerrainGeoPoint(6.9, 51.9));
    }

    private static byte[] SampleRaw(TacviewTerrainDefinition definition)
    {
        short[] heights = Enumerable.Range(0, definition.Width * definition.Height)
            .Select(value => (short)(value * 10))
            .ToArray();
        return TacviewTerrainRaster.EncodeLittleEndian(heights, definition.Width, definition.Height);
    }

    private static string Touch(string directory, string fileName, DateTime lastWriteUtc)
    {
        string path = Path.Combine(directory, fileName);
        File.WriteAllText(path, "x");
        File.SetLastWriteTimeUtc(path, lastWriteUtc);
        return path;
    }

    private static string CreateTemporaryDirectory()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "VTOLVRTacviewTerrainTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void DeleteTemporaryDirectory(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Simulates another game instance publishing the same terrain ID first:
    /// the competing install completes, then this writer's own write fails.
    /// </summary>
    private sealed class ConcurrentWinnerThenThrowWriter : IAtomicTerrainFileWriter
    {
        private readonly string _directory;
        private readonly TacviewTerrainDefinition _definition;
        private readonly byte[] _raw;
        private bool _raced;

        public ConcurrentWinnerThenThrowWriter(
            string directory,
            TacviewTerrainDefinition definition,
            byte[] raw)
        {
            _directory = directory;
            _definition = definition;
            _raw = raw;
        }

        public void Write(string targetPath, byte[] contents)
        {
            if (!_raced)
            {
                _raced = true;
                TacviewTerrainInstallResult winner =
                    new TacviewTerrainCache(_directory).TryInstall(_definition, _raw);
                Assert.Equal(TacviewTerrainInstallStatus.Installed, winner.Status);
            }

            throw new IOException("simulated lost publication race");
        }
    }
}
