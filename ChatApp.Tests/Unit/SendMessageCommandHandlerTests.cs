namespace ChatApp.Tests.Unit
{
    public static class SendMessageCommandHandlerTests
    {
        public static bool IsStockCommand(string content)
        {
            return content.StartsWith("/stock=", StringComparison.OrdinalIgnoreCase);
        }

        public static string ExtractStockCode(string content)
        {
            if (!IsStockCommand(content))
                return string.Empty;

            var parts = content.Split('=', 2);
            return parts.Length == 2 ? parts[1].Trim() : string.Empty;
        }
    }
}