using SQLite;

namespace TDE3_BancoRelacional.Models
{
    public class Compra
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int ClienteId { get; set; }

        public DateTime Data { get; set; } = DateTime.Now;
    }
}