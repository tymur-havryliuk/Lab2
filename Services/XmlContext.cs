using System.Collections.Generic;
using Lab2.Services.Strategies;

namespace Lab2.Services
{
    public class XmlContext
    {
        private IXmlAnalyzerStrategy _strategy;

        public XmlContext(IXmlAnalyzerStrategy strategy)
        {
            _strategy = strategy;
        }

        public void SetStrategy(IXmlAnalyzerStrategy strategy)
        {
            _strategy = strategy;
        }

        public List<Dictionary<string, string>> ExecuteSearch(string filePath, string attributeName, string value)
        {
            return _strategy.Search(filePath, attributeName, value);
        }
    }
}