namespace RestAPIFurb.Dominio.Entidades;

public static class PerfisUsuario
{
    public const string Administrador = "ADMINISTRADOR";

    public const string Operador = "OPERADOR";

    public const string ExpressaoRegularPerfilValido = "^(ADMINISTRADOR|OPERADOR)$";

    public static bool EhValido(string? perfil) =>
        perfil is Administrador or Operador;
}
