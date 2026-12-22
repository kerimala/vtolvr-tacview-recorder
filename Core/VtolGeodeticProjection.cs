using System;

namespace VTOLVRTacviewSPRecorder.Core;

/// <summary>
/// Double-precision replica of VTOL VR's VTMapManager.WorldPositionToGPSCoords
/// horizontal projection, evaluated directly on global (floating-origin
/// independent) coordinates.
///
/// The game's own entry point accepts a float Unity world position. A terrain
/// corner 100+ km away loses centimetres in that float conversion, and the loss
/// depends on the current floating-origin offset, so the same map could produce
/// different corner coordinates (and therefore a different terrain MapId)
/// depending on where the player spawned. The game converts world back to
/// global in doubles before projecting, so evaluating the same formula on the
/// global point removes the float step without changing the result.
///
/// Callers must cross-check against the game's function (see
/// <see cref="AgreesWith"/>) and fall back to it if a game update changes the
/// projection.
/// </summary>
public static class VtolGeodeticProjection
{
    // Constants exactly as they appear in the game's IL (the degree-to-radian
    // factor is Unity's float Mathf.Deg2Rad widened to double).
    public const double MetersPerDegree = 111319.9;
    public const double DegreesToRadians = 0.0174532923847437;

    /// <summary>
    /// Projects a global horizontal position. <paramref name="scenarioLatitude"/>
    /// and <paramref name="scenarioLongitude"/> are the map's scenario location
    /// (zero when the game has no map loaded).
    /// </summary>
    public static TacviewTerrainGeoPoint FromGlobal(
        double globalX,
        double globalZ,
        double scenarioLatitude,
        double scenarioLongitude)
    {
        double localLatitude = globalZ / MetersPerDegree;
        double metersPerLongitudeDegree = Math.Abs(
            Math.Cos(localLatitude * DegreesToRadians) * MetersPerDegree);
        double localLongitude = metersPerLongitudeDegree > 0.0
            ? globalX / metersPerLongitudeDegree
            : 0.0;

        return new TacviewTerrainGeoPoint(
            localLongitude + scenarioLongitude,
            localLatitude + scenarioLatitude);
    }

    /// <summary>
    /// True when two projections of the same point agree within
    /// <paramref name="toleranceDegrees"/>. Float world-space conversion error
    /// is far below 1e-5 degrees (about one metre), while a changed game
    /// formula would differ by much more.
    /// </summary>
    public static bool AgreesWith(
        TacviewTerrainGeoPoint exact,
        TacviewTerrainGeoPoint game,
        double toleranceDegrees = 1e-5)
    {
        return TacviewTerrainDefinition.IsFinite(exact.Latitude) &&
            TacviewTerrainDefinition.IsFinite(exact.Longitude) &&
            Math.Abs(exact.Latitude - game.Latitude) <= toleranceDegrees &&
            Math.Abs(exact.Longitude - game.Longitude) <= toleranceDegrees;
    }
}
