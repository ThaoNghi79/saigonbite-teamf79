namespace SaigonBite.Common
{
    public static class Lang
    {
        private static bool english;

        public static event Action? Changed;

        public static bool English
        {
            get => english;
            set
            {
                if (english == value)
                {
                    return;
                }

                english = value;
                Changed?.Invoke();
            }
        }

        public static string T(string vietnamese, string englishText)
        {
            return english ? englishText : vietnamese;
        }
    }
}
