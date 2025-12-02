using System.Collections.Generic;

namespace Lab2.Services.Strategies
{
    public interface IXmlAnalyzerStrategy
    {
        // Повертаємо список словників (динамічний об'єкт)
        List<Dictionary<string, string>> Search(string filePath, string attributeName, string value);
    }
}