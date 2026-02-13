using System;
using System.IO;
using System.Threading.Tasks;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using Xunit;
using SeleniumWithOpenAIDemo.Utilities; // adjust namespace if different

namespace SeleniumWithOpenAIDemo.Tests
{
    public class ForOpenAI_VerifyPOM_Tests
    {
        /// <summary>
        /// This async test:
        ///  - reads Pages/HomePage.cs with ForOpenAI.ReadPageObjectModelPage
        ///  - opens the real site with Selenium, grabs driver.PageSource (rendered DOM)
        ///  - calls ForOpenAI.VerifyPageLocatorFromAiAsync(pomContent, pageSource)
        ///  - parses AI reply and asserts True
        /// </summary>
        [Fact]
        public async Task HomePage_Pom_Locators_ShouldMatch_LivePage_ByOpenAI()
        {
            // 1) Read POM content (adjust file name if your page class name differs)
            string pomFileName = "HomePage.cs";
            string pomContent = ForOpenAI.ReadPageObjectModelPage(pomFileName);

            // 2) Launch browser and navigate to the live page
            IWebDriver driver = new ChromeDriver();
            try
            {
                // Maximize to reduce mobile view differences (optional)
                driver.Manage().Window.Maximize();

                // Navigate to the home page (use http or https as needed)
                driver.Navigate().GoToUrl("https://www.rahulshettyacademy.com/");

                // Wait a little for client-side JS to render dynamic content (better: use explicit waits)
                // You can replace this with WebDriverWait checks specific to your page
                await Task.Delay(TimeSpan.FromSeconds(2));

                // 3) Grab the rendered page HTML
                string liveHtml = driver.PageSource;

                // 4) Call OpenAI wrapper to verify POM locators vs HTML
                // This returns assistant raw text (expected "True" or "False")
                string aiReply = await ForOpenAI.VerifyPageLocatorFromAiAsync(pomContent, liveHtml);

                // 5) Normalize AI reply and interpret as boolean
                string normalized = (aiReply ?? string.Empty).Trim().Trim('"', '\'').ToLowerInvariant();

                bool aiSaysTrue = normalized.StartsWith("true");

                // 6) Assert: fail test if AI says False (or ambiguous)
                Assert.True(aiSaysTrue, $"OpenAI verification failed or returned non-True. Raw AI reply: '{aiReply}'");
            }
            finally
            {
                // Always quit browser to free resources
                try { driver.Quit(); } catch { /* ignore cleanup errors */ }
            }
        }
    }
}
