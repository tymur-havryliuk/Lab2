using System.Collections.Generic;
using System.Xml;
using Lab2.Services.Strategies;

namespace Lab2.Services.Strategies
{
    public class SaxAnalyzerStrategy : IXmlAnalyzerStrategy
    {
        public List<Dictionary<string, string>> Search(string filePath, string attributeName, string value)
        {
            var results = new List<Dictionary<string, string>>();
            
            using (XmlReader reader = XmlReader.Create(filePath))
            {
                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.HasAttributes)
                    {
                        var attributes = new Dictionary<string, string>();
                        
                        while (reader.MoveToNextAttribute())
                        {
                            attributes[reader.LocalName] = reader.Value;
                        }

                        bool match = string.IsNullOrEmpty(attributeName) || 
                                     (attributes.ContainsKey(attributeName) && 
                                      attributes[attributeName].Contains(value ?? ""));

                        if (match)
                        {
                            results.Add(attributes);
                        }
                    }
                }
            }
            return results;
        }
    }
}