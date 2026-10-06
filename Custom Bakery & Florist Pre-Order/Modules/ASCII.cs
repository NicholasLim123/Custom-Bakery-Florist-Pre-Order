namespace Custom_Bakery___Florist_Pre_Order.Modules
{
    public static class ASCII
    {
        public static string Generate(int max = 7, params (int min, int max)[] ascii_codes)
        {
            if (ascii_codes.Length == 0) ascii_codes = [
                (48, 57),
                (65, 90),
                (97, 122),
            ];

            Random rand = new Random();

            string a = "";
            for (int i = 0; i < max; i++)
            {
                var codes = ascii_codes[rand.Next(0, ascii_codes.Length)];

                int code = rand.Next(codes.min, codes.max);
                a += (char)code;
            }

            return a;
        }
    }
}
