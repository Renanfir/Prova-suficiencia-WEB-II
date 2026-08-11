namespace RestAPIFurb.Aplicacao.Seguranca;

public interface IServicoHashSenha
{
    string GerarHash(string senha);

    bool Verificar(string senha, string hashArmazenado);
}
