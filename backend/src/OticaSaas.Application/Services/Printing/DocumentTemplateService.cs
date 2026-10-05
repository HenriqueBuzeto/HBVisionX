using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;

namespace OticaSaas.Application.Services.Printing;

public sealed class DocumentTemplateService : IDocumentTemplateService
{
    public string GenerateXmlTemplate(string templateType, object data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        var serializer = new XmlSerializer(data.GetType());
        using var sw = new StringWriterWithUtf8Encoding();
        serializer.Serialize(sw, data);
        return sw.ToString();
    }

    private class StringWriterWithUtf8Encoding : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}
