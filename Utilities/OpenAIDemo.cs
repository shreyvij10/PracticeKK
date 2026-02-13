using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenAI.Chat;

namespace SeleniumWithOpenAIDemo.Utilities
{
    /// <summary>
    /// Minimal wrapper around OpenAI ChatClient to verify POM locators against HTML.
    /// Keeps the same method names/signatures you requested, but:
    ///  - sends a strict prompt asking ONLY for 'True' or 'False'
    ///  - trims very long inputs to avoid token overflows
    ///  - returns the raw assistant text (caller may parse it)
    /// </summary>
    public class ForOpenAI
    {
        // Replace with your key or prefer setting OPENAI_API_KEY in environment and pass it in at runtime.
        private static readonly string apiKey =
    Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY environment variable not set.");


        /// <summary>
        /// Read a POM file from the Pages folder under project root (example: "HomePage.cs").
        /// </summary>
        public static string ReadPageObjectModelPage(string pageName)
        {
            var currentDirectory = Directory.GetCurrentDirectory();

            // Try to locate project root from typical bin/... layout
            var projectRoot = Directory.GetParent(currentDirectory)?
                .Parent?
                .Parent?
                .FullName ?? currentDirectory;

            var pagePath = Path.Combine(projectRoot, "Pages", pageName);

            if (!File.Exists(pagePath))
                throw new FileNotFoundException($"POM file not found: {pagePath}");

            var pageContent = File.ReadAllText(pagePath);
            return pageContent;
        }

        /// <summary>
        /// Verify POM locators against HTML by asking the model.
        /// The model is instructed to reply with ONLY 'True' or 'False'.
        /// Returns assistant text (usually "True" or "False", possibly with small variations).
        /// </summary>
        public static async Task<string> VerifyPageLocatorFromAiAsync(string pomFileContent, string htmlPageSource)
        {
            if (string.IsNullOrWhiteSpace(pomFileContent)) throw new ArgumentNullException(nameof(pomFileContent));
            if (string.IsNullOrWhiteSpace(htmlPageSource)) throw new ArgumentNullException(nameof(htmlPageSource));

            // Safety: trim very large inputs to keep token usage reasonable.
            // If you need full content, remove/trust this trimming.
            const int MaxPomChars = 80_000;
            const int MaxHtmlChars = 120_000;
            string pomTrimmed = pomFileContent.Length > MaxPomChars ? pomFileContent.Substring(0, MaxPomChars) + "...(truncated)" : pomFileContent;
            string htmlTrimmed = htmlPageSource.Length > MaxHtmlChars ? htmlPageSource.Substring(0, MaxHtmlChars) + "...(truncated)" : htmlPageSource;

            // Build a strict prompt. System message enforces single-token True/False reply.
            var systemInstruction = new StringBuilder();
            systemInstruction.AppendLine("You are a strict verifier. Compare the locators in the provided Selenium POM (C#) with the provided HTML.");
            systemInstruction.AppendLine("Return exactly one token ONLY: either True or False (no extra text).");
            systemInstruction.AppendLine("Return True only if every primary locator in the POM (By.CssSelector, By.Id, By.Name, By.LinkText, By.XPath) matches at least one element in the HTML.");
            systemInstruction.AppendLine("Return False if any such locator cannot be matched.");
            string systemMsg = systemInstruction.ToString();

            // Compose user message containing the POM and the page source (trimmed)
            var userBuilder = new StringBuilder();
            userBuilder.AppendLine("=== POM (C#) ===");
            userBuilder.AppendLine(pomTrimmed);
            userBuilder.AppendLine("=== END POM ===");
            userBuilder.AppendLine();
            userBuilder.AppendLine("=== PAGE SOURCE (HTML) ===");
            userBuilder.AppendLine(htmlTrimmed);
            userBuilder.AppendLine("=== END PAGE SOURCE ===");
            userBuilder.AppendLine();
            userBuilder.AppendLine("Respond ONLY with 'True' or 'False'.");

            string userMessage = userBuilder.ToString();

            // Create the chat client (your snippet used `ChatClient client = new(model: ..., apiKey);`)
            // This relies on the OpenAI.Chat SDK available in your environment as in your example.
            ChatClient client = new(model: "gpt-4o-mini", apiKey);

            // Send chat completion request. The SDK method names vary by package; your original used CompleteChatAsync(string).
            // Keep formatting compact: pass system + user messages concatenated into the single chat call if SDK expects string.
            // If your SDK supports structured messages, you can pass them instead (the snippet uses a single string).
            var chatMessage = $"{systemMsg}\n\n{userMessage}";

            // Call the SDK (await response)
            ChatCompletion completion;
            try
            {
                completion = await client.CompleteChatAsync(chatMessage);
            }
            catch (Exception ex)
            {
                // Return the exception message so caller can log/inspect
                return $"ERROR: Exception calling OpenAI: {ex.Message}";
            }

            // Extract assistant message text (safe access)
            var assistantText = completion?.Content?.FirstOrDefault()?.Text?.Trim();

            if (string.IsNullOrWhiteSpace(assistantText))
            {
                return "ERROR: No response from model.";
            }

            // The model was instructed to respond with only True/False.
            // For convenience, normalize common variants and return the assistant text as-is.
            // Caller may interpret assistantText (e.g., compare to "True", case-insensitive).
            return assistantText;
        }
    }
}
