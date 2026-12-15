using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace SOM
{
    /// <summary>Single JSON database in %LocalAppData%\StudioOrderManager. Every change calls Save().</summary>
    public static class Store
    {
        public static Database Data = new Database();
        public static string DataDir;
        public static string LoadError;   // set when data.json was unreadable and was set aside
        public static event Action Changed;

        public static string DataFile { get { return Path.Combine(DataDir, "data.json"); } }
        public static string AttachmentsDir { get { return Path.Combine(DataDir, "attachments"); } }

        static DataContractJsonSerializer MakeSerializer()
        {
            var settings = new DataContractJsonSerializerSettings
            {
                DateTimeFormat = new DateTimeFormat("yyyy-MM-dd'T'HH:mm:ss"),
                UseSimpleDictionaryFormat = true
            };
            return new DataContractJsonSerializer(typeof(Database), settings);
        }

        public static string DefaultDir()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "StudioOrderManager");
        }

        public static void Init(string dir = null)
        {
            DataDir = dir ?? DefaultDir();
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(AttachmentsDir);
            LoadError = null;
            Data = new Database();
            if (!File.Exists(DataFile)) return;
            try
            {
                using (var fs = File.OpenRead(DataFile))
                {
                    var db = (Database)MakeSerializer().ReadObject(fs);
                    if (db == null) throw new InvalidDataException("empty");
                    db.Normalize();
                    Data = db;
                }
            }
            catch (Exception ex)
            {
                // Keep the unreadable file untouched (renamed) instead of overwriting it.
                string moved = Path.Combine(DataDir, "data.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                try { File.Move(DataFile, moved); } catch { }
                LoadError = moved + "\n" + ex.Message;
                Data = new Database();
            }
        }

        public static void Save()
        {
            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                using (var w = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
                {
                    MakeSerializer().WriteObject(w, Data);
                    w.Flush();
                }
                bytes = ms.ToArray();
            }
            Directory.CreateDirectory(DataDir);
            string tmp = DataFile + ".tmp";
            File.WriteAllBytes(tmp, bytes);
            if (File.Exists(DataFile)) File.Replace(tmp, DataFile, null);
            else File.Move(tmp, DataFile);
            var h = Changed;
            if (h != null) h();
        }

        // ---- attachments (files are copied into the data folder) ----

        public static string PathOf(GalleryItem it)
        {
            return Path.Combine(AttachmentsDir, it.StoredName);
        }

        /// <summary>Copies a file into the data folder and returns the new item (not yet added to Data.Gallery).</summary>
        public static GalleryItem ImportFile(string sourcePath, GalleryCategory cat, string orderId)
        {
            Directory.CreateDirectory(AttachmentsDir);
            var it = new GalleryItem
            {
                FileName = Path.GetFileName(sourcePath),
                Category = cat,
                OrderId = orderId
            };
            it.StoredName = it.Id + Path.GetExtension(sourcePath);
            File.Copy(sourcePath, PathOf(it));
            return it;
        }

        public static void DeleteStoredFile(GalleryItem it)
        {
            try { File.Delete(PathOf(it)); } catch { }
        }
    }
}
