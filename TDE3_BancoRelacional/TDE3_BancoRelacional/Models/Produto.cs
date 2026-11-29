using SQLite;

namespace TDE3_BancoRelacional.Models
{
    public class Produto
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [MaxLength(100), NotNull]
        public string Nome { get; set; } = "";

        public decimal Preco { get; set; }

        public int Estoque { get; set; }

        public override string ToString() => $"{Nome} - {Preco:C} (estoque: {Estoque})";
    }
}