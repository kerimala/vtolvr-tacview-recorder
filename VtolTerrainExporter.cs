using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VTOLVRTacviewSPRecorder.Core;

namespace VTOLVRTacviewSPRecorder.Main;

internal sealed class VtolTerrainExporter : IDisposable
{
    private const int FingerprintSamplesPerAxis = 65;
    internal const int MaximumExportDimension = 1025;
    private const int RowsPerFrame = 4;

    // Akutan terrain IDs whose background resolution failed (fail-closed
    // topology) in this game session. The geometry is identical next mission,
    // so the multi-second worker build is not repeated. Unity thread only.
    private static readonly HashSet<string> FailedMeshTerrainIds =
        new HashSet<string>(StringComparer.Ordinal);

    private readonly MonoBehaviour _coroutineHost;
    private readonly IVtolTerrainSource _source;
    private readonly TacviewTerrainCache _cache;
    private readonly TacviewTerrainDefinition _definition;
    private IEnumerator _routine;
    private Task<TacviewTerrainCacheProbe> _cacheCheckTask;
    private Task<TacviewTerrainInstallResult> _installTask;
    private bool _terrainReady;
    private bool _disposed;

    private VtolTerrainExporter(
        MonoBehaviour coroutineHost,
        IVtolTerrainSource source,
        TacviewTerrainCache cache,
        TacviewTerrainDefinition definition)
    {
        _coroutineHost = coroutineHost;
        _source = source;
        _cache = cache;
        _definition = definition;
    }

    public string MapId => _definition.TerrainId;

    public string SourceDescription => _source.Description;

    public bool VerifyTerrainReadyOnDisk()
    {
        try
        {
            return _cache.IsCurrent(_definition);
        }
        catch
        {
            return false;
        }
    }

    public bool IsTerrainReady
    {
        get
        {
            if (_terrainReady)
            {
                return true;
            }

            // Observe already completed Core-only tasks without waiting. This closes
            // the narrow gap where the file worker has published terrain but Unity
            // has not resumed this coroutine before the mission ends.
            Task<TacviewTerrainInstallResult> installTask = _installTask;
            if (installTask != null &&
                installTask.Status == TaskStatus.RanToCompletion &&
                IsVerifiedInstallResult(installTask.Result))
            {
                return true;
            }

            Task<TacviewTerrainCacheProbe> cacheCheckTask = _cacheCheckTask;
            if (cacheCheckTask == null ||
                cacheCheckTask.Status != TaskStatus.RanToCompletion ||
                !cacheCheckTask.Result.IsCurrent)
            {
                return false;
            }

            try
            {
                return _cache.IsCurrent(_definition);
            }
            catch
            {
                return false;
            }
        }
    }

    private bool IsVerifiedInstallResult(TacviewTerrainInstallResult result)
    {
        if (result == null || result.Status == TacviewTerrainInstallStatus.Failed)
        {
            return false;
        }

        try
        {
            return File.Exists(result.RawPath) &&
                File.Exists(result.XmlPath) &&
                File.Exists(result.ChecksumPath) &&
                new FileInfo(result.RawPath).Length == _definition.ExpectedRawLength &&
                _cache.IsCurrent(_definition);
        }
        catch
        {
            return false;
        }
    }

    public static bool TryPrepare(
        MonoBehaviour coroutineHost,
        VTMapManager mapManager,
        VTScenario scenario,
        out VtolTerrainExporter exporter,
        out string mapId,
        out string error)
    {
        exporter = null;
        error = null;
        mapId = null;

        try
        {
            if (coroutineHost == null)
            {
                throw new ArgumentNullException(nameof(coroutineHost));
            }

            if (mapManager == null)
            {
                throw new ArgumentNullException(nameof(mapManager));
            }

            string mapIdentity = GetMapIdentity(mapManager, scenario);

            if (!VtolTerrainSourceFactory.TryCreate(mapManager, out IVtolTerrainSource source, out string sourceError))
            {
                throw new InvalidOperationException(sourceError);
            }

            double widthMeters = source.MaxGlobalX - source.MinGlobalX;
            double heightMeters = source.MaxGlobalZ - source.MinGlobalZ;
            double worldSizeMeters = Math.Max(widthMeters, heightMeters);
            if (!TacviewTerrainDefinition.IsFinite(widthMeters) ||
                !TacviewTerrainDefinition.IsFinite(heightMeters) ||
                widthMeters <= 0.0 || heightMeters <= 0.0)
            {
                throw new InvalidOperationException("VTOL terrain source reported invalid global bounds.");
            }

            TacviewTerrainGeoPoint bottomLeft = ToGeoPoint(
                mapManager,
                source.MinGlobalX,
                source.MinGlobalZ);
            TacviewTerrainGeoPoint bottomRight = ToGeoPoint(
                mapManager,
                source.MaxGlobalX,
                source.MinGlobalZ);
            TacviewTerrainGeoPoint topRight = ToGeoPoint(
                mapManager,
                source.MaxGlobalX,
                source.MaxGlobalZ);
            TacviewTerrainGeoPoint topLeft = ToGeoPoint(
                mapManager,
                source.MinGlobalX,
                source.MaxGlobalZ);
            var fingerprintInput = new TacviewTerrainFingerprintInput
            {
                MapIdentity = mapIdentity,
                SourceSignature = source.SourceSignature,
                WorldSizeMeters = worldSizeMeters,
                SourceWidth = source.SourceWidth,
                SourceHeight = source.SourceHeight,
                ExportWidth = source.ExportWidth,
                ExportHeight = source.ExportHeight,
                BottomLeft = bottomLeft,
                BottomRight = bottomRight,
                TopRight = topRight,
                TopLeft = topLeft
            };

            if (source is VtolMeshTerrainSource)
            {
                // The Akutan heightfield is resolved later on a worker thread.
                // Its verified mesh signature identifies the geometry, so the
                // MapId does not need the resolved heights and recording can
                // start without waiting for (or freezing on) the build.
                fingerprintInput.HeightsIdentifiedBySourceSignature = true;
            }
            else
            {
                double[] sparseSamples = SampleFingerprint(source);
                GetHeightRange(sparseSamples, out double minimumHeight, out double maximumHeight);
                fingerprintInput.MinimumHeightMeters = minimumHeight;
                fingerprintInput.MaximumHeightMeters = maximumHeight;
                fingerprintInput.SparseHeightSamples = sparseSamples;
            }

            string fingerprint = TacviewTerrainId.ComputeFingerprint(fingerprintInput);

            string terrainId = TacviewTerrainId.BuildVersioned(mapIdentity, fingerprint);
            var definition = new TacviewTerrainDefinition(
                terrainId,
                source.ExportWidth,
                source.ExportHeight,
                bottomLeft,
                bottomRight,
                topRight,
                topLeft);
            string applicationData = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(applicationData) || !Path.IsPathRooted(applicationData))
            {
                throw new InvalidOperationException("Windows did not provide a safe per-user AppData path.");
            }

            string terrainDirectory = Path.Combine(
                applicationData,
                "Tacview",
                "Data",
                "Terrain",
                "Custom");

            exporter = new VtolTerrainExporter(
                coroutineHost,
                source,
                new TacviewTerrainCache(terrainDirectory),
                definition);
            mapId = exporter.MapId;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.GetType().Name + ": " + ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Used only by RecorderLifecycle before the ACMI writer exists. It makes
    /// bounded readiness retries aware of Campaign static terrain without
    /// making an unsupported terrain source block recording indefinitely.
    /// </summary>
    public static bool IsTerrainSourceAvailable(VTMapManager mapManager, out string error)
    {
        return VtolTerrainSourceFactory.IsSourceAvailable(mapManager, out error);
    }
    public void Start()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(VtolTerrainExporter));
        }

        if (_routine != null)
        {
            return;
        }

        Log(
            $"Tacview terrain source prepared: {_source.Description} " +
            $"({_definition.Width}x{_definition.Height}, MapId '{_definition.TerrainId}').");
        _routine = ExportRoutine();
        _coroutineHost.StartCoroutine(_routine);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        IEnumerator routine = _routine;
        _routine = null;
        try
        {
            if (routine != null)
            {
                _coroutineHost.StopCoroutine(routine);
            }
        }
        finally
        {
            // A destroyed coroutine host must not leave the mesh build running.
            (_source as VtolMeshTerrainSource)?.CancelRasterBuild();
        }
    }

    private IEnumerator ExportRoutine()
    {
        IEnumerator coreRoutine = ExportRoutineCore();
        try
        {
            while (true)
            {
                bool movedNext = false;
                bool failed = false;
                object current = null;
                try
                {
                    movedNext = coreRoutine.MoveNext();
                    if (movedNext)
                    {
                        current = coreRoutine.Current;
                    }
                }
                catch (Exception ex)
                {
                    failed = true;
                    LogWarn(
                        $"Tacview terrain export failed for '{_definition.TerrainId}': {ex}. " +
                        "ACMI recording continues.");
                }

                if (failed || !movedNext)
                {
                    break;
                }

                yield return current;
            }
        }
        finally
        {
            (coreRoutine as IDisposable)?.Dispose();
            _routine = null;
        }
    }

    private IEnumerator ExportRoutineCore()
    {
        // Let entity recording start first. Cache hashing and file installation run on
        // worker threads; only the public VTOL height API is sampled on Unity's thread.
        yield return null;

        // The actual Task.Run lives in the Unity-free Core assembly boundary.
        // No Unity/VTOL object can be passed into that API.
        Task<TacviewTerrainCacheProbe> cacheCheck =
            TacviewTerrainBackground.CheckCacheAsync(_cache, _definition);
        _cacheCheckTask = cacheCheck;
        while (!cacheCheck.IsCompleted)
        {
            yield return null;
        }

        TacviewTerrainCacheProbe cacheProbe = cacheCheck.GetAwaiter().GetResult();
        if (cacheProbe.IsCurrent)
        {
            // The worker just hashed the cache. It is re-verified once more on
            // disk when the mission ends (VerifyTerrainReadyOnDisk) before the
            // MapId is activated, so a second 2 MB hash on Unity's main thread
            // here would only add a frame hitch.
            _terrainReady = true;
            // A current Akutan cache needs no heightfield at all: drop the
            // ~128 MB triangle snapshot without ever building it.
            (_source as VtolMeshTerrainSource)?.ReleaseSnapshot();
            Log($"Tacview terrain cache is current: {_definition.TerrainId}");
            yield break;
        }

        if (!cacheProbe.CanWrite)
        {
            (_source as VtolMeshTerrainSource)?.ReleaseSnapshot();
            LogWarn(
                $"Tacview terrain folder is not writable for '{_definition.TerrainId}': {cacheProbe.Error}. " +
                "Skipping terrain export; ACMI recording continues without a MapId.");
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(cacheProbe.Error))
        {
            LogWarn(
                $"Tacview terrain cache check could not be completed for '{_definition.TerrainId}': " +
                $"{cacheProbe.Error}. The companion will attempt a safe rebuild.");
        }

        VtolMeshTerrainSource meshTerrainSource = _source as VtolMeshTerrainSource;
        if (meshTerrainSource != null && !meshTerrainSource.HasResolvedRaster)
        {
            if (FailedMeshTerrainIds.Contains(_definition.TerrainId))
            {
                meshTerrainSource.ReleaseSnapshot();
                LogWarn(
                    $"Tacview terrain '{_definition.TerrainId}' failed to resolve earlier in this game session; " +
                    "not rebuilding it. ACMI recording continues without a MapId.");
                yield break;
            }

            // Index and resolve the Akutan lattice on a worker thread while
            // the mission records. Only adopting the result touches Unity.
            Task build = meshTerrainSource.StartRasterBuild();
            while (!build.IsCompleted)
            {
                if (_disposed)
                {
                    yield break;
                }

                yield return null;
            }

            if (_disposed)
            {
                yield break;
            }

            if (!meshTerrainSource.TryCompleteRasterBuild(
                    out string buildError,
                    out bool deterministicFailure))
            {
                // Remember only geometry/topology rejections; a scene change or
                // resource failure must not block Akutan terrain until restart.
                if (deterministicFailure)
                {
                    FailedMeshTerrainIds.Add(_definition.TerrainId);
                }

                LogWarn(
                    $"Tacview Akutan terrain could not be resolved for '{_definition.TerrainId}': {buildError}. " +
                    "ACMI recording continues and the MapId will not be activated.");
                yield break;
            }
        }

        var heights = new short[checked(_definition.Width * _definition.Height)];
        for (int row = 0; row < _definition.Height; row++)
        {
            if (_disposed)
            {
                yield break;
            }

            // The worker has resolved an immutable Akutan raster. Its
            // 35-mesh live check only needs to run at the
            // start and end of the export, not on every one of its 508 rows.
            bool checkAvailability = meshTerrainSource == null ||
                row == 0 ||
                row == _definition.Height - 1;
            if (checkAvailability && !_source.IsAvailable)
            {
                LogWarn(
                    $"Tacview terrain source '{_source.Description}' became unavailable at row {row} of " +
                    $"{_definition.Height}; terrain export for '{_definition.TerrainId}' stopped. " +
                    "ACMI recording continues without a MapId.");
                yield break;
            }

            double globalZ = Lerp(
                _source.MinGlobalZ,
                _source.MaxGlobalZ,
                TacviewTerrainRaster.NormalizedZForRawRow(row, _definition.Height));
            int rowOffset = row * _definition.Width;
            for (int column = 0; column < _definition.Width; column++)
            {
                double globalX = Lerp(
                    _source.MinGlobalX,
                    _source.MaxGlobalX,
                    TacviewTerrainRaster.NormalizedXForColumn(column, _definition.Width));
                float altitude;
                try
                {
                    // Copy the worker's lattice directly. Generated and Unity
                    // Terrain sources still use their public sampling APIs.
                    altitude = meshTerrainSource != null
                        ? meshTerrainSource.SampleResolvedRasterAltitude(row, column)
                        : _source.SampleAltitude(globalX, globalZ);
                }
                catch (InvalidOperationException) when (meshTerrainSource != null)
                {
                    throw new InvalidOperationException(
                        "The MeshCollider terrain source failed exact export coverage; its MapId will remain inactive.");
                }
                heights[rowOffset + column] = TacviewTerrainRaster.QuantizeMeters(altitude);
            }

            if ((row + 1) % RowsPerFrame == 0)
            {
                yield return null;
            }
        }

        byte[] rawBytes = TacviewTerrainRaster.EncodeLittleEndian(
            heights,
            _definition.Width,
            _definition.Height);
        // The payload copies the completed byte buffer before crossing into the
        // Core-only background worker. No Unity/VTOL object is captured.
        var payload = new TacviewTerrainPayload(_definition, rawBytes);
        Task<TacviewTerrainInstallResult> installTask =
            TacviewTerrainBackground.InstallAsync(_cache, payload);
        _installTask = installTask;
        while (!installTask.IsCompleted)
        {
            yield return null;
        }

        TacviewTerrainInstallResult result = installTask.GetAwaiter().GetResult();
        if (result.Status == TacviewTerrainInstallStatus.Failed)
        {
            LogWarn(
                $"Tacview terrain export failed for '{_definition.TerrainId}': {result.Error}. " +
                "ACMI recording continues without changing Tacview's installation.");
            yield break;
        }

        // TryInstall verified the RAW against its checksum before publishing
        // the XML, on the worker thread. The authoritative on-disk check runs
        // once at mission end before the MapId is activated.
        _terrainReady = true;

        Log(
            $"Tacview terrain {(result.Status == TacviewTerrainInstallStatus.Installed ? "installed" : "cache verified")}: " +
            $"{_definition.TerrainId} ({_definition.Width}x{_definition.Height}) at '{result.XmlPath}'. " +
            "Restart Tacview before opening this recording.");
    }

    private static double[] SampleFingerprint(IVtolTerrainSource source)
    {
        var samples = new double[FingerprintSamplesPerAxis * FingerprintSamplesPerAxis];
        int sampleIndex = 0;
        for (int row = 0; row < FingerprintSamplesPerAxis; row++)
        {
            double normalizedZ = TacviewTerrainRaster.NormalizedZForRawRow(
                row,
                FingerprintSamplesPerAxis);
            for (int column = 0; column < FingerprintSamplesPerAxis; column++)
            {
                double normalizedX = TacviewTerrainRaster.NormalizedXForColumn(
                    column,
                    FingerprintSamplesPerAxis);
                samples[sampleIndex++] = source.SampleAltitude(
                    Lerp(source.MinGlobalX, source.MaxGlobalX, normalizedX),
                    Lerp(source.MinGlobalZ, source.MaxGlobalZ, normalizedZ));
            }
        }

        return samples;
    }

    private static void GetHeightRange(double[] samples, out double minimumHeight, out double maximumHeight)
    {
        if (samples == null || samples.Length == 0)
        {
            throw new ArgumentException("At least one terrain sample is required.", nameof(samples));
        }

        minimumHeight = samples[0];
        maximumHeight = samples[0];
        for (int index = 1; index < samples.Length; index++)
        {
            minimumHeight = Math.Min(minimumHeight, samples[index]);
            maximumHeight = Math.Max(maximumHeight, samples[index]);
        }
    }

    private static double Lerp(double minimum, double maximum, double normalized)
    {
        return minimum + ((maximum - minimum) * normalized);
    }

    private static TacviewTerrainGeoPoint ToGeoPoint(
        VTMapManager mapManager,
        double globalX,
        double globalZ)
    {
        Vector3 worldPoint = VTMapManager.GlobalToWorldPoint(
            new Vector3D(globalX, 0.0, globalZ));
        Vector3D gpsPoint = mapManager.WorldPositionToGPSCoords(worldPoint);
        var gamePoint = new TacviewTerrainGeoPoint(gpsPoint.y, gpsPoint.x);

        // The game's projection goes through a float world position whose
        // rounding depends on the floating-origin offset. Corners feed both the
        // terrain fingerprint and the XML, so use the origin-independent double
        // replica whenever it agrees with the game (it always should unless a
        // game update changed the projection).
        try
        {
            double scenarioLatitude = 0.0;
            double scenarioLongitude = 0.0;
            if (mapManager.map != null)
            {
                mapManager.GetScenarioLocation(out float latitude, out float longitude);
                scenarioLatitude = latitude;
                scenarioLongitude = longitude;
            }

            TacviewTerrainGeoPoint exactPoint = VtolGeodeticProjection.FromGlobal(
                globalX,
                globalZ,
                scenarioLatitude,
                scenarioLongitude);
            if (VtolGeodeticProjection.AgreesWith(exactPoint, gamePoint))
            {
                return exactPoint;
            }

            LogWarn(
                "Tacview terrain corner projection differs from VTOL VR's GPS conversion; " +
                "using the game's value. The terrain MapId may vary between sessions.");
        }
        catch (Exception ex)
        {
            LogWarn($"Origin-independent terrain corner projection failed; using the game's value: {ex.Message}");
        }

        return gamePoint;
    }

    private static string GetMapIdentity(VTMapManager mapManager, VTScenario scenario)
    {
        VTMap map = mapManager?.map;
        return map == null
            ? VtolActorClassifier.FirstNonEmpty(scenario?.mapID, "map")
            : VtolActorClassifier.FirstNonEmpty(
                map.mapID,
                scenario?.mapID,
                map.mapName,
                map.sceneName,
                "map");
    }

}
