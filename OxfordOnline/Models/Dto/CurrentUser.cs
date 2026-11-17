namespace OxfordOnline.Models.Dto
{
    /// <summary>Usuário autenticado: api_user.id e api_user.user (login do token).</summary>
    public sealed record CurrentUser(int Id, string Login);
}
