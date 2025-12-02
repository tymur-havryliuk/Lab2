using System.Collections.Generic;
using System.Xml;

namespace Lab2.Services.Strategies
{
    public class DomAnalyzerStrategy : IXmlAnalyzerStrategy
    {
        public List<Dictionary<string, string>> Search(string filePath, string attributeName, string value)
        {
            var results = new List<Dictionary<string, string>>();
            XmlDocument doc = new XmlDocument();
            doc.Load(filePath);

            // Беремо всі дочірні елементи кореневого вузла
            if (doc.DocumentElement == null) return results;

            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element) continue;

                var attributes = new Dictionary<string, string>();
                if (node.Attributes != null)
                {
                    foreach (XmlAttribute attr in node.Attributes)
                    {
                        attributes[attr.Name] = attr.Value;
                    }
                }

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