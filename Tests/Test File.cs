using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using SeleniumWithOpenAIDemo.Pages;
using System;
using Xunit;

namespace SeleniumWithOpenAIDemo.Tests
{
    public class HomePageTests
    {
        [Fact]
        public void Verify_HomePage_Loads_And_Courses_Appear()
        {
            // Create Chrome browser instance
            IWebDriver driver = new ChromeDriver();

            // Maximize browser window for better visibility & stability
            driver.Manage().Window.Maximize();

            try
            {
                // Create POM object for homepage
                var home = new HomePage(driver);

                // ---- STEP 1: OPEN THE PAGE ----
                home.Open();

                // ---- STEP 2: VERIFY TITLE ----
                Assert.Contains("Rahul Shetty Academy",
                    home.GetPageTitle(),
                    StringComparison.OrdinalIgnoreCase);

                // ---- STEP 3: VERIFY LOGO ----
                Assert.True(home.IsLogoVisible(), "Logo should be visible on home page");

                // ---- STEP 4: VERIFY HERO SECTION ----
                Assert.True(home.IsHeroVisible(), "Hero slider image should appear");

                // ---- STEP 5: READ SALES BANNER TEXT ----
                // Not a strict assertion because data varies by weekend/day
                var banner = home.GetSalesBannerText();
                Assert.NotNull(banner);

                // ---- STEP 6: WAIT FOR COURSES (AJAX LOADED) ----
                var courses = home.WaitForCoursesToLoad(minExpected: 1);
                Assert.True(courses.Count >= 1, "Course cards were not loaded!");

                // ---- STEP 7: PARSE COURSE CARDS ----
                var courseCards = home.GetCourseCards(limit: 5);
                Assert.True(courseCards.Count > 0, "Failed to read course cards");

                // ---- STEP 8: PRINT COURSE DETAILS ----
                foreach (var card in courseCards)
                {
                    Console.WriteLine(card); // Calls CourseCard.ToString()
                    Assert.False(string.IsNullOrWhiteSpace(card.Name),
                        "Course name should not be empty");
                }
            }
            finally
            {
                // Close browser even if test fails
                driver.Quit();
            }
        }
    }
}
