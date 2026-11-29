using SQLite;

namespace TDE3_BancoRelacional.Models
{
    public class ItemCompra
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int CompraId { get; set; }

        [Indexed]
        public int ProdutoId { get; set; }

        public int Quantidade { get; set; }

        public decimal PrecoUnitario { get; set; }
    }
}