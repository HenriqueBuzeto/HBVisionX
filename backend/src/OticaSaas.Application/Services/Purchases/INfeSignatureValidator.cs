using System.Xml.Linq;

namespace OticaSaas.Application.Services.Purchases
{
    public interface INfeSignatureValidator
    {
        string ValidateSignature(XDocument doc);
    }
}
