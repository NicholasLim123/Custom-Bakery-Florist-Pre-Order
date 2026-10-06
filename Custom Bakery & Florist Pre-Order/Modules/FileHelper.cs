namespace Custom_Bakery___Florist_Pre_Order.Modules
{
    // extensions are similar to Lua "self". In the first parameter of the method, you can see "this [dataType] [varName]", the "this" indicates self, so the given data type can access the method

    public static class FileExtensions { }

    // extends IFormFile
    public static class FileObjectExtensions
    {
        // (in bytes) returns true if the given file size is within the given range
        public static bool IsFileSize(
            this IFormFile file,
            long min = -1,
            long max = -1
            ) => (min < 0 || file.Length >= min) && (max < 0 || file.Length <= max);

        // returns true if content types contain any of the given
        public static bool ContentTypeContainsAny(this IFormFile file, params string[] content_types)
        {
            return content_types.Contains(file.ContentType);
        }
    }

    // extends string
    public static class FileNameExtensions
    {
        // returns the extension of given name, e.g: .png, .txt, etc
        public static string GetExtension(this string file_name, bool trim_dot = false)
        {
            string extension = Path.GetExtension(file_name);
            return trim_dot ? extension.TrimStart('.') : extension;
        }
    }

    // extends bytes related stuff
    public static class FileSizeExtensions
    {
        public static long KBToBytes(this int value) => value * 1024L;
        public static long MBToBytes(this int value) => value * 1024L * 1024L;
        public static long GBToBytes(this int value) => value * 1024L * 1024L * 1024L;

        // returns a format
        public static string ToFileSize(this long bytes, int decimals = 2)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB", "PB" };

            double size = bytes;
            int unitIndex = 0;

            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{Math.Round(size, decimals)} {units[unitIndex]}";
        }

        // separates the string given from ToFileSize(), e.g: "2 KB" = (2, "KB")
        public static (double Size, string Unit) SeparateFileSize(long bytes, int decimals = 2)
        {
            string[] format = bytes.ToFileSize(decimals).Split(" ");
            return (double.Parse(format[0]), format[1]);
        }
    }
}
