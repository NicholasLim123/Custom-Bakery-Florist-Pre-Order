namespace Custom_Bakery___Florist_Pre_Order.Modules
{
    public class AssetManager
    {
        private readonly string root = "storage";
        public IWebHostEnvironment WebHost;

        public AssetManager(IWebHostEnvironment web_host)
        {
            WebHost = web_host;
        }

        // combines path with the set root directory
        public string CombinePath(params string[] paths)
        {
            string[] combined = [WebHost.WebRootPath, root, .. paths];
            return Path.Combine(combined);
        }

        // for files
        public bool HasFile(string? path)
        {
            return System.IO.File.Exists(path);
        }
        public void DeleteFile(string path) => System.IO.File.Delete(path);

        // for containers (folder)
        public bool HasDirectory(string? path)
        {
            return System.IO.Directory.Exists(path);
        }
        public void DeleteDirectory(string path) => System.IO.Directory.Delete(path);
    }
}
