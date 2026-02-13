using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SeleniumWithOpenAIDemo.Pages
{
    public class HomePage
    {
        private readonly IWebDriver driver;          // Browser driver (Chrome, Firefox, etc.)
        private readonly WebDriverWait wait;         // Explicit wait helper for dynamic elements

        public HomePage(IWebDriver driver)
        {
            this.driver = driver;
            // WebDriverWait with 15 sec timeout to wait for visible elements
            this.wait = new WebDriverWait(driver, TimeSpan.FromSeconds(15));
        }

        // ------------------------------
        // ELEMENT LOCATORS (POM STYLE)
        // ------------------------------

        // Logo at the top-left
        private IWebElement Logo =>
            driver.FindElement(By.CssSelector("a.logo img[src*='rs_logo.png']"));

        // Register button in the top-right
        private IWebElement RegisterButton =>
            driver.FindElement(By.CssSelector("a.theme-btn[href*='sign_up']"));

        // Login link (top-right)
        private IWebElement LoginButton =>
            driver.FindElement(By.CssSelector("a.register-btn[href*='sign_in']"));

        // Navigation link to Courses page
        private IWebElement CoursesNav =>
            driver.FindElement(By.CssSelector("a[href*='courses']"));

        // Sales banner countdown text
        private IWebElement SalesEndsIn =>
            driver.FindElement(By.Id("salesEndsIn"));

        // Hero/Slider image at the top of the page
        private IWebElement HeroImage =>
            driver.FindElement(By.CssSelector("img[alt='First slide'], img[src*='qa_slide_new.png']"));

        // Dynamic course card container (AJAX loaded)
        private IReadOnlyCollection<IWebElement> CourseBlocks =>
            driver.FindElements(By.CssSelector("#courses-block .courses-block"));


        // ------------------------------
        // PAGE ACTIONS
        // ------------------------------

        public void Open()
        {
            // Navigate browser to the home page
            driver.Navigate().GoToUrl("http://www.rahulshettyacademy.com/");
        }

        // Get the browser's title text
        public string GetPageTitle() => driver.Title;

        // Check if the logo is visible on the page
        public bool IsLogoVisible()
        {
            try
            {
                // If a cookie/consent overlay is blocking elements, try to dismiss common selectors first.
                var cookieSelectors = new[]
                {
                    "button#cookie_action_close_header",
                    "button[aria-label='dismiss cookie']",
                    "button.cookie-consent-accept",
                    "button.accept-cookie",
                    ".cookie-consent button"
                };

                foreach (var cs in cookieSelectors)
                {
                    try
                    {
                        var candidates = driver.FindElements(By.CssSelector(cs));
                        if (candidates.Count > 0 && candidates[0].Displayed)
                        {
                            try { candidates[0].Click(); } catch { /* best-effort only */ }
                        }
                    }
                    catch { /* ignore and continue */ }
                }

                // Try multiple, more-robust selectors in case the site markup changed
                var logoSelectors = new[]
                {
                    "a.logo img[src*='rs_logo.png']",
                    "header a img.logo",
                    "img[alt*='Rahul']",
                    "img[alt*='Rahul Shetty']",
                    "img[src*='logo']"
                };

                foreach (var sel in logoSelectors)
                {
                    try
                    {
                        wait.Until(ExpectedConditions.ElementIsVisible(By.CssSelector(sel)));
                        var el = driver.FindElement(By.CssSelector(sel));
                        if (el != null && el.Displayed)
                            return true;
                    }
                    catch
                    {
                        // If this selector didn't match / timeout, try next selector
                    }
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        // Check if the hero image is visible
        public bool IsHeroVisible()
        {
            try
            {
                wait.Until(ExpectedConditions.ElementIsVisible(
                    By.CssSelector("img[alt='First slide'], img[src*='qa_slide_new.png']")));
                return HeroImage.Displayed;
            }
            catch
            {
                return false;
            }
        }

        // Read the text from the sales banner (text changes dynamically)
        public string GetSalesBannerText()
        {
            try
            {
                return SalesEndsIn.Text;
            }
            catch
            {
                return "";
            }
        }

        // Wait for AJAX-loaded course cards to appear
        public IReadOnlyCollection<IWebElement> WaitForCoursesToLoad(int minExpected = 1)
        {
            // Wait until course count >= minExpected
            wait.Until(_ =>
            {
                var courses = CourseBlocks;
                return courses.Count >= minExpected;
            });

            return CourseBlocks;
        }

        // Extract meaningful data from each course card
        public List<CourseCard> GetCourseCards(int limit = 10)
        {
            var results = new List<CourseCard>();

            // Iterate over course blocks, take only top N (limit)
            foreach (var block in CourseBlocks.Take(limit))
            {
                try
                {
                    // Course title link
                    var titleEl = block.FindElement(
                        By.CssSelector(".inner-box .lower-content .upper-box h2 a"));

                    // Author (optional)
                    var authorEl = block.FindElements(
                        By.CssSelector(".inner-box .lower-content .upper-box .author"))
                        .FirstOrDefault();

                    // Price data (may include Rupee + Dollar)
                    var priceEl = block.FindElements(
                        By.CssSelector(".lower-box .post-meta"))
                        .FirstOrDefault();

                    // Add to result list as a DTO object
                    results.Add(new CourseCard
                    {
                        Name = titleEl.Text.Trim(),
                        Url = titleEl.GetAttribute("href"),
                        Author = authorEl?.Text?.Trim(),
                        PriceText = priceEl?.Text?.Trim()
                    });
                }
                catch
                {
                    // If any course fails to parse, skip it
                }
            }
            return results;
        }
    }
}
