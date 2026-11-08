using System;
using System.Threading.Tasks;

namespace VTOLVRTacviewSPRecorder.Core;

public sealed class TacviewTerrainCacheProbe
{
    internal TacviewTerrainCacheProbe(bool isCurrent, string error, bool canWrite = true)
    {
        IsCurrent = isCurrent;
        Error = error;
        CanWrite = canWrite;
    }

    public bool IsCurrent { get; }

    public string Error { get; }

    /// <summary>
    /// False when the cache is not current and the terrain folder rejected a
    /// write probe; exporting would only waste a full sampling pass.
    /// </summary>
    public bool CanWrite { get; }
}

public sealed class TacviewTerrainPayload
{
    private readonly byte[] _rawBytes;

    public TacviewTerrainPayload(TacviewTerrainDefinition definition, byte[] rawBytes)
    {
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        if (rawBytes == null || rawBytes.LongLength != definition.ExpectedRawLength)
        {
            throw new ArgumentException("RAW byte count does not match the terrain dimensions.", nameof(rawBytes));
        }

        _rawBytes = new byte[rawBytes.Length];
        Buffer.BlockCopy(rawBytes, 0, _rawBytes, 0, rawBytes.Length);
    }

    public TacviewTerrainDefinition Definition { get; }

    internal TacviewTerrainInstallResult Install(TacviewTerrainCache cache)
    {
        return cache.TryInstall(Definition, _rawBytes);
    }
}

public static class TacviewTerrainBackground
{
    // Long enough that a concurrent game instance's in-flight write is never
    // touched; short enough that crash leftovers do not accumulate.
    private static readonly TimeSpan StaleTemporaryFileAge = TimeSpan.FromHours(1);

    // This Core-only type is the sole background-thread boundary for terrain.
    // The Core test project compiles without Unity, Assembly-CSharp, or VTOLAPI.
    public static Task<TacviewTerrainCacheProbe> CheckCacheAsync(
        TacviewTerrainCache cache,
        TacviewTerrainDefinition definition)
    {
        if (cache == null)
        {
            throw new ArgumentNullException(nameof(cache));
        }

        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        return Task.Run(() =>
        {
            try
            {
                try
                {
                    cache.DeleteStaleTemporaryFiles(StaleTemporaryFileAge, DateTime.UtcNow);
                }
                catch
                {
                    // Housekeeping must never block the cache check.
                }

                if (cache.IsCurrent(definition))
                {
                    return new TacviewTerrainCacheProbe(true, null);
                }

                return cache.CanWrite(definition, out string writeError)
                    ? new TacviewTerrainCacheProbe(false, null)
                    : new TacviewTerrainCacheProbe(false, writeError, canWrite: false);
            }
            catch (Exception ex)
            {
                return new TacviewTerrainCacheProbe(
                    false,
                    ex.GetType().Name + ": " + ex.Message);
            }
        });
    }

    public static Task<TacviewTerrainInstallResult> InstallAsync(
        TacviewTerrainCache cache,
        TacviewTerrainPayload payload)
    {
        if (cache == null)
        {
            throw new ArgumentNullException(nameof(cache));
        }

        if (payload == null)
        {
            throw new ArgumentNullException(nameof(payload));
        }

        return Task.Run(() => payload.Install(cache));
    }
}
