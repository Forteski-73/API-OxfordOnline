using OxfordOnline.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OxfordOnline.Models
{
    [Table("breakage_record")]
    public class BreakageRecord
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("breakage_id")]
        public uint BreakageId { get; set; }

        [Required]
        [Column("store_id")]
        [MaxLength(10)]
        public string StoreId { get; set; } = string.Empty;

        [Required]
        [Column("product_id")]
        [MaxLength(10)]
        public string ProductId { get; set; } = string.Empty;

        [Column("quantity")]
        public uint Quantity { get; set; } = 1;

        // Conjunto pires + xícara: ambos 0 (não é conjunto) ou ambos > 0 (CHECK ck_breakage_saucer_cup).
        [Column("saucer_quantity")]
        public uint SaucerQuantity { get; set; }

        [Column("cup_quantity")]
        public uint CupQuantity { get; set; }

        // Preço unitário no momento do registro. Nulo em registros antigos.
        [Column("unit_price")]
        public decimal? UnitPrice { get; set; }

        // Coluna gerada no banco (quantity * unit_price STORED): nunca atribuir.
        [Column("total_value")]
        public decimal? TotalValue { get; set; }

        [Required]
        [Column("reason")]
        [MaxLength(200)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [Column("photo_url")]
        [MaxLength(500)]
        public string PhotoUrl { get; set; } = string.Empty;

        // Coluna ENUM do banco: a conversão para texto está em AppDbContext.OnModelCreating.
        [Column("status")]
        public BreakageStatus Status { get; set; } = BreakageStatus.PENDENTE_GERENTE;

        [Column("rejection_reason")]
        [MaxLength(500)]
        public string? RejectionReason { get; set; }

        [Required]
        [Column("created_by")]
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        [Column("manager_reviewed_by")]
        [MaxLength(100)]
        public string? ManagerReviewedBy { get; set; }

        [Column("manager_reviewed_at")]
        public DateTime? ManagerReviewedAt { get; set; }

        [Column("ic_reviewed_by")]
        [MaxLength(100)]
        public string? IcReviewedBy { get; set; }

        [Column("ic_reviewed_at")]
        public DateTime? IcReviewedAt { get; set; }

        [Column("written_off_by")]
        [MaxLength(100)]
        public string? WrittenOffBy { get; set; }

        [Column("written_off_at")]
        public DateTime? WrittenOffAt { get; set; }

        // Ids (api_user.id) de quem fez cada ação. Os campos de texto acima guardam o login no
        // momento da ação e são o que o app recebe; os ids não são expostos.
        [Column("created_by_user_id")]
        public int? CreatedByUserId { get; set; }

        [Column("manager_reviewed_by_user_id")]
        public int? ManagerReviewedByUserId { get; set; }

        [Column("ic_reviewed_by_user_id")]
        public int? IcReviewedByUserId { get; set; }

        [Column("written_off_by_user_id")]
        public int? WrittenOffByUserId { get; set; }

        public ApiUser? CreatedByUser { get; set; }

        public ApiUser? ManagerReviewedByUser { get; set; }

        public ApiUser? IcReviewedByUser { get; set; }

        public ApiUser? WrittenOffByUser { get; set; }

        public Store? Store { get; set; }

        public Product? Product { get; set; }

        public List<BreakageHistory> History { get; set; } = new();
    }
}
