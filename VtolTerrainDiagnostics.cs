using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace VTOLVRTacviewSPRecorder.Main;

/// <summary>
/// One-time log of the terrain geometry that is actually loaded on Akutan,
/// written only when the closed Akutan terrain family was not found. It exists
/// to find out why discovery fails on a given game version (renamed meshes,
/// different hierarchy, or colliders not loaded yet) without guessing. It only
/// reads metadata: no vertex or index buffers are copied.
/// </summary>
internal static class VtolTerrainDiagnostics
{
    private const string AkutanMapId = "map_akutan";
    private const int MaximumColliderLines = 80;
    private const int MaximumTerrainLines = 10;
    private const int TerrainLikeVertexCount = 4000;
    private const int PathSegments = 6;
    private const string Prefix = "Akutan terrain diagnostic";

    // Unity thread only. Keyed by map manager instance and moment, so each
    // mission logs each snapshot once.
    private static readonly HashSet<string> Logged = new HashSet<string>(StringComparer.Ordinal);

    public static bool IsAkutan(VTMapManager mapManager)
    {
        return mapManager != null && mapManager.map != null &&
            string.Equals(mapManager.map.mapID, AkutanMapId, StringComparison.Ordinal);
    }

    public static void LogAkutanTerrainOnce(VTMapManager mapManager, string moment)
    {
        if (!IsAkutan(mapManager))
        {
            return;
        }

        string key = mapManager.GetInstanceID().ToString(CultureInfo.InvariantCulture) + "|" + moment;
        if (!Logged.Add(key))
        {
            return;
        }

        try
        {
            LogColliders(moment);
            LogUnityTerrains(moment);
        }
        catch (Exception ex)
        {
            LogWarn($"{Prefix} ({moment}) failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void LogColliders(string moment)
    {
        MeshCollider[] colliders = Resources.FindObjectsOfTypeAll<MeshCollider>();
        var selected = new List<ColliderInfo>();
        int loaded = 0;
        int underAkutan2 = 0;
        int underPlatoons = 0;
        int terrainLike = 0;

        for (int index = 0; index < colliders.Length; index++)
        {
            MeshCollider collider = colliders[index];
            if (collider == null || collider.gameObject == null ||
                !collider.gameObject.scene.IsValid() || !collider.gameObject.scene.isLoaded)
            {
                continue;
            }

            loaded++;
            string path = BuildPath(collider.transform, out bool hasAkutan2, out bool hasPlatoons, out bool hasTerrainName);
            if (hasAkutan2)
            {
                underAkutan2++;
            }

            if (hasPlatoons)
            {
                underPlatoons++;
            }

            Mesh mesh = collider.sharedMesh;
            int vertexCount = mesh == null ? 0 : mesh.vertexCount;
            string meshName = mesh == null ? "<null>" : mesh.name ?? string.Empty;
            bool nameHint = hasTerrainName ||
                meshName.IndexOf("terrain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                meshName.IndexOf("akutan", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isTerrainLike = vertexCount >= TerrainLikeVertexCount;
            if (isTerrainLike)
            {
                terrainLike++;
            }

            if (hasAkutan2 || hasPlatoons || nameHint || isTerrainLike)
            {
                selected.Add(new ColliderInfo(collider, mesh, path, vertexCount));
            }
        }

        selected.Sort((left, right) => right.VertexCount.CompareTo(left.VertexCount));
        Log(
            $"{Prefix} ({moment}): {loaded} loaded MeshColliders, {underAkutan2} under 'akutan2', " +
            $"{underPlatoons} under 'Platoons', {terrainLike} with >= {TerrainLikeVertexCount} vertices; " +
            $"listing {Math.Min(selected.Count, MaximumColliderLines)} of {selected.Count} terrain candidates " +
            "(largest first).");

        for (int index = 0; index < selected.Count && index < MaximumColliderLines; index++)
        {
            Log($"{Prefix} ({moment}) collider {index + 1}: {Describe(selected[index])}");
        }
    }

    private static void LogUnityTerrains(string moment)
    {
        Terrain[] terrains = Resources.FindObjectsOfTypeAll<Terrain>();
        int loaded = 0;
        var lines = new List<string>();
        for (int index = 0; index < terrains.Length; index++)
        {
            Terrain terrain = terrains[index];
            if (terrain == null || terrain.gameObject == null ||
                !terrain.gameObject.scene.IsValid() || !terrain.gameObject.scene.isLoaded)
            {
                continue;
            }

            loaded++;
            if (lines.Count >= MaximumTerrainLines)
            {
                continue;
            }

            TerrainData data = terrain.terrainData;
            lines.Add(
                "path=" + BuildPath(terrain.transform, out _, out _, out _) +
                " | data=" + (data == null ? "<null>" : data.name) +
                " | resolution=" + (data == null ? "-" : data.heightmapResolution.ToString(CultureInfo.InvariantCulture)) +
                " | size=" + (data == null ? "-" : FormatVector(data.size)) +
                " | active=" + terrain.gameObject.activeInHierarchy.ToString(CultureInfo.InvariantCulture) +
                " | enabled=" + terrain.enabled.ToString(CultureInfo.InvariantCulture));
        }

        Log($"{Prefix} ({moment}): {loaded} loaded Unity Terrain component(s).");
        for (int index = 0; index < lines.Count; index++)
        {
            Log($"{Prefix} ({moment}) unity-terrain {index + 1}: {lines[index]}");
        }
    }

    private static string Describe(ColliderInfo info)
    {
        MeshCollider collider = info.Collider;
        Mesh mesh = info.Mesh;
        long indexCount = 0;
        if (mesh != null)
        {
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                indexCount += mesh.GetIndexCount(subMesh);
            }
        }

        MeshFilter filter = collider.GetComponent<MeshFilter>();
        Mesh filterMesh = filter == null ? null : filter.sharedMesh;
        LODGroup lodGroup = collider.GetComponentInParent<LODGroup>();
        var builder = new StringBuilder(320);
        builder.Append("path=").Append(info.Path)
            .Append(" | mesh=").Append(mesh == null ? "<null>" : mesh.name)
            .Append(" | verts=").Append(info.VertexCount.ToString(CultureInfo.InvariantCulture))
            .Append(" | indices=").Append(indexCount.ToString(CultureInfo.InvariantCulture))
            .Append(" | submeshes=").Append(mesh == null ? "-" : mesh.subMeshCount.ToString(CultureInfo.InvariantCulture))
            .Append(" | readable=").Append(mesh == null ? "-" : mesh.isReadable.ToString(CultureInfo.InvariantCulture))
            .Append(" | active=").Append(collider.gameObject.activeInHierarchy.ToString(CultureInfo.InvariantCulture))
            .Append(" | enabled=").Append(collider.enabled.ToString(CultureInfo.InvariantCulture))
            .Append(" | convex=").Append(collider.convex.ToString(CultureInfo.InvariantCulture))
            .Append(" | filterMesh=").Append(filter == null ? "<none>" : filterMesh == null ? "<null>" : filterMesh.name)
            .Append(" | lodGroup=").Append(lodGroup == null ? "<none>" : lodGroup.name)
            .Append(" | localBoundsSize=").Append(mesh == null ? "-" : FormatVector(mesh.bounds.size));
        return builder.ToString();
    }

    private static string BuildPath(
        Transform transform,
        out bool hasAkutan2,
        out bool hasPlatoons,
        out bool hasTerrainName)
    {
        hasAkutan2 = false;
        hasPlatoons = false;
        hasTerrainName = false;
        var segments = new List<string>();
        int depth = 0;
        for (Transform current = transform; current != null && depth < 64; current = current.parent, depth++)
        {
            string name = current.name ?? string.Empty;
            hasAkutan2 |= string.Equals(name, "akutan2", StringComparison.Ordinal);
            hasPlatoons |= string.Equals(name, "Platoons", StringComparison.Ordinal);
            hasTerrainName |= name.IndexOf("terrain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("akutan", StringComparison.OrdinalIgnoreCase) >= 0;
            segments.Add(name);
        }

        segments.Reverse();
        int skip = Math.Max(0, segments.Count - PathSegments);
        string path = string.Join("/", segments.GetRange(skip, segments.Count - skip).ToArray());
        return skip > 0 ? ".../" + path : path;
    }

    private static string FormatVector(Vector3 value)
    {
        return value.x.ToString("0.#", CultureInfo.InvariantCulture) + "x" +
            value.y.ToString("0.#", CultureInfo.InvariantCulture) + "x" +
            value.z.ToString("0.#", CultureInfo.InvariantCulture);
    }

    private readonly struct ColliderInfo
    {
        public ColliderInfo(MeshCollider collider, Mesh mesh, string path, int vertexCount)
        {
            Collider = collider;
            Mesh = mesh;
            Path = path;
            VertexCount = vertexCount;
        }

        public MeshCollider Collider { get; }

        public Mesh Mesh { get; }

        public string Path { get; }

        public int VertexCount { get; }
    }
}
