using OxfordOnline.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OxfordOnline.Models
{
    [Table("breakage_history")]
    public class BreakageHistory
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("history_id")]
        public uint HistoryId { get; set; }

        [Column("breakage_id")]
        public uint BreakageId { get; set; }

        // Coluna ENUM do banco: a conversão para texto está em AppDbContext.OnModelCreating.
        [Column("event")]
        public BreakageEvent Event { get; set; }

        [Column("field_name")]
        [MaxLength(50)]
        public string? FieldName { get; set; }

        [Column("old_value")]
        [MaxLength(500)]
        public string? OldValue { get; set; }

        [Column("new_value")]
        [MaxLength(500)]
        public string? NewValue { get; set; }

        [Column("justification")]
        [MaxLength(500)]
        public string? Justification { get; set; }

        [Required]
        [Column("created_by")]
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;

        // api_user.id de quem gerou o evento (não exposto ao app).
        [Column("created_by_user_id")]
        public int? CreatedByUserId { get; set; }

        public ApiUser? CreatedByUser { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}
