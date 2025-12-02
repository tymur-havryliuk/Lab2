using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Lab2.Services.Strategies
{
    public class LinqAnalyzerStrategy : IXmlAnalyzerStrategy
    {
        public List<Dictionary<string, string>> Search(string filePath, string attributeName, string value)
        {
            var results = new List<Dictionary<string, string>>();
            XDocument doc = XDocument.Load(filePath);

            if (doc.Root == null) return results;

            foreach (var element in doc.Root.Elements())
            {
                var attributes = element.Attributes()
                    .ToDictionary(a => a.Name.LocalName, a => a.Value);

                bool match = string.IsNullOrEmpty(attributeName) || 
                             (attributes.ContainsKey(attributeName) && 
                              attributes[attributeName].Contains(value ?? ""));

                if (match)
                {
                    results.Add(attributes);
                }
            }

            return results;
        }
    }
}