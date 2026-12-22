using System;
using UnityEngine;

namespace VTOLVRTacviewSPRecorder.Main;

internal static class VtolAkutanHierarchy
{
    // Both the ordinary tiles and the nested .037 tile live below
    // Platoons/akutan2. Walking up from a collider visits akutan2 first.
    internal static bool Matches(Transform transform)
    {
        for (Transform current = transform; current != null; current = current.parent)
        {
            if (string.Equals(current.name, "akutan2", StringComparison.Ordinal))
            {
                Transform parent = current.parent;
                return parent != null && string.Equals(parent.name, "Platoons", StringComparison.Ordinal);
            }
        }

        return false;
    }
}
