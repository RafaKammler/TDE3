using SQLite;

namespace TDE3_BancoRelacional.Models
{
    public class Cliente
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [MaxLength(100), NotNull]
        public string Nome { get; set; } = "";

        [MaxLength(120), NotNull]
        public string Email { get; set; } = "";

        [MaxLength(15)]
        public string Telefone { get; set; } = "";

        public override string ToString() => Nome;
    }
}