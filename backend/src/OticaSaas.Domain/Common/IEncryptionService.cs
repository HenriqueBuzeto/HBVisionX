namespace OticaSaas.Domain.Common;

public interface IEncryptionService
{
    string? Encrypt(string? plainText);
    string? Decrypt(string? cipherText);
    string? HashNormalized(string? value);
    string? MaskCpf(string? cpf);
    string? MaskEmail(string? email);
    string? MaskPhone(string? phone);
}
