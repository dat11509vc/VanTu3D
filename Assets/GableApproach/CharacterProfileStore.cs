using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace VanTu.MP1
{
    public enum CharacterProfileStatus
    {
        Ready,
        Missing,
        Invalid,
        UnsupportedVersion,
        Unavailable
    }

    public sealed class CharacterProfileStore
    {
        private const int MaxProfileBytes = 4096;
        private static readonly UTF8Encoding Encoding = new UTF8Encoding(false, true);
        private static readonly object Gate = new object();
        private readonly string path;

        [Serializable]
        private sealed class VersionHeader
        {
            public int version = 0;
        }

        public CharacterProfileStore()
            : this(Path.Combine(Application.persistentDataPath, "MP1", "character.json"))
        {
        }

        public CharacterProfileStore(string path)
        {
            this.path = Path.GetFullPath(path);
        }

        public CharacterProfileStatus Load(out CharacterProfile profile)
        {
            lock (Gate)
                return Read(out profile);
        }

        public CharacterProfileStatus LoadOrCreate(CharacterProfile profile, out CharacterProfile saved)
        {
            saved = null;
            if (profile == null || !profile.IsValid())
                return CharacterProfileStatus.Invalid;

            lock (Gate)
            {
                var existing = Read(out saved);
                if (existing != CharacterProfileStatus.Missing && existing != CharacterProfileStatus.Invalid)
                    return existing;
                return Write(profile, existing == CharacterProfileStatus.Invalid, out saved);
            }
        }

        public CharacterProfileStatus Update(CharacterProfile original, CharacterProfile edited, out CharacterProfile saved)
        {
            lock (Gate)
            {
                var status = Read(out saved);
                if (status != CharacterProfileStatus.Ready)
                    return status;
                if (original == null || edited == null || !edited.IsValid() ||
                    JsonUtility.ToJson(saved) != JsonUtility.ToJson(original))
                    return CharacterProfileStatus.Unavailable;
                return Write(edited, true, out saved);
            }
        }

        private CharacterProfileStatus Write(CharacterProfile profile, bool replace, out CharacterProfile saved)
        {
            saved = null;
            string pending = path + ".tmp";
            bool written = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] data = Encoding.GetBytes(JsonUtility.ToJson(profile, true));
                using (var stream = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    written = true;
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }

                if (replace)
                    File.Replace(pending, path, null);
                else
                    File.Move(pending, path);
                written = false;
                saved = profile;
                return CharacterProfileStatus.Ready;
            }
            catch (IOException)
            {
                return CharacterProfileStatus.Unavailable;
            }
            catch (UnauthorizedAccessException)
            {
                return CharacterProfileStatus.Unavailable;
            }
            finally
            {
                if (written)
                {
                    try { File.Delete(pending); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private CharacterProfileStatus Read(out CharacterProfile profile)
        {
            profile = null;
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (stream.Length < 2 || stream.Length > MaxProfileBytes)
                    return CharacterProfileStatus.Invalid;

                var data = new byte[(int)stream.Length];
                int read = 0;
                while (read < data.Length)
                {
                    int count = stream.Read(data, read, data.Length - read);
                    if (count == 0)
                        return CharacterProfileStatus.Invalid;
                    read += count;
                }

                string json = Encoding.GetString(data);
                var header = JsonUtility.FromJson<VersionHeader>(json);
                if (header == null || header.version <= 0)
                    return CharacterProfileStatus.Invalid;
                if (header.version != CharacterProfile.CurrentVersion)
                    return CharacterProfileStatus.UnsupportedVersion;

                var candidate = JsonUtility.FromJson<CharacterProfile>(json);
                if (candidate == null || !candidate.IsValid())
                    return CharacterProfileStatus.Invalid;
                profile = candidate;
                return CharacterProfileStatus.Ready;
            }
            catch (FileNotFoundException)
            {
                return CharacterProfileStatus.Missing;
            }
            catch (DirectoryNotFoundException)
            {
                return CharacterProfileStatus.Missing;
            }
            catch (ArgumentException)
            {
                return CharacterProfileStatus.Invalid;
            }
            catch (IOException)
            {
                return CharacterProfileStatus.Unavailable;
            }
            catch (UnauthorizedAccessException)
            {
                return CharacterProfileStatus.Unavailable;
            }
        }
    }
}
