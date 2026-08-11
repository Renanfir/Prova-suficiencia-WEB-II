using RestAPIFurb.Aplicacao.Seguranca;

namespace RestAPIFurb.Infraestrutura.Seguranca;

public sealed class ServicoHashSenha : IServicoHashSenha
{
    public const int FatorDeTrabalho = 11;

    public string GerarHash(string senha)
    {
        if (string.IsNullOrEmpty(senha))
        {
            throw new ArgumentException("A senha nao pode ser vazia.", nameof(senha));
        }

        return BCrypt.Net.BCrypt.HashPassword(senha, FatorDeTrabalho);
    }

    public bool Verificar(string senha, string hashArmazenado)
    {
        if (string.IsNullOrWhiteSpace(senha) || string.IsNullOrWhiteSpace(hashArmazenado))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(senha, hashArmazenado);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // Hash corrompido ou em formato desconhecido no banco: tratamos como
            // credencial invalida (401) em vez de deixar estourar um 500.
            return false;
        }
    }
}
