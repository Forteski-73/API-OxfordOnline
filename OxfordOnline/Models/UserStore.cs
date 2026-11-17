using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OxfordOnline.Models
{
    // Lojas de Estoquista/Gerente. Chave composta (user_id, store_id) em AppDbContext.
    [Table("user_store")]
    public class UserStore
    {
        // FK para api_user.id
        [Column("user_id")]
        public int UserId { get; set; }

        [Column("store_id")]
        [MaxLength(10)]
        public string StoreId { get; set; } = string.Empty;

        public ApiUser? User { get; set; }

        public Store? Store { get; set; }
    }
}
