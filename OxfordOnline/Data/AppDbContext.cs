using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OxfordOnline.Models;
using OxfordOnline.Models.Dto;
using OxfordOnline.Models.OxfordOnline.Models;

namespace OxfordOnline.Data
{
    public class AppDbContext : DbContext
    {
        private readonly IConfiguration _configuration;
        public AppDbContext(DbContextOptions<AppDbContext> options, IConfiguration configuration)
            : base(options)
        {
            _configuration = configuration;
        }

        public DbSet<ApiUser> ApiUser { get; set; }

        public DbSet<Profile> Profile { get; set; }

        public DbSet<Menu> Menu { get; set; }

        public DbSet<ProfileMenu> ProfileMenu { get; set; }

        public DbSet<UserAccount> UserAccount { get; set; }

        public DbSet<Product> Product { get; set; }

        public DbSet<Image> Image { get; set; }

        public DbSet<Invent> Invent { get; set; }

        public DbSet<InventDim> InventDim { get; set; }

        public DbSet<Oxford> Oxford { get; set; }

        public DbSet<TaxInformation> TaxInformation { get; set; }

        public DbSet<Tag> Tag { get; set; }

        public DbSet<ProductBrand> ProductBrand { get; set; }

        public DbSet<ProductLine> ProductLine { get; set; }

        public DbSet<ProductFamily> ProductFamily { get; set; }

        public DbSet<ProductDecoration> ProductDecoration { get; set; }

        public DbSet<ProductAttributeMap> ProductAttributeMap { get; set; }

        public DbSet<Pallet> Pallet { get; set; }

        public DbSet<PalletImage> PalletImage { get; set; }

        public DbSet<PalletItem> PalletItem { get; set; }

        public DbSet<PalletLoadHead> PalletLoadHead { get; set; }

        public DbSet<Models.PalletLoadLine> PalletLoadLine { get; set; }

        public DbSet<PalletInvoice> PalletInvoice { get; set; } = null!;

        public DbSet<Models.InventoryGuid> InventoryGuid { get; set; }

        public DbSet<Models.Inventory> Inventory { get; set; }

        public DbSet<Models.InventoryRecord> InventoryRecord { get; set; }

        public DbSet<Models.InventoryMask> InventoryMask { get; set; }

        public DbSet<Models.InventoryHeader> InventoryHeader { get; set; }

        public DbSet<PalletGroup> ProductPack { get; set; }

        public DbSet<PalletGroupImage> ProductPackImage { get; set; }

        public DbSet<PalletGroupItem> ProductPackItem { get; set; }

        public DbSet<ProductBom> ProductBom { get; set; }

        public DbSet<ProductPackingBomAx> ProductPackingBomAx { get; set; }

        public DbSet<ProductPackingBom> ProductPackingBom { get; set; }

        public DbSet<TvDevice> TvDevice { get; set; }

        public DbSet<Device> Device { get; set; }

        public DbSet<Video> Videos { get; set; }
        public DbSet<VideoCategory> VideoCategories { get; set; }

        public DbSet<InventSum> InventSum { get; set; }
        public DbSet<InventLocation> InventLocation { get; set; }

        public DbSet<BreakageRecord> BreakageRecord { get; set; }

        public DbSet<BreakageHistory> BreakageHistory { get; set; }

        public DbSet<Store> Store { get; set; }

        public DbSet<UserStore> UserStore { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                var connectionString = _configuration.GetConnectionString("DefaultConnection");

                optionsBuilder.UseMySql(connectionString,
                    ServerVersion.AutoDetect(connectionString)); // Detecta a versão do banco automaticamente
            }
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Chave primária composta para a tabela profile_menus
            modelBuilder.Entity<ProfileMenu>().HasKey(pm => new { pm.ProfileId, pm.MenuId });

            // Define a Chave Primária Composta (PalletId + ProductId)
            modelBuilder.Entity<PalletItem>().HasKey(pi => new { pi.PalletId, pi.ProductId });

            // Define Explicitamente a Relação de Chave Estrangeira com Product
            // Isso garante que o EF Core saiba como buscar o Product.
            modelBuilder.Entity<PalletItem>()
                .HasOne(pi => pi.Product) // A propriedade de navegação PalletItem.Product
                .WithMany()
                .HasForeignKey(pi => pi.ProductId); // Usando PalletItem.ProductId como FK

            // Chave primária composta para PalletLoadLine
            modelBuilder.Entity<Models.PalletLoadLine>().HasKey(pll => new { pll.LoadId, pll.PalletId });

            modelBuilder.Entity<Models.PalletLoadLine>()
                .HasOne(pll => pll.Pallet)
                .WithMany()
                .HasForeignKey(pll => pll.PalletId);

            // Chave Estrangeira de ProductPack com Product
            modelBuilder.Entity<PalletGroupImage>().HasKey(p => new { p.PackId, p.PackSequence });

            modelBuilder.Entity<PalletGroupItem>().HasKey(p => new { p.PackId, p.PackProductId });

            // Mapeamento da Chave Primária Composta do InventSum
            modelBuilder.Entity<InventSum>().HasKey(x => new { x.ProductId, x.InventLocationId });

            // ===== Quebras (banco migrado por script SQL; o EF só mapeia, não cria) =====
            modelBuilder.Entity<UserStore>(e =>
            {
                e.HasKey(us => new { us.UserId, us.StoreId });

                e.HasOne(us => us.User).WithMany().HasForeignKey(us => us.UserId)
                    .HasConstraintName("fk_user_store_user")
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(us => us.Store).WithMany().HasForeignKey(us => us.StoreId)
                    .HasConstraintName("fk_user_store_store")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<BreakageRecord>(e =>
            {
                // As colunas status/event são ENUM no banco: grava o nome do valor, não o índice numérico.
                e.Property(b => b.Status).HasConversion<string>();

                e.Property(b => b.UnitPrice).HasPrecision(15, 2);

                // Coluna gerada no banco: o EF nunca a envia em INSERT/UPDATE.
                e.Property(b => b.TotalValue)
                    .HasPrecision(17, 2)
                    .HasComputedColumnSql("`quantity` * `unit_price`", stored: true);

                e.HasOne(b => b.Store).WithMany().HasForeignKey(b => b.StoreId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.Product).WithMany().HasForeignKey(b => b.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(b => b.History).WithOne().HasForeignKey(h => h.BreakageId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Quatro FKs para api_user: cada uma explícita, para o EF não inferir colunas.
                e.HasOne(b => b.CreatedByUser).WithMany()
                    .HasForeignKey(b => b.CreatedByUserId)
                    .HasConstraintName("fk_breakage_created_by_user")
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.ManagerReviewedByUser).WithMany()
                    .HasForeignKey(b => b.ManagerReviewedByUserId)
                    .HasConstraintName("fk_breakage_manager_by_user")
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.IcReviewedByUser).WithMany()
                    .HasForeignKey(b => b.IcReviewedByUserId)
                    .HasConstraintName("fk_breakage_ic_by_user")
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.WrittenOffByUser).WithMany()
                    .HasForeignKey(b => b.WrittenOffByUserId)
                    .HasConstraintName("fk_breakage_written_off_by_user")
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BreakageHistory>(e =>
            {
                e.Property(h => h.Event).HasConversion<string>();

                e.HasOne(h => h.CreatedByUser).WithMany()
                    .HasForeignKey(h => h.CreatedByUserId)
                    .HasConstraintName("fk_history_created_by_user")
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
