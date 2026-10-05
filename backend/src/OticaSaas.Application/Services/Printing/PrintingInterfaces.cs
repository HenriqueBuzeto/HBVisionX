namespace OticaSaas.Application.Services.Printing;

public interface IDocumentTemplateService
{
    string GenerateXmlTemplate(string templateType, object data);
}

public interface IDocumentRenderer
{
    string RenderToHtml(string xmlContent, string format);
    byte[] RenderToEscPos(string xmlContent, string format);
}
