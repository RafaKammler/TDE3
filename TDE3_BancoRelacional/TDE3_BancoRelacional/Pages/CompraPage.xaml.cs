using System.Collections.ObjectModel;
using TDE3_BancoRelacional.Data;
using TDE3_BancoRelacional.Models;

namespace TDE3_BancoRelacional.Pages
{
    public partial class CompraPage : ContentPage
    {
        private readonly DatabaseService _db;
        private List<Cliente> _clientes = new();
        private List<Produto> _produtos = new();
        private readonly ObservableCollection<ItemCarrinho> _carrinho = new();
        private CompraResumo? _compraEditando;
        private Dictionary<int, int> _originais = new(); // qtd já reservada pela compra em edição

        public CompraPage(DatabaseService db)
        {
            InitializeComponent();
            _db = db;
            CarrinhoView.ItemsSource = _carrinho;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CarregarTudoAsync();
        }

        private async Task CarregarTudoAsync()
        {
            _clientes = await _db.GetClientesAsync();
            _produtos = await _db.GetProdutosAsync();
            ClientePicker.ItemsSource = _clientes;
            ProdutoPicker.ItemsSource = _produtos;
            ComprasView.ItemsSource = await _db.GetComprasAsync();
            AtualizarTotal();
        }

        private void AtualizarTotal() =>
            TotalLabel.Text = $"Total: {_carrinho.Sum(i => i.Subtotal):C}";

        private async void OnAdicionarItemClicked(object? sender, EventArgs e)
        {
            if (ProdutoPicker.SelectedItem is not Produto p)
            {
                await DisplayAlertAsync("Validação", "Selecione um produto.", "OK");
                return;
            }
            if (!int.TryParse(QtdEntry.Text, out var qtd) || qtd <= 0)
            {
                await DisplayAlertAsync("Validação", "Informe uma quantidade inteira maior que zero.", "OK");
                return;
            }

            var existente = _carrinho.FirstOrDefault(i => i.ProdutoId == p.Id);
            _originais.TryGetValue(p.Id, out var original);
            var disponivel = p.Estoque + original;

            if ((existente?.Quantidade ?? 0) + qtd > disponivel)
            {
                await DisplayAlertAsync("Estoque insuficiente", $"Disponível: {disponivel} unidade(s).", "OK");
                return;
            }

            if (existente != null)
            {
                var idx = _carrinho.IndexOf(existente);
                _carrinho[idx] = new ItemCarrinho
                {
                    ProdutoId = existente.ProdutoId,
                    ProdutoNome = existente.ProdutoNome,
                    PrecoUnitario = existente.PrecoUnitario,
                    Quantidade = existente.Quantidade + qtd
                };
            }
            else
            {
                _carrinho.Add(new ItemCarrinho
                {
                    ProdutoId = p.Id,
                    ProdutoNome = p.Nome,
                    PrecoUnitario = p.Preco,
                    Quantidade = qtd
                });
            }

            QtdEntry.Text = "";
            AtualizarTotal();
        }

        private void OnRemoverItemClicked(object? sender, EventArgs e)
        {
            if ((sender as Button)?.BindingContext is ItemCarrinho item)
            {
                _carrinho.Remove(item);
                AtualizarTotal();
            }
        }

        private async void OnSalvarCompraClicked(object? sender, EventArgs e)
        {
            if (ClientePicker.SelectedItem is not Cliente cliente)
            {
                await DisplayAlertAsync("Validação", "Selecione o cliente.", "OK");
                return;
            }
            if (_carrinho.Count == 0)
            {
                await DisplayAlertAsync("Validação", "Adicione pelo menos um item à compra.", "OK");
                return;
            }

            var compra = new Compra
            {
                Id = _compraEditando?.Id ?? 0,
                ClienteId = cliente.Id,
                Data = _compraEditando?.Data ?? DateTime.Now
            };

            try
            {
                await _db.SalvarCompraAsync(compra, _carrinho.ToList());
            }
            catch (InvalidOperationException ex)
            {
                await DisplayAlertAsync("Erro", ex.Message, "OK");
                return;
            }

            await DisplayAlertAsync("Sucesso", "Compra salva com sucesso!", "OK");
            await NovaCompraAsync();
        }

        private async void OnExcluirCompraClicked(object? sender, EventArgs e)
        {
            if (_compraEditando == null)
            {
                await DisplayAlertAsync("Atenção", "Selecione uma compra na lista.", "OK");
                return;
            }
            if (!await DisplayAlertAsync("Confirmar", $"Excluir a compra #{_compraEditando.Id}?", "Sim", "Não")) return;

            await _db.ExcluirCompraAsync(_compraEditando.Id);
            await NovaCompraAsync();
        }

        private async void OnNovaCompraClicked(object? sender, EventArgs e) => await NovaCompraAsync();

        private async void OnCompraSelecionada(object? sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not CompraResumo r) return;

            _compraEditando = r;
            ClientePicker.SelectedIndex = _clientes.FindIndex(c => c.Id == r.ClienteId);

            var itens = await _db.GetItensAsync(r.Id);
            _carrinho.Clear();
            foreach (var i in itens) _carrinho.Add(i);

            _originais = itens.ToDictionary(i => i.ProdutoId, i => i.Quantidade);
            SalvarBtn.Text = "Atualizar compra";
            AtualizarTotal();
        }

        private async Task NovaCompraAsync()
        {
            _compraEditando = null;
            _originais = new();
            _carrinho.Clear();
            ComprasView.SelectedItem = null;
            ClientePicker.SelectedIndex = -1;
            ProdutoPicker.SelectedIndex = -1;
            QtdEntry.Text = "";
            SalvarBtn.Text = "Finalizar compra";
            await CarregarTudoAsync(); // recarrega estoque e lista
        }
    }
}