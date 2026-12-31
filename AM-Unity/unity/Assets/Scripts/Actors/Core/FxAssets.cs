using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // Capture the path on the Unity thread before starting any background texture reads.
    internal static class FxAssets
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static string apk;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize() => apk=Application.dataPath;
#endif
        public static string PathFor(string group,string file)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return "assets/"+group+"/"+file;
#else
            return Path.Combine(Application.streamingAssetsPath,group,file);
#endif
        }

        public static Stream Open(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Each reader owns its archive. In particular Detail257D may run on a worker.
            using var zip=System.IO.Compression.ZipFile.OpenRead(apk);
            var item=zip.GetEntry(path.Replace('\\','/')) ?? throw new FileNotFoundException(path);
            if(item.Length<=0 || item.Length>16*1024*1024)throw new InvalidDataException(path);
            using var src=item.Open();
            var data=new MemoryStream((int)item.Length);
            src.CopyTo(data);
            if(data.Length!=item.Length)throw new EndOfStreamException(path);
            data.Position=0;
            return data;
#else
            return File.OpenRead(path);
#endif
        }

        public static byte[] Bytes(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var data=(MemoryStream)Open(path);
            return data.GetBuffer();
#else
            return File.ReadAllBytes(path);
#endif
        }
    }
}
