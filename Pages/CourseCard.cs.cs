namespace SeleniumWithOpenAIDemo.Pages
{
    /// <summary>
    /// DTO class to hold details extracted from
    /// each course displayed on the homepage.
    /// </summary>
    public class CourseCard
    {
        public string Name { get; set; }       // Course title
        public string Url { get; set; }        // Link to course page
        public string Author { get; set; }     // Course instructor
        public string PriceText { get; set; }  // Price (currency text)

        // Helpful when printing course data to the console
        public override string ToString()
        {
            return $"{Name} | {Author} | {PriceText} | {Url}";
        }
    }
}
