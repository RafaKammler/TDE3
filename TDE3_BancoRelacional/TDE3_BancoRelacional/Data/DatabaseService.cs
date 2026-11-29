using SQLite;
using TDE3_BancoRelacional.Models;

namespace TDE3_BancoRelacional.Data
{
    public class DatabaseService
    {
        private Task<SQLiteAsyncConnection>? _init;

        private Task<SQLiteAsyncConnection> GetConnAsync() => _init ??= CriarAsync();

        private static async Task<SQLiteAsyncConnection> CriarAsync()
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "tde3_banco.db3");
            var conn = new SQLiteAsyncConnection(path,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            await conn.CreateTableAsync<Cliente>();
            await conn.CreateTableAsync<Produto>();
            await conn.CreateTableAsync<Compra>();
            await conn.CreateTableAsync<ItemCompra>();
            return conn;
        }

        // ===================== CLIENTE =====================
        public async Task<List<Cliente>> GetClientesAsync()
        {
            var c = await GetConnAsync();
            return await c.Table<Cliente>().OrderBy(x => x.Nome).ToListAsync();
        }

        public async Task SalvarClienteAsync(Cliente cliente)
        {
            var c = await GetConnAsync();
            if (cliente.Id == 0) await c.InsertAsync(cliente);
            else await c.UpdateAsync(cliente);
        }

        public async Task<bool> EmailExisteAsync(string email, int ignorarId)
        {
            var c = await GetConnAsync();
            var n = await c.Table<Cliente>()
                .Where(x => x.Email == email && x.Id != ignorarId).CountAsync();
            return n > 0;
        }

        public async Task<bool> ClienteTemComprasAsync(int clienteId)
        {
            var c = await GetConnAsync();
            return await c.Table<Compra>().Where(x => x.ClienteId == clienteId).CountAsync() > 0;
        }

        public async Task ExcluirClienteAsync(Cliente cliente)
        {
            var c = await GetConnAsync();
            await c.DeleteAsync(cliente);
        }

        // ===================== PRODUTO =====================
        public async Task<List<Produto>> GetProdutosAsync()
        {
            var c = await GetConnAsync();
            return await c.Table<Produto>().OrderBy(x => x.Nome).ToListAsync();
        }

        public async Task SalvarProdutoAsync(Produto produto)
        {
            var c = await GetConnAsync();
            if (produto.Id == 0) await c.InsertAsync(produto);
            else await c.UpdateAsync(produto);
        }

        public async Task<bool> ProdutoEmUsoAsync(int produtoId)
        {
            var c = await GetConnAsync();
            return await c.Table<ItemCompra>().Where(x => x.ProdutoId == produtoId).CountAsync() > 0;
        }

        public async Task ExcluirProdutoAsync(Produto produto)
        {
            var c = await GetConnAsync();
            await c.DeleteAsync(produto);
        }

        // ===================== COMPRA + ITENS =====================
        public async Task<List<CompraResumo>> GetComprasAsync()
        {
            var c = await GetConnAsync();
            var compras = await c.Table<Compra>().OrderByDescending(x => x.Data).ToListAsync();
            var clientes = await c.Table<Cliente>().ToListAsync();
            var itens = await c.Table<ItemCompra>().ToListAsync();

            return compras.Select(x => new CompraResumo
            {
                Id = x.Id,
                ClienteId = x.ClienteId,
                ClienteNome = clientes.FirstOrDefault(cl => cl.Id == x.ClienteId)?.Nome ?? "(removido)",
                Data = x.Data,
                Total = itens.Where(i => i.CompraId == x.Id).Sum(i => i.Quantidade * i.PrecoUnitario)
            }).ToList();
        }

        public async Task<List<ItemCarrinho>> GetItensAsync(int compraId)
        {
            var c = await GetConnAsync();
            var itens = await c.Table<ItemCompra>().Where(i => i.CompraId == compraId).ToListAsync();
            var produtos = await c.Table<Produto>().ToListAsync();

            return itens.Select(i => new ItemCarrinho
            {
                ProdutoId = i.ProdutoId,
                ProdutoNome = produtos.FirstOrDefault(p => p.Id == i.ProdutoId)?.Nome ?? "(removido)",
                Quantidade = i.Quantidade,
                PrecoUnitario = i.PrecoUnitario
            }).ToList();
        }

        /// Insere ou atualiza a compra e seus itens em uma única transação,
        /// devolvendo o estoque antigo e baixando o novo.
        public async Task SalvarCompraAsync(Compra compra, List<ItemCarrinho> itens)
        {
            var c = await GetConnAsync();
            await c.RunInTransactionAsync(tran =>
            {
                if (compra.Id != 0)
                {
                    var antigos = tran.Table<ItemCompra>().Where(i => i.CompraId == compra.Id).ToList();
                    foreach (var a in antigos)
                    {
                        var p = tran.Find<Produto>(a.ProdutoId);
                        if (p != null) { p.Estoque += a.Quantidade; tran.Update(p); }
                        tran.Delete(a);
                    }
                    tran.Update(compra);
                }
                else
                {
                    tran.Insert(compra);
                }

                foreach (var it in itens)
                {
                    var p = tran.Find<Produto>(it.ProdutoId);
                    if (p == null || p.Estoque < it.Quantidade)
                        throw new InvalidOperationException($"Estoque insuficiente para \"{it.ProdutoNome}\".");

                    p.Estoque -= it.Quantidade;
                    tran.Update(p);

                    tran.Insert(new ItemCompra
                    {
                        CompraId = compra.Id,
                        ProdutoId = it.ProdutoId,
                        Quantidade = it.Quantidade,
                        PrecoUnitario = it.PrecoUnitario
                    });
                }
            });
        }

        public async Task ExcluirCompraAsync(int compraId)
        {
            var c = await GetConnAsync();
            await c.RunInTransactionAsync(tran =>
            {
                var itens = tran.Table<ItemCompra>().Where(i => i.CompraId == compraId).ToList();
                foreach (var i in itens)
                {
                    var p = tran.Find<Produto>(i.ProdutoId);
                    if (p != null) { p.Estoque += i.Quantidade; tran.Update(p); }
                    tran.Delete(i);
                }
                tran.Delete<Compra>(compraId);
            });
        }
    }
}