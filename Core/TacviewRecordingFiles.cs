using System;
using System.IO;

namespace VTOLVRTacviewSPRecorder.Core;

internal static class TacviewRecordingFiles
{
    internal static string RecordingDirectory(string documents)
    {
        // An empty special folder silently turns Path.Combine into a relative
        // path. Never put recordings under the game's working directory.
        if (string.IsNullOrWhiteSpace(documents) || !Path.IsPathRooted(documents) ||
            (Path.DirectorySeparatorChar == '\\' && Path.GetPathRoot(documents).Length < 3))
        {
            throw new InvalidOperationException("Windows did not provide an absolute Documents folder.");
        }

        return Path.Combine(documents, "Tacview", "VTOL VR");
    }

    internal static FileStream CreateTemporary(string requestedPath, out string finalPath)
    {
        while (true)
        {
            finalPath = GetAvailablePath(requestedPath);
            string temporaryPath = finalPath + ".tmp";
            FileStream stream;
            try
            {
                stream = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.Read,
                    4096,
                    FileOptions.SequentialScan);
            }
            catch (IOException) when (File.Exists(temporaryPath) || File.Exists(finalPath))
            {
                // Another writer won the reservation. Its file must survive.
                continue;
            }

            if (!File.Exists(finalPath))
            {
                return stream;
            }

            // A writer may have finalized between our name check and CreateNew.
            // Only our own empty reservation is safe to remove.
            stream.Dispose();
            File.Delete(temporaryPath);
        }
    }

    internal static string GetAvailablePath(string requestedPath)
    {
        if (!File.Exists(requestedPath + ".tmp") && !File.Exists(requestedPath))
        {
            return requestedPath;
        }

        string directory = Path.GetDirectoryName(requestedPath);
        string fileName = Path.GetFileNameWithoutExtension(requestedPath);
        string extension = Path.GetExtension(requestedPath);
        for (int suffix = 1; ; suffix++)
        {
            string candidate = Path.Combine(directory, $"{fileName}_{suffix}{extension}");
            if (!File.Exists(candidate + ".tmp") && !File.Exists(candidate))
            {
                return candidate;
            }
        }
    }
}
